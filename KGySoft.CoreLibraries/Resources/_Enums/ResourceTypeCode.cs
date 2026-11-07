#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: ResourceTypeCode.cs
///////////////////////////////////////////////////////////////////////////////
//  Copyright (C) KGy SOFT, 2005-2026 - All Rights Reserved
//
//  You should have received a copy of the LICENSE file at the top-level
//  directory of this distribution.
//
//  Please refer to the LICENSE file if you want to use this source code.
///////////////////////////////////////////////////////////////////////////////

#endregion

namespace KGySoft.Resources
{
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
        Int64 = 10,
        UInt64 = 11,
        Single = 12,
        Double = 13,
        Decimal = 14,
        DateTime = 15,
        TimeSpan = 16,

        // types with a special representation (introduced in V2)
        ByteArray = 0x20,
        Stream = 0x21,

        // User types - deserialization requires TypeConverter, ctor with Stream, or BinaryFormatter
        CustomType = 0x40
    }
}