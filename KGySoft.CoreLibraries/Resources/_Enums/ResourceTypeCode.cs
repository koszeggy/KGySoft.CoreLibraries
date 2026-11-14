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

#region Usings

using System;

#endregion

namespace KGySoft.Resources
{
    /// <summary>
    /// Represents the type code of a <see cref="CompiledResourceItem"/> instance.
    /// </summary>
    public enum ResourceTypeCode
    {
        /// <summary>
        /// Represents a resource item that is a <see langword="null"/> reference.
        /// </summary>
        Null = 0,

        /// <summary>
        /// Represents a resource item of type <see cref="string"/>.
        /// </summary>
        String = 1,

        /// <summary>
        /// Represents a resource item of type <see cref="bool"/>.
        /// </summary>
        Boolean = 2,

        /// <summary>
        /// Represents a resource item of type <see cref="char"/>.
        /// </summary>
        Char = 3,

        /// <summary>
        /// Represents a resource item of type <see cref="byte"/>.
        /// </summary>
        Byte = 4,

        /// <summary>
        /// Represents a resource item of type <see cref="sbyte"/>.
        /// </summary>
        SByte = 5,

        /// <summary>
        /// Represents a resource item of type <see cref="short"/>.
        /// </summary>
        Int16 = 6,

        /// <summary>
        /// Represents a resource item of type <see cref="ushort"/>.
        /// </summary>
        UInt16 = 7,

        /// <summary>
        /// Represents a resource item of type <see cref="int"/>.
        /// </summary>
        Int32 = 8,

        /// <summary>
        /// Represents a resource item of type <see cref="uint"/>.
        /// </summary>
        UInt32 = 9,

        /// <summary>
        /// Represents a resource item of type <see cref="long"/>.
        /// </summary>
        Int64 = 10,

        /// <summary>
        /// Represents a resource item of type <see cref="ulong"/>.
        /// </summary>
        UInt64 = 11,

        /// <summary>
        /// Represents a resource item of type <see cref="float"/>.
        /// </summary>
        Single = 12,

        /// <summary>
        /// Represents a resource item of type <see cref="double"/>.
        /// </summary>
        Double = 13,

        /// <summary>
        /// Represents a resource item of type <see cref="decimal"/>.
        /// </summary>
        Decimal = 14,

        /// <summary>
        /// Represents a resource item of type <see cref="DateTime"/>.
        /// </summary>
        DateTime = 15,

        /// <summary>
        /// Represents a resource item of type <see cref="TimeSpan"/>.
        /// </summary>
        TimeSpan = 16,

        // types with a special representation (introduced in V2)

        /// <summary>
        /// Represents a resource item of type <see cref="Array">byte[]</see>.
        /// </summary>
        ByteArray = 0x20,

        /// <summary>
        /// Represents a resource item of type <see cref="System.IO.Stream"/>.
        /// </summary>
        Stream = 0x21,

        /// <summary>
        /// Represents a custom user type.
        /// </summary>
        UserType = 0x40

        // NOTE: when used internally, ResourceTypeCode may have values larger than UserType
    }
}