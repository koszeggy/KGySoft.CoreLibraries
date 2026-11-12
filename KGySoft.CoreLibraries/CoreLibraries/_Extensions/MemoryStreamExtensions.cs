#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: MemoryStreamExtensions.cs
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
using System.IO;

using KGySoft.Reflection;

#endregion

namespace KGySoft.CoreLibraries
{
    internal static class MemoryStreamExtensions
    {
        #region Methods

        /// <summary>
        /// Returns the internal byte[] buffer if it has the same length as the stream.
        /// </summary>
        internal static byte[]? TryGetInternalBuffer(this MemoryStream ms)
        {
#if NET46_OR_GREATER || NETSTANDARD || NETCOREAPP
            if (ms.TryGetBuffer(out ArraySegment<byte> buffer))
                return buffer.Count == buffer.Array!.Length ? buffer.Array : null;
#endif


            if (ms.GetType() != typeof(MemoryStream))
                return null;

            return ms.InternalGetBuffer() is byte[] array && array.Length == ms.Length ? array : null;
        }

        #endregion
    }
}