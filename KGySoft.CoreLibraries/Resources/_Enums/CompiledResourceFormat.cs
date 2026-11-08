#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: CompiledResourceFormat.cs
///////////////////////////////////////////////////////////////////////////////
//  Copyright (C) KGy SOFT, 2005-2026 - All Rights Reserved
//
//  You should have received a copy of the LICENSE file at the top-level
//  directory of this distribution.
//
//  Please refer to the LICENSE file if you want to use this source code.
///////////////////////////////////////////////////////////////////////////////

#endregion

using System.ComponentModel;

namespace KGySoft.Resources
{
    /// <summary>
    /// Represents the serialization format of a <see cref="CompiledResourceItem"/> instance.
    /// </summary>
    public enum CompiledResourceFormat
    {
        /// <summary>
        /// Indicates that the resource represents a known type. The raw data of the resource is the direct representation of the value in little-endian byte order.
        /// </summary>
        KnownType = 0,

        /// <summary>
        /// Indicates that the raw data of the resource is a <see cref="System.Runtime.Serialization.Formatters.Binary.BinaryFormatter"/> stream.
        /// </summary>
        BinaryFormatter = 1,

        /// <summary>
        /// Indicates that the raw data of the resource should be interpreted as a byte array that can be deserialized by a <see cref="TypeConverter"/>.
        /// </summary>
        TypeConverterByteArray = 2,

        /// <summary>
        /// Indicates that the raw data of the resource should be interpreted as a UTF-8 string that can be deserialized by a <see cref="TypeConverter"/>.
        /// </summary>
        TypeConverterString = 3,
        
        /// <summary>
        /// Indicates that the raw data stream of the resource should be passed to the constructor of the resource type.
        /// </summary>
        StreamConstructor = 4
    }
}