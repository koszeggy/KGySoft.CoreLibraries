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

using System;
using System.Collections;
using System.IO;
using System.Resources;

using KGySoft.Collections;
using KGySoft.CoreLibraries;

#endregion

namespace KGySoft.Resources
{
    /// <summary>
    /// Similar to RuntimeResourceSet, but with security fixes. Used by <see cref="HybridResourceManager"/> for compiled resources.
    /// Though unlike the base ResourceSet, RuntimeResourceSet does not the all types immediately, it still uses Type.GetType to resolve types.
    /// When used from HRM, GetObject returns a safe wrapper in safe mode that allows checking the type as a string before actually getting the value.
    /// Also, supports AOT mode much better than RuntimeResourceSet, which is very picky for the types in AOT mode.
    /// When using a regular ResourceManager, types in the .resx files must be used very carefully for AOT mode:
    /// - the assembly part can only be omitted for simple types, e.g.type="System.Byte", but not type="System.Byte[]"
    /// - the assembly MUST be mscorlib with full name (no aliases are tolerated, except for WinForms' ResXFileRef)
    /// - System.IO.MemoryStream can also be used, but only with AQN, using mscorlib identity with no alias
    /// - every other type attempt throws FileNotFoundException: Could not resolve assembly 'System.Reflection.Metadata.AssemblyNameInfo' when opening a resource set, even if only string resources are actually accessed.
    /// </summary>
    internal sealed partial class CompiledResourceSet : ResourceSet
    {
        #region Nested types

        #region Enumerations

        internal enum ResourceTypeCode
        {
            // Primitives
            Null = 0,
            String = 1,
            Boolean = 2,
            Char = 3,
            Byte = 4,
            SByte = 5,
            Int16 = 6,
            UInt16 = 7,
            Int32 = 8,
            UInt32 = 9,
            Int64 = 0xa,
            UInt64 = 0xb,
            Single = 0xc,
            Double = 0xd,
            Decimal = 0xe,
            DateTime = 0xf,
            TimeSpan = 0x10,

            LastPrimitive = TimeSpan,

            // types with a special representation
            ByteArray = 0x20,
            Stream = 0x21,

            // User types - deserialization requires TypeConverter, ctor with Stream, or BinaryFormatter
            StartOfUserTypes = 0x40
        }

        #endregion

        #region Nested structs

        #region ResourceLocator struct

        private struct ResourceLocator
        {
            #region Properties

            internal int DataPosition { get; }

            internal object? Value { get; }

            #endregion

            #region Constructors

            internal ResourceLocator(int dataPos, object? value)
            {
                DataPosition = dataPos;
                Value = value;
            }

            #endregion

            #region Methods

            internal static bool CanCache(ResourceTypeCode value)
            {
#warning TODO: remove, apply the same logic as in
                return value <= ResourceTypeCode.LastPrimitive;
            }

            #endregion
        }

        #endregion

        #endregion

        #endregion

        #region Fields

        private bool safeMode;
        private bool cloneValues;
        private StringKeyedDictionary<ResourceLocator>? resources;
        private StringKeyedDictionary<ResourceLocator>? resourcesIgnoreCase;
        private CompiledResourceReader? resReader;

        #endregion

        #region Properties

        #region Public Properties

#warning TODO: set by caller GetResourceSet, implement interface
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

        #endregion

        #region Internal Properties

#warning TODO: set by caller GetResourceSet, implement interface
        internal bool SafeMode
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

        #endregion

        #region Constructors

        private CompiledResourceSet(BinaryReader br, bool useExtensions)
        {
#if NETFRAMEWORK
            // base ctor initializes a Hashtable that we don't need (and the base(false) ctor is not available).
            Table = null;
#endif

            resources = new StringKeyedDictionary<ResourceLocator>();
            resReader = new CompiledResourceReader(this, br, useExtensions);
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

        private static bool IsDefaultReader(string readerTypeName, out bool enableExtensions)
        {
#warning TODO: IsDefaultReader
            enableExtensions = readerTypeName.StartsWith("System.Resources.Extensions.DeserializingResourceReader", StringComparison.Ordinal);
            return true;
            // System.Resources.ResourceReader, mscorlib, Version=2.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089
            // System.Resources.ResourceReader, mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089
            // System.Resources.Extensions.DeserializingResourceReader, System.Resources.Extensions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51
        }

        private static bool IsDefaultResourceSet(string resSetTypeName)
        {
#warning TODO: IsDefaultResourceSet
            return true;
            // System.Resources.RuntimeResourceSet
            // System.Resources.Extensions.RuntimeResourceSet, System.Resources.Extensions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51
        }

        private static object? ReadValue(CompiledResourceReader reader, string name, int dataPos, bool isString, out ResourceLocator locator)
        {
            object? value;
            ResourceTypeCode typeCode;

            if (isString)
            {
                value = reader.LoadString(name, dataPos);
                typeCode = ResourceTypeCode.String;
            }
            else
            {
                value = reader.LoadObject(name, dataPos, out typeCode);
            }

            locator = new ResourceLocator(dataPos, ResourceLocator.CanCache(typeCode) ? value : null);
            return value;
        }

        #endregion

        #endregion

        #region Instance Methods

        #region Public Methods

        public override string? GetString(string name) => (string?)GetValueInternal(name, false, true, safeMode, cloneValues, resources, ref resourcesIgnoreCase);

        public override string? GetString(string name, bool ignoreCase) => (string?)GetValueInternal(name, ignoreCase, true, safeMode, cloneValues, resources, ref resourcesIgnoreCase);

        public override object? GetObject(string name) => GetValueInternal(name, false, false, safeMode, cloneValues, resources, ref resourcesIgnoreCase);

        public override object? GetObject(string name, bool ignoreCase) => GetValueInternal(name, ignoreCase, false, safeMode, cloneValues, resources, ref resourcesIgnoreCase);

        public override IDictionaryEnumerator GetEnumerator()
        {
            if (resReader is not CompiledResourceReader reader)
                return Throw.ObjectDisposedException<IDictionaryEnumerator>();
            return reader.GetEnumeratorInternal();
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

        private object? GetValueInternal(string name, bool ignoreCase, bool isString, bool asSafe, bool cloneValue, StringKeyedDictionary<ResourceLocator>? data, ref StringKeyedDictionary<ResourceLocator>? dataCaseInsensitive)
        {
            if (data == null || resReader is not CompiledResourceReader reader)
                return Throw.ObjectDisposedException<object>();
            if (name == null!)
                Throw.ArgumentNullException(Argument.name);

            object? value;
            ResourceLocator resEntry;

            lock (data.SyncRootInternal)
            {
                // Find the offset within the data section
                int dataPos;
                if (data.TryGetValue(name, out resEntry))
                {
                    value = resEntry.Value;
                    if (value != null)
                        return value;

                    // When data type cannot be cached
                    dataPos = resEntry.DataPosition;
                    return isString ? reader.LoadString(name, dataPos) : reader.LoadObject(name, dataPos);
                }

                dataPos = reader.FindPosForResource(name);
                if (dataPos >= 0)
                {
                    value = ReadValue(reader, name, dataPos, isString, out resEntry);
                    data[name] = resEntry;
                    return value;
                }
            }

            if (!ignoreCase)
            {
                return null;
            }

            // We haven't found the particular resource we're looking for
            // and may have to search for it in a case-insensitive way.
            bool initialize = false;
            if (dataCaseInsensitive == null)
            {
                dataCaseInsensitive = new StringKeyedDictionary<ResourceLocator>(StringSegmentComparer.OrdinalIgnoreCase);
                initialize = true;
            }

            lock (dataCaseInsensitive.SyncRootInternal)
            {
                if (initialize)
                {
                    // TODO: make it work without en.DataPosition (Value should return a CompiledResourceDataNode)
                    CompiledResourceReader.CompiledResourceEnumerator en = reader.GetEnumeratorInternal();
                    while (en.MoveNext())
                    {
                        // The resource key must be read before the data position.
                        string currentKey = (string)en.Key;
                        ResourceLocator resLoc = new ResourceLocator(en.DataPosition, null);
                        dataCaseInsensitive.Add(currentKey, resLoc);
                    }
                }

                if (!dataCaseInsensitive.TryGetValue(name, out resEntry))
                    return null;

                if (resEntry.Value != null)
                    return resEntry.Value;

                value = ReadValue(reader, name, resEntry.DataPosition, isString, out resEntry);

                if (resEntry.Value != null)
                    dataCaseInsensitive[name] = resEntry;
            }

            return value;
        }

        #endregion

        #endregion

        #endregion
    }
}
