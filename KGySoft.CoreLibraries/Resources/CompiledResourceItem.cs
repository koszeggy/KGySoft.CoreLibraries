#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: CompiledResourceItem.cs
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
using System.Collections.Specialized;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;

using KGySoft.CoreLibraries;
using KGySoft.Serialization.Binary;

#endregion

#region Suppressions

#if NETFRAMEWORK
// ReSharper disable NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract - wrong ToString annotation in older frameworks.
#endif

#endregion

namespace KGySoft.Resources
{
    /// <summary>
    /// Represents a resource item in a compiled assembly manifest resource stream (in a .NET .dll or .exe file).
    /// </summary>
    /// <remarks>
    /// <para>This class is the counterpart of the <see cref="ResXDataNode"/> type for compiled binary resource sets. An instance of this type is returned
    /// by the <see cref="O:KGySoft.Resources.HybridResourceManager.GetObject">GetObject</see> methods of <see cref="HybridResourceManager"/> and <see cref="DynamicResourceManager"/>
    /// classes when their <see cref="HybridResourceManager.SafeMode"/> property is <see langword="true"/>, and the resource was found in a compiled resource set.</para>
    /// <para>The purpose of this class is to safely examine the type of a resource item before actually deserializing it.</para>
    /// </remarks>
    [DebuggerDisplay("{Name,nq} ({ToString(),nq})")]
    public sealed class CompiledResourceItem
    {
        #region Constants

        private const int flagIsCached = 1;
        private const int flagIsCloned = flagIsCached << 1;

        #endregion

        #region Fields

        #region Static Fields

        private static readonly BitVector32.Section sectionFlags = BitVector32.CreateSection(flagIsCached | flagIsCloned);
        private static readonly BitVector32.Section sectionFormat = BitVector32.CreateSection((short)CompiledResourceFormat.StreamConstructor, sectionFlags);

        #endregion

        #region Instance Fields

        private readonly long dataPosition;
        private readonly CompiledResourceReader? reader;
        private readonly ResourceTypeCode typeCode;

        private BitVector32 state;
        private object? cachedValue;
        
        #endregion

        #endregion

        #region Properties

        #region Public Properties

        /// <summary>
        /// Gets the name of this resource.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the type information as a <see cref="string">string</see>. It can be either an assembly qualified name, if the type name is actually stored
        /// by the compiled resource stream, or just a full name for some natively supported types.
        /// The property returns <see langword="null"/> if the resource represents a <see langword="null"/> reference.
        /// </summary>
        public string? TypeName { get; }

        /// <summary>
        /// Gets the type code of the resource. When it returns <see cref="ResourceTypeCode.UserType"/>,
        /// the <see cref="TypeName"/> and <see cref="Format"/> properties provide more details.
        /// </summary>
        public ResourceTypeCode TypeCode => typeCode >= ResourceTypeCode.UserType ? ResourceTypeCode.UserType : typeCode;

        /// <summary>
        /// Gets the format of the raw data that can be obtained by the <see cref="GetRawData">GetRawData</see> method.
        /// When it returns <see cref="CompiledResourceFormat.KnownType"/>, it is always safe to call the <see cref="GetValue">GetValue</see> method.
        /// </summary>
        public CompiledResourceFormat Format => (CompiledResourceFormat)state[sectionFormat];

        #endregion

        #endregion

        #region Constructors

        internal CompiledResourceItem(string name, string? typeName)
        {
            Name = name;
            TypeName = typeName;
        }

        internal CompiledResourceItem(CompiledResourceReader reader, string name, string typeName, ResourceTypeCode typeCode, bool isExtendedFormat)
            : this(name, typeName)
        {
#if NET45_OR_GREATER || !NETFRAMEWORK
            Debug.Assert(reader.SyncRoot.IsHeldByCurrentThread);
#endif
            this.reader = reader;
            this.typeCode = typeCode;
            switch (typeCode)
            {
                case <= ResourceTypeCode.TimeSpan:
                    state[flagIsCached] = true;
                    break;

                case ResourceTypeCode.ByteArray or ResourceTypeCode.Stream:
                    state[flagIsCloned] = true;
                    break;

                case >= ResourceTypeCode.UserType:
                    CompiledResourceFormat format = isExtendedFormat ? (CompiledResourceFormat)reader.Reader.Read7BitInt() : CompiledResourceFormat.BinaryFormatter;
                    if (format is < CompiledResourceFormat.BinaryFormatter or > CompiledResourceFormat.StreamConstructor)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                    state[sectionFormat] = (int)format;
                    break;
            }

            dataPosition = reader.Reader.BaseStream.Position;
        }

        #endregion

        #region Methods

        #region Public Methods

        /// <summary>
        /// Retrieves the object that is stored by this <see cref="CompiledResourceItem"/>.
        /// </summary>
        /// <returns>The object that corresponds to the stored value.</returns>
        /// <exception cref="TypeLoadException">The corresponding type or its container assembly could not be loaded.</exception>
        /// <exception cref="SerializationException">An error occurred during the binary deserialization of the resource.</exception>
        /// <exception cref="BadImageFormatException">Invalid compiled resource stream.</exception>
        /// <exception cref="InvalidOperationException">An appropriate type converter is not available.</exception>
        /// <remarks>
        /// <note type="security">When using this method make sure that the .NET assembly file of the resource data to be deserialized is from a trusted source.
        /// This method might load assemblies during type resolve and allows deserializing resources by <see cref="BinaryFormatter"/>.
        /// To disallow loading assemblies or using unsafe deserialization use the <see cref="O:KGySoft.Resources.CompiledResourceItem.GetValueSafe">GetValueSafe</see> methods instead.</note>
        /// <para>If the stored value is already cached in memory, it is returned directly.</para>
        /// </remarks>
        public object? GetValue() => DoGetValue(typeCode is ResourceTypeCode.String, true, false);

        /// <summary>
        /// Retrieves the object that is stored by this <see cref="CompiledResourceItem"/>.
        /// </summary>
        /// <param name="expectedType">The expected type of the result. Can be <see langword="null"/> if the result is a natively supported type,
        /// or the result is already cached in this <see cref="CompiledResourceItem"/> instance. This parameter is optional.
        /// <br/>Default value: <see langword="null"/>.</param>
        /// <returns>The object that corresponds to the stored value.</returns>
        /// <exception cref="TypeLoadException">The corresponding type or its container assembly could not be loaded.</exception>
        /// <exception cref="ArgumentException"><paramref name="expectedType"/> is not <see langword="null"/>, and the actual type of the resource is not <paramref name="expectedType"/>.</exception>
        /// <exception cref="SerializationException">An error occurred during the binary deserialization of the resource.</exception>
        /// <exception cref="BadImageFormatException">Invalid compiled resource stream.</exception>
        /// <exception cref="InvalidOperationException">An appropriate type converter is not available.</exception>
        /// <remarks>
        /// <note type="security">When using this method it is guaranteed that no new assembly is loaded during the deserialization, and it throws a <see cref="SerializationException"/>
        /// if the resource was serialized by <see cref="BinaryFormatter"/>. To allow loading assemblies or using <see cref="BinaryFormatter"/>, use the <see cref="GetValue">GetValue</see> method instead.</note>
        /// <para>If the stored value is already cached in memory, it is returned directly.</para>
        /// </remarks>
        public object? GetValueSafe(Type? expectedType = null)
        {
            object? result = DoGetValue(false, true, true, expectedType);
            if (result is not null && expectedType?.CanAcceptValue(result) == false)
                Throw.ArgumentException(Res.ResourcesTypeMismatch(Name, expectedType, result.GetType()));
            return result;
        }

        /// <summary>
        /// Retrieves the object that is stored by this <see cref="CompiledResourceItem"/>.
        /// </summary>
        /// <typeparam name="T">The expected type of the result. For types that are not supported natively it should not be an interface or an abstract type
        /// but the exact type of the resource. Otherwise, if there is no cached result stored in this <see cref="ResXDataNode"/> instance
        /// the deserialization will fail due to an unexpected type.</typeparam>
        /// <returns>The object that corresponds to the stored value.</returns>
        /// <exception cref="TypeLoadException">The corresponding type or its container assembly could not be loaded.</exception>
        /// <exception cref="ArgumentException">The actual type of the resource is not <typeparamref name="T"/>.</exception>
        /// <exception cref="SerializationException">An error occurred during the binary deserialization of the resource.</exception>
        /// <exception cref="BadImageFormatException">Invalid compiled resource stream.</exception>
        /// <exception cref="InvalidOperationException">An appropriate type converter is not available.</exception>
        /// <remarks>
        /// <note type="security">When using this method it is guaranteed that no new assembly is loaded during the deserialization, and it throws a <see cref="SerializationException"/>
        /// if the resource was serialized by <see cref="BinaryFormatter"/>. To allow loading assemblies or using <see cref="BinaryFormatter"/>, use the <see cref="GetValue">GetValue</see> method instead.</note>
        /// <para>If the stored value is already cached in memory, it is returned directly.</para>
        /// </remarks>
        public T? GetValueSafe<[DynamicallyAccessedMembers(BinarySerializer.NeededMembers)]T>()
        {
            var result = DoGetValue(false, true, true, typeof(T));
            if (result is null)
            {
                if (typeof(T).IsValueType && !typeof(T).IsNullable())
                    Throw.ArgumentException(Res.SerializationNonNullResultExpected(typeof(T)));
            }
            else if (result is not T)
                Throw.ArgumentException(Res.ResourcesTypeMismatch(Name, typeof(T), result.GetType()));

            return (T?)result;
        }

        /// <summary>
        /// Gets the raw binary data as a <see cref="Stream"/>, as it is stored in the compiled assembly resource manifest.
        /// </summary>
        /// <returns>A <see cref="Stream"/> that represents the raw binary resource data.</returns>
        public Stream GetRawData() => reader is null ? Stream.Null : reader.GetStream(dataPosition, typeCode);

        /// <summary>
        /// Gets the string representation of this <see cref="CompiledResourceItem"/>.
        /// If the resource is already deserialized and cached, it returns the <see cref="Object.ToString">ToString</see> of the possibly cached value;
        /// otherwise, it returns the type name of the resource. If the resource represents a <see langword="null"/> reference, it returns an empty string.
        /// </summary>
        /// <returns>The string representation of this <see cref="CompiledResourceItem"/>.</returns>
        public override string ToString() => typeCode == ResourceTypeCode.Null ? String.Empty
            : cachedValue is object value ? value.ToString() ?? String.Empty
            : GetAvailableTypeName();

        #endregion

        #region Internal Methods

        /// <summary>
        /// Called from <see cref="CompiledResourceSet"/> when <see cref="CompiledResourceSet.SafeMode"/> is <see langword="false"/>.
        /// </summary>
        internal object? GetValueInternal(bool isString, bool cloneValue) => DoGetValue(isString, cloneValue, false);

        /// <summary>
        /// Called from <see cref="CompiledResourceSet"/> when <see cref="CompiledResourceSet.SafeMode"/> is <see langword="true"/>.
        /// </summary>
        internal object? GetStringSafe()
        {
            if (typeCode == ResourceTypeCode.Null)
                return null;

            object? result = cachedValue;
            if (result is string str)
                return str;

            // returning a string for any type
            if (result is not null)
                return result.ToStringInternal(CultureInfo.InvariantCulture);

            // actual non-loaded string: loading and always caching the string value
            if (typeCode == ResourceTypeCode.String)
                return cachedValue ??= (string)reader!.LoadObject(Name, dataPosition, typeCode, Format, false)!;

            // non-loaded non-string resource in safe mode: returning the type name as string
            return GetAvailableTypeName();
        }

        /// <summary>
        /// Trying to get the value as a memory stream. In safe mode returns null only if the resource is actually null.
        /// In non-safe mode returns null if there is no deserialized memory stream available - depending on TypeCode, the caller should go for a 2nd attempt with GetValue[Internal].
        /// </summary>
        internal MemoryStream? TryGetMemoryStreamDirect(bool safeMode)
        {
            // cached memory stream - trying to avoid reallocating the buffer
            if (cachedValue is MemoryStream ms)
                return new MemoryStream(ms.TryGetInternalBuffer() ?? ms.ToArray(), false);

            // actual stream
            if (typeCode == ResourceTypeCode.Stream)
            {
                // The result is normally an UnmanagedMemoryStream, but on partially trusted domains an actual MemoryStream is returned.
                Stream stream = GetRawData();
#if NETFRAMEWORK || NETSTANDARD2_0 // only in .NET Framework: the stream can be an actual MemoryStream, which is cached
                if (cachedValue == null && EnsureIsCached(stream))
                    cachedValue = stream;
#endif
                return stream.AsMemoryStream();
            }

            // actual null resource
            if (typeCode == ResourceTypeCode.Null)
                return null;

            // byte array or anything else in safe mode: returning the underlying stream
            if (typeCode == ResourceTypeCode.ByteArray || safeMode)
                return GetRawData().AsMemoryStream();

            // other value in non-safe mode: returning a null result, and depending on TypeCode, expecting a follow-up call that deserializes the value
            return null;
        }

        #endregion

        #region Private Methods

        private object? DoGetValue(bool isString, bool cloneValue, bool safeMode, Type? expectedType = null)
        {
            Debug.Assert(cachedValue == null || state[sectionFlags] != 0, "When cachedValue is set, IsCached/IsCloned flags are expected to be set");
            if (cachedValue is string || typeCode == ResourceTypeCode.Null)
                return cachedValue;

            if (isString)
            {
                Debug.Assert(expectedType is null);
                if (typeCode is not ResourceTypeCode.String)
                    Throw.InvalidOperationException(Res.ResourcesNonStringResourceWithType(Name, cachedValue?.GetType().GetName(TypeNameKind.LongName) ?? GetAvailableTypeName()));
                cachedValue ??= reader!.LoadObject(Name, dataPosition, typeCode, Format, safeMode);
                Debug.Assert(cachedValue is string);
                return cachedValue;
            }

            // special handling for memory stream: though not returning the cached value, trying to avoid cloning the buffer
            if (cachedValue is MemoryStream ms)
                return new MemoryStream(ms.TryGetInternalBuffer() ?? ms.ToArray(), false);

            if (cachedValue != null && (state[flagIsCached] || !cloneValue))
                return cachedValue;

            object? result = reader!.LoadObject(Name, dataPosition, typeCode, Format, safeMode, expectedType);
            if (cachedValue == null
                && result is not (null or UnmanagedMemoryStream) // never caching an UnmanagedMemoryStream, even if cloneValue is false; null is not really expected here, but can be returned by a binary formatted IObjectReference, for example
                && (EnsureIsCached(result) || !cloneValue)) // the order should not be reversed, so the flags are always set with cachedValue
            {
                cachedValue = result;
            }

            return result;
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private bool EnsureIsCached(object obj)
        {
            bool isCached = state[flagIsCached];
            if (state[sectionFlags] != 0)
                return isCached;

            // Neither IsCached, nor IsCloned is set: evaluating CanOmitCloning.
            // Caching non-derived memory stream (e.g. by BinaryFormatter or in a partially trusted domain), so its buffer can be reused without reallocating it.
            isCached = obj.GetType() == typeof(MemoryStream) || obj.GetType().CanOmitCloning();
            lock (reader!.SyncRoot)
            {
                if (isCached)
                    state[flagIsCached] = true;
                else
                    state[flagIsCloned] = true;
            }

            return isCached;
        }

        private string GetAvailableTypeName()
        {
            if (TypeName != null)
                return TypeName;
            ResourceTypeCode code = (ResourceTypeCode)Math.Min((int)typeCode, (int)ResourceTypeCode.UserType);
            return code.ToString(EnumFormattingOptions.Auto);
        }

        #endregion

        #endregion
    }
}
