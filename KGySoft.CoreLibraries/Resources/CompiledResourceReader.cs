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

        #endregion

        #region Fields

        private readonly BinaryReader reader;
        private readonly bool extensionsEnabled;
        private readonly ResourceSetVersion version;
        private readonly (string Name, Type? Type)[] types;
        private readonly long dataSectionOffset;
        private readonly Lock syncRoot = new();

        private CompiledResourceSet? owner;

        #endregion

        #region Properties

        [SuppressMessage("ReSharper", "InconsistentlySynchronizedField", Justification = "False alarm, it is always in lock when accessed")]
        internal BinaryReader Reader => reader;
        internal Lock SyncRoot => syncRoot;

        #endregion

        #region Constructors

        internal CompiledResourceReader(CompiledResourceSet resourceSet, BinaryReader br, bool useExtensions, out StringKeyedDictionary<ResourceLocator> resources)
        {
            #region Local Methods

            static string ReadName(BinaryReader reader, long namePosition, out int dataOffset)
            {
                long pos = reader.BaseStream.Position;
                reader.BaseStream.Seek(namePosition, SeekOrigin.Begin);
                int byteLen = reader.Read7BitInt();
                if (byteLen < 0)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                // Cannot use reader.ReadString, because the resource name is in UTF-16.
                // TODO: If little endian and fully trusted domain, use UnmanagedMemoryStream directly
                byte[] bytes = reader.ReadBytes(byteLen);
                if (bytes.Length != byteLen)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                dataOffset = reader.ReadInt32();
                if (dataOffset < 0)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                reader.BaseStream.Position = pos;
                return Encoding.Unicode.GetString(bytes);
            }

            #endregion

            Debug.Assert(br.BaseStream is UnmanagedMemoryStream, "br.BaseStream is expected to be an UnmanagedMemoryStream");
            owner = resourceSet;
            reader = br;
            extensionsEnabled = useExtensions;

            try
            {
                // The magic number, resource manager version, reader and resource set type names are already read before calling this ctor.
                version = (ResourceSetVersion)reader.ReadInt32();
                if (version is not (ResourceSetVersion.V1 or ResourceSetVersion.V2))
                    Throw.NotSupportedException(Res.ResourcesCompiledSetVersionNotSupported((int)version));

                int count = reader.ReadInt32();
                if (count < 0)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                resources = new StringKeyedDictionary<ResourceLocator>(count);

                // Types: Reading only the names without resolving them.
                int typesCount = reader.ReadInt32();
                if (typesCount < 0)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                types = new (string, Type?)[typesCount];
                for (int i = 0; i < typesCount; i++)
                    types[i].Name = reader.ReadString();

                // Here start the name hashes aligned to 8 bytes. We skip this part, because we read all names,
                // so we don't need to rely on the custom hash implementation. We temporarily skip the names as well,
                // because we need to read the name section offset first, which is after the names.
                long pos = reader.BaseStream.Position;
                long offset = count * 8; // * 8: count x hash + count x name position
                int alignedPos = (int)pos & 7;
                if (alignedPos != 0)
                    offset += 8 - alignedPos;

                reader.BaseStream.Seek(offset, SeekOrigin.Current);
                dataSectionOffset = reader.ReadInt32();
                long nameSectionOffset = reader.BaseStream.Position;
                if (dataSectionOffset < nameSectionOffset)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                // Seeking back to the names, and reading them as well. NOTE: the original implementation reads and stores the hashes and the positions only,
                // but after all that is less performant, because on it may hash three times: once to check if the item is already cached, and then two times again if it was not found in the
                // dictionary (the 3rd one is when the ResourceLocator is set back in the cache). Also, the second hashing must follow a very strict implementation,
                // combined with a binary search and a custom equality check between a string and an unmanaged memory section. So we read the names along with the resource locations initially.
                // The locators are not replaced anymore, only their Value might be set. It also makes full enumerations more performant.
                reader.BaseStream.Seek(-(count + 1) * 4, SeekOrigin.Current);
                for (int i = 0; i < count; i++)
                {
                    int namePosition = reader.ReadInt32();
                    if (namePosition < 0)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                    resources[ReadName(reader, nameSectionOffset + namePosition, out int dataOffset)] = new ResourceLocator(dataOffset);
                }
            }
            catch (Exception e) when (!e.IsCritical())
            {
                resources = null!;
                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid, e);
            }
        }

        #endregion

        #region Methods

        #region Public Methods

        public void Dispose()
        {
            if (owner is null)
                return;
            owner = null;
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
                    int typeIndex = reader.Read7BitInt();
                    if (typeIndex == -1)
                        return new CompiledResourceItem(name, null);
                    typeName = types[typeIndex].Name;
                    typeCode = ToTypeCode(typeName, typeIndex);
                }
                else // if (version == ResourceSetVersion.V2)
                {
                    typeCode = (ResourceTypeCode)reader.Read7BitInt();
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
                            ResourceTypeCode.String => reader.ReadString(),
                            ResourceTypeCode.Boolean => reader.ReadBoolean(),
                            ResourceTypeCode.Char => (char)reader.ReadUInt16(),
                            ResourceTypeCode.Byte => reader.ReadByte(),
                            ResourceTypeCode.SByte => reader.ReadSByte(),
                            ResourceTypeCode.Int16 => reader.ReadInt16(),
                            ResourceTypeCode.UInt16 => reader.ReadUInt16(),
                            ResourceTypeCode.Int32 => reader.ReadInt32(),
                            ResourceTypeCode.UInt32 => reader.ReadUInt32(),
                            ResourceTypeCode.Int64 => reader.ReadInt64(),
                            ResourceTypeCode.UInt64 => reader.ReadUInt64(),
                            ResourceTypeCode.Single => reader.ReadSingle(),
                            ResourceTypeCode.Double => reader.ReadDouble(),
                            ResourceTypeCode.Decimal => reader.ReadDecimal(),
                            ResourceTypeCode.DateTime => DateTime.FromBinary(reader.ReadInt64()),
                            ResourceTypeCode.TimeSpan => new TimeSpan(reader.ReadInt64()),
                            _ => null! // not possible, just to suppress the warning
                        };
                    }

                    switch (typeCode)
                    {
                        // V2+ types
                        case ResourceTypeCode.ByteArray:
                            int len = reader.ReadInt32();
                            if (len < 0 || len > reader.BaseStream.Length)
                                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                            return reader.ReadBytes(len);

                        case ResourceTypeCode.Stream: // produced by ResXFileRef nodes with MemoryStream type
                            len = reader.ReadInt32();
                            if (len < 0 || len > reader.BaseStream.Length - reader.BaseStream.Position)
                                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

#if NETFRAMEWORK || NETSTANDARD2_0
#warning test if this is alright, or the UnmanagedMemoryStream returning branch should be in another method
                            if (EnvironmentHelper.IsPartiallyTrustedDomain)
                                return new MemoryStream(reader.ReadBytes(len));
#endif
                            var ums = (UnmanagedMemoryStream)reader.BaseStream;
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
                    ResourceTypeCode.String => reader.Read7BitInt(),
                    ResourceTypeCode.Boolean or ResourceTypeCode.Byte or ResourceTypeCode.SByte => 1,
                    ResourceTypeCode.Char or ResourceTypeCode.Int16 or ResourceTypeCode.UInt16 => 2,
                    ResourceTypeCode.Int32 or ResourceTypeCode.UInt32 => 4,
                    ResourceTypeCode.Int64 or ResourceTypeCode.UInt64 => 8,
                    ResourceTypeCode.Single => 4,
                    ResourceTypeCode.Double => 8,
                    ResourceTypeCode.Decimal => 16,
                    ResourceTypeCode.DateTime => 8,
                    ResourceTypeCode.TimeSpan => 8,
                    ResourceTypeCode.ByteArray or ResourceTypeCode.Stream => reader.ReadInt32(),
                    _ => extensionsEnabled ? reader.Read7BitInt() : GetBinaryFormattedLength()
                };

                if (len < 0 || len > reader.BaseStream.Length - reader.BaseStream.Position)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

#if NETFRAMEWORK || NETSTANDARD2_0
#warning test if this is alright, or the UnmanagedMemoryStream returning branch should be in another method
                if (EnvironmentHelper.IsPartiallyTrustedDomain)
                    return new MemoryStream(reader.ReadBytes(len));
#endif
                var ums = (UnmanagedMemoryStream)reader.BaseStream;
                unsafe { return new UnmanagedMemoryStream(ums.PositionPointer, len, len, FileAccess.Read); }
            }
        }

        #endregion

        #region Private Methods

        private object? DeserializeObject(string name, int typeIndex, bool safeMode, CompiledResourceFormat format, Type? expectedType = null)
        {
#if NET45_OR_GREATER || !NETFRAMEWORK
            Debug.Assert(syncRoot.IsHeldByCurrentThread);
#endif

            if (safeMode && format == CompiledResourceFormat.BinaryFormatter)
                Throw.SerializationException(Res.ResourcesBinaryFormatterSafeModeNotSupported(name));

            object? value;
            Type type = ResolveType(typeIndex, safeMode, expectedType);
            switch (format)
            {
                case CompiledResourceFormat.BinaryFormatter:
                    int length = extensionsEnabled ? reader.Read7BitInt() : GetBinaryFormattedLength();
                    if (length < 0)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                    long originalPosition = reader.BaseStream.Position;
                    value = ReadBinaryFormattedObject(name);

                    // updating the type if it was not specified (only when extensions are enabled)
                    if (type == typeof(UnknownType))
                        type = types[typeIndex].Type = value?.GetType() ?? typeof(object);

                    // ensuring that BF reads the whole stream
                    long bytesRead = reader.BaseStream.Position - originalPosition;
                    if (bytesRead != length)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                    break;

                case CompiledResourceFormat.TypeConverterByteArray:
                    length = reader.Read7BitInt();

                    // We could actually use GetBinaryFormattedLength to validate the length, but this is just a quick safeguard against a possible OutOfMemoryException attack
                    if (length < 0 || length > reader.BaseStream.Length - reader.BaseStream.Position)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                    // Handling MemoryStream like this is not supported by System.ResourceManager.
                    // This is how we can handle a MemoryStream embedded into a .resx file with byte[] mimetype (not supported by .NET Framework, which produces a null resource in such case).
                    TypeConverter converter = type == typeof(MemoryStream) ? MemoryStreamConverter.Instance : TypeDescriptor.GetConverter(type);
                    if (!converter.CanConvertFrom(typeof(byte[])))
                        Throw.InvalidOperationException(Res.ResourcesConvertFromByteArrayNotSupported(name, converter.GetType()));

                    byte[] data = reader.ReadBytes(length);
                    value = converter.ConvertFrom(data);
                    break;

                case CompiledResourceFormat.TypeConverterString:
                    string stringData = reader.ReadString();

                    // Special handling for byte[], if no assembly alias was specified in the .resx file, so the compiler created a TypeConverterString entry for it
                    if (type == Reflector.ByteArrayType && (value = ResXCommon.FromBase64(stringData)) != null)
                        break;

                    converter = TypeDescriptor.GetConverter(type);
                    if (!converter.CanConvertFrom(typeof(string)))
                        Throw.InvalidOperationException(Res.ResourcesConvertFromStringNotSupported(name, converter.GetType()));

                    value = converter.ConvertFromInvariantString(stringData);
                    break;

                case CompiledResourceFormat.StreamConstructor:
                    length = reader.Read7BitInt();
                    if (length < 0 || length > reader.BaseStream.Length - reader.BaseStream.Position)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                    Stream stream;

#if NETFRAMEWORK || NETSTANDARD2_0
                    if (EnvironmentHelper.IsPartiallyTrustedDomain)
                    {
                        byte[] bytes = reader.ReadBytes(length);
                        stream = new MemoryStream(bytes, false);
                    }
                    else
#endif
                    {
                        unsafe { stream = new UnmanagedMemoryStream(((UnmanagedMemoryStream)reader.BaseStream).PositionPointer, length, length, FileAccess.Read); }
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
#if NET45_OR_GREATER || !NETFRAMEWORK
            Debug.Assert(syncRoot.IsHeldByCurrentThread);
#endif
            Debug.Assert(!owner!.SafeMode);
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
                return formatter.Deserialize(reader.BaseStream);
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
#if NET45_OR_GREATER || !NETFRAMEWORK
            Debug.Assert(syncRoot.IsHeldByCurrentThread);
#endif
            Stream stream = reader.BaseStream;
            long pos = stream.Position;
            long end = stream.Length;
            foreach (ResourceLocator locator in owner?.ResourcesInternal?.Values ?? Throw.ObjectDisposedException<ICollection<ResourceLocator>>())
            {
                long dataPos = dataSectionOffset + locator.DataPosition;
                if (dataPos > pos && dataPos < end)
                    end = dataPos;
            }

            return (int)(end - pos);
        }

        #endregion

        #endregion
    }
}
