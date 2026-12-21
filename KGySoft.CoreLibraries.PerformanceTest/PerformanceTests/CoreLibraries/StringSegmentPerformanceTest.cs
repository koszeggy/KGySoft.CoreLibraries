#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: StringSegmentPerformanceTest.cs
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
using System.Globalization;

using KGySoft.Collections;

using NUnit.Framework;

#endregion

namespace KGySoft.CoreLibraries.PerformanceTests.CoreLibraries
{
    [TestFixture]
    public class StringSegmentPerformanceTest
    {
        #region Constants

        private const string testStringShort = "short: 0123456789";
        private const string testStringLong = "long: 01234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890123456789";
        private const int limitCount = 2;

        #endregion

        #region Methods

        [TestCase(testStringShort)]
        [TestCase(testStringLong)]
        public void SubstringTest(string s) => new PerformanceTest
            {
                TestName = $"Length = {s.Length}",
                Iterations = 1_000_000,
            }
            .AddCase(() => s.Substring(1), "String.Substring")
            .AddCase(() => s.AsSegment().Substring(1), "StringSegment.Substring")
            .AddCase(() => new StringSegmentInternal(s).Substring(1), "StringSegmentInternal.Substring")
            .AddCase(() => new StringSegmentInternal(s).Slice(1), "StringSegmentInternal.Slice")
            .DoTest()
            .DumpResults(Console.Out);

        [TestCase(testStringShort)]
        [TestCase(testStringLong)]
        public void SubstringTestWithLength(string s) => new PerformanceTest
            {
                TestName = $"Length = {s.Length}",
                Iterations = 1_000_000,
            }
            .AddCase(() => s.Substring(1, 2), "String.Substring")
            .AddCase(() => s.AsSegment().Substring(1, 2), "StringSegment.Substring")
            .AddCase(() => new StringSegmentInternal(s).Substring(1, 2), "StringSegmentInternal.Substring")
            .AddCase(() => new StringSegmentInternal(s).Slice(1, 2), "StringSegmentInternal.Slice")
            .DoTest()
            .DumpResults(Console.Out);

        [TestCase(testStringShort)]
        [TestCase(testStringLong)]
        public void SplitWholeByWhitespacesTest(string s) => new PerformanceTest
            {
                TestName = $"Length: {s.Length}; Separator: White spaces",
                Iterations = 1_000_000,
            }
            .AddCase(() => s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries), "String.Split(null, RemoveEmptyEntries)")
            .AddCase(() => s.AsSegment().Split(StringSegmentSplitOptions.RemoveEmptyEntries), "StringSegment.Split(StringSegmentSplitOptions.RemoveEmptyEntries)")
            .AddCase(() =>
            {
                StringSegment rest = s.AsSegment();
                while (!rest.IsNull)
                    rest.ReadToWhiteSpace();
            }, "StringSegmentExtensions.ReadToWhiteSpace()")
            .DoTest()
            .DumpResults(Console.Out);

        [TestCase(testStringShort)]
        [TestCase(testStringLong)]
        public void SplitLimitedByWhitespacesTest(string s) => new PerformanceTest
            {
                TestName = $"Length: {s.Length}; Separator: White spaces; Count: {limitCount}",
                Iterations = 1_000_000
            }
            .AddCase(() => s.Split((char[])null, limitCount, StringSplitOptions.RemoveEmptyEntries), "String.Split(null, count, StringSplitOptions.RemoveEmptyEntries)")
            .AddCase(() => s.AsSegment().Split(limitCount, StringSegmentSplitOptions.RemoveEmptyEntries), "StringSegment.Split(count, StringSegmentSplitOptions.RemoveEmptyEntries)")
            .AddCase(() =>
            {
                StringSegment rest = s.AsSegment();
                for (int i = 0; i < limitCount - 1 && !rest.IsNull; i++)
                    rest.ReadToWhiteSpace();
            }, "StringSegmentExtensions.ReadToWhiteSpace(char)")
            .DoTest()
            .DumpResults(Console.Out);

        [TestCase('0', testStringShort)]
        [TestCase('0', testStringLong)]
        [TestCase(':', testStringShort)]
        [TestCase(':', testStringLong)]
        public void SplitWholeStringByCharTest(char sep, string s) => new PerformanceTest
            {
                TestName = $"Length: {s.Length}; Separator: '{sep}'",
                Iterations = 1_000_000
            }
            .AddCase(() => s.Split(sep), "String.Split(char)")
            .AddCase(() => s.AsSegment().Split(sep), "StringSegment.Split(char)")
            .AddCase(() =>
            {
                var rest = s.AsSegment();
                while (!rest.IsNull)
                    rest.ReadToSeparator(sep);
            }, "StringSegmentExtensions.ReadToSeparator(char)")
            .AddCase(() => new StringSegmentInternal(s).Split(sep), "StringSegmentInternal.Split(char)")
            .AddCase(() =>
            {
                var rest = new StringSegmentInternal(s);
                while (rest.TryGetNextSegment(sep, out var _)) { }
            }, "StringSegmentInternal.TryGetNextSegment(char)")
            .DoTest()
            .DumpResults(Console.Out);

        [TestCase('0', testStringShort)]
        [TestCase('0', testStringLong)]
        [TestCase(':', testStringShort)]
        [TestCase(':', testStringLong)]
        public void SplitLimitedByCharTest(char sep, string s) => new PerformanceTest
            {
                TestName = $"Length: {s.Length}; Separator: '{sep}'; Count: {limitCount}",
                Iterations = 1_000_000
            }
            .AddCase(() => s.Split(new[] { sep }, limitCount), "String.Split(char, count)")
            .AddCase(() => s.AsSegment().Split(sep, limitCount), "StringSegment.Split(char, count)")
            .AddCase(() =>
            {
                StringSegment rest = s.AsSegment();
                for (int i = 0; i < limitCount - 1 && !rest.IsNull; i++)
                    rest.ReadToSeparator(sep);
            }, "StringSegmentExtensions.ReadToSeparator(char)")
            .DoTest()
            .DumpResults(Console.Out);

        [TestCase("01", testStringShort)]
        [TestCase("01", testStringLong)]
        [TestCase(": ", testStringShort)]
        [TestCase(": ", testStringLong)]
        public void SplitWholeStringByStringTest(string sep, string s) => new PerformanceTest
            {
                TestName = $"Length: {s.Length}; Separator: \"{sep}\"",
                Iterations = 1_000_000
            }
            .AddCase(() => s.Split(new[] { sep }, StringSplitOptions.None), "String.Split(string)")
            .AddCase(() => s.AsSegment().Split(sep.AsSegment()), "StringSegment.Split(StringSegment)")
            .AddCase(() => s.AsSegment().Split(sep), "StringSegment.Split(string)")
            .AddCase(() =>
            {
                StringSegment separator = sep;
                var rest = s.AsSegment();
                while (!rest.IsNull)
                    rest.ReadToSeparator(separator);
            }, "StringSegmentExtensions.ReadToSeparator(StringSegment)")
            .AddCase(() =>
            {
                var rest = s.AsSegment();
                while (!rest.IsNull)
                    rest.ReadToSeparator(sep);
            }, "StringSegmentExtensions.ReadToSeparator(string)")
            .DoTest()
            .DumpResults(Console.Out);

        [TestCase("01", testStringShort)]
        [TestCase("01", testStringLong)]
        [TestCase(": ", testStringShort)]
        [TestCase(": ", testStringLong)]
        public void SplitLimitedByStringTest(string sep, string s) => new PerformanceTest
            {
                TestName = $"Length: {s.Length}; Separator: \"{sep}\"; Count: {limitCount}",
                Iterations = 1_000_000
            }
            .AddCase(() => s.Split(new[] { sep }, limitCount, StringSplitOptions.None), "String.Split(string, count)")
            .AddCase(() => s.AsSegment().Split(sep.AsSegment(), limitCount), "StringSegment.Split(StringSegment, count)")
            .AddCase(() => s.AsSegment().Split(sep, limitCount), "StringSegment.Split(string, count)")
            .AddCase(() =>
            {
                StringSegment separator = sep;
                StringSegment rest = s.AsSegment();
                for (int i = 0; i < limitCount - 1 && !rest.IsNull; i++)
                    rest.ReadToSeparator(separator);
            }, "StringSegmentExtensions.ReadToSeparator(StringSegment)")
            .AddCase(() =>
            {
                StringSegment rest = s.AsSegment();
                for (int i = 0; i < limitCount - 1 && !rest.IsNull; i++)
                    rest.ReadToSeparator(sep);
            }, "StringSegmentExtensions.ReadToSeparator(string)")
            .DoTest()
            .DumpResults(Console.Out);

        [TestCase("Short text")]
        [TestCase("Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.")]
        public void EqualsOrdinalTest(string s)
        {
            #region Local Methods

            static bool Equals_0_Vanilla(string s1, int offset1, string s2, int offset2, int length)
            {
                for (int i = 0; i < length; i++)
                {
                    if (s1[i + offset1] != s2[i + offset2])
                        return false;
                }

                return true;
            }

            static bool Equals_1_StringCompareOrdinal(string s1, int offset1, string s2, int offset2, int length)
                => String.CompareOrdinal(s1, offset1, s2, offset2, length) == 0;

            static bool Equals_2_StringCompare(string s1, int offset1, string s2, int offset2, int length)
                => String.Compare(s1, offset1, s2, offset2, length, StringComparison.Ordinal) == 0;

#if NETCOREAPP2_1_OR_GREATER
            static bool Equals_3_SpanEquals(string s1, int offset1, string s2, int offset2, int length)
                => s1.AsSpan(offset1, length).Equals(s2.AsSpan(offset2, length), StringComparison.Ordinal);

            static bool Equals_4_SpanCompareTo(string s1, int offset1, string s2, int offset2, int length)
                => s1.AsSpan(offset1, length).CompareTo(s2.AsSpan(offset2, length), StringComparison.Ordinal) == 0;

            static bool Equals_5_SpanSequenceEqual(string s1, int offset1, string s2, int offset2, int length)
                => s1.AsSpan(offset1, length).SequenceEqual(s2.AsSpan(offset2, length));
#endif

            #endregion

            string s2 = s + "\n";

            new PerformanceTest<bool> { Iterations = 50_000_000, Repeat = 3 }
                .AddCase(() => Equals_0_Vanilla(s, 0, s2, 0, s.Length), nameof(Equals_0_Vanilla))
                .AddCase(() => Equals_1_StringCompareOrdinal(s, 0, s2, 0, s.Length), nameof(Equals_1_StringCompareOrdinal))
                .AddCase(() => Equals_2_StringCompare(s, 0, s2, 0, s.Length), nameof(Equals_2_StringCompare))
#if NETCOREAPP2_1_OR_GREATER
                .AddCase(() => Equals_3_SpanEquals(s, 0, s2, 0, s.Length), nameof(Equals_3_SpanEquals))
                .AddCase(() => Equals_4_SpanCompareTo(s, 0, s2, 0, s.Length), nameof(Equals_4_SpanCompareTo))
                .AddCase(() => Equals_5_SpanSequenceEqual(s, 0, s2, 0, s.Length), nameof(Equals_5_SpanSequenceEqual))
#endif
                .DoTest()
                .DumpResults(Console.Out);

            // .NET Core 2.1-11: SequenceEqual
            // .NET Framework: String.CompareOrdinal
        }

        [TestCase("Short text")]
        [TestCase("Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.")]
        public void CompareOrdinalTest(string s)
        {
            #region Local Methods

            static int Compare_1_StringCompareOrdinal(string s1, int offset1, string s2, int offset2, int length)
                => String.CompareOrdinal(s1, offset1, s2, offset2, length);

            static int Compare_2_StringCompare(string s1, int offset1, string s2, int offset2, int length)
                => String.Compare(s1, offset1, s2, offset2, length, StringComparison.Ordinal);

#if NETCOREAPP2_1_OR_GREATER
            static int Compare_3_SpanCompareTo(string s1, int offset1, string s2, int offset2, int length)
                => s1.AsSpan(offset1, length).CompareTo(s2.AsSpan(offset2, length), StringComparison.Ordinal);
#endif

            #endregion

            string s2 = s + "\n";

            new PerformanceTest<int> { Iterations = 50_000_000, Repeat = 3 }
                .AddCase(() => Compare_1_StringCompareOrdinal(s, 0, s2, 0, s.Length), nameof(Compare_1_StringCompareOrdinal))
                .AddCase(() => Compare_2_StringCompare(s, 0, s2, 0, s.Length), nameof(Compare_2_StringCompare))
#if NETCOREAPP2_1_OR_GREATER
                .AddCase(() => Compare_3_SpanCompareTo(s, 0, s2, 0, s.Length), nameof(Compare_3_SpanCompareTo))
#endif
                .DoTest()
                .DumpResults(Console.Out);

            // .NET 11.
            // 1. Compare_1_StringCompareOrdinal: average time: 261.54 ms
            //   #1         260.62 ms   <---- Best
            //   #2         261.51 ms
            //   #3         262.50 ms   <---- Worst
            //   Worst-Best difference: 1.88 ms (0.72%)
            // 2. Compare_3_SpanCompareTo: average time: 274.93 ms (+13.38 ms / 105.12%)
            //   #1         271.72 ms   <---- Best
            //   #2         272.82 ms
            //   #3         280.24 ms   <---- Worst
            //   Worst-Best difference: 8.52 ms (3.14%)
            // 3. Compare_2_StringCompare: average time: 350.88 ms (+89.33 ms / 134.16%)
            //   #1         352.54 ms
            //   #2         347.31 ms   <---- Best
            //   #3         352.77 ms   <---- Worst
            //   Worst-Best difference: 5.46 ms (1.57%)
        }

        [TestCase("Short text")]
        [TestCase("Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua.")]
        //[TestCase("🙂Some longer test text that exceeds 32 characters")]
        [TestCase("Árvíztűrő tükörfúrógép")]
        //[TestCase("Φοίνικες σὺν Κάδμῳ ἀπικόμενοι ἐσήγαγον διδασκάλια ἐς τοὺς Ἕλληνας καὶ δὴ καὶ γράμματα.")]
        public void EqualsOrdinalIgnoreCaseTest(string s)
        {
            #region Local Methods

            static bool EqualsIgnoreCase_0_Old(string s1, int offset1, string s2, int offset2, int length)
            {
                for (int i = 0; i < length; i++)
                {
                    if (Char.ToUpperInvariant(s1[i + offset1]) != Char.ToUpperInvariant(s2[i + offset2]))
                        return false;
                }

                return true;
            }

            static unsafe bool EqualsIgnoreCase_1_Custom(string s1, int offset1, string s2, int offset2, int length)
            {
                // This is in sync with StringSegmentComparer.GetHashCodeOrdinalIgnoreCase, no particular optimizations apart from caching
                fixed (char* ptr1 = s1)
                fixed (char* ptr2 = s2)
                {
                    char* c1 = ptr1 + offset1;
                    char* c2 = ptr2 + offset2;

                    while (length > 0)
                    {
                        if (Char.IsHighSurrogate(*c1) && Char.IsHighSurrogate(*c2) && length > 1 && Char.IsLowSurrogate(c1[1]) && Char.IsLowSurrogate(c2[1]))
                        {
                            if (c1->ToLowerOrdinal(c1[1]) != c2->ToLowerOrdinal(c2[1]))
                                return false;
                            length -= 2;
                        }
                        else
                        {
                            if (c1->ToLowerOrdinal() != c2->ToLowerOrdinal())
                                return false;
                            length -= 1;
                        }
                    }

                    return true;
                }
            }

            // passing the same parameters just for the tests
            static bool EqualsIgnoreCase_2_StringEquals(string s1, int offset1, string s2, int offset2, int length)
                => String.Equals(s1, s2, StringComparison.OrdinalIgnoreCase);

            static bool EqualsIgnoreCase_3_StringCompare(string s1, int offset1, string s2, int offset2, int length)
                => String.Compare(s1, offset1, s2, offset2, length, StringComparison.OrdinalIgnoreCase) == 0;

#if NETCOREAPP2_1_OR_GREATER
            static bool EqualsIgnoreCase_4_SpanEquals(string s1, int offset1, string s2, int offset2, int length)
                => s1.AsSpan(offset1, length).Equals(s2.AsSpan(offset2, length), StringComparison.OrdinalIgnoreCase);

            static bool EqualsIgnoreCase_5_SpanCompareTo(string s1, int offset1, string s2, int offset2, int length)
                => s1.AsSpan(offset1, length).CompareTo(s2.AsSpan(offset2, length), StringComparison.OrdinalIgnoreCase) == 0;
#endif

            #endregion

            string s1 = s;
            string s2 = s + "\n";
            s2 = s2.Substring(0, s1.Length);
            Assert.IsFalse(ReferenceEquals(s1, s2));
            Assert.IsTrue(s1 == s2);

            new PerformanceTest<bool> { Iterations = 10_000_000, Repeat = 3 }
                //.AddCase(() => EqualsIgnoreCase_0_Old(s1, 0, s2, 0, s1.Length), nameof(EqualsIgnoreCase_0_Old))
                //.AddCase(() => EqualsIgnoreCase_1_Custom(s1, 0, s2, 0, s1.Length), nameof(EqualsIgnoreCase_1_Custom))
                //.AddCase(() => EqualsIgnoreCase_2_StringEquals(s1, 0, s2, 0, s1.Length), nameof(EqualsIgnoreCase_2_StringEquals))
                .AddCase(() => EqualsIgnoreCase_3_StringCompare(s1, 0, s2, 0, s1.Length), nameof(EqualsIgnoreCase_3_StringCompare))
#if NETCOREAPP2_1_OR_GREATER
                //.AddCase(() => EqualsIgnoreCase_4_SpanEquals(s1, 0, s2, 0, s1.Length), nameof(EqualsIgnoreCase_4_SpanEquals))
                .AddCase(() => EqualsIgnoreCase_5_SpanCompareTo(s1, 0, s2, 0, s1.Length), nameof(EqualsIgnoreCase_5_SpanCompareTo))
#endif
                .DoTest()
                .DumpResults(Console.Out);

            // .NET Core 3.0+: Span.Equals
            // .NET Framework/.NET Core 2.x: String.Compare
        }
    }

    #endregion
}
