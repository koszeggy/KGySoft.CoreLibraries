#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: CharExtensions.cs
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
using System.Runtime.CompilerServices;

using KGySoft.Reflection;

#endregion

namespace KGySoft.CoreLibraries
{
    /// <summary>
    /// Provides extension methods for the <see cref="char">char</see> type.
    /// </summary>
    public static class CharExtensions
    {
        #region Nested classes

        private static class UnicodeBmpHelper
        {
            #region Fields

            private static readonly char[] lowercaseBasicPlane = InitializeLowercaseTable(0);
            private static readonly char[]?[] lowercaseTables = new char[256][];

            #endregion

            #region Methods
            
            #region Internal Methods

            [MethodImpl(MethodImpl.AggressiveInlining)]
            internal static char ToLower(char c)
            {
                if (c <= 255)
                    return lowercaseBasicPlane[c];
                int page = c >> 8;
                char[] table = lowercaseTables[page] ??= InitializeLowercaseTable(page);
                return table.Length == 0 ? c : table[c & 0xFF];
            }

            #endregion

            #region Private Methods

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static char[] InitializeLowercaseTable(int page)
            {
                var result = new char[256];
                int offset = page << 8;
                bool keep = false;
                for (int i = 0; i < result.Length; i++)
                {
                    // upper + lower: so for example, Σ/ς/σ or S/s/ſ have the same normalized value
                    char c = (char)(offset + i);
                    char lower = Char.ToLowerInvariant(Char.ToUpperInvariant(c));
                    result[i] = lower;
                    if (c != lower)
                        keep = true;
                }

                return keep ? result : Reflector<char>.EmptyArray;
            }

            #endregion

            #endregion
        }

        #endregion

        #region Methods

        #region Public Methods

        /// <summary>
        /// Gets whether <paramref name="c"/> is a non-character code point in Unicode.
        /// </summary>
        /// <param name="c">The <see cref="char"/> code point to check.</param>
        /// <returns><see langword="true"/> if <paramref name="c"/> is a non-character code point in Unicode; otherwise, <see langword="false"/>.</returns>
        [MethodImpl(MethodImpl.AggressiveInlining)]
        public static bool IsNonCharacter(this char c)
            => (c >= 0xFDD0 && c <= 0xFDEF)
            || c >= 0xFFFE;

        /// <summary>
        /// Gets whether <paramref name="c"/> is a valid standalone character code point in Unicode.
        /// That is, if <paramref name="c"/> is not a half-surrogate and is not defined as a non-character code point.
        /// </summary>
        /// <param name="c">The <see cref="char"/> code point to check.</param>
        /// <returns><see langword="true"/> if <paramref name="c"/> is a valid standalone character code point in Unicode; otherwise, <see langword="false"/>.</returns>
        [MethodImpl(MethodImpl.AggressiveInlining)]
        public static bool IsValidCharacter(this char c)
            => !Char.IsSurrogate(c) && !IsNonCharacter(c);

        #endregion

        #region Internal Methods

        /// <summary>
        /// Similar to Char.ToLowerInvariant (and Char.ToLowerOrdinal in .NET 11+), but
        /// - much faster than those
        /// - behavior is in sync with StringSegmentComparer.OrdinalIgnoreCase
        /// - normalizes letters that map to the same uppercase letter (e.g. Σ/ς/σ or S/s/ſ or S/s/ſ) - that's why it should not be public
        /// </summary>
        internal static char ToLowerOrdinal(this char c) => UnicodeBmpHelper.ToLower(c);

        #endregion

        #endregion
    }
}
