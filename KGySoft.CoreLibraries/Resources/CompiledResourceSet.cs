#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: CompiledResourceSet.cs
///////////////////////////////////////////////////////////////////////////////
//  Copyright (C) KGy SOFT, 2005-2026 - All Rights Reserved
//
//  You should have received a copy of the LICENSE file at the top-level
//  directory of this distribution.
//
//  Please refer to the LICENSE file if you want to use this source code.
///////////////////////////////////////////////////////////////////////////////

#endregion

#region Usings

using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Resources;

using KGySoft.Collections;
using KGySoft.CoreLibraries;
using KGySoft.Reflection;

#endregion

namespace KGySoft.Resources
{
    /// <summary>
    /// Similar to RuntimeResourceSet, but with security fixes. Used by <see cref="HybridResourceManager"/> for compiled resources.
    /// Though unlike the base ResourceSet, RuntimeResourceSet does not load all types immediately, it still uses Type.GetType to resolve types.
    /// Also, supports AOT mode much better than RuntimeResourceSet, which is very picky for the types in AOT mode.
    /// When using a regular ResourceManager, types in the .resx files must be used very carefully for AOT mode:
    /// - the assembly part can only be omitted for simple types, e.g.type="System.Byte", but not type="System.Byte[]"
    /// - the assembly MUST be mscorlib with full name (no aliases are tolerated, except for WinForms' ResXFileRef)
    /// - System.IO.MemoryStream can also be used, but only with AQN, using mscorlib identity with no alias
    /// - every other type attempt throws FileNotFoundException: Could not resolve assembly 'System.Reflection.Metadata.AssemblyNameInfo' when opening a resource set, even if only string resources are actually accessed.
    /// Furthermore, it supports SafeMode, in which GetObject returns a CompiledResourceItem, and GetString never throws. The public SafeMode property is now set only
    /// when the resource set itself is returned (getting a resource from the manager uses GetValueInternal instead), but if there will be some AssemblyManifestResourceManager class,
    /// then maybe this class can be made public as well, similarly to ResXResourceManager and ResXResourceSet.
    /// </summary>
    internal sealed class CompiledResourceSet : ResourceSet, IResourceSetInternal, IEnumerable
    {
        #region Nested classes

        private sealed class CompiledResourceEnumerator : IDictionaryEnumerator
        {
            #region Enumerations

            private enum States
            {
                BeforeFirst,
                Enumerating,
                AfterLast
            }

            #endregion

            #region Fields

            private readonly CompiledResourceSet owner;

            private StringKeyedDictionary<ResourceLocator>.Enumerator wrappedEnumerator;
            private States state;
            private CompiledResourceItem? currentNode; // used when the resource is loaded by the enumerator

            #endregion

            #region Properties

            public object Current => Entry;

            public DictionaryEntry Entry
            {
                get
                {
                    if (state != States.Enumerating)
                        Throw.InvalidOperationException(Res.IEnumeratorEnumerationNotStartedOrFinished);

                    KeyValuePair<string, ResourceLocator> current = wrappedEnumerator.Current;

                    // If the resource has not been loaded yet, the ResourceLocator.Value field is null. In that case we load the value by CompiledResourceSet.GetValueInternal,
                    // which also sets the Value in the StringKeyedDictionary by reference. As current is a copy here, it will not appear in currentValue, so we cache the result
                    // in the currentNode field, which is relevant only when someone reads the Current, Value or Entry properties of this enumerator multiple times
                    // without moving to the next entry. On repeated enumerations current.Value.Value will never be null again.
                    // NOTE: the resource is still not deserialized at this step, because asSafe is true, so GetValueInternal returns only the CompiledResourceDataNode.
                    CompiledResourceItem value = current.Value.Value
                        ?? (currentNode ??= (CompiledResourceItem)owner.GetValueInternal(current.Key, ignoreCase: false, isString: false, asSafe: true, cloneValue: false)!);

                    // This is where an actual deserialization may occur, if safeMode is false. It can even be toggled during the enumeration.
                    return new DictionaryEntry(current.Key, owner.safeMode ? value : value.GetValueInternal(false, owner.cloneValues));
                }
            }

            public object Key
            {
                get
                {
                    if (state != States.Enumerating)
                        Throw.InvalidOperationException(Res.IEnumeratorEnumerationNotStartedOrFinished);
                    return wrappedEnumerator.Current.Key;
                }
            }

            public object? Value => Entry.Value;

            #endregion

            #region Constructors

            internal CompiledResourceEnumerator(CompiledResourceSet owner)
            {
                this.owner = owner;
                StringKeyedDictionary<ResourceLocator>? data = owner.resources;
                if (data == null)
                    Throw.ObjectDisposedException();
                wrappedEnumerator = data.GetEnumerator();
                state = States.BeforeFirst;
            }

            #endregion

            #region Methods

            public bool MoveNext()
            {
                if (state == States.AfterLast)
                    return false;
                if (state == States.BeforeFirst)
                    state = States.Enumerating;

                currentNode = null;
                if (wrappedEnumerator.MoveNext())
                    return true;

                state = States.AfterLast;
                return false;
            }

            public void Reset()
            {
                state = States.BeforeFirst;
                wrappedEnumerator.Reset();
            }

            #endregion
        }

        #endregion

        #region Constants

        private const string defaultReaderName = "System.Resources.ResourceReader";
        private const string defaultExtensionsReaderName = "System.Resources.Extensions.DeserializingResourceReader";
        private const string defaultResourceSetName = "System.Resources.RuntimeResourceSet";
        private const string defaultExtensionsResourceSetName = "System.Resources.Extensions.RuntimeResourceSet";
        private const string resourceExtensionsAssemblyName = "System.Resources.Extensions";

        #endregion

        #region Fields

        private bool safeMode;
        private bool cloneValues = true;
        private StringKeyedDictionary<ResourceLocator>? resources;
        private StringKeyedDictionary<ResourceLocator>? resourcesIgnoreCase;
        private CompiledResourceReader? resReader;

        #endregion

        #region Properties

        #region Public Properties

        public bool CloneValues
        {
            get => cloneValues;
            set
            {
                if (resources == null)
                    Throw.ObjectDisposedException();
                cloneValues = value;
            }
        }

        public bool SafeMode
        {
            get => safeMode;
            set
            {
                if (resources == null)
                    Throw.ObjectDisposedException();
                safeMode = value;
            }
        }

        #endregion

        #region Internal Properties

        internal StringKeyedDictionary<ResourceLocator>? ResourcesInternal => resources;

        #endregion

        #endregion

        #region Constructors

        private CompiledResourceSet(BinaryReader br, bool useExtensions)
        {
#if NETFRAMEWORK
            // base ctor initializes a Hashtable that we don't need (and the base(false) ctor is not available).
            Table = null;
#endif

            resReader = new CompiledResourceReader(this, br, useExtensions, out resources);
        }

        #endregion

        #region Methods

        #region Static Methods

        #region Internal Methods

        /// <summary>
        /// Similar to ManifestBasedResourceGroveler.CreateResourceSet.
        /// Security fix: not using Type.GetType for custom resource reader and resource set types. Actually not allowing any custom reader/set types.
        /// If that was needed, we could use some expected types like in the safe-mode serializers that could be configured in HybridResourceManager, for example.
        /// </summary>
        internal static CompiledResourceSet Create(Stream stream)
        {
            Debug.Assert(stream.CanSeek, "Expected to be called with a manifest resource stream, which is seekable");
            var reader = new BinaryReader(stream);

            // Checking the header, including the desired reader and resource set type.
            // The stream position of the reader is after these entries when creating the resource set.
            int id = reader.ReadInt32();
            if (id != ResourceManager.MagicNumber)
                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
            int headerVersion = reader.ReadInt32();
            if (headerVersion <= 0)
                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

            // Checking reader and set types. Allowing default types only.
            // NOTE: If System.Resources.ResourceManager.AllowCustomResourceTypes (app context switch, default: true) gets true,
            // the type names are resolved by the unsafe Type.GetType. We don't allow custom types, because we cannot guarantee that
            // a custom reader and/or resource set can handle resources safely, and they have no API to get a wrapper in safe mode either.
            int numBytesToSkip = reader.ReadInt32();
            long endPosition = reader.BaseStream.Position + numBytesToSkip;
            string readerTypeName = reader.ReadString();
            if (!IsDefaultReader(readerTypeName, out bool enableExtensions))
                Throw.NotSupportedException(Res.ResourcesCustomCompiledReaderNotSupported(readerTypeName));
            string resSetTypeName = reader.ReadString();
            if (!IsDefaultResourceSet(resSetTypeName))
                Throw.NotSupportedException(Res.ResourcesCustomCompiledSetNotSupported(resSetTypeName));

            reader.BaseStream.Seek(endPosition, SeekOrigin.Begin);
            return new CompiledResourceSet(reader, enableExtensions);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Gets whether the specified reader type name is one of the default compiled resource reader types.
        /// Typical values:
        /// - System.Resources.ResourceReader, mscorlib, Version=2.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089
        /// - System.Resources.ResourceReader, mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089
        /// - System.Resources.Extensions.DeserializingResourceReader, System.Resources.Extensions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51
        /// </summary>
        private static bool IsDefaultReader(string readerTypeName, out bool enableExtensions)
        {
            // This would not work for generics, but the expected type names are not generic.
            var segment = new StringSegmentInternal(readerTypeName);
            segment.TryGetNextSegment(',', out StringSegmentInternal typeName);
            segment.TryGetNextSegment(',', out StringSegmentInternal asmName);
            typeName.TrimEnd();
            asmName.Trim();
            enableExtensions = false;

            if (typeName.Equals(defaultReaderName))
                return asmName.Length == 0 || asmName.EqualsOrdinalIgnoreCase(AssemblyResolver.MscorlibName);

            if (!typeName.Equals(defaultExtensionsReaderName) || (asmName.Length != 0 && !asmName.EqualsOrdinalIgnoreCase(resourceExtensionsAssemblyName)))
                return false;

            enableExtensions = true;
            return true;
        }

        /// <summary>
        /// Gets whether the specified resource set type name is one of the default compiled resource set types.
        /// Typical values:
        /// - System.Resources.RuntimeResourceSet
        /// - System.Resources.Extensions.RuntimeResourceSet, System.Resources.Extensions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51
        /// </summary>
        private static bool IsDefaultResourceSet(string resSetTypeName)
        {
            // This would not work for generics, but the expected type names are not generic.
            var segment = new StringSegmentInternal(resSetTypeName);
            segment.TryGetNextSegment(',', out StringSegmentInternal typeName);
            segment.TryGetNextSegment(',', out StringSegmentInternal asmName);
            typeName.TrimEnd();
            asmName.Trim();

            return typeName.Equals(defaultResourceSetName) && (asmName.Length == 0 || asmName.EqualsOrdinalIgnoreCase(AssemblyResolver.MscorlibName))
                || typeName.Equals(defaultExtensionsResourceSetName) && (asmName.Length == 0 || asmName.EqualsOrdinalIgnoreCase(resourceExtensionsAssemblyName));
        }

        #endregion

        #endregion

        #region Instance Methods

        #region Public Methods

        public override string? GetString(string name) => (string?)GetValueInternal(name, false, true, safeMode, cloneValues);

        public override string? GetString(string name, bool ignoreCase) => (string?)GetValueInternal(name, ignoreCase, true, safeMode, cloneValues);

        public override object? GetObject(string name) => GetValueInternal(name, false, false, safeMode, cloneValues);

        public override object? GetObject(string name, bool ignoreCase) => GetValueInternal(name, ignoreCase, false, safeMode, cloneValues);

        public override IDictionaryEnumerator GetEnumerator() => new CompiledResourceEnumerator(this);

        public bool ContainsResource(string name, bool ignoreCase)
        {
            if (resources is not StringKeyedDictionary<ResourceLocator> res)
                return Throw.ObjectDisposedException<bool>();
            if (res.ContainsKey(name))
                return true;

            if (!ignoreCase)
                return false;

            InitResourcesIgnoreCase();
            if (resourcesIgnoreCase is not StringKeyedDictionary<ResourceLocator> resIgnoreCase)
                return Throw.ObjectDisposedException<bool>();
            return resIgnoreCase.ContainsKey(name);
        }

        #endregion

        #region Internal Methods

        internal object? GetValueInternal(string name, bool ignoreCase, bool isString, bool asSafe, bool cloneValue)
        {
            StringKeyedDictionary<ResourceLocator>? data = resources;
            if (data == null || resReader is not CompiledResourceReader reader)
                return Throw.ObjectDisposedException<object>();
            if (name == null!)
                Throw.ArgumentNullException(Argument.name);

            // Obtaining a reference to the resource entry if it exists. Unlike in the System version, we hash only once,
            // lock only when the resource is not cached yet (or when initializing the case-insensitive cache), and we don't rely on the hashing algorithm.
            // Loading the value this way also prevents changing the dictionary, so no InvalidOperationException is thrown from the enumerator.
            ref ResourceLocator resEntry = ref data.TryGetValueRef(name, out bool found);
            if (!found)
            {
                if (!ignoreCase)
                    return null;

                StringKeyedDictionary<ResourceLocator>? dataIgnoreCase = resourcesIgnoreCase;
                if (dataIgnoreCase == null)
                {
                    InitResourcesIgnoreCase();
                    dataIgnoreCase = resourcesIgnoreCase;
                    if (dataIgnoreCase == null)
                        return Throw.ObjectDisposedException<object>();

                    resEntry = dataIgnoreCase.TryGetValueRef(name, out found);
                    if (!found)
                        return null;
                }
            }

            // Here we have the resource entry, though it might not be loaded yet.
            if (resEntry.Value == null)
            {
                // Loading the resource. NOTE: unlike in System version, we lock only for loading the resource data.
                // We lock always on the case-sensitive cache, though the entry can belong to the case-insensitive one, which is alright.
                lock (data.SyncRootInternal)
                {
                    // not null: lost race - though in worst case we might deserialize the resource twice, but the lock guarantees that we always store and return the first instance
                    resEntry.Value ??= reader.LoadResource(name, resEntry.DataPosition);
                }
            }

            Debug.Assert(resEntry.Value != null);
            return asSafe
                ? isString ? resEntry.Value!.GetStringSafe() : resEntry.Value
                : resEntry.Value!.GetValueInternal(isString, cloneValue);
        }

        #endregion

        #region Protected Methods

        protected override void Dispose(bool disposing)
        {
            if (resReader is not CompiledResourceReader reader)
                return;

            if (disposing)
                reader.Dispose();

            resReader = null;
            resources = null;
            resourcesIgnoreCase = null;
            base.Dispose(disposing);
        }

        #endregion

        #region Private Methods

        private void InitResourcesIgnoreCase()
        {
            StringKeyedDictionary<ResourceLocator>? data = resources;
            if (data == null)
                Throw.ObjectDisposedException();
            
            lock (data.SyncRootInternal)
            {
                // not null: lost race
                if (resourcesIgnoreCase != null)
                    return;

                // not using the collection constructor, because by ignoring the case we may have collisions
                var dataIgnoreCase = new StringKeyedDictionary<ResourceLocator>(data.Count, true);
                foreach (KeyValuePair<string, ResourceLocator> item in data)
                    dataIgnoreCase[item.Key] = item.Value;

                resourcesIgnoreCase = dataIgnoreCase;
            }
        }

        #endregion

        #region Explicitly Implemented Interface Methods

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        object? IResourceSetInternal.GetResource(string name, bool ignoreCase, bool isString, bool asSafe, bool cloneValue)
            => GetValueInternal(name, ignoreCase, isString, asSafe, cloneValue);

        #endregion

        #endregion

        #endregion
    }
}
