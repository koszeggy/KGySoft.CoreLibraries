#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: MemoryStreamConverter.cs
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
using System.ComponentModel;
using System.Globalization;
using System.IO;

using KGySoft.Reflection;

#endregion

namespace KGySoft.ComponentModel
{
    internal sealed class MemoryStreamConverter : TypeConverter
    {
        #region Fields

        private static MemoryStreamConverter? singletonInstance;

        #endregion

        #region Properties

        internal static MemoryStreamConverter Instance => singletonInstance ??= new MemoryStreamConverter();

        #endregion

        #region Methods

        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == Reflector.ByteArrayType;

        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == Reflector.ByteArrayType;

        public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => destinationType == Reflector.ByteArrayType && value is MemoryStream ms ? ms.ToArray() : base.ConvertTo(context, culture, value, destinationType)!;

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object? value)
            // should not be checked by as cast because due to the CLR behavior that would allow sbyte[] as well
            => value?.GetType() == Reflector.ByteArrayType ? new MemoryStream((byte[])value) : base.ConvertFrom(context!, culture!, value!);

        #endregion
    }
}
