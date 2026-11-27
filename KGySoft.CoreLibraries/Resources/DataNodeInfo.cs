#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: DataNodeInfo.cs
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
using System.Diagnostics.CodeAnalysis;
using System.IO;

using KGySoft.Reflection;

#endregion

namespace KGySoft.Resources
{
    internal class DataNodeInfo
    {
        #region Fields

        internal bool CompatibleFormat;
        internal string Name = default!;
        internal string? Comment;
        internal string? TypeName;
        internal string? AssemblyAliasValue;
        internal string? MimeType;
        internal string? ValueData;
        internal int Line; //only used to track position in the reader
        internal int Column; //only used to track position in the reader

        #endregion

        #region Methods

        #region Static Methods

#if !NETCOREAPP || NETCOREAPP3_0_OR_GREATER
        [RequiresUnreferencedCode("Accessing WinForms NodeInfo properties by reflection")]
        internal static DataNodeInfo InitFromWinForms(object nodeInfoWinForms)
        {
            object pos = Accessors.DataNodeInfo_GetReaderPosition(nodeInfoWinForms)!;
            return new DataNodeInfo
            {
                CompatibleFormat = true,
                Name = Accessors.DataNodeInfo_GetName(nodeInfoWinForms)!,
                Comment = Accessors.DataNodeInfo_GetComment(nodeInfoWinForms),
                TypeName = Accessors.DataNodeInfo_GetTypeName(nodeInfoWinForms),
                MimeType = Accessors.DataNodeInfo_GetMimeType(nodeInfoWinForms),
                ValueData = Accessors.DataNodeInfo_GetValueData(nodeInfoWinForms),
                Line = Accessors.Point_GetY(pos),
                Column = Accessors.Point_GetX(pos)
            };
        }
#endif

        #endregion

        #region Instance Methods

        internal DataNodeInfo Clone() => (DataNodeInfo)MemberwiseClone();

        internal void DetectCompatibleFormat()
        {
            CompatibleFormat = MimeType != ResXCommon.KGySoftSerializedObjectMimeType
                && (TypeName == null || (!TypeName.StartsWith(ResXCommon.ResXFileRefNameKGySoft, StringComparison.Ordinal)
                && !TypeName.StartsWith(ResXCommon.ResXNullRefNameKGySoft, StringComparison.Ordinal)
                && TypeName != typeof(MemoryStream).FullName)); // MemoryStream is also not compatible because we use an internal TypeConverter for it
        }

        internal string? GetTypeName()
        {
            if (TypeName != null)
                return TypeName;

            // occurs when there is no <value> element in the .resx
            if (ValueData == null)
                return typeof(ResXNullRef).AssemblyQualifiedName;

            if (MimeType == null)
                return Reflector.StringType.AssemblyQualifiedName;

            return null;
        }

        #endregion

        #endregion
    }
}
