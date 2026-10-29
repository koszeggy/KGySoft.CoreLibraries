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
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Threading;

using KGySoft.CoreLibraries;
using KGySoft.Reflection;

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

            internal sealed class CompiledResourceEnumerator : IDictionaryEnumerator
            {
                #region Constants

                private const int ENUM_DONE = int.MinValue;
                private const int ENUM_NOT_STARTED = -1;

                #endregion

                #region Fields

                private readonly CompiledResourceReader reader;

                private bool currentIsValid;
                private int currentName;
                private int dataPosition; // cached for case-insensitive table

                #endregion

                #region Properties

                #region Public Properties

                public object Key
                {
                    get
                    {
#warning TODO: enumeration validation
                        //if (currentName == ENUM_DONE) throw new InvalidOperationException(SR.InvalidOperation_EnumEnded);
                        //if (!currentIsValid) throw new InvalidOperationException(SR.InvalidOperation_EnumNotStarted);
                        //if (reader._resCache == null) throw new InvalidOperationException(SR.ResourceReaderIsClosed);

                        return reader.AllocateStringForNameIndex(currentName, out dataPosition);
                    }
                }

                public object Current => Entry;

                public DictionaryEntry Entry
                {
                    get
                    {
#warning TODO: enumeration validation
                        //if (currentName == ENUM_DONE) throw new InvalidOperationException(SR.InvalidOperation_EnumEnded);
                        //if (!currentIsValid) throw new InvalidOperationException(SR.InvalidOperation_EnumNotStarted);
                        //if (reader._resCache == null) throw new InvalidOperationException(SR.ResourceReaderIsClosed);

                        string key = reader.AllocateStringForNameIndex(currentName, out dataPosition); // AllocateStringForNameIndex could lock on _reader

                        object? value = null;
                        // Lock the cache first, then the reader (in this case, we don't actually need to lock the reader and cache at the same time).
                        // Lock order MUST match RuntimeResourceSet.GetObject to avoid deadlock.
#if NET45_OR_GREATER || !NETFRAMEWORK
                        Debug.Assert(!reader.syncRoot.IsHeldByCurrentThread);
#endif

                        lock (reader.owner.resources.SyncRootInternal)
                        {
                            if (reader.owner.resources.TryGetValue(key, out ResourceLocator locator))
                            {
                                value = locator.Value;
                            }
                        }

                        if (value is null)
                        {
                            if (dataPosition == -1)
                                value = reader.GetValueForNameIndex(key, currentName);
                            else
                                value = reader.LoadObject(key, dataPosition);
                            // If enumeration and subsequent lookups happen very
                            // frequently in the same process, add a ResourceLocator
                            // to _resCache here (we'll also need to extend the lock block!).
                            // But WinForms enumerates and just about everyone else does lookups.
                            // So caching here may bloat working set.
                        }
                        return new DictionaryEntry(key, value);
                    }
                }

                public object? Value
                {
                    get
                    {
#warning TODO: enumeration validation
                        //if (currentName == ENUM_DONE) throw new InvalidOperationException(SR.InvalidOperation_EnumEnded);
                        //if (!currentIsValid) throw new InvalidOperationException(SR.InvalidOperation_EnumNotStarted);
                        //if (reader._resCache == null) throw new InvalidOperationException(SR.ResourceReaderIsClosed);

                        // Consider using _resCache here, eventually, if
                        // this proves to be an interesting perf scenario.
                        // But mixing lookups and enumerators shouldn't be
                        // particularly compelling.
                        // TODO: it evaluates Key by reading its name, refactor it
                        return reader.GetValueForNameIndex(Key.ToString()!, currentName);
                    }
                }

                #endregion

                #region Internal Properties

                internal int DataPosition => dataPosition;

                #endregion

                #endregion

                #region Constructors

                internal CompiledResourceEnumerator(CompiledResourceReader reader)
                {
                    currentName = ENUM_NOT_STARTED;
                    this.reader = reader;
                    dataPosition = -2;
                }

                #endregion

                #region Methods

                public bool MoveNext()
                {
                    if (currentName == reader.count - 1 || currentName == ENUM_DONE)
                    {
                        currentIsValid = false;
                        currentName = ENUM_DONE;
                        return false;
                    }
                    currentIsValid = true;
                    currentName++;
                    return true;
                }

                public void Reset()
                {
#warning TODO: enumeration validation
                    //if (reader._resCache == null) throw new InvalidOperationException(SR.ResourceReaderIsClosed);
                    currentIsValid = false;
                    currentName = ENUM_NOT_STARTED;
                }

                #endregion
            }

            #endregion

            #endregion

            #region Fields

            private readonly BinaryReader reader;
            private readonly bool extensionsEnabled;
            private readonly ResourceSetVersion version;
            private readonly int count;
            private readonly (string Name, Type? Type)[] types;
            private readonly (int NameHash, int NamePosition)[] entriesMeta;
            private readonly long dataSectionOffset;
            private readonly long nameSectionOffset;
            private readonly Lock syncRoot = new();

            private CompiledResourceSet? owner;

            #endregion

            #region Constructors

            internal CompiledResourceReader(CompiledResourceSet resourceSet, BinaryReader br, bool useExtensions)
            {
                Debug.Assert(br.BaseStream is UnmanagedMemoryStream, "br.BaseStream is expected to be an UnmanagedMemoryStream");
                owner = resourceSet;
                reader = br;
                extensionsEnabled = useExtensions;

                try
                {
                    // The magic number, resource manager version, reader and resource set type names are already read before calling this ctor.
                    version = (ResourceSetVersion)reader!.ReadInt32();
                    if (!version.IsDefined())
                        Throw.NotSupportedException(Res.ResourcesCompiledSetVersionNotSupported((int)version));

                    count = reader.ReadInt32();
                    if (count < 0)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                    // Types: Reading only the names without resolving them.
                    int typesCount = reader.ReadInt32();
                    if (typesCount < 0)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                    types = new (string, Type?)[typesCount];
                    for (int i = 0; i < typesCount; i++)
                        types[i].Name = reader.ReadString();

                    // type name hashes are aligned to 8 bytes
                    long pos = reader.BaseStream.Position;
                    int alignBytes = ((int)pos) & 7;
                    if (alignBytes != 0)
                    {
                        for (int i = 0; i < 8 - alignBytes; i++)
                            reader.ReadByte();
                    }

                    // reading type name hashes and the relative positions for the names
                    entriesMeta = new (int, int)[count];
                    for (int i = 0; i < count; i++)
                        entriesMeta[i].NameHash = reader.ReadInt32();

                    for (int i = 0; i < count; i++)
                    {
                        int namePosition = reader.ReadInt32();
                        if (namePosition < 0)
                            Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                        entriesMeta[i].NamePosition = namePosition;
                    }

                    dataSectionOffset = reader.ReadInt32();
                    nameSectionOffset = reader.BaseStream.Position;
                    if (dataSectionOffset < nameSectionOffset)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                }
                catch (Exception e) when (!e.IsCritical())
                {
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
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

            internal string? LoadString(string name, int pos)
            {
                Debug.Assert(owner != null, "As the caller is in a lock, disposed state is not expected here.");

                // the caller is also in a lock, one of the resource dictionaries
                lock (syncRoot)
                {
                    reader.BaseStream.Seek(dataSectionOffset + pos, SeekOrigin.Begin);
                    string? s = null;
                    int typeIndex = reader.Read7BitInt();
                    if (version == ResourceSetVersion.V1)
                    {
                        if (typeIndex == -1)
                            return null;
                        if (FindType(typeIndex) != typeof(string)) // TODO: do not resolve, check safeMode
                            Throw.InvalidOperationException(Res.ResourcesNonStringResourceWithType(name, types[typeIndex].Name));
                        s = reader.ReadString();
                    }
                    else
                    {
                        ResourceTypeCode typeCode = (ResourceTypeCode)typeIndex;
                        if (typeCode != ResourceTypeCode.String && typeCode != ResourceTypeCode.Null)
                        {
                            string? typeString;
                            if (typeCode < ResourceTypeCode.StartOfUserTypes)
                                typeString = typeCode.ToString();
                            else
                                typeString = types[typeCode - ResourceTypeCode.StartOfUserTypes].Name;
                            Throw.InvalidOperationException(Res.ResourcesNonStringResourceWithType(name, typeString));
                        }
                        if (typeCode == ResourceTypeCode.String) // ignore Null
                            s = reader.ReadString();
                    }
                    return s;
                }
            }

            internal object? LoadObject(string name, int pos)
            {
                lock (syncRoot)
                {
                    return version == ResourceSetVersion.V1 ? LoadObjectV1(name, pos) : LoadObjectV2(name, pos, out var _);
                }
            }

            internal object? LoadObject(string name, int pos, out ResourceTypeCode typeCode)
            {
                lock (syncRoot)
                {
                    if (version == ResourceSetVersion.V1)
                    {
                        object? o = LoadObjectV1(name, pos);
                        typeCode = (o is string) ? ResourceTypeCode.String : ResourceTypeCode.StartOfUserTypes;
                        return o;
                    }
                    return LoadObjectV2(name, pos, out typeCode);
                }
            }

            internal int FindPosForResource(string name)
            {
                #region Local Methods

                // This hash function MUST be publicly documented with the resource
                // file format, AND we may NEVER change this hash function's return
                // value (without changing the file format).
                static int HashFunction(string key)
                {
                    // Never change this hash function.  We must standardize it so that
                    // others can read & write our .resources files.  Additionally, we
                    // have a copy of it in InternalResGen as well.
                    uint hash = 5381;
                    for (int i = 0; i < key.Length; i++)
                        hash = ((hash << 5) + hash) ^ key[i];
                    return (int)hash;
                }

                // This compares the String in the .resources file at the current position
                // with the string you pass in.
                // Whoever calls this method should make sure that they take a lock
                // so no one else can cause us to seek in the stream.
                bool CompareStringEqualsName(string name)
                {
                    #region Local Methods

#if NETFRAMEWORK || NETSTANDARD2_0
                    static bool EqualsPartiallyTrusted(Stream stream, string name, int byteLen)
                    {
                        byte[] bytes = new byte[byteLen];
                        int numBytesToRead = byteLen;
                        while (numBytesToRead > 0)
                        {
                            int n = stream.Read(bytes, byteLen - numBytesToRead, numBytesToRead);
                            if (n == 0)
                                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                            numBytesToRead -= n;
                        }

                        return CompareOrdinalBytesToString(bytes, byteLen / 2, name) == 0;
                    }

                    // Input is one string to compare with, and a byte[] containing chars in
                    // little endian unicode.  Pass in the number of valid chars.
                    static unsafe int CompareOrdinalStringToBytes(string a, byte[] b, int bCharLength)
                    {
                        int i = 0;
                        int r = 0;
                        // Compare the min length # of characters, then return length diffs.
                        int numChars = a.Length;
                        if (numChars > bCharLength)
                            numChars = bCharLength;
                        if (bCharLength == 0)   // Can't use fixed on a 0-element array.
                            return (a.Length == 0) ? 0 : -1;
                        fixed (byte* pb = b)
                        {
                            byte* pChar = pb;
                            while (i < numChars && r == 0)
                            {
                                // little endian format
                                int asChar = pChar[0] | pChar[1] << 8;
                                r = a[i++] - asChar;
                                pChar += sizeof(char);
                            }
                        }

                        if (r != 0)
                            return r;
                        return a.Length - bCharLength;
                    }

                    static int CompareOrdinalBytesToString(byte[] a, int aCharLength, string b)
                    {
                        return -CompareOrdinalStringToBytes(b, a, aCharLength);
                    }
#endif


                    static unsafe bool EqualsUnsafe(Stream stream, string name, int byteLen)
                    {
                        var ums = (UnmanagedMemoryStream)stream;
                        byte* bytes = ums.PositionPointer;
                        // Skip over the data in the Stream, positioning ourselves right after it.
                        ums.Seek(byteLen, SeekOrigin.Current);
                        if (ums.Position > ums.Length)
                            Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                        // On 64-bit machines, these char*'s may be misaligned.  Use a
                        // byte-by-byte comparison instead.
                        return CompareOrdinalUnsafe(bytes, byteLen, name) == 0;
                    }

                    // This method is to handle potentially misaligned data accesses.
                    // The byte* must point to little endian Unicode characters.
                    static unsafe int CompareOrdinalUnsafe(byte* a, int byteLen, string b)
                    {
                        Debug.Assert((byteLen & 1) == 0, "CompareOrdinal is expecting a UTF-16 string length, which must be even!");
                        Debug.Assert(byteLen >= 0, "byteLen must be non-negative.");

                        int r = 0;
                        int i = 0;
                        // Compare the min length # of characters, then return length diffs.
                        int numChars = byteLen >> 1;
                        if (numChars > b.Length)
                            numChars = b.Length;
                        while (i < numChars && r == 0)
                        {
                            // Must compare character by character, not byte by byte.
                            char aCh = (char)(*a++ | (*a++ << 8));
                            r = aCh - b[i++];
                        }

                        return r != 0 ? r : byteLen - b.Length * 2;
                    }

                    #endregion
#if NET45_OR_GREATER || !NETFRAMEWORK
                    Debug.Assert(syncRoot.IsHeldByCurrentThread);
#endif

                    int byteLen = reader.Read7BitInt();
                    if (byteLen < 0)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
#if NETFRAMEWORK || NETSTANDARD2_0
                    if (EnvironmentHelper.IsPartiallyTrustedDomain)
                        return EqualsPartiallyTrusted(reader.BaseStream, name, byteLen);
                    else
#endif

                    {
                        return EqualsUnsafe(reader.BaseStream, name, byteLen);
                    }
                }

                #endregion

                int hash = HashFunction(name);

                // Binary search over the hashes.  Use the entriesMeta array to
                // determine where they exist in the underlying stream.
                int lo = 0;
                int hi = count - 1;
                int index = -1;
                bool success = false;
                while (lo <= hi)
                {
                    index = (lo + hi) >> 1;
                    // Do NOT use subtraction here, since it will wrap for large
                    // negative numbers.
                    int currentHash = GetNameHash(index);
                    int c;
                    if (currentHash == hash)
                        c = 0;
                    else if (currentHash < hash)
                        c = -1;
                    else
                        c = 1;

                    if (c == 0)
                    {
                        success = true;
                        break;
                    }
                    if (c < 0)
                        lo = index + 1;
                    else
                        hi = index - 1;
                }
                if (!success)
                {
                    return -1;
                }

                // index is the location in our hash array that corresponds with a
                // value in the namePositions array.
                // There could be collisions in our hash function.  Check on both sides
                // of index to find the range of hash values that are equal to the
                // target hash value.
                if (lo != index)
                {
                    lo = index;
                    while (lo > 0 && GetNameHash(lo - 1) == hash)
                        lo--;
                }
                if (hi != index)
                {
                    hi = index;
                    while (hi < count - 1 && GetNameHash(hi + 1) == hash)
                        hi++;
                }

                lock (syncRoot)
                {
                    for (int i = lo; i <= hi; i++)
                    {
                        reader.BaseStream.Seek(nameSectionOffset + GetNamePosition(i), SeekOrigin.Begin);
                        if (CompareStringEqualsName(name))
                        {
                            int dataPos = reader.ReadInt32();
                            if (dataPos < 0 || dataPos >= reader.BaseStream.Length - dataSectionOffset)
                                Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                            return dataPos;
                        }
                    }
                }

                return -1;
            }

            internal CompiledResourceEnumerator GetEnumeratorInternal()
            {
                return new CompiledResourceEnumerator(this);
            }

            #endregion

            #region Private Methods

            private int GetNameHash(int index)
            {
                Debug.Assert(index >= 0 && index < count, $"Bad index into hash array.  index: {index}");
                return entriesMeta[index].NameHash;
            }

            private int GetNamePosition(int index)
            {
                Debug.Assert(index >= 0 && index < count, $"Bad index into name position array.  index: {index}");
                int result = entriesMeta[index].NamePosition;

                if (result < 0 || result > dataSectionOffset - nameSectionOffset)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                return result;
            }

            private object? LoadObjectV1(string name, int pos)
            {
                Debug.Assert(owner != null, "reader is disposed");
                Debug.Assert(version == ResourceSetVersion.V1);
#if NET45_OR_GREATER || !NETFRAMEWORK
                Debug.Assert(syncRoot.IsHeldByCurrentThread);
#endif


                try
                {
                    reader.BaseStream.Seek(dataSectionOffset + pos, SeekOrigin.Begin);
                    int typeIndex = reader.Read7BitInt();
                    if (typeIndex == -1)
                        return null;
                    Type type = FindType(typeIndex);
                    // Consider putting in logic to see if this type is a
                    // primitive or a value type first, so we can reach the
                    // deserialization code faster for arbitrary objects.

                    if (type == typeof(string))
                        return reader.ReadString();
                    else if (type == typeof(int))
                        return reader.ReadInt32();
                    else if (type == typeof(byte))
                        return reader.ReadByte();
                    else if (type == typeof(sbyte))
                        return reader.ReadSByte();
                    else if (type == typeof(short))
                        return reader.ReadInt16();
                    else if (type == typeof(long))
                        return reader.ReadInt64();
                    else if (type == typeof(ushort))
                        return reader.ReadUInt16();
                    else if (type == typeof(uint))
                        return reader.ReadUInt32();
                    else if (type == typeof(ulong))
                        return reader.ReadUInt64();
                    else if (type == typeof(float))
                        return reader.ReadSingle();
                    else if (type == typeof(double))
                        return reader.ReadDouble();
                    else if (type == typeof(DateTime))
                    {
                        // Ideally we should use DateTime's ToBinary & FromBinary,
                        // but we can't for compatibility reasons.
                        return new DateTime(reader.ReadInt64());
                    }
                    else if (type == typeof(TimeSpan))
                        return new TimeSpan(reader.ReadInt64());
                    else if (type == typeof(decimal))
                    {
#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
                        Span<int> bits = stackalloc int[4];
#else
                        int[] bits = new int[4];
#endif

                        for (int i = 0; i < bits.Length; i++)
                            bits[i] = reader.ReadInt32();
                        return new Decimal(bits);
                    }
                    else
                    {
                        return DeserializeObject(name, typeIndex);
                    }
                }
                catch (EndOfStreamException eof)
                {
                    return Throw.BadImageFormatException<object>(Res.ResourcesCompiledStreamInvalid, eof);
                }
                catch (ArgumentOutOfRangeException e)
                {
                    return Throw.BadImageFormatException<object>(Res.ResourcesCompiledStreamInvalid, e);
                }
            }

            private object? LoadObjectV2(string name, int pos, out ResourceTypeCode typeCode)
            {
                Debug.Assert(owner != null, "reader is disposed");
                Debug.Assert(version == ResourceSetVersion.V2);
#if NET45_OR_GREATER || !NETFRAMEWORK
                Debug.Assert(syncRoot.IsHeldByCurrentThread);
#endif


                try
                {
                    reader.BaseStream.Seek(dataSectionOffset + pos, SeekOrigin.Begin);
                    typeCode = (ResourceTypeCode)reader.Read7BitInt();

                    switch (typeCode)
                    {
                        case ResourceTypeCode.Null:
                            return null;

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
                    typeCode = default;
                    return Throw.BadImageFormatException<object>(Res.ResourcesCompiledStreamInvalid, eof);
                }
                catch (ArgumentOutOfRangeException e)
                {
                    typeCode = default;
                    return Throw.BadImageFormatException<object>(Res.ResourcesCompiledStreamInvalid, e);
                }
            }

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
                types[typeIndex].Type = Type.GetType(types[typeIndex].Name);
                return types[typeIndex].Type ?? Throw.NotSupportedException<Type>(Res.ReflectionCannotResolveType(types[typeIndex].Name));
            }

            private object DeserializeObject(string name, int typeIndex)
            {
                // TODO: remove
                //if (!EnableUnsafeBinaryFormatterSerialization)
                //{
                //    throw new NotSupportedException(SR.BinaryFormatter_SerializationDisallowed);
                //}

                //if (_binaryFormatter is null)
                //{
                //    InitializeBinaryFormatter();
                //}

                //Debug.Assert(_binaryFormatter is not null, "BinaryFormatter should be initialized or we should have thrown an exception!");

                //Type type = FindType(typeIndex);

                //object graph = DeserializeLocal(reader.BaseStream);

                //// guard against corrupted resources
                //if (graph.GetType() != type)
                //    throw new BadImageFormatException(SR.Format(SR.BadImageFormat_ResType_SerBlobMismatch, type.FullName, graph.GetType().FullName));

                //return graph;

                //[UnconditionalSuppressMessage("AotAnalysis", "IL3050:RequiresDynamicCode",
                //    Justification = "InitializeBinaryFormatter will get trimmed out when AllowCustomResourceTypes is set to false. " +
                //    "When set to true, we will already throw a warning for this feature switch, so we suppress this one in order for" +
                //    "the user to only get one error.")]
                //void InitializeBinaryFormatter()
                //{
                //    _binaryFormatter = CreateBinaryFormatter();
                //}

                //[UnconditionalSuppressMessage("AotAnalysis", "IL3050:RequiresDynamicCode",
                //    Justification = "InitializeBinaryFormatter will get trimmed out when AllowCustomResourceTypes is set to false. " +
                //    "When set to true, we will already throw a warning for this feature switch, so we suppress this one in order for" +
                //    "the user to only get one error.")]
                //[UnconditionalSuppressMessage("ReflectionAnalysis", "IL2121:RequiresUnreferencedCode",
                //    Justification = "InitializeBinaryFormatter will get trimmed out when AllowCustomResourceTypes is set to false. " +
                //    "When set to true, we will already throw a warning for this feature switch, so we suppress this one in order for" +
                //    "the user to only get one error.")]
                //[UnconditionalSuppressMessage("ReflectionAnalysis", "IL2026:RequiresUnreferencedCode",
                //    Justification = "InitializeBinaryFormatter will get trimmed out when AllowCustomResourceTypes is set to false. " +
                //    "When set to true, we will already throw a warning for this feature switch, so we suppress this one in order for" +
                //    "the user to only get one error.")]
                //object DeserializeLocal(Stream stream) => Deserialize(_binaryFormatter, stream);

                // TODO: required members
                ////[FeatureSwitchDefinition("System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization")]
                ////private static bool EnableUnsafeBinaryFormatterSerialization { get; } = AppContext.TryGetSwitch("System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization", out bool value)
                ////    ? value
                ////    : false;

                ////[RequiresUnreferencedCode("BinaryFormatter serialization is not trim compatible because the type of objects being processed cannot be statically discovered.")]
                ////[UnsafeAccessor(UnsafeAccessorKind.Method, Name = "Deserialize")]
                ////private static extern object Deserialize(
                ////    [UnsafeAccessorType(BinaryFormatterTypeName)] object formatter,
                ////    Stream serializationStream);

                ////[UnsafeAccessor(UnsafeAccessorKind.Constructor)]
                ////[return: UnsafeAccessorType(BinaryFormatterTypeName)]
                ////private static extern object CreateBinaryFormatter();


                Type type = FindType(typeIndex);
                if (!extensionsEnabled)
                    return ReadBinaryFormattedObject();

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

                            value = ReadBinaryFormattedObject();

#warning handle UnknownType
                            //if (type == typeof(UnknownType)) // System.Resources.Extensions.UnknownType
                            //{
                            //    // type information was omitted at the time of writing
                            //    // allow the payload to define the type
                            //    type = value.GetType();
                            //}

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
                                // For the case that we've memory mapped in the .resources
                                // file, just return a Stream pointing to that block of memory.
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

                // Make sure we deserialized the type that we expected.
                // This protects against bad typeconverters or bad binaryformatter payloads.
                if (value.GetType() != type)
                    Throw.BadImageFormatException(Res.ResourcesTypeMismatch(name, type, value.GetType()));

                return value;
            }

            private object ReadBinaryFormattedObject()
            {
                // TODO: consider special handling?
                //if (extensionsEnabled)
                //{
                //    BinaryFormattedObject binaryFormattedObject = new(reader.BaseStream);

                //    return binaryFormattedObject.Deserialize();
                //}
                //else
                {
                    // TODO: handle .NET9+
#pragma warning disable SYSLIB0011
                    BinaryFormatter? formatter = new()
                    {
                        //Binder = new UndoTruncatedTypeNameSerializationBinder()
                    };
                    return formatter.Deserialize(reader.BaseStream);
#pragma warning restore SYSLIB0011
                }
            }

            /// <summary>
            /// This is used in the enumerator.  The enumerator iterates from 0 to n
            /// of our resources and this returns the resource name for a particular
            /// index.  The parameter is NOT a virtual offset.
            /// </summary>
            private unsafe string AllocateStringForNameIndex(int index, out int dataOffset)
            {
                byte[] bytes;
                int byteLen;
                long nameVA = GetNamePosition(index);
                lock (this)
                {
                    reader.BaseStream.Seek(nameVA + nameSectionOffset, SeekOrigin.Begin);
                    // Can't use reader.ReadString, since it's using UTF-8!
                    byteLen = reader.Read7BitInt();
                    if (byteLen < 0)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                    // TODO: use UMS in fully trusted domain
                    //if (_ums != null)
                    //{
                    //    if (_ums.Position > _ums.Length - byteLen)
                    //        throw new BadImageFormatException(SR.Format(SR.BadImageFormat_ResourcesIndexTooLong, index));

                    //    string? s = null;
                    //    char* charPtr = (char*)_ums.PositionPointer;

                    //    if (BitConverter.IsLittleEndian)
                    //    {
                    //        s = new string(charPtr, 0, byteLen / 2);
                    //    }
                    //    else
                    //    {
                    //        char[] arr = new char[byteLen / 2];
                    //        for (int i = 0; i < arr.Length; i++)
                    //        {
                    //            arr[i] = (char)BinaryPrimitives.ReverseEndianness((short)charPtr[i]);
                    //        }
                    //        s = new string(arr);
                    //    }

                    //    _ums.Position += byteLen;
                    //    dataOffset = reader.ReadInt32();
                    //    if (dataOffset < 0 || dataOffset >= reader.BaseStream.Length - _dataSectionOffset)
                    //    {
                    //        throw new FormatException(SR.Format(SR.BadImageFormat_ResourcesDataInvalidOffset, dataOffset));
                    //    }
                    //    return s;
                    //}

                    // TODO: use another BinaryReader and ReadString. It's safer for long strings
                    bytes = new byte[byteLen];
                    // We must read byteLen bytes, or we have a corrupted file.
                    // Use a blocking read in case the stream doesn't give us back
                    // everything immediately.
                    int count = byteLen;
                    while (count > 0)
                    {
                        int n = reader.Read(bytes, byteLen - count, count);
                        if (n == 0)
                            Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                        count -= n;
                    }
                    dataOffset = reader.ReadInt32();
                    if (dataOffset < 0 || dataOffset >= reader.BaseStream.Length - dataSectionOffset)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                }
                return Encoding.Unicode.GetString(bytes, 0, byteLen);
            }

            /// <summary>
            /// This is used in the enumerator.  The enumerator iterates from 0 to n
            /// of our resources and this returns the resource value for a particular
            /// index.  The parameter is NOT a virtual offset.
            /// TODO: remove, used by the current enumerator
            /// </summary>
            private object? GetValueForNameIndex(string name, int index)
            {
                long nameVA = GetNamePosition(index);
                lock (this)
                {
                    reader.BaseStream.Seek(nameVA + nameSectionOffset, SeekOrigin.Begin);
                    SkipString();

                    int dataPos = reader.ReadInt32();
                    if (dataPos < 0 || dataPos >= reader.BaseStream.Length - dataSectionOffset)
                        Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);

                    if (version == ResourceSetVersion.V1)
                        return LoadObjectV1(name, dataPos);
                    else
                        return LoadObjectV2(name, dataPos, out var _);
                }
            }

            /// <summary>
            /// TODO: remove
            /// </summary>
            private void SkipString()
            {
                // Note: this method assumes that it is called either during object
                // construction or within another method that locks on this.

                int stringLength = reader.Read7BitInt();
                if (stringLength < 0)
                    Throw.BadImageFormatException(Res.ResourcesCompiledStreamInvalid);
                reader.BaseStream.Seek(stringLength, SeekOrigin.Current);
            }

            #endregion

            #endregion
        }
    }
}
