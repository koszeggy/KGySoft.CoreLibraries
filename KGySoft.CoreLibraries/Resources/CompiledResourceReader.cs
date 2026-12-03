#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: CompiledResourceReader.cs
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
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Threading;

using KGySoft.Collections;
using KGySoft.ComponentModel;
using KGySoft.CoreLibraries;
using KGySoft.Reflection;
using KGySoft.Serialization;
using KGySoft.Serialization.Binary;

#endregion

#region Suppressions

#if NET5_0_OR_GREATER
#pragma warning disable SYSLIB0011 // Type is obsolete - supporting BinaryFormatter-serialized resources for compatibility reasons in non-safe mode
#endif

#endregion

namespace KGySoft.Resources
{
    internal sealed class CompiledResourceReader : IDisposable
    {
        #region Nested types

        #region Enumerations

        private enum ResourceSetVersion { V1 = 1, V2 = 2 }

        #endregion

        #region Nested classes

        private sealed class UnknownType;

        #endregion

        #endregion

        #region Constants

        private const ResourceTypeCode startOfUserTypes = ResourceTypeCode.UserType;
        private const string unknownTypeName = "System.Resources.Extensions.UnknownType";
        private const string defaultReaderName = "System.Resources.ResourceReader";
        private const string defaultExtensionsReaderName = "System.Resources.Extensions.DeserializingResourceReader";
        private const string defaultResourceSetName = "System.Resources.RuntimeResourceSet";
        private const string defaultExtensionsResourceSetName = "System.Resources.Extensions.RuntimeResourceSet";
        private const string resourceExtensionsAssemblyName = "System.Resources.Extensions";

        #endregion

        #region Fields

        private readonly BinaryReader reader;
        private readonly UnmanagedMemoryStream? nativeStream;
        private readonly bool extensionsEnabled;
        private readonly ResourceSetVersion version;
        private readonly (string Name, Type? Type)[] types;
        private readonly long dataSectionOffset;
        private readonly Lock syncRoot = new();

        private StringKeyedDictionary<ResourceLocator>? resources;

        #endregion

        #region Properties

        internal Lock SyncRoot => syncRoot;

        internal StringKeyedDictionary<ResourceLocator>? Resources => resources;

        [SuppressMessage("ReSharper", "InconsistentlySynchronizedField", Justification = "False alarm, the ctor (ReadName) is alright with no locks")]
        internal long Position => reader.BaseStream.Position;

        #endregion

        #region Constructors

        private CompiledResourceReader(Stream stream)
        {
            reader = new BinaryReader(stream);

#if NETFRAMEWORK || NETSTANDARD2_0
            if (!EnvironmentHelper.IsPartiallyTrustedDomain)
#endif
            {
                nativeStream = stream as UnmanagedMemoryStream;
            }

            try
            {
                // Checking the header, including the desired reader and resource set type.
                // The stream reader.BaseStream.Position of the reader is after these entries when creating the resource set.
                int id = ReadInt32();
                if (id != ResourceManager.MagicNumber)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                int headerVersion = ReadInt32();
                if (headerVersion <= 0)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                // Checking reader and set types. Allowing default types only.
                // NOTE: If System.Resources.ResourceManager.AllowCustomResourceTypes (app context switch, default: true) gets true,
                // the type names are resolved by the unsafe Type.GetType. We don't allow custom types, because we cannot guarantee that
                // a custom reader and/or resource set can handle resources safely, and they have no API to get a wrapper in safe mode either.
                int numBytesToSkip = ReadInt32();
                long endPosition = stream.Position + numBytesToSkip;
                string readerTypeName = ReadString();
                if (!IsDefaultReader(readerTypeName, out extensionsEnabled))
                    Throw.NotSupportedException(Res.ResourcesCustomCompiledReaderNotSupported(readerTypeName));
                string resSetTypeName = ReadString();
                if (!IsDefaultResourceSet(resSetTypeName))
                    Throw.NotSupportedException(Res.ResourcesCustomCompiledSetNotSupported(resSetTypeName));

                stream.Seek(endPosition, SeekOrigin.Begin);
                version = (ResourceSetVersion)ReadInt32();
                if (version is not (ResourceSetVersion.V1 or ResourceSetVersion.V2))
                    Throw.NotSupportedException(Res.ResourcesCompiledSetVersionNotSupported((int)version));

                int count = ReadInt32();
                if (count < 0)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                resources = new StringKeyedDictionary<ResourceLocator>(count);

                // Types: Reading only the names without resolving them.
                int typesCount = ReadInt32();
                if (typesCount < 0)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                types = new (string, Type?)[typesCount];
                for (int i = 0; i < typesCount; i++)
                    types[i].Name = ReadString();

                // Here start the name hashes aligned to 8 bytes. We skip this part, because we read all names,
                // so we don't need to rely on the custom hash implementation. We temporarily skip the names as well,
                // because we need to read the name section offset first, which is after the names.
                long pos = stream.Position;
                long offset = count * 8; // * 8: count x hash + count x name position
                int alignedPos = (int)pos & 7;
                if (alignedPos != 0)
                    offset += 8 - alignedPos;

                stream.Seek(offset, SeekOrigin.Current);
                dataSectionOffset = ReadInt32();
                long nameSectionOffset = stream.Position;
                if (dataSectionOffset < nameSectionOffset)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                // Seeking back to the names, and reading them as well. NOTE: the original implementation reads and stores the hashes and the positions only,
                // but after all that is less performant, because on it may hash three times: once to check if the item is already cached, and then two times again if it was not found in the
                // dictionary (the 3rd one is when the ResourceLocator is set back in the cache). Also, the second hashing must follow a very strict implementation,
                // combined with a binary search and a custom equality check between a string and an unmanaged memory section. So we read the names along with the resource locations initially.
                // The locators are not replaced anymore, only their Value might be set. It also makes full enumerations more performant.
                stream.Seek(-(count + 1) * 4, SeekOrigin.Current);
                for (int i = 0; i < count; i++)
                {
                    int namePosition = ReadInt32();
                    if (namePosition < 0)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                    resources[ReadName(nameSectionOffset + namePosition, out int dataOffset)] = new ResourceLocator(dataOffset);
                }
            }
            catch (Exception e) when (!e.IsCritical())
            {
                resources = null!;
                stream.Close();
                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid, e);
            }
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
        internal static CompiledResourceSet CreateResourceSet(Stream stream)
        {
            Debug.Assert(stream.CanSeek, "Expected to be called with a manifest resource stream, which is seekable");
            var reader = new CompiledResourceReader(stream);
            return new CompiledResourceSet(reader);
        }

        #endregion

        #region Private  Methods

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

        public void Dispose()
        {
            if (resources is null)
                return;
            resources = null;
            reader.Close();
        }

        #endregion

        #region Internal Methods

        internal CompiledResourceItem LoadResource(string name, int dataPosition)
        {
            #region Local Methods

            static string ToType(ResourceTypeCode typeCode)
            {
                Type type = typeCode switch
                {
                    ResourceTypeCode.String => typeof(string),
                    ResourceTypeCode.Boolean => typeof(bool),
                    ResourceTypeCode.Char => typeof(char),
                    ResourceTypeCode.Byte => typeof(byte),
                    ResourceTypeCode.SByte => typeof(sbyte),
                    ResourceTypeCode.Int16 => typeof(short),
                    ResourceTypeCode.UInt16 => typeof(ushort),
                    ResourceTypeCode.Int32 => typeof(int),
                    ResourceTypeCode.UInt32 => typeof(uint),
                    ResourceTypeCode.Int64 => typeof(long),
                    ResourceTypeCode.UInt64 => typeof(ulong),
                    ResourceTypeCode.Single => typeof(float),
                    ResourceTypeCode.Double => typeof(double),
                    ResourceTypeCode.Decimal => typeof(decimal),
                    ResourceTypeCode.DateTime => typeof(DateTime),
                    ResourceTypeCode.TimeSpan => typeof(TimeSpan),
                    ResourceTypeCode.ByteArray => typeof(byte[]),
                    ResourceTypeCode.Stream => typeof(MemoryStream), // actually either UnmanagedMemoryStream or MemoryStream
                    _ => Throw.BadImageFormatException<Type>(Res.ResourcesCompiledStreamInvalid)
                };
                return type.FullName!; // none of them are generic types, so this is alright
            }

            static ResourceTypeCode ToTypeCode(string typeName, int typeIndex)
            {
                // V1 resources have special handling for fix 16 types, but they are also resolved by name.
                // The System reader uses the unsafe Type.GetType here, we just use some mapping to a set of known types here.
                Type? type = TypeResolver.ResolveType(typeName, SerializationHelper.ResolveKnownType, ResolveTypeOptions.None);
                return type == typeof(string) ? ResourceTypeCode.String
                    : type == typeof(bool) ? ResourceTypeCode.Boolean
                    : type == typeof(char) ? ResourceTypeCode.Char
                    : type == typeof(byte) ? ResourceTypeCode.Byte
                    : type == typeof(sbyte) ? ResourceTypeCode.SByte
                    : type == typeof(short) ? ResourceTypeCode.Int16
                    : type == typeof(ushort) ? ResourceTypeCode.UInt16
                    : type == typeof(int) ? ResourceTypeCode.Int32
                    : type == typeof(uint) ? ResourceTypeCode.UInt32
                    : type == typeof(long) ? ResourceTypeCode.Int64
                    : type == typeof(ulong) ? ResourceTypeCode.UInt64
                    : type == typeof(float) ? ResourceTypeCode.Single
                    : type == typeof(double) ? ResourceTypeCode.Double
                    : type == typeof(decimal) ? ResourceTypeCode.Decimal
                    : type == typeof(DateTime) ? ResourceTypeCode.DateTime
                    : type == typeof(TimeSpan) ? ResourceTypeCode.TimeSpan
                    : startOfUserTypes + typeIndex; // any other type uses BinaryFormatter in V1 resources
            }

            #endregion

            lock (syncRoot)
            {
                reader.BaseStream.Position = dataSectionOffset + dataPosition;
                string typeName;
                ResourceTypeCode typeCode;
                if (version == ResourceSetVersion.V1)
                {
                    int typeIndex = Read7BitInt();
                    if (typeIndex == -1)
                        return new CompiledResourceItem(name, null);
                    typeName = types[typeIndex].Name;
                    typeCode = ToTypeCode(typeName, typeIndex);
                }
                else // if (version == ResourceSetVersion.V2)
                {
                    typeCode = (ResourceTypeCode)Read7BitInt();
                    if (typeCode == ResourceTypeCode.Null)
                        return new CompiledResourceItem(name, null);
                    typeName = typeCode < startOfUserTypes
                        ? ToType(typeCode)
                        : types[typeCode - startOfUserTypes].Name;
                }

                return new CompiledResourceItem(this, name, typeName, typeCode, extensionsEnabled);
            }
        }

        internal object? LoadObject(string name, long pos, ResourceTypeCode typeCode, CompiledResourceFormat format, bool safeMode, Type? expectedType = null)
        {
            Debug.Assert(typeCode > ResourceTypeCode.Null);
            lock (syncRoot)
            {
                try
                {
                    reader.BaseStream.Position = pos;
                    if (typeCode <= ResourceTypeCode.TimeSpan)
                    {
                        return typeCode switch
                        {
                            ResourceTypeCode.String => ReadString(),
                            ResourceTypeCode.Boolean => ReadBoolean(),
                            ResourceTypeCode.Char => (char)ReadUInt16(),
                            ResourceTypeCode.Byte => ReadByte(),
                            ResourceTypeCode.SByte => ReadSByte(),
                            ResourceTypeCode.Int16 => ReadInt16(),
                            ResourceTypeCode.UInt16 => ReadUInt16(),
                            ResourceTypeCode.Int32 => ReadInt32(),
                            ResourceTypeCode.UInt32 => ReadUInt32(),
                            ResourceTypeCode.Int64 => ReadInt64(),
                            ResourceTypeCode.UInt64 => ReadUInt64(),
                            ResourceTypeCode.Single => ReadSingle(),
                            ResourceTypeCode.Double => ReadDouble(),
                            ResourceTypeCode.Decimal => ReadDecimal(),
                            ResourceTypeCode.DateTime => DateTime.FromBinary(ReadInt64()),
                            ResourceTypeCode.TimeSpan => new TimeSpan(ReadInt64()),
                            _ => null! // not possible, just to suppress the warning
                        };
                    }

                    switch (typeCode)
                    {
                        // V2+ types
                        case ResourceTypeCode.ByteArray:
                            int len = ReadInt32();
                            return ReadBytes(len);

                        case ResourceTypeCode.Stream: // produced by ResXFileRef nodes with MemoryStream type
                            len = ReadInt32();
                            if (nativeStream is not UnmanagedMemoryStream ums)
                                return new MemoryStream(ReadBytes(len));

                            if (len > ums.Length - ums.Position)
                                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                            unsafe { return new UnmanagedMemoryStream(ums.PositionPointer, len, len, FileAccess.Read); }

                        default:
                            if (typeCode < startOfUserTypes)
                                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                            break;
                    }

                    // serialized objects
                    int typeIndex = typeCode - startOfUserTypes;
                    return DeserializeObject(name, typeIndex, safeMode, format, expectedType);
                }
                catch (EndOfStreamException e)
                {
                    return Throw.BadImageFormatException<object>(Res.ResourcesCompiledStreamInvalid, e);
                }
            }
        }

        internal Stream GetStream(long pos, ResourceTypeCode typeCode)
        {
            Debug.Assert(typeCode > ResourceTypeCode.Null);
            lock (syncRoot)
            {
                reader.BaseStream.Position = pos;
                int len = typeCode switch
                {
                    ResourceTypeCode.String => Read7BitInt(),
                    ResourceTypeCode.Boolean or ResourceTypeCode.Byte or ResourceTypeCode.SByte => 1,
                    ResourceTypeCode.Char or ResourceTypeCode.Int16 or ResourceTypeCode.UInt16 => 2,
                    ResourceTypeCode.Int32 or ResourceTypeCode.UInt32 => 4,
                    ResourceTypeCode.Int64 or ResourceTypeCode.UInt64 => 8,
                    ResourceTypeCode.Single => 4,
                    ResourceTypeCode.Double => 8,
                    ResourceTypeCode.Decimal => 16,
                    ResourceTypeCode.DateTime => 8,
                    ResourceTypeCode.TimeSpan => 8,
                    ResourceTypeCode.ByteArray or ResourceTypeCode.Stream => ReadInt32(),
                    _ => extensionsEnabled ? Read7BitInt() : GetBinaryFormattedLength()
                };

                if (nativeStream is not UnmanagedMemoryStream ums)
                    return new MemoryStream(ReadBytes(len));

                unsafe { return new UnmanagedMemoryStream(ums.PositionPointer, len, len, FileAccess.Read); }
            }
        }

        [SuppressMessage("ReSharper", "InconsistentlySynchronizedField", Justification = "False alarm, the ctor (ReadString) is alright with no locks")]
        internal int Read7BitInt()
        {
            if (nativeStream is not UnmanagedMemoryStream ums || ums.Position >= ums.Length)
                return reader.Read7BitInt();

            unsafe
            {
                byte* pos = ums.PositionPointer;
                byte* eof = pos + (ums.Length - ums.Position);

                int result = 0;
                int shift = 0;
                while (true)
                {
                    // Check for a corrupted stream. Max 4 * 7 bits are valid
                    if (shift == 35)
                        Throw.FormatException(Res.FormatBad7BitInt);

                    int b = *pos;
                    result |= (b & 0x7F) << shift;
                    shift += 7;
                    pos++;

                    if ((b & 0x80) == 0)
                        break;

                    if (pos == eof)
                        Throw.EndOfStreamException();
                }

                ums.PositionPointer = pos;
                return result;
            }
        }

        #endregion

        #region Private Methods

        [SuppressMessage("ReSharper", "InconsistentlySynchronizedField", Justification = "False alarm, called from the ctor only")]
        private string ReadName(long namePosition, out int dataOffset)
        {
            long pos = Position;
            reader.BaseStream.Seek(namePosition, SeekOrigin.Begin);
            int byteLen = Read7BitInt();
            string result;

            if (nativeStream is UnmanagedMemoryStream ums)
            {
                if (byteLen < 0 || ums.Position + byteLen > ums.Length)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                unsafe
                {
                    result = BitConverter.IsLittleEndian
                        ? new String((char*)ums.PositionPointer, 0, byteLen >> 1)
                        : new String((sbyte*)ums.PositionPointer, 0, byteLen, Encoding.Unicode);
                }

                ums.Seek(byteLen, SeekOrigin.Current);
            }
            else
            {
                // Cannot use ReadString, because the resource name is in UTF-16.
                byte[] bytes = ReadBytes(byteLen);
                Debug.Assert(bytes.Length == byteLen, "EOF was validated above");
                result = Encoding.Unicode.GetString(bytes);
            }

            dataOffset = ReadInt32();
            if (dataOffset < 0)
                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
            reader.BaseStream.Position = pos;
            return result;
        }

        private object? DeserializeObject(string name, int typeIndex, bool safeMode, CompiledResourceFormat format, Type? expectedType = null)
        {
            Debug.Assert(syncRoot.IsHeldByCurrentThread);
            if (safeMode && format == CompiledResourceFormat.BinaryFormatter)
                Throw.SerializationException(Res.ResourcesBinaryFormatterSafeModeNotSupported(name));

            object? value;
            Type type = ResolveType(typeIndex, safeMode, expectedType);
            switch (format)
            {
                case CompiledResourceFormat.BinaryFormatter:
                    int length = extensionsEnabled ? Read7BitInt() : GetBinaryFormattedLength();
                    if (length < 0)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                    long originalPosition = Position;
                    value = ReadBinaryFormattedObject(name);

                    // updating the type if it was not specified (only when extensions are enabled)
                    if (type == typeof(UnknownType))
                        type = types[typeIndex].Type = value?.GetType() ?? typeof(object);

                    // ensuring that BF reads the whole stream
                    long bytesRead = Position - originalPosition;
                    if (bytesRead != length)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                    break;

                case CompiledResourceFormat.TypeConverterByteArray:
                    length = Read7BitInt();

                    // Handling MemoryStream like this is not supported by System.ResourceManager.
                    // This is how we can handle a MemoryStream embedded into a .resx file with byte[] mimetype (not supported by .NET Framework, which produces a null resource in such case).
                    TypeConverter converter = type == typeof(MemoryStream) ? MemoryStreamConverter.Instance : TypeDescriptor.GetConverter(type);
                    if (!converter.CanConvertFrom(typeof(byte[])))
                        Throw.InvalidOperationException(Res.ResourcesConvertFromByteArrayNotSupported(name, converter.GetType()));

                    byte[] data = ReadBytes(length);
                    value = converter.ConvertFrom(data);
                    break;

                case CompiledResourceFormat.TypeConverterString:
                    string stringData = ReadString();

                    // Special handling for byte[], if no assembly alias was specified in the .resx file, so the compiler created a TypeConverterString entry for it
                    if (type == Reflector.ByteArrayType && (value = ResXCommon.FromBase64(stringData)) != null)
                        break;

                    converter = TypeDescriptor.GetConverter(type);
                    if (!converter.CanConvertFrom(typeof(string)))
                        Throw.InvalidOperationException(Res.ResourcesConvertFromStringNotSupported(name, converter.GetType()));

                    value = converter.ConvertFromInvariantString(stringData);
                    break;

                case CompiledResourceFormat.StreamConstructor:
                    length = Read7BitInt();
                    Stream stream;

                    if (nativeStream is not UnmanagedMemoryStream ums)
                    {
                        byte[] bytes = ReadBytes(length);
                        stream = new MemoryStream(bytes, false);
                    }
                    else
                    {
                        if (length < 0 || length > reader.BaseStream.Length - Position)
                            Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                        unsafe { stream = new UnmanagedMemoryStream(ums.PositionPointer, length, length, FileAccess.Read); }
                    }

                    value = Reflector.CreateInstance(type, stream);
                    break;

                default:
                    return Throw.BadImageFormatException<object>(Res.ResourcesCompiledStreamInvalid);
            }

            if (value == null)
            {
                if (!type.CanAcceptValue(null))
                    Throw.BadImageFormatException(Res.SerializationNonNullResultExpected(type));
            }
            else if (value.GetType() != type)
                Throw.BadImageFormatException(Res.ResourcesTypeMismatch(name, type, value.GetType()));

            return value;
        }

        [RequiresUnreferencedCode(TypeResolver.RequiresUnreferencedCode)]
        private Type ResolveType(int typeIndex, bool safeMode, Type? expectedType)
        {
            if ((uint)typeIndex >= (uint)types.Length)
                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
            Type? result = types[typeIndex].Type;
            if (result is not null)
                return result;

            string typeName = types[typeIndex].Name;
            if (expectedType is not null)
            {
                if (expectedType.MatchesName(typeName))
                    result = expectedType;
                else
                    Throw.ArgumentException(Argument.expectedType, Res.SerializationUnexpectedResult(expectedType, typeName));
            }
            else if (typeName == unknownTypeName)
                result = typeof(UnknownType);
            else if (safeMode)
                result = TypeResolver.ResolveType(typeName, SerializationHelper.ResolveKnownType, ResolveTypeOptions.None);
            else
                result = TypeResolver.ResolveType(typeName, null, ResolveTypeOptions.AllowPartialAssemblyMatch | ResolveTypeOptions.TryToLoadAssemblies);

            if (result is not null)
                return types[typeIndex].Type = result;

            string message = safeMode
                ? Res.ResourcesTypeLoadExceptionSafe(typeName)
                : Res.ResourcesTypeLoadException(typeName);
            return Throw.TypeLoadException<Type>(message);
        }

#if NET5_0_OR_GREATER
        [SuppressMessage("Security", "CS0618:Type or member is obsolete", Justification = "To provide compatibility format, not executed in safe mode")]
#endif
#if !NET8_0_OR_GREATER
        [SuppressMessage("ReSharper", "UnusedParameter.Local", Justification = "Target dependent")]
#endif
        [SuppressMessage("ReSharper", "ReturnTypeCanBeNotNullable", Justification = "False alarm, the deserialized value can be null by IObjectReference.GetRealObject")]
        private object? ReadBinaryFormattedObject(string name)
        {
            Debug.Assert(syncRoot.IsHeldByCurrentThread);
            using var surrogate = new CustomSerializerSurrogateSelector { IgnoreNonExistingFields = true };
            BinaryFormatter formatter = new()
            {
                SurrogateSelector = surrogate,
                Binder = new WeakAssemblySerializationBinder()
            };

#if NET8_0_OR_GREATER
            try
#endif
            {
                return formatter.Deserialize(nativeStream ?? reader.BaseStream);
            }
#if NET9_0_OR_GREATER
            catch (PlatformNotSupportedException e)
            {
                return Throw.PlatformNotSupportedException<object>(Res.ResourcesBinaryFormatterRemoved(name), e);
            }
#endif
#if NET8_0_OR_GREATER
            catch (NotSupportedException e)
            {
                return Throw.NotSupportedException<object>(Res.ResourcesBinaryFormatterDisabled(name), e);
            }
#endif
        }

        /// <summary>
        /// Gets the length of the BinaryFormatter object graph at the current position without performing a deserialization,
        /// by looking for the beginning of the next resource, or the end of the stream.
        /// </summary>
        private int GetBinaryFormattedLength()
        {
            Debug.Assert(syncRoot.IsHeldByCurrentThread);
            Stream stream = nativeStream ?? reader.BaseStream;
            long pos = stream.Position;
            long end = stream.Length;
            foreach (ResourceLocator locator in resources?.Values ?? Throw.ObjectDisposedException<ICollection<ResourceLocator>>())
            {
                long dataPos = dataSectionOffset + locator.DataPosition;
                if (dataPos > pos && dataPos < end)
                    end = dataPos;
            }

            return (int)(end - pos);
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private byte ReadByte()
        {
            // position is checked to throw always the same exception on EOF, and because Seek does not validate the length
            if (nativeStream is not UnmanagedMemoryStream ums || ums.Position >= ums.Length)
                return reader.ReadByte();

            // Seek is faster than Position++, because the latter validates the stream status twice
            ums.Seek(1, SeekOrigin.Current);
            unsafe { return *(ums.PositionPointer - 1); }
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private short ReadInt16()
        {
            if (!BitConverter.IsLittleEndian || nativeStream is not UnmanagedMemoryStream ums || ums.Position > ums.Length - 2)
                return reader.ReadInt16();

            ums.Seek(2, SeekOrigin.Current);
            unsafe { return ums.PositionPointer[-2].ReadUnaligned<short>(); }
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        [SuppressMessage("ReSharper", "InconsistentlySynchronizedField", Justification = "False alarm, the ctor is alright with no locks")]
        private int ReadInt32()
        {
            if (!BitConverter.IsLittleEndian || nativeStream is not UnmanagedMemoryStream ums || ums.Position > ums.Length - 4)
                return reader.ReadInt32();

            ums.Seek(4, SeekOrigin.Current);
            unsafe { return ums.PositionPointer[-4].ReadUnaligned<int>(); }
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private long ReadInt64()
        {
            if (!BitConverter.IsLittleEndian || nativeStream is not UnmanagedMemoryStream ums || ums.Position > ums.Length - 8)
                return reader.ReadInt64();

            ums.Seek(8, SeekOrigin.Current);
            unsafe { return ums.PositionPointer[-8].ReadUnaligned<long>(); }
        }

        private sbyte ReadSByte() => (sbyte)ReadByte();
        private bool ReadBoolean() => ReadByte() != 0;
        private ushort ReadUInt16() => (ushort)ReadInt16();
        private uint ReadUInt32() => (uint)ReadInt32();
        private ulong ReadUInt64() => (ulong)ReadInt64();

        private float ReadSingle()
        {
            if (!BitConverter.IsLittleEndian || nativeStream is not UnmanagedMemoryStream ums || ums.Position > ums.Length - 4)
                return reader.ReadSingle();

            ums.Seek(4, SeekOrigin.Current);
            unsafe { return ums.PositionPointer[-4].ReadUnaligned<float>(); }
        }

        private double ReadDouble()
        {
            if (!BitConverter.IsLittleEndian || nativeStream is not UnmanagedMemoryStream ums || ums.Position > ums.Length - 8)
                return reader.ReadDouble();

            unsafe { return ums.PositionPointer[0].ReadUnaligned<double>(); }
        }

        private decimal ReadDecimal()
        {
            if (!BitConverter.IsLittleEndian || nativeStream is not UnmanagedMemoryStream ums || ums.Position > ums.Length - 16)
                return reader.ReadDecimal();

            unsafe { return ums.PositionPointer[0].As<byte, decimal>(); }
        }

        private string ReadString()
        {
            if (nativeStream is not UnmanagedMemoryStream ums)
                return reader.ReadString();

            int length = Read7BitInt();
#if NET46_OR_GREATER || !NETFRAMEWORK
            if (length < 0 || ums.Position + length > ums.Length)
                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
            string result;
            unsafe { result = Encoding.UTF8.GetString(ums.PositionPointer, length); }
            ums.Seek(length, SeekOrigin.Current);
#else
            string result = Encoding.UTF8.GetString(ReadBytes(length));
#endif
            return result;
        }

        [SuppressMessage("ReSharper", "InconsistentlySynchronizedField", Justification = "False alarm, the ctor (ReadName) is alright with no locks")]
        private byte[] ReadBytes(int length)
        {
            // validating even when using BinaryReader.ReadBytes, because that allows specifying a length too large
            if (length < 0 || length > reader.BaseStream.Length - Position)
                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
            if (nativeStream is not UnmanagedMemoryStream ums)
                return reader.ReadBytes(length);

#if NET5_0_OR_GREATER
            byte[] result = GC.AllocateUninitializedArray<byte>(length);
#else
            var result = new byte[length];
#endif

            unsafe { Marshal.Copy((IntPtr)ums.PositionPointer, result, 0, length); }
            ums.Seek(length, SeekOrigin.Current);
            return result;
        }

        #endregion

        #endregion

        #endregion
    }
}
