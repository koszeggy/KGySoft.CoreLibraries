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
        #region Methods

        #region Static Methods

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

        private static int GetHashCodeOrdinalNonRandomized_0_Old(string s)
        {
            var result = 13;

            // ReSharper disable once ForCanBeConvertedToForeach - performance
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

        #endregion

        #endregion
    }
}