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
using System.Threading;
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
                    //hash1 = ((hash1 << 5) + hash1 + (hash1 >> 27)) ^ ptr[0];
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

        [TestCase("1")]
        [TestCase("2")]
        [TestCase("3")]
        [TestCase("Some longer test text that exceeds 32 characters.")]
        [TestCase("Some longer test text that exceeds 32 characters!")]
        [TestCase("Some longer test text that exceeds 32 characters?")]
        public void GetHashCodeOrdinalTest(string s)
        {
            Console.WriteLine();
            Console.WriteLine($"Value: {s}");
            Console.WriteLine($"Old: {GetHashCodeOrdinalNonRandomized_0_Old(s):B32}");
            Console.WriteLine($"Baseline: {GetHashCodeOrdinalNonRandomized_1_Baseline(s):B32}");
            Console.WriteLine($"Unrolled: {GetHashCodeOrdinalNonRandomized_2_Unrolled(s):B32}");
            Console.WriteLine($"Unrolled Acc: {GetHashCodeOrdinalNonRandomized_3_UnrolledAcc(s):B32}");

            IEqualityComparer<string>? systemNonRandomized = Reflector.ResolveType("System.Collections.Generic.NonRandomizedStringEqualityComparer")
                ?.InvokeMethod("GetStringComparer", StringComparer.Ordinal) as IEqualityComparer<string>;

            Console.WriteLine($"System: {systemNonRandomized?.GetHashCode(s):B32}");

            var test = new PerformanceTest<int> { TestName = nameof(GetHashCodeOrdinalTest) }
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