#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: StringSegmentComparerPerformanceTest.cs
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
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

using KGySoft.Collections;
#if NETCOREAPP3_0_OR_GREATER
using System.Numerics;
#endif

using KGySoft.Reflection;

using NUnit.Framework;

#endregion

#nullable enable

namespace KGySoft.CoreLibraries.PerformanceTests.CoreLibraries
{
    [TestFixture]
    public class StringSegmentComparerPerformanceTest
    {
        #region Fields

        private static readonly LockFreeCache<uint, uint> toLowerCache = new(SurrogateToLower, null, LockFreeCacheOptions.Profile128);

        #endregion

        #region Methods

        #region Static Methods

        private static uint SurrogateToLower(uint value)
        {
#if NETCOREAPP3_0_OR_GREATER
            return ((uint)Rune.ToLowerInvariant(new Rune((char)(value & 0xFFFF), (char)(value >> 16))).Value).AsUtf16();

#else
            string lower = new String([(char)(value & 0xFFFF), (char)(value >> 16)]).ToLowerInvariant();
            return lower[0] | (uint)lower[1] << 16;
#endif
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinal_1_NullTermOpt(string s, uint seed1, uint seed2, uint factor)
        {
            uint hash1 = seed1;
            uint hash2 = seed2;
            int len = s.Length;
            int rem = len;

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    Debug.Assert(ptrString[s.Length] == '\0', "Strings expected to be null terminated");
                    Debug.Assert(((int)ptrString & 3) == 0, "Managed string should start at 4 bytes boundary");

                    // Processing 4 chars (2 dword items) in one iteration. If length is 4x + 3, we consume the null terminator, too.
                    uint* posDword = (uint*)ptrString;
                    while (rem > 2)
                    {
                        rem -= 4;
                        hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ posDword[0];
                        hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ posDword[1];
                        posDword += 2;
                    }

                    // Last 1 or 2 chars.
                    if (rem > 0)
                        hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ posDword[0];

                    // making sure the last char affects the low 16 bits of the hash
                    if ((len & 1) == 0 && len > 0)
                        hash2 ^= ptrString[len - 1];
                }
            }

            return (int)(hash1 + (hash2 * factor));
        }

        private static int GetHashCodeOrdinal_2_UnalignedSection(string s, int offset, int length, uint seed1, uint seed2, uint factor)
        {
            uint hash1 = seed1;
            uint hash2 = seed2;

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    byte* pos = (byte*)(ptrString + offset);
                    char* end = (char*)pos + length - 4;
                    while (pos <= end)
                    {
                        hash1 = (((hash1 << 5) | (hash1 >> 27)) + hash1) ^ pos[0].ReadUnaligned<uint>();
                        hash2 = (((hash2 << 5) | (hash2 >> 27)) + hash2) ^ pos[4].ReadUnaligned<uint>();
                        pos += 8;
                    }

                    switch (length & 3)
                    {
                        case 3:
                            hash1 = (((hash1 << 5) | (hash1 >> 27)) + hash1) ^ pos[0].ReadUnaligned<uint>();
                            hash2 = (((hash2 << 5) | (hash2 >> 27)) + hash2) ^ *(char*)(pos + 4);
                            break;
                        case 2:
                            hash2 = (((hash2 << 5) | (hash2 >> 27)) + hash2) ^ pos[0].ReadUnaligned<uint>();
                            if (BitConverter.IsLittleEndian)
                                hash2 ^= *(char*)(pos + 2);
                            break;
                        case 1:
                            hash2 = (((hash2 << 5) | (hash2 >> 27)) + hash2) ^ *(char*)pos;
                            break;
                        case 0 when BitConverter.IsLittleEndian && length > 0:
                            hash2 ^= *(char*)(pos - 2);
                            break;
                    }
                }
            }

            return (int)(hash1 + hash2 * factor);
        }

        private static int GetHashCodeOrdinal_3_Compatible(string s, int offset, int length, uint seed1, uint seed2, uint factor)
        {
            uint hash1 = seed1;
            uint hash2 = seed2;

            // the fallback implementation without using pointers
            int pos = offset;
            int end = pos + length - 4;
            while (pos <= end)
            {
                hash1 = (((hash1 << 5) | (hash1 >> 27)) + hash1) ^ (s[pos] | ((uint)s[pos + 1] << 16));
                hash2 = (((hash2 << 5) | (hash2 >> 27)) + hash2) ^ (s[pos + 2] | ((uint)s[pos + 3] << 16));
                pos += 4;
            }

            switch (length & 3)
            {
                case 3:
                    uint value1 = s[pos] | ((uint)s[pos + 1] << 16);
                    hash1 = (((hash1 << 5) | (hash1 >> 27)) + hash1) ^ value1;
                    hash2 = (((hash2 << 5) | (hash2 >> 27)) + hash2) ^ s[pos + 2];
                    break;
                case 2:
                    hash2 = (((hash2 << 5) | (hash2 >> 27)) + hash2) ^ (s[pos] | ((uint)s[pos + 1] << 16));
                    hash2 ^= s[pos + 1];
                    break;
                case 1:
                    hash2 = (((hash2 << 5) | (hash2 >> 27)) + hash2) ^ s[pos];
                    break;
                case 0 when length > 0:
                    hash2 ^= s[pos - 1];
                    break;
            }

            return (int)(hash1 + hash2 * factor);
        }

        private static int GetHashCodeOrdinal_4_Simplified(string s, int offset, int length, uint seed1, uint seed2, uint factor)
        {
            uint hash1 = seed1;
            uint hash2 = seed2;

            // the simplified fallback implementation without using pointers
            for (int i = 0; i < length; i++)
            {
                if ((i & 1) == 0)
                    hash1 = ((hash1 << 5) + (hash1 >> 27)) ^ s[i + offset];
                else
                    hash2 = ((hash2 << 5) + (hash2 >> 27)) ^ s[i + offset];
            }

            return (int)(hash1 + hash2 * factor);
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalNonRandomized_0_Old(string s)
        {
            var result = 13;

            // ReSharper disable once ForCanBeConvertedToForeach
            for (int i = 0; i < s.Length; i++)
                result = result * 397 + s[i];

            return result;
        }


        private unsafe static int GetHashCodeOrdinalNonRandomized_1_Baseline(string s)
        {
            fixed (char* src = s)
            {
                uint hash1 = 13;
                uint hash2 = 397;

                uint c;
                char* ptr = src;
                while ((c = ptr[0]) != 0)
                {
                    hash1 = ((hash1 << 5) + (hash1 >> 27)) ^ c;
                    c = ptr[1];
                    if (c == 0)
                        break;
                    hash2 = ((hash2 << 5) + (hash2 >> 27)) ^ c;
                    ptr += 2;
                }

                return (int)(hash1 + hash2 * 1319691083);
            }
        }

        private unsafe static int GetHashCodeOrdinalNonRandomized_2_Unrolled(string s)
        {

            fixed (char* src = s)
            {
                uint hash1 = 13;
                uint hash2 = 397;

                uint* ptr = (uint*)src;
                int length = s.Length;

                while (length > 2)
                {
                    length -= 4;
                    hash1 = (((hash1 << 5) | (hash1 >> 27)) + hash1) ^ ptr[0];
                    hash2 = (((hash2 << 5) | (hash2 >> 27)) + hash2) ^ ptr[1];
                    ptr += 2;
                }

                if (length > 0)
                    hash2 = ((hash2 << 5) + hash2 + (hash2 >> 27)) ^ ptr[0];

                return (int)(hash1 + (hash2 * 1319691083));
            }
        }

#if NETCOREAPP3_0_OR_GREATER
        private unsafe static int GetHashCodeOrdinalNonRandomized_3_UnrolledAcc(string s)
        {
            fixed (char* src = s)
            {
                uint hash1 = 13;
                uint hash2 = 397;

                uint* ptr = (uint*)src;
                int length = s.Length;

                while (length > 2)
                {
                    length -= 4;
                    hash1 = (BitOperations.RotateLeft(hash1, 5) + hash1) ^ ptr[0];
                    hash2 = (BitOperations.RotateLeft(hash2, 5) + hash2) ^ ptr[1];
                    ptr += 2;
                }

                if (length > 0)
                    hash2 = (BitOperations.RotateLeft(hash2, 5) + hash2) ^ ptr[0];

                return (int)(hash1 + hash2 * 1319691083);
            }
        }
#endif

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseNonRandomized_0_Old(string s)
        {
            var result = 13;

            // ReSharper disable once ForCanBeConvertedToForeach
            for (int i = 0; i < s.Length; i++)
                result = result * 397 + Char.ToUpperInvariant(s[i]);

            return result;
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseSlow_1_Simple(string s, int pos, int length, uint hash1, uint hash2, uint factor)
        {
            bool isOdd = true;
            while (pos < length)
            {
                uint value;
                char c = s[pos];
                pos += 1;
                char low;
                if (Char.IsHighSurrogate(c) && pos < length && Char.IsLowSurrogate(low = s[pos]))
                {
                    pos += 1;
#if NETCOREAPP3_0_OR_GREATER
                    value = (uint)Rune.ToLowerInvariant(new Rune(c, low)).Value;
                    if (!BitConverter.IsLittleEndian)
                        value = value.RotateLeft(16);
#else
                    string lower = new String([c, low]).ToLowerInvariant();
                    value = lower[0] | (uint)lower[1] << 16;
#endif
                }
                else
                {
                    value = c.ToLowerOrdinal();
                    if (pos < length && !Char.IsHighSurrogate(c = s[pos]))
                    {
                        pos += 1;
                        value |= ((uint)c.ToLowerOrdinal() << 16);
                    }
                }

                if (isOdd)
                    hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ value;
                else
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ value;
                isOdd = !isOdd;
            }

            // Applying the last non-surrogate char to make sure that the last char affects the low 16 bits.
            // Unlike for the case-sensitive hash code, we always do this for the last char here, because we don't know how many characters Advance processed.
            char last = s[pos - 1];
            if (!Char.IsSurrogate(last))
                hash2 ^= last.ToLowerOrdinal();
            return (int)(hash1 + hash2 * factor);
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseSlow_1b_SimpleUnrolled(string s, int pos, int length, uint hash1, uint hash2, uint factor)
        {
            while (pos < length)
            {
                uint value;
                char c = s[pos];
                pos += 1;
                char low;
                if (Char.IsHighSurrogate(c) && pos < length && Char.IsLowSurrogate(low = s[pos]))
                {
                    pos += 1;
#if NETCOREAPP3_0_OR_GREATER
                    value = (uint)Rune.ToLowerInvariant(new Rune(c, low)).Value;
                    if (!BitConverter.IsLittleEndian)
                        value = value.RotateLeft(16);
#else
                            string lower = new String([c, low]).ToLowerInvariant();
                            value = lower[0] | (uint)lower[1] << 16;
#endif
                }
                else
                {
                    value = c.ToLowerOrdinal();
                    if (pos < length && !Char.IsHighSurrogate(c = s[pos]))
                    {
                        pos += 1;
                        value |= ((uint)c.ToLowerOrdinal() << 16);
                    }
                }

                hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ value;

                if (pos < length)
                {
                    if (Char.IsHighSurrogate(c) && pos < length && Char.IsLowSurrogate(low = s[pos]))
                    {
                        pos += 1;
#if NETCOREAPP3_0_OR_GREATER
                        value = (uint)Rune.ToLowerInvariant(new Rune(c, low)).Value;
                        if (!BitConverter.IsLittleEndian)
                            value = value.RotateLeft(16);
#else
                                string lower = new String([c, low]).ToLowerInvariant();
                                value = lower[0] | (uint)lower[1] << 16;
#endif
                    }
                    else
                    {
                        value = c.ToLowerOrdinal();
                        if (pos < length && !Char.IsHighSurrogate(c = s[pos]))
                        {
                            pos += 1;
                            value |= ((uint)c.ToLowerOrdinal() << 16);
                        }
                    }

                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ value;
                }
            }

            // Applying the last non-surrogate char to make sure that the last char affects the low 16 bits.
            // Unlike for the case-sensitive hash code, we always do this for the last char here, because we don't know how many characters Advance processed.
            char last = s[pos - 1];
            if (!Char.IsSurrogate(last))
                hash2 ^= last.ToLowerOrdinal();

            return (int)(hash1 + hash2 * factor);
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseSlow_2_SingleChar(string s, int pos, int length, uint hash1, uint hash2, uint factor)
        {
            bool isOdd = true;
            while (pos < length)
            {
                uint value;
                char c = s[pos];
                pos += 1;
                char low;
                if (Char.IsHighSurrogate(c) && pos < length && Char.IsLowSurrogate(low = s[pos]))
                {
                    pos += 1;
#if NETCOREAPP3_0_OR_GREATER
                    value = (uint)Rune.ToLowerInvariant(new Rune(c, low)).Value;
                    if (!BitConverter.IsLittleEndian)
                        value = value.RotateLeft(16);
#else
                            string lower = new String([c, low]).ToLowerInvariant();
                            value = lower[0] | (uint)lower[1] << 16;
#endif
                }
                else
                {
                    value = c.ToLowerOrdinal();
                }

                if (isOdd)
                    hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ value;
                else
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ value;
                isOdd = !isOdd;
            }

            // Applying the last non-surrogate char to make sure that the last char affects the low 16 bits.
            // Unlike for the case-sensitive hash code, we always do this for the last char here, because we don't know how many characters Advance processed.
            char last = s[pos - 1];
            if (!Char.IsSurrogate(last))
                hash2 ^= last.ToLowerOrdinal();
            return (int)(hash1 + hash2 * factor);
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseSlow_2b_SingleCharUnrolled(string s, int pos, int length, uint hash1, uint hash2, uint factor)
        {
            while (pos < length)
            {
                uint value;
                char c = s[pos];
                pos += 1;
                char low;
                if (Char.IsHighSurrogate(c) && pos < length && Char.IsLowSurrogate(low = s[pos]))
                {
                    pos += 1;
#if NETCOREAPP3_0_OR_GREATER
                    value = (uint)Rune.ToLowerInvariant(new Rune(c, low)).Value;
                    if (!BitConverter.IsLittleEndian)
                        value = value.RotateLeft(16);
#else
                            string lower = new String([c, low]).ToLowerInvariant();
                            value = lower[0] | (uint)lower[1] << 16;
#endif
                }
                else
                    value = c.ToLowerOrdinal();

                hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ value;

                if (pos < length)
                {
                    if (Char.IsHighSurrogate(c) && pos < length && Char.IsLowSurrogate(low = s[pos]))
                    {
                        pos += 1;
#if NETCOREAPP3_0_OR_GREATER
                        value = (uint)Rune.ToLowerInvariant(new Rune(c, low)).Value;
                        if (!BitConverter.IsLittleEndian)
                            value = value.RotateLeft(16);
#else
                                string lower = new String([c, low]).ToLowerInvariant();
                                value = lower[0] | (uint)lower[1] << 16;
#endif
                    }
                    else
                        value = c.ToLowerOrdinal();

                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ value;
                }

            }

            // Applying the last non-surrogate char to make sure that the last char affects the low 16 bits.
            // Unlike for the case-sensitive hash code, we always do this for the last char here, because we don't know how many characters Advance processed.
            char last = s[pos - 1];
            if (!Char.IsSurrogate(last))
                hash2 ^= last.ToLowerOrdinal();
            return (int)(hash1 + hash2 * factor);
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseSlow_3_AdvancingPack(string s, int pos, int length, uint hash1, uint hash2, uint factor)
        {
            [MethodImpl(MethodImpl.AggressiveInlining)]
            static uint Advance(string s, ref int pos)
            {
                Debug.Assert(pos < s.Length);
                int shift = 0;
                uint result = 0;
                int len = s.Length;
                do
                {
                    char c = s[pos];

                    // single UTF16 code point or invalid char
                    if (!Char.IsHighSurrogate(c))
                    {
                        c = c.ToLowerOrdinal();

                        // advancing a single byte
                        if ((c & 0xFF00) == 0)
                        {
                            result |= (uint)c << shift;
                            shift += 8;
                            pos += 1;
                            continue;
                        }

                        // at least two bytes are required
                        if (shift > 16)
                            break;
                        result |= (uint)c << shift;
                        shift += 16;
                        pos += 1;
                        continue;
                    }

                    // looking for a surrogate pair
                    if (pos + 1 < len)
                    {
                        char low = s[pos + 1];
                        if (Char.IsLowSurrogate(low))
                        {
                            // we need the whole uint for a surrogate pair
                            if (shift != 0)
                                break;

#if NETCOREAPP3_0_OR_GREATER
                            pos += 2;
                            if (BitConverter.IsLittleEndian)
                                return (uint)Rune.ToLowerInvariant(new Rune(c, low)).Value;
                            return ((uint)Rune.ToLowerInvariant(new Rune(c, low)).Value).RotateLeft(16);
#else
                            string lower = s.Substring(pos, 2).ToLowerInvariant();
                            pos += 2;
                            return lower[0] | (uint)lower[1] << 16;
#endif
                        }
                    }


                    // unpaired surrogate: at least two bytes are required
                    if (shift > 16)
                        break;
                    result |= (uint)c << shift;
                    shift += 16;
                    pos += 1;
                } while (pos < len && shift <= 24);
                return result;
            }

            do
            {
                hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ Advance(s, ref pos);
                if (pos < length)
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ Advance(s, ref pos);
            } while (pos < length);

            // Applying the last non-surrogate char to make sure that the last char affects the low 16 bits.
            // Unlike for the case-sensitive hash code, we always do this for the last char here, because we don't know how many characters Advance processed.
            char last = s[pos - 1];
            if (!Char.IsSurrogate(last))
                hash2 ^= last.ToLowerOrdinal();
            return (int)(hash1 + hash2 * factor);
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseSlow_4_AdvancingSimple(string s, int pos, int length, uint hash1, uint hash2, uint factor)
        {
            [MethodImpl(MethodImpl.AggressiveInlining)]
            static uint Advance(string s, ref int pos)
            {
                Debug.Assert(pos < s.Length);
                uint result;
                int length = s.Length;
                char c = s[pos];
                pos += 1;
                char low;
                if (Char.IsHighSurrogate(c) && pos < length && Char.IsLowSurrogate(low = s[pos]))
                {
                    pos += 1;
#if NETCOREAPP3_0_OR_GREATER
                    result = (uint)Rune.ToLowerInvariant(new Rune(c, low)).Value;
                    if (!BitConverter.IsLittleEndian)
                        result = result.RotateLeft(16);
#else
                    // TODO: only if IsUpper
                    string lower = new String([c, low]).ToLowerInvariant();
                    result = lower[0] | (uint)lower[1] << 16;
#endif
                }
                else
                {
                    result = c.ToLowerOrdinal();
                    if (pos < length && !Char.IsHighSurrogate(c = s[pos]))
                    {
                        pos += 1;
                        result |= ((uint)c.ToLowerOrdinal() << 16);
                    }
                }

                return result;
            }

            do
            {
                hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ Advance(s, ref pos);
                if (pos < length)
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ Advance(s, ref pos);
            } while (pos < length);

            // Applying the last non-surrogate char to make sure that the last char affects the low 16 bits.
            // Unlike for the case-sensitive hash code, we always do this for the last char here, because we don't know how many characters Advance processed.
            char last = s[pos - 1];
            if (!Char.IsSurrogate(last))
                hash2 ^= last.ToLowerOrdinal();
            return (int)(hash1 + hash2 * factor);
        }


        #endregion

        #region Instance Methods

        [TestCase("Abc1")]
        [TestCase("Abc2")]
        [TestCase("Abc3")]
        [TestCase("Some longer test text that exceeds 32 characters.")]
        [TestCase("Some longer test text that exceeds 32 characters!")]
        [TestCase("Some longer test text that exceeds 32 characters?")]
        public void GetHashCodeOrdinalTest(string s)
        {
            Thread.Sleep(1);
            //const int seed1 = 13;
            //const int seed2 = 397;
            //const int factor = 1319691083;
            uint seed1 = (uint)HashHelper.GetNextPrime(ThreadSafeRandom.Instance.Next(3, HashHelper.MaxPrime + 1));
            uint seed2 = (uint)HashHelper.GetNextPrime(ThreadSafeRandom.Instance.Next(3, HashHelper.MaxPrime + 1));
            uint factor = ThreadSafeRandom.Instance.SampleUInt32() | 1;
            Console.WriteLine();
            Console.WriteLine($"Value: {s}");
            Console.WriteLine($"Seed 1: {seed1}");
            Console.WriteLine($"Seed 2: {seed2}");
            Console.WriteLine($"Factor: {factor}");
            Console.WriteLine($"Old:        {GetHashCodeOrdinalNonRandomized_0_Old(s):X8}");
            Console.WriteLine($"NullTerm:   {GetHashCodeOrdinal_1_NullTermOpt(s, seed1, seed2, factor):X8}");
            Console.WriteLine($"Unaligned:  {GetHashCodeOrdinal_2_UnalignedSection(s, 0, s.Length, seed1, seed2, factor):X8}");
            Console.WriteLine($"Compatible: {GetHashCodeOrdinal_3_Compatible(s, 0, s.Length, seed1, seed2, factor):X8}");
            Console.WriteLine($"Simplified: {GetHashCodeOrdinal_4_Simplified(s, 0, s.Length, seed1, seed2, factor):X8}");
            IEqualityComparer<string>? systemNonRandomized = Reflector.ResolveType("System.Collections.Generic.NonRandomizedStringEqualityComparer")
                ?.InvokeMethod("GetStringComparer", StringComparer.Ordinal) as IEqualityComparer<string>;

            Console.WriteLine($"System NR:  {systemNonRandomized?.GetHashCode(s):X8}");

            var test = new PerformanceTest<int>
            {
                TestName = nameof(GetHashCodeOrdinalTest),
                Iterations = 100_000_000,
                Repeat = 3
            }
                .AddCase(s.GetHashCode, "String.GetHashCode")
                .AddCase(() => GetHashCodeOrdinalNonRandomized_0_Old(s), nameof(GetHashCodeOrdinalNonRandomized_0_Old))
                .AddCase(() => GetHashCodeOrdinal_1_NullTermOpt(s, seed1, seed2, factor), nameof(GetHashCodeOrdinal_1_NullTermOpt))
                .AddCase(() => GetHashCodeOrdinal_2_UnalignedSection(s, 0, s.Length, seed1, seed2, factor), nameof(GetHashCodeOrdinal_2_UnalignedSection))
                .AddCase(() => GetHashCodeOrdinal_3_Compatible(s, 0, s.Length, seed1, seed2, factor), nameof(GetHashCodeOrdinal_3_Compatible))
                .AddCase(() => GetHashCodeOrdinal_4_Simplified(s, 0, s.Length, seed1, seed2, factor), nameof(GetHashCodeOrdinal_4_Simplified))
#if NETCOREAPP3_0_OR_GREATER
                .AddCase(() => GetHashCodeOrdinalNonRandomized_3_UnrolledAcc(s), nameof(GetHashCodeOrdinalNonRandomized_3_UnrolledAcc))
#endif
                ;

            if (systemNonRandomized != null)
                test.AddCase(() => systemNonRandomized.GetHashCode(s), "System.NonRandomizedStringEqualityComparer");

            test.DoTest().DumpResults(Console.Out);
        }

        //[TestCase("1")]
        //[TestCase("2")]
        //[TestCase("3")]
        //[TestCase("A1")]
        //[TestCase("A2")]
        //[TestCase("A3")]
        //[TestCase("Ab1")]
        //[TestCase("Ab2")]
        //[TestCase("Ab3")]
        //[TestCase("Abc1")]
        //[TestCase("Abc2")]
        //[TestCase("Abc3")]
        //[TestCase("Abc 1")]
        //[TestCase("Abc 2")]
        //[TestCase("Abc 3")]
        [TestCase("Some longer test text that exceeds 32 characters.")]
        //[TestCase("Some longer test text that exceeds 32 characters!")]
        //[TestCase("Some longer test text that exceeds 32 characters?")]
        //[TestCase("Some longer test text that exceeds 32 characters🙂")]
        //[TestCase("🙂Some longer test text that exceeds 32 characters")]
        [TestCase("Árvíztűrő tükörfúrógép")]
        //[TestCase("Φοίνικες σὺν Κάδμῳ ἀπικόμενοι ἐσήγαγον διδασκάλια ἐς τοὺς Ἕλληνας καὶ δὴ καὶ γράμματα.")]
        //[TestCase("𐐔")]
        //[TestCase("𐐼")]
        //[TestCase("𐐔 and 𐐼 are non-BMP letters with cases.")]
        public void GetHashCodeOrdinalIgnoreCaseTest(string s)
        {
            Thread.Sleep(1);
            const int seed1 = 13;
            const int seed2 = 397;
            const int factor = 1319691083;
            //uint seed1 = (uint)HashHelper.GetNextPrime(ThreadSafeRandom.Instance.Next(3, HashHelper.MaxPrime + 1));
            //uint seed2 = (uint)HashHelper.GetNextPrime(ThreadSafeRandom.Instance.Next(3, HashHelper.MaxPrime + 1));
            //uint factor = ThreadSafeRandom.Instance.SampleUInt32() | 1;
            Console.WriteLine();
            Console.WriteLine($"Value: {s}");
            Console.WriteLine($"Seed 1: {seed1}");
            Console.WriteLine($"Seed 2: {seed2}");
            Console.WriteLine($"Factor: {factor}");
            int hash;
            Console.WriteLine($"Old:        {hash = GetHashCodeOrdinalIgnoreCaseNonRandomized_0_Old(s):X8}");
            //Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseNonRandomized_0_Old(s.ToLowerInvariant()));
            //Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseNonRandomized_0_Old(s.ToUpperInvariant()));
            Console.WriteLine($"Slow 1:        {hash = GetHashCodeOrdinalIgnoreCaseSlow_1_Simple(s, 0, s.Length, seed1, seed2, factor):X8}");
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_1_Simple(s.ToLowerInvariant(), 0, s.Length, seed1, seed2, factor));
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_1_Simple(s.ToUpperInvariant(), 0, s.Length, seed1, seed2, factor));
            Console.WriteLine($"Slow 1b:        {hash = GetHashCodeOrdinalIgnoreCaseSlow_1b_SimpleUnrolled(s, 0, s.Length, seed1, seed2, factor):X8}");
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_1b_SimpleUnrolled(s.ToLowerInvariant(), 0, s.Length, seed1, seed2, factor));
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_1b_SimpleUnrolled(s.ToUpperInvariant(), 0, s.Length, seed1, seed2, factor));
            Console.WriteLine($"Slow 2:        {hash = GetHashCodeOrdinalIgnoreCaseSlow_2_SingleChar(s, 0, s.Length, seed1, seed2, factor):X8}");
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_2_SingleChar(s.ToLowerInvariant(), 0, s.Length, seed1, seed2, factor));
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_2_SingleChar(s.ToUpperInvariant(), 0, s.Length, seed1, seed2, factor));
            Console.WriteLine($"Slow 2b:        {hash = GetHashCodeOrdinalIgnoreCaseSlow_2b_SingleCharUnrolled(s, 0, s.Length, seed1, seed2, factor):X8}");
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_2b_SingleCharUnrolled(s.ToLowerInvariant(), 0, s.Length, seed1, seed2, factor));
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_2b_SingleCharUnrolled(s.ToUpperInvariant(), 0, s.Length, seed1, seed2, factor));
            Console.WriteLine($"Slow 3:        {hash = GetHashCodeOrdinalIgnoreCaseSlow_3_AdvancingPack(s, 0, s.Length, seed1, seed2, factor):X8}");
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_3_AdvancingPack(s.ToLowerInvariant(), 0, s.Length, seed1, seed2, factor));
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_3_AdvancingPack(s.ToUpperInvariant(), 0, s.Length, seed1, seed2, factor));
            Console.WriteLine($"Slow 4:        {hash = GetHashCodeOrdinalIgnoreCaseSlow_4_AdvancingSimple(s, 0, s.Length, seed1, seed2, factor):X8}");
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_4_AdvancingSimple(s.ToLowerInvariant(), 0, s.Length, seed1, seed2, factor));
            Assert.AreEqual(hash, GetHashCodeOrdinalIgnoreCaseSlow_4_AdvancingSimple(s.ToUpperInvariant(), 0, s.Length, seed1, seed2, factor));
            IEqualityComparer<string>? systemNonRandomized = Reflector.ResolveType("System.Collections.Generic.NonRandomizedStringEqualityComparer")
                ?.InvokeMethod("GetStringComparer", StringComparer.OrdinalIgnoreCase) as IEqualityComparer<string>;

            Console.WriteLine($"System NR:  {systemNonRandomized?.GetHashCode(s):X8}");

            var test = new PerformanceTest<int>
            {
                TestName = $"{nameof(GetHashCodeOrdinalTest)}: {s}",
                Iterations = 10_000_000,
                Repeat = 3
            }
                .AddCase(() => GetHashCodeOrdinalIgnoreCaseNonRandomized_0_Old(s), nameof(GetHashCodeOrdinalIgnoreCaseNonRandomized_0_Old))
#if NETCOREAPP
                .AddCase(() => s.GetHashCode(StringComparison.OrdinalIgnoreCase), "String.GetHashCode(OrdinalIgnoreCase)")
#endif
                .AddCase(() => StringComparer.OrdinalIgnoreCase.GetHashCode(s), "StringComparer.OrdinalIgnoreCase.GetHashCode")
                .AddCase(() => StringSegmentComparer.OrdinalIgnoreCase.GetHashCode(s), "StringSegmentComparer.OrdinalIgnoreCase.GetHashCode")
                .AddCase(() => StringSegmentComparer.GetHashCodeOrdinalIgnoreCase(s), $"{nameof(StringSegmentComparer.GetHashCodeOrdinalIgnoreCase)} optimized")
                .AddCase(() => StringSegmentComparer.GetHashCodeOrdinalIgnoreCase(s, 0, s.Length), $"{nameof(StringSegmentComparer.GetHashCodeOrdinalIgnoreCase)} section")
                //.AddCase(() => GetHashCodeOrdinalIgnoreCaseSlow_1_Simple(s, 0, s.Length, seed1, seed2, factor), nameof(GetHashCodeOrdinalIgnoreCaseSlow_1_Simple))
                //.AddCase(() => GetHashCodeOrdinalIgnoreCaseSlow_1b_SimpleUnrolled(s, 0, s.Length, seed1, seed2, factor), nameof(GetNonRandomizedHashCodeOrdinalIgnoreCaseSlow_1b_SimpleUnrolled))
                //.AddCase(() => GetHashCodeOrdinalIgnoreCaseSlow_2_SingleChar(s, 0, s.Length, seed1, seed2, factor), nameof(GetNonRandomizedHashCodeOrdinalIgnoreCaseSlow_2_SingleChar))
                //.AddCase(() => GetHashCodeOrdinalIgnoreCaseSlow_2b_SingleCharUnrolled(s, 0, s.Length, seed1, seed2, factor), nameof(GetNonRandomizedHashCodeOrdinalIgnoreCaseSlow_2b_SingleCharUnrolled))
                //.AddCase(() => GetHashCodeOrdinalIgnoreCaseSlow_3_AdvancingPack(s, 0, s.Length, seed1, seed2, factor), nameof(GetNonRandomizedHashCodeOrdinalIgnoreCaseSlow_3_AdvancingPack))
                //.AddCase(() => GetHashCodeOrdinalIgnoreCaseSlow_4_AdvancingSimple(s, 0, s.Length, seed1, seed2, factor), nameof(GetHashCodeOrdinalIgnoreCaseSlow_4_AdvancingSimple))
                ;

            if (systemNonRandomized != null)
                test.AddCase(() => systemNonRandomized.GetHashCode(s), "System.NonRandomizedStringEqualityComparer");

            test.DoTest().DumpResults(Console.Out);

            // ==[GetHashCodeOrdinalTest: Some longer test text that exceeds 32 characters. (.NET Core 11.0.1) Results]================================================
            // Iterations: 10,000,000
            // Warming up: Yes
            // Test cases: 7
            // Repeats: 3
            // Calling GC.Collect: Yes
            // Forced CPU Affinity: No
            // Cases are sorted by time (quickest first)
            // --------------------------------------------------
            // 1. GetHashCodeOrdinalIgnoreCase optimized: average time: 99.04 ms
            //   #1          99.27 ms
            //   #2          99.42 ms   <---- Worst
            //   #3          98.43 ms   <---- Best
            //   Worst-Best difference: 0.99 ms (1.01%)
            // 2. GetHashCodeOrdinalIgnoreCase section: average time: 100.37 ms (+1.33 ms / 101.34%)
            //   #1         100.14 ms
            //   #2          98.00 ms   <---- Best
            //   #3         102.96 ms   <---- Worst
            //   Worst-Best difference: 4.95 ms (5.05%)
            // 3. StringSegmentComparer.OrdinalIgnoreCase.GetHashCode: average time: 101.77 ms (+2.73 ms / 102.76%)
            //   #1         100.03 ms   <---- Best
            //   #2         102.33 ms
            //   #3         102.97 ms   <---- Worst
            //   Worst-Best difference: 2.94 ms (2.94%)
            // 4. System.NonRandomizedStringEqualityComparer: average time: 184.35 ms (+85.32 ms / 186.15%)
            //   #1         184.70 ms
            //   #2         185.62 ms   <---- Worst
            //   #3         182.74 ms   <---- Best
            //   Worst-Best difference: 2.87 ms (1.57%)
            // 5. StringComparer.OrdinalIgnoreCase.GetHashCode: average time: 288.52 ms (+189.48 ms / 291.32%)
            //   #1         285.76 ms   <---- Best
            //   #2         289.41 ms
            //   #3         290.37 ms   <---- Worst
            //   Worst-Best difference: 4.62 ms (1.62%)
            // 6. String.GetHashCode(OrdinalIgnoreCase): average time: 291.88 ms (+192.85 ms / 294.72%)
            //   #1         291.92 ms
            //   #2         290.27 ms   <---- Best
            //   #3         293.46 ms   <---- Worst
            //   Worst-Best difference: 3.19 ms (1.10%)
            // 7. GetHashCodeOrdinalIgnoreCaseNonRandomized_0_Old: average time: 311.49 ms (+212.46 ms / 314.52%)
            //   #1         313.03 ms
            //   #2         308.08 ms   <---- Best
            //   #3         313.37 ms   <---- Worst
            //   Worst-Best difference: 5.29 ms (1.72%)
            // 

            // ==[GetHashCodeOrdinalTest: Árvíztűrő tükörfúrógép (.NET Core 11.0.1) Results]================================================
            // Iterations: 10,000,000
            // Warming up: Yes
            // Test cases: 7
            // Repeats: 3
            // Calling GC.Collect: Yes
            // Forced CPU Affinity: No
            // Cases are sorted by time (quickest first)
            // --------------------------------------------------
            // 1. GetHashCodeOrdinalIgnoreCase optimized: average time: 189.04 ms
            //   #1         189.44 ms   <---- Worst
            //   #2         188.43 ms   <---- Best
            //   #3         189.26 ms
            //   Worst-Best difference: 1.01 ms (0.54%)
            // 2. GetHashCodeOrdinalIgnoreCase section: average time: 191.20 ms (+2.16 ms / 101.14%)
            //   #1         193.54 ms   <---- Worst
            //   #2         189.37 ms   <---- Best
            //   #3         190.70 ms
            //   Worst-Best difference: 4.17 ms (2.20%)
            // 3. StringSegmentComparer.OrdinalIgnoreCase.GetHashCode: average time: 193.40 ms (+4.36 ms / 102.31%)
            //   #1         191.21 ms   <---- Best
            //   #2         195.08 ms   <---- Worst
            //   #3         193.91 ms
            //   Worst-Best difference: 3.87 ms (2.02%)
            // 4. System.NonRandomizedStringEqualityComparer: average time: 228.27 ms (+39.23 ms / 120.75%)
            //   #1         228.38 ms
            //   #2         226.89 ms   <---- Best
            //   #3         229.56 ms   <---- Worst
            //   Worst-Best difference: 2.67 ms (1.18%)
            // 5. String.GetHashCode(OrdinalIgnoreCase): average time: 262.30 ms (+73.26 ms / 138.76%)
            //   #1         264.22 ms   <---- Worst
            //   #2         260.74 ms   <---- Best
            //   #3         261.95 ms
            //   Worst-Best difference: 3.48 ms (1.34%)
            // 6. StringComparer.OrdinalIgnoreCase.GetHashCode: average time: 263.62 ms (+74.58 ms / 139.45%)
            //   #1         265.82 ms   <---- Worst
            //   #2         261.11 ms   <---- Best
            //   #3         263.93 ms
            //   Worst-Best difference: 4.71 ms (1.80%)
            // 7. GetHashCodeOrdinalIgnoreCaseNonRandomized_0_Old: average time: 989.69 ms (+800.65 ms / 523.53%)
            //   #1         985.79 ms   <---- Best
            //   #2         992.59 ms   <---- Worst
            //   #3         990.69 ms
            //   Worst-Best difference: 6.79 ms (0.69%)
        }

        [TestCase("1")]
        [TestCase("2")]
        [TestCase("3")]
        [TestCase("Some longer test text that exceeds 32 characters.")]
        [TestCase("Some longer test text that exceeds 32 characters!")]
        [TestCase("Some longer test text that exceeds 32 characters?")]
        public void GetHashCodeOrdinalTestNonRandomized(string s)
        {
            Console.WriteLine();
            Console.WriteLine($"Value: {s}");
            Console.WriteLine($"Old:      {GetHashCodeOrdinalNonRandomized_0_Old(s):X8}");
            Console.WriteLine($"Baseline: {GetHashCodeOrdinalNonRandomized_1_Baseline(s):X8}");
            Console.WriteLine($"Unrolled: {GetHashCodeOrdinalNonRandomized_2_Unrolled(s):X8}");
            //Console.WriteLine($"Unrolled Acc: {GetHashCodeOrdinalNonRandomized_3_UnrolledAcc(s):X8}");

            IEqualityComparer<string>? systemNonRandomized = Reflector.ResolveType("System.Collections.Generic.NonRandomizedStringEqualityComparer")
                ?.InvokeMethod("GetStringComparer", StringComparer.Ordinal) as IEqualityComparer<string>;

            Console.WriteLine($"System: {systemNonRandomized?.GetHashCode(s):X8}");

            var test = new PerformanceTest<int> { TestName = nameof(GetHashCodeOrdinalTestNonRandomized) }
                .AddCase(s.GetHashCode, "String.GetHashCode")
                .AddCase(() => GetHashCodeOrdinalNonRandomized_0_Old(s), nameof(GetHashCodeOrdinalNonRandomized_0_Old))
                .AddCase(() => GetHashCodeOrdinalNonRandomized_1_Baseline(s), nameof(GetHashCodeOrdinalNonRandomized_1_Baseline))
                .AddCase(() => GetHashCodeOrdinalNonRandomized_2_Unrolled(s), nameof(GetHashCodeOrdinalNonRandomized_2_Unrolled))
#if NETCOREAPP3_0_OR_GREATER
                .AddCase(() => GetHashCodeOrdinalNonRandomized_3_UnrolledAcc(s), nameof(GetHashCodeOrdinalNonRandomized_3_UnrolledAcc))
#endif
                ;

            if (systemNonRandomized != null)
                test.AddCase(() => systemNonRandomized.GetHashCode(s), "NonRandomizedStringEqualityComparer");

            test.DoTest().DumpResults(Console.Out);
        }

        [TestCase("🙂")]
        [TestCase("𐐔")]
        public void SurrogatePairToLowerTest(string s)
        {
            #region Local Methods

            static uint AsUInt32(string s) => s[0] | ((uint)s[1] << 16);

            static uint ToLower_0_StringChecked(string s)
            {
                if (Char.IsUpper(s, 0))
                    s = new String([s[0], s[1]]).ToLowerInvariant();
                return AsUInt32(s);
            }

            static uint ToLower_1_CharCached(char high, char low) => toLowerCache[high | ((uint)low << 16)];

            #endregion

            new PerformanceTest<uint>()
                .AddCase(() => AsUInt32(s.ToLowerInvariant()), "String.ToLowerInvariant")
#if NETCOREAPP3_0_OR_GREATER
                .AddCase(() => (uint)Rune.ToLowerInvariant(new Rune(s[0], s[1])).Value, "Rune.ToLowerInvariant")
                .AddCase(() => ((uint)Rune.ToLowerInvariant(new Rune(s[0], s[1])).Value).AsUtf16(), "Rune.ToLowerInvariant (AsUtf16)")
#endif
                .AddCase(() => ToLower_0_StringChecked(s), nameof(ToLower_0_StringChecked))
                .AddCase(() => ToLower_1_CharCached(s[0], s[1]), nameof(ToLower_1_CharCached))
                .DoTest()
                .DumpResults(Console.Out);
        }

        #endregion

        #endregion
    }
}