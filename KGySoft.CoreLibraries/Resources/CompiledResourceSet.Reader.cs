#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: CompiledResourceSet.Reader.cs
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
using System.ComponentModel;
#if NET5_0_OR_GREATER
using System.Diagnostics.CodeAnalysis;
#endif
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Threading;

using KGySoft.Collections;
using KGySoft.CoreLibraries;
using KGySoft.Reflection;
using KGySoft.Serialization.Binary;

#endregion

#region Suppressions

#if NET5_0_OR_GREATER
#pragma warning disable SYSLIB0011 // Type is obsolete - supporting BinaryFormatter-serialized resources for compatibility reasons in non-safe mode
#endif

#endregion

namespace KGySoft.Resources
{
    internal sealed partial class CompiledResourceSet
    {
        private sealed class CompiledResourceReader : IDisposable
        {
            #region Nested types

            #region Enumerations

            private enum ResourceSetVersion { V1 = 1, V2 = 2 }

            private enum SerializationFormat
            {
                BinaryFormatter = 1,
                TypeConverterByteArray = 2,
                TypeConverterString = 3,
                ActivatorStream = 4
            }

            #endregion

            #region Nested classes

            private sealed class UnknownType;

            #endregion

            #endregion

            #region Constants

            private const string unknownTypeName = "System.Resources.Extensions.UnknownType";

            #endregion

            #region Fields

            private readonly BinaryReader reader;
            private readonly bool extensionsEnabled;
            private readonly ResourceSetVersion version;
            private readonly int count;
            private readonly (string Name, Type? Type)[] types;
            private readonly long dataSectionOffset;
            private readonly Lock syncRoot = new();

            private CompiledResourceSet? owner;

            #endregion

            #region Properties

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
                    version = (ResourceSetVersion)reader!.ReadInt32();
                    if (version is not (ResourceSetVersion.V1 or ResourceSetVersion.V2))
                        Throw.NotSupportedException(Res.ResourcesCompiledSetVersionNotSupported((int)version));

                    count = reader.ReadInt32();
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

            internal CompiledResourceDataNode LoadResource(string name, int dataPosition)
            {
                lock (syncRoot)
                {
                    reader.BaseStream.Position = dataSectionOffset + dataPosition;
                    string typeName;
                    ResourceTypeCode typeCode;
                    if (version == ResourceSetVersion.V1)
                    {
                        int typeIndex = reader.Read7BitInt();
                        if (typeIndex == -1)
                            return new CompiledResourceDataNode(name, null);
                        typeName = types[typeIndex].Name;
                        typeCode = default; //TODO GetTypeCode(typeName);
#warning V1 typecode
                    }
                    else // if (version == ResourceSetVersion.V2)
                    {
                        typeCode = (ResourceTypeCode)reader.Read7BitInt();
                        typeName = typeCode < ResourceTypeCode.StartOfUserTypes
                            ? typeCode.ToString(EnumFormattingOptions.Auto)
                            : types[typeCode - ResourceTypeCode.StartOfUserTypes].Name;
                    }

                    return new CompiledResourceDataNode(this, name, typeName, typeCode);
                }
            }

            internal object LoadObject(string name, long pos, ResourceTypeCode typeCode)
            {
                Debug.Assert(typeCode != ResourceTypeCode.Null, "Null is expected to be handled in the caller");
                lock (syncRoot)
                {
                    try
                    {
                        reader.BaseStream.Position = pos;
                        switch (typeCode)
                        {
                            case ResourceTypeCode.String:
                                return reader.ReadString();

                            case ResourceTypeCode.Boolean:
                                return reader.ReadBoolean();

                            case ResourceTypeCode.Char:
                                return (char)reader.ReadUInt16();

                            case ResourceTypeCode.Byte:
                                return reader.ReadByte();

                            case ResourceTypeCode.SByte:
                                return reader.ReadSByte();

                            case ResourceTypeCode.Int16:
                                return reader.ReadInt16();

                            case ResourceTypeCode.UInt16:
                                return reader.ReadUInt16();

                            case ResourceTypeCode.Int32:
                                return reader.ReadInt32();

                            case ResourceTypeCode.UInt32:
                                return reader.ReadUInt32();

                            case ResourceTypeCode.Int64:
                                return reader.ReadInt64();

                            case ResourceTypeCode.UInt64:
                                return reader.ReadUInt64();

                            case ResourceTypeCode.Single:
                                return reader.ReadSingle();

                            case ResourceTypeCode.Double:
                                return reader.ReadDouble();

                            case ResourceTypeCode.Decimal:
                                return reader.ReadDecimal();

                            case ResourceTypeCode.DateTime:
                                // Use DateTime's ToBinary & FromBinary.
                                long data = reader.ReadInt64();
                                return DateTime.FromBinary(data);

                            case ResourceTypeCode.TimeSpan:
                                long ticks = reader.ReadInt64();
                                return new TimeSpan(ticks);

                            // Special types
                            case ResourceTypeCode.ByteArray:
                                {
                                    int len = reader.ReadInt32();
                                    if (len < 0)
                                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                                    if (len > reader.BaseStream.Length)
                                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                                    return reader.ReadBytes(len);
                                }

                            case ResourceTypeCode.Stream:
                                {
                                    int len = reader.ReadInt32();
                                    if (len < 0)
                                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

#if NETFRAMEWORK || NETSTANDARD2_0
#warning test if this is alright, or the UnmanagedMemoryStream returning branch should be in another method
                                if (EnvironmentHelper.IsPartiallyTrustedDomain)
                                    return new MemoryStream(reader.ReadBytes(len));
#endif


                                    // making sure we don't create an UnmanagedMemoryStream that is longer than the resource stream
                                    var ums = (UnmanagedMemoryStream)reader.BaseStream;
                                    if (len > ums.Length - ums.Position)
                                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                                    unsafe
                                    {
                                        return new UnmanagedMemoryStream(ums.PositionPointer, len, len, FileAccess.Read);
                                    }
                                }

                            default:
                                if (typeCode < ResourceTypeCode.StartOfUserTypes)
                                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                                break;
                        }

                        // Normal serialized objects
                        int typeIndex = typeCode - ResourceTypeCode.StartOfUserTypes;
                        return DeserializeObject(name, typeIndex);
                    }
                    catch (EndOfStreamException eof)
                    {
                        return Throw.BadImageFormatException<object>(Res.ResourcesCompiledStreamInvalid, eof);
                    }
                }
            }

            #endregion

            #region Private Methods

            private Type FindType(int typeIndex)
            {
#warning TODO: use expected type in safe mode, so no AllowCustomResourceTypes is needed
                //if (!AllowCustomResourceTypes)
                //{
                //    throw new NotSupportedException(SR.ResourceManager_ReflectionNotAllowed);
                //}

                if (typeIndex < 0 || typeIndex >= types.Length)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                // TODO
                //[UnconditionalSuppressMessage("ReflectionAnalysis", "IL2026:RequiresUnreferencedCode",
                //    Justification = "UseReflectionToGetType will get trimmed out when AllowCustomResourceTypes is set to false. " +
                //        "When set to true, we will already throw a warning for this feature switch, so we suppress this one in order for" +
                //        "the user to only get one error.")]
                Type UseReflectionToGetTypeLocal(int typeIndex) => UseReflectionToGetType(typeIndex);

                return types[typeIndex].Type ?? UseReflectionToGetTypeLocal(typeIndex);
            }

            private Type UseReflectionToGetType(int typeIndex)
            {
#warning TODO: use TypeResolver, respect safe mode
                // manually mapping UnknownType
                if (types[typeIndex].Name == unknownTypeName)
                    return typeof(UnknownType);

                types[typeIndex].Type = Type.GetType(types[typeIndex].Name);
                return types[typeIndex].Type ?? Throw.NotSupportedException<Type>(Res.ReflectionCannotResolveType(types[typeIndex].Name));
            }

            private object DeserializeObject(string name, int typeIndex)
            {
                Type type = FindType(typeIndex);
                if (!extensionsEnabled)
                    return ReadBinaryFormattedObject(name);

                // read type
                SerializationFormat format = (SerializationFormat)reader.Read7BitInt();

                object value;

                // read data
                switch (format)
                {
                    case SerializationFormat.BinaryFormatter:
                        {
                            int length = reader.Read7BitInt();
                            if (length < 0)
                                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                            long originalPosition = reader.BaseStream.Position;

                            value = ReadBinaryFormattedObject(name);
                            if (type == typeof(UnknownType))
                                type = value.GetType();

                            long bytesRead = reader.BaseStream.Position - originalPosition;

                            // Ensure BF read what we expected.
                            if (bytesRead != length)
                                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                            break;
                        }
                    case SerializationFormat.TypeConverterByteArray:
                        {
                            int length = reader.Read7BitInt();
                            if (length < 0)
                                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                            TypeConverter converter = TypeDescriptor.GetConverter(type);
                            if (!converter.CanConvertFrom(typeof(byte[])))
                                Throw.InvalidOperationException(Res.ResourcesConvertFromByteArrayNotSupported(converter.GetType()));

                            byte[] data = reader.ReadBytes(length);
                            value = converter.ConvertFrom(data)!;
                            break;
                        }
                    case SerializationFormat.TypeConverterString:
                        {
                            string stringData = reader.ReadString();

                            TypeConverter converter = TypeDescriptor.GetConverter(type);
                            if (!converter.CanConvertFrom(typeof(string)))
                                Throw.InvalidOperationException(Res.ResourcesConvertFromStringNotSupported(converter.GetType()));

                            value = converter.ConvertFromInvariantString(stringData)!;
                            break;
                        }
                    case SerializationFormat.ActivatorStream:
                        {
                            int length = reader.Read7BitInt();
                            if (length < 0)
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
                                unsafe
                                {
                                    stream = new UnmanagedMemoryStream(((UnmanagedMemoryStream)reader.BaseStream).PositionPointer, length, length, FileAccess.Read);
                                }
                            }

                            value = Reflector.CreateInstance(type, stream);
                            break;
                        }
                    default:
                        return Throw.BadImageFormatException<object>(Res.ResourcesCompiledStreamInvalid);
                }

                if (value.GetType() != type)
                    Throw.BadImageFormatException(Res.ResourcesTypeMismatch(name, type, value.GetType()));

                return value;
            }

#if NET5_0_OR_GREATER
            [SuppressMessage("Security", "CS0618:Type or member is obsolete", Justification = "To provide compatibility format, not executed in safe mode")]
#endif
            private object ReadBinaryFormattedObject(string name)
            {
                Debug.Assert(!owner!.safeMode);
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

            #endregion

            #endregion
        }
    }
}
