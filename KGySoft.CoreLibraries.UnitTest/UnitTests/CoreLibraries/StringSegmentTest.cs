#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: StringSegmentTest.cs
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
using System.Linq;
using System.Reflection;
using System.Security;
using System.Security.Permissions;

using KGySoft.Reflection;

using NUnit.Framework;

#endregion

namespace KGySoft.CoreLibraries.UnitTests.CoreLibraries
{
    [TestFixture]
    public class StringSegmentTest : TestBase
    {
        #region Nested classes

#if NETFRAMEWORK
        private class Sandbox : MarshalByRefObject
        {
            internal void DoTest()
            {
                Assert.IsTrue(EnvironmentHelper.IsPartiallyTrustedDomain);
                var test = new StringSegmentTest();
             
                test.GetHashCodeNullTest();

                test.GetHashCodeTest("");
                test.GetHashCodeTest("A");
                test.GetHashCodeTest("Ab");
                test.GetHashCodeTest("Abc");
                test.GetHashCodeTest("Abc1");
                test.GetHashCodeTest("Abc12");
                test.GetHashCodeTest("Some longer test text that contains non-Ascii characters. 🙂 :)");
                test.GetHashCodeTest("Árvíztűrő tükörfúrógép");
                test.GetHashCodeTest("Φοίνικες σὺν Κάδμῳ ἀπικόμενοι ἐσήγαγον διδασκάλια ἐς τοὺς Ἕλληνας καὶ δὴ καὶ γράμματα.");
                test.GetHashCodeTest("𐐔 and 𐐼 are non-BMP letters with cases.");

                test.GetHashCodeNonRandomizedTest("", -68650148);
                test.GetHashCodeNonRandomizedTest("A", -729295695);
                test.GetHashCodeNonRandomizedTest("Ab", 1188239941);
                test.GetHashCodeNonRandomizedTest("Abc", -1658899514);
                test.GetHashCodeNonRandomizedTest("Abc1", -1408498736);
                test.GetHashCodeNonRandomizedTest("Abc12", 64571008);
                test.GetHashCodeNonRandomizedTest("Some longer test text that contains non-Ascii characters. 🙂 :)", -1458084373);

                test.GetHashCodeNonRandomizedIgnoreCaseTest("", -68650148);
                test.GetHashCodeNonRandomizedIgnoreCaseTest("A", 1758161745);
                test.GetHashCodeNonRandomizedIgnoreCaseTest("Ab", 1907798245);
                test.GetHashCodeNonRandomizedIgnoreCaseTest("Abc", 108999590);
                test.GetHashCodeNonRandomizedIgnoreCaseTest("Abc1", -1408498768);
                test.GetHashCodeNonRandomizedIgnoreCaseTest("Abc12", 1832470112);
                test.GetHashCodeNonRandomizedIgnoreCaseTest("Some longer test text that contains non-Ascii characters. 🙂 :)", -26944523);
                test.GetHashCodeNonRandomizedIgnoreCaseTest("Árvíztűrő tükörfúrógép", 1291818438);
            }
        }
#endif

        #endregion

        #region Methods

        [Test]
        public void ConversionsNullAndEmptyTest()
        {
            StringSegment ss = null;
            Assert.IsTrue(ss == null, "Compare with null works due to implicit operator and string comparison");
            Assert.IsNotNull(ss, "SS is actually a value type");
            Assert.IsTrue(ss.IsNull);
            Assert.IsNull(ss.ToString());
            Assert.IsNull((string)ss);

            ss = "";
            Assert.IsTrue(ss == "", "Implicit operator and string comparison");
            Assert.IsFalse(ss.IsNull);
            Assert.IsTrue(ss.IsNullOrEmpty);
            Assert.IsTrue(ss.Length == 0);
            Assert.AreEqual("", ss.ToString());
            Assert.IsTrue(ss == "");
        }

        [Test]
        public void EqualsTest()
        {
            StringSegment ss = null;
            Assert.IsTrue(ss.Equals(null));
            Assert.IsTrue(ss.Equals((object)null));

            ss = "";
            Assert.IsTrue(ss.Equals(""));
            Assert.IsTrue(ss.Equals((object)""));

            AssertAreNotEqual(StringSegment.Null, StringSegment.Empty);
        }

        [Test]
        public void GetHashCodeNullTest()
        {
            Assert.AreEqual(0, StringSegment.Null.GetHashCode());
            Assert.AreEqual(0, StringSegment.Null.GetHashCode(StringComparison.Ordinal));
            Assert.AreEqual(0, StringSegment.Null.GetHashCode(StringComparison.OrdinalIgnoreCase));
            Assert.AreEqual(0, StringSegment.Null.GetHashCode(StringComparison.CurrentCulture));
            Assert.AreEqual(0, StringSegment.Null.GetHashCode(StringComparison.CurrentCultureIgnoreCase));
            Assert.AreEqual(0, StringSegment.Null.GetHashCode(StringComparison.InvariantCulture));
            Assert.AreEqual(0, StringSegment.Null.GetHashCode(StringComparison.InvariantCultureIgnoreCase));
            Assert.AreEqual(0, StringSegmentComparer.OrdinalNonRandomized.GetHashCode(StringSegment.Null));
            Assert.AreEqual(0, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(StringSegment.Null));
            Assert.AreNotEqual(StringSegment.Null.GetHashCode(), StringSegment.Empty.GetHashCode());
        }

        [TestCase("")]
        [TestCase("A")]
        [TestCase("Ab")]
        [TestCase("Abc")]
        [TestCase("Abc1")]
        [TestCase("Abc12")]
        [TestCase("Some longer test text that contains non-Ascii characters. 🙂 :)")]
        [TestCase("Árvíztűrő tükörfúrógép")]
        [TestCase("Φοίνικες σὺν Κάδμῳ ἀπικόμενοι ἐσήγαγον διδασκάλια ἐς τοὺς Ἕλληνας καὶ δὴ καὶ γράμματα.")]
        [TestCase("𐐔 and 𐐼 are non-BMP letters with cases.")]
        public void GetHashCodeTest(string s)
        {
            StringSegment segment = s;
            int hashCode = segment.GetHashCode();
            Assert.AreEqual(hashCode, segment.GetHashCode(StringComparison.Ordinal));
            Assert.AreEqual(hashCode, StringSegmentComparer.Ordinal.GetHashCode(s));
            Assert.AreEqual(hashCode, StringSegmentComparer.Ordinal.GetHashCode(segment));
            Assert.AreEqual(hashCode, StringSegmentComparer.Ordinal.GetHashCode((1 + s).AsSegment(1)));
            Assert.AreEqual(hashCode, StringSegmentComparer.Ordinal.GetHashCode((11 + s).AsSegment(2)));
            Assert.AreEqual(hashCode, StringSegmentComparer.Ordinal.GetHashCode(new StringSegmentInternal(s)));
            Assert.AreEqual(hashCode, StringSegmentComparer.Ordinal.GetHashCode(new StringSegmentInternal(1 + s, 1, s.Length)));
            Assert.AreEqual(hashCode, StringSegmentComparer.Ordinal.GetHashCode(new StringSegmentInternal(11 + s, 2, s.Length)));
#if NETCOREAPP2_1_OR_GREATER
            Assert.AreEqual(hashCode, StringSegmentComparer.Ordinal.GetHashCode(s.AsSpan()));
#endif

            hashCode = segment.GetHashCode(StringComparison.OrdinalIgnoreCase);
            Assert.AreEqual(hashCode, StringSegmentComparer.OrdinalIgnoreCase.GetHashCode(s));
            Assert.AreEqual(hashCode, StringSegmentComparer.OrdinalIgnoreCase.GetHashCode(s.ToUpperInvariant()));
            Assert.AreEqual(hashCode, StringSegmentComparer.OrdinalIgnoreCase.GetHashCode(s.ToLowerInvariant()));
            Assert.AreEqual(hashCode, StringSegmentComparer.OrdinalIgnoreCase.GetHashCode(segment));
            Assert.AreEqual(hashCode, StringSegmentComparer.OrdinalIgnoreCase.GetHashCode((1 + s).AsSegment(1)));
            Assert.AreEqual(hashCode, StringSegmentComparer.OrdinalIgnoreCase.GetHashCode((11 + s).AsSegment(2)));
            Assert.AreEqual(hashCode, StringSegmentComparer.OrdinalIgnoreCase.GetHashCode(new StringSegmentInternal(s)));
            Assert.AreEqual(hashCode, StringSegmentComparer.OrdinalIgnoreCase.GetHashCode(new StringSegmentInternal(1 + s, 1, s.Length)));
            Assert.AreEqual(hashCode, StringSegmentComparer.OrdinalIgnoreCase.GetHashCode(new StringSegmentInternal(11 + s, 2, s.Length)));
#if NETCOREAPP2_1_OR_GREATER
            Assert.AreEqual(hashCode, StringSegmentComparer.OrdinalIgnoreCase.GetHashCode(s.AsSpan()));
#endif

            hashCode = segment.GetHashCode(StringComparison.InvariantCulture);
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCulture.GetHashCode(s));
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCulture.GetHashCode(segment));
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCulture.GetHashCode((1 + s).AsSegment(1)));
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCulture.GetHashCode((11 + s).AsSegment(2)));
#if NETCOREAPP2_1_OR_GREATER
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCulture.GetHashCode(s.AsSpan()));
#endif

            hashCode = segment.GetHashCode(StringComparison.InvariantCultureIgnoreCase);
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCultureIgnoreCase.GetHashCode(s));
#if NET5_0_OR_GREATER || !WINDOWS // NLS fails with case conversions in the non-BMP area, whereas ICU is alright
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCultureIgnoreCase.GetHashCode(s.ToUpperInvariant()));
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCultureIgnoreCase.GetHashCode(s.ToLowerInvariant())); 
#endif
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCultureIgnoreCase.GetHashCode(segment));
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCultureIgnoreCase.GetHashCode((1 + s).AsSegment(1)));
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCultureIgnoreCase.GetHashCode((11 + s).AsSegment(2)));
#if NETCOREAPP2_1_OR_GREATER
            Assert.AreEqual(hashCode, StringSegmentComparer.InvariantCultureIgnoreCase.GetHashCode(s.AsSpan()));
#endif

            hashCode = segment.GetHashCode(StringComparison.CurrentCulture);
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCulture.GetHashCode(s));
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCulture.GetHashCode(segment));
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCulture.GetHashCode((1 + s).AsSegment(1)));
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCulture.GetHashCode((11 + s).AsSegment(2)));
#if NETCOREAPP2_1_OR_GREATER
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCulture.GetHashCode(s.AsSpan()));
#endif

            hashCode = segment.GetHashCode(StringComparison.CurrentCultureIgnoreCase);
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCultureIgnoreCase.GetHashCode(s));
#if NET5_0_OR_GREATER || !WINDOWS // NLS fails with case conversions in the non-BMP area, whereas ICU is alright
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCultureIgnoreCase.GetHashCode(s.ToUpperInvariant()));
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCultureIgnoreCase.GetHashCode(s.ToLowerInvariant())); 
#endif
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCultureIgnoreCase.GetHashCode(segment));
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCultureIgnoreCase.GetHashCode((1 + s).AsSegment(1)));
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCultureIgnoreCase.GetHashCode((11 + s).AsSegment(2)));
#if NETCOREAPP2_1_OR_GREATER
            Assert.AreEqual(hashCode, StringSegmentComparer.CurrentCultureIgnoreCase.GetHashCode(s.AsSpan()));
#endif

            // Quality test: the last char affects the low 16 bits of the result. It's important when AND hashing strategy is used.
            // NOTE: the original non-randomized string hash is weak in this regard for even lengths on little endian, and odd lengths big endian CPUs.
            Assert.AreNotEqual($"{s}1".AsSegment().GetHashCode() & 0xFFFF, $"{s}2".AsSegment().GetHashCode() & 0xFFFF);
            Assert.AreNotEqual($"{s}1".AsSegment().GetHashCodeOrdinalIgnoreCase() & 0xFFFF, $"{s}2".AsSegment().GetHashCodeOrdinalIgnoreCase() & 0xFFFF);
        }

        [TestCase("", -68650148)]
        [TestCase("A", -729295695)]
        [TestCase("Ab", 1188239941)]
        [TestCase("Abc", -1658899514)]
        [TestCase("Abc1", -1408498736)]
        [TestCase("Abc12", 64571008)]
        [TestCase("Some longer test text that contains non-Ascii characters. 🙂 :)", -1458084373)]
        public void GetHashCodeNonRandomizedTest(string s, int expectedHash)
        {
            StringSegment segment = s;
            int hashCode = StringSegmentComparer.OrdinalNonRandomized.GetHashCode(s);
            Assert.AreEqual(expectedHash, hashCode);
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalNonRandomized.GetHashCode(segment));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalNonRandomized.GetHashCode((1 + s).AsSegment(1)));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalNonRandomized.GetHashCode((11 + s).AsSegment(2)));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalNonRandomized.GetHashCode(new StringSegmentInternal(s)));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalNonRandomized.GetHashCode(new StringSegmentInternal(1 + s, 1, s.Length)));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalNonRandomized.GetHashCode(new StringSegmentInternal(11 + s, 2, s.Length)));
#if NETCOREAPP2_1_OR_GREATER
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalNonRandomized.GetHashCode(s.AsSpan()));
#endif

            // Quality test: the last char affects the low 16 bits of the result. It's important when AND hashing strategy is used.
            // NOTE: the original non-randomized string hash is weak in this regard for even lengths on little endian, and odd lengths on big endian CPUs.
            Assert.AreNotEqual(StringSegmentComparer.OrdinalNonRandomized.GetHashCode(s + 1) & 0xFFFF, StringSegmentComparer.OrdinalNonRandomized.GetHashCode(s + 2) & 0xFFFF);
        }

        [TestCase("", -68650148)]
        [TestCase("A", 1758161745)]
        [TestCase("Ab", 1907798245)]
        [TestCase("Abc", 108999590)]
        [TestCase("Abc1", -1408498768)]
        [TestCase("Abc12", 1832470112)]
        [TestCase("Some longer test text that contains non-Ascii characters. 🙂 :)", -26944523)]
        [TestCase("Árvíztűrő tükörfúrógép", 1291818438)]
#if NET5_0_OR_GREATER || !WINDOWS
        [TestCase("Φοίνικες σὺν Κάδμῳ ἀπικόμενοι ἐσήγαγον διδασκάλια ἐς τοὺς Ἕλληνας καὶ δὴ καὶ γράμματα.", 488577962)] // ICU considers σ, ς and Σ equal
#else
        [TestCase("Φοίνικες σὺν Κάδμῳ ἀπικόμενοι ἐσήγαγον διδασκάλια ἐς τοὺς Ἕλληνας καὶ δὴ καὶ γράμματα.", 179922108)] // NLS considers ς different from σ and Σ
#endif
        [TestCase("𐐔 and 𐐼 are non-BMP letters with cases.", -658488692)]
        public void GetHashCodeNonRandomizedIgnoreCaseTest(string s, int expectedHash)
        {
            StringSegment segment = s;
            int hashCode = StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(s);
            Assert.AreEqual(expectedHash, hashCode);
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(s.ToUpperInvariant()));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(s.ToLowerInvariant()));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(segment));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode((1 + s).AsSegment(1)));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode((11 + s).AsSegment(2)));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(new StringSegmentInternal(s)));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(new StringSegmentInternal(1 + s, 1, s.Length)));
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(new StringSegmentInternal(11 + s, 2, s.Length)));
#if NETCOREAPP2_1_OR_GREATER
            Assert.AreEqual(expectedHash, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(s.AsSpan()));
#endif

            // Quality test: the last char affects the low 16 bits of the result. It's important when AND hashing strategy is used.
            // NOTE: the original non-randomized string hash is weak in this regard for even lengths on little endian, and odd lengths on big endian CPUs.
            Assert.AreNotEqual(StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(s + 1) & 0xFFFF, StringSegmentComparer.OrdinalIgnoreCaseNonRandomized.GetHashCode(s + 2) & 0xFFFF);
        }

        [TestCase(null, null)]
        [TestCase(null, "")]
        [TestCase("", null)]
        [TestCase("alpha", "alpha")]
        [TestCase("alpha", "beta")]
        [TestCase("beta", "alpha")]
        [TestCase("alpha", "alphabet")]
        [TestCase("alphabet", "alpha")]
        public void ComparisonsTest(string a, string b)
        {
            AssertAreEqual(a == b, a.AsSegment() == b.AsSegment());

            foreach (StringComparison comparison in Enum<StringComparison>.GetValues())
            {
                AssertAreEqual(String.Equals(a, b, comparison), StringSegment.Equals(a, b, comparison));
                Assert.AreEqual(Math.Sign(String.Compare(a, b, comparison)), Math.Sign(StringSegment.Compare(a, b, comparison)));
            }

            AssertAreEqual(StringComparer.Ordinal.Equals(a, b), StringSegmentComparer.Ordinal.Equals(a, b));
            AssertAreEqual(StringComparer.Ordinal.Equals(a, b), StringSegmentComparer.Ordinal.Equals((object)a, b));
            AssertAreEqual(StringComparer.Ordinal.Equals(a, b), StringSegmentComparer.Ordinal.Equals((object)a, (StringSegment)b));
            AssertAreEqual(StringComparer.Ordinal.Equals(a, b), StringSegmentComparer.OrdinalRandomized.Equals(a, b));
            AssertAreEqual(StringComparer.Ordinal.Equals(a, b), StringSegmentComparer.OrdinalRandomized.Equals((object)a, b));
            AssertAreEqual(StringComparer.Ordinal.Equals(a, b), StringSegmentComparer.OrdinalRandomized.Equals((object)a, (StringSegment)b));
            AssertAreEqual(StringComparer.Ordinal.Equals(a, b), StringSegmentComparer.OrdinalNonRandomized.Equals(a, b));
            AssertAreEqual(StringComparer.Ordinal.Equals(a, b), StringSegmentComparer.OrdinalNonRandomized.Equals((object)a, b));
            AssertAreEqual(StringComparer.Ordinal.Equals(a, b), StringSegmentComparer.OrdinalNonRandomized.Equals((object)a, (StringSegment)b));
            Assert.AreEqual(Math.Sign(StringComparer.Ordinal.Compare(a, b)), Math.Sign(StringSegmentComparer.Ordinal.Compare(a, b)));
            Assert.AreEqual(Math.Sign(StringComparer.Ordinal.Compare(a, b)), Math.Sign(StringSegmentComparer.Ordinal.Compare((object)a, b)));
            Assert.AreEqual(Math.Sign(StringComparer.Ordinal.Compare(a, b)), Math.Sign(StringSegmentComparer.Ordinal.Compare((object)a, (StringSegment)b)));
            AssertAreEqual(StringComparer.OrdinalIgnoreCase.Equals(a, b), StringSegmentComparer.OrdinalIgnoreCase.Equals(a, b));
            Assert.AreEqual(Math.Sign(StringComparer.OrdinalIgnoreCase.Compare(a, b)), Math.Sign(StringSegmentComparer.OrdinalIgnoreCase.Compare(a, b)));
            AssertAreEqual(StringComparer.CurrentCulture.Equals(a, b), StringSegmentComparer.CurrentCulture.Equals(a, b));
            Assert.AreEqual(Math.Sign(StringComparer.CurrentCulture.Compare(a, b)), Math.Sign(StringSegmentComparer.CurrentCulture.Compare(a, b)));
            AssertAreEqual(StringComparer.CurrentCultureIgnoreCase.Equals(a, b), StringSegmentComparer.CurrentCultureIgnoreCase.Equals(a, b));
            Assert.AreEqual(Math.Sign(StringComparer.CurrentCultureIgnoreCase.Compare(a, b)), Math.Sign(StringSegmentComparer.CurrentCultureIgnoreCase.Compare(a, b)));
        }

        [TestCase("Alpha")]
        [TestCase("Árvíztűrő tükörfúrógép")]
        [TestCase("Φοίνικες σὺν Κάδμῳ ἀπικόμενοι ἐσήγαγον διδασκάλια ἐς τοὺς Ἕλληνας καὶ δὴ καὶ γράμματα.")]
        [TestCase("Σσς, Ssſ, KkK, 🙂, 𐐔𐐼")]
        public void OrdinalIgnoreCaseComparisonsTest(string s)
        {
            Console.WriteLine(s);
            var sc = StringComparer.OrdinalIgnoreCase;
            var ssc = StringSegmentComparer.OrdinalIgnoreCase;
            int scHash = sc.GetHashCode(s);
            int sscHash = ssc.GetHashCode(s);
            string lower = s.ToLowerInvariant();
            string upper = s.ToUpperInvariant();
            bool lowerEquals = sc.Equals(s, lower);
            bool upperEquals = sc.Equals(s, upper);
            AssertAreEqual(lowerEquals, ssc.Equals(s, lower));
            AssertAreEqual(upperEquals, ssc.Equals(s, upper));
            AssertAreEqual(lowerEquals, ssc.Equals(s.AsSegment(), lower));
            AssertAreEqual(upperEquals, ssc.Equals(s.AsSegment(), upper));
            AssertAreEqual(lowerEquals, ssc.Equals(s.AsSegment(), lower.AsSegment()));
            AssertAreEqual(upperEquals, ssc.Equals(s.AsSegment(), upper.AsSegment()));
            AssertAreEqual(lowerEquals, ssc.Equals(new StringSegmentInternal(s), lower));
            AssertAreEqual(upperEquals, ssc.Equals(new StringSegmentInternal(s), upper));
            if (scHash == sc.GetHashCode(lower))
                Assert.AreEqual(sscHash, ssc.GetHashCode(lower), "Original and ToLower hash codes should equal");
            if (scHash == sc.GetHashCode(upper))
                Assert.AreEqual(sscHash, ssc.GetHashCode(upper), "Original and ToUpper hash codes should equal");
        }

        [TestCase("k", "K")]
        [TestCase("k", "K")]
        [TestCase("K", "K")]
        [TestCase("S", "s")]
        [TestCase("S", "ſ")]
        [TestCase("s", "ſ")]
        [TestCase("Σ", "σ")]
        [TestCase("Σ", "ς")]
        [TestCase("σ", "ς")]
        [TestCase("𐐔", "𐐼")]
        public void GetHashCodeEqualsIgnoreCaseConsistencyTest(string s1, string s2)
        {
            foreach (StringComparison comparison in Enum<StringComparison>.GetValues())
            {
                bool equals = String.Equals(s1, s2, comparison);
                AssertAreEqual(equals, StringSegment.Equals(s1, s2, comparison));
                AssertAreEqual(equals, String.Compare(s1, s2, comparison) == 0);
                AssertAreEqual(equals, StringSegment.Compare(s1, s2, comparison) == 0);

                // hash codes must be equal for equal pairs
                if (equals)
                {
#if NETCOREAPP2_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
                    Assert.AreEqual(s1.GetHashCode(comparison), s2.GetHashCode(comparison));
#endif
                    Assert.AreEqual(s1.AsSegment().GetHashCode(comparison), s2.AsSegment().GetHashCode(comparison));
                }
            }
        }

        [TestCase(-1, null, "")]
        [TestCase(0, "", "")]
        [TestCase(0, "x", "")]
        [TestCase(0, " ", " ")]
        [TestCase(1, " ,, ", ",")]
        [TestCase(2, " ,, ", ", ")]
        [TestCase(1, " ,., ", ",")]
        [TestCase(3, " ,., ", ", ")]
        [TestCase(-1, " ,.", ", ")]
        public void IndexOf(int expectedResult, string s, string toSearch)
        {
            Assert.AreEqual(expectedResult, s.AsSegment().IndexOf(toSearch));
            AssertAreEqual(expectedResult >= 0, s.AsSegment().Contains(toSearch));
            Assert.AreEqual(expectedResult, s.AsSegment().IndexOf(toSearch.AsSegment()));
            AssertAreEqual(expectedResult >= 0, s.AsSegment().Contains(toSearch.AsSegment()));
            Assert.AreEqual(expectedResult, s.AsSegment().IndexOf(toSearch, 0, s?.Length ?? 0));
            Assert.AreEqual(expectedResult, s.AsSegment().IndexOf(toSearch.AsSegment(), 0, s?.Length ?? 0));
            Assert.AreEqual(expectedResult, s.AsSegment().IndexOf((" " + toSearch).AsSegment(1), 0, s?.Length ?? 0));
            if (s != null)
            {
                Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).IndexOf(toSearch));
                Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).IndexOf(toSearch.AsSegment()));
                Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).IndexOf((" " + toSearch).AsSegment(1)));
            }

            if (toSearch.Length == 1)
            {
                Assert.AreEqual(expectedResult, s.AsSegment().IndexOf(toSearch[0]));
                AssertAreEqual(expectedResult >= 0, s.AsSegment().Contains(toSearch[0]));
                Assert.AreEqual(expectedResult, s.AsSegment().IndexOf(toSearch[0], 0));
                Assert.AreEqual(expectedResult, s.AsSegment().IndexOf(toSearch[0], 0, s?.Length ?? 0));
            }

#if NETCOREAPP2_1_OR_GREATER
            Assert.AreEqual(expectedResult, s.AsSegment().IndexOf(toSearch.AsSpan(), 0, s?.Length ?? 0));
            if (s != null)
                Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).IndexOf(toSearch.AsSpan(), 0, s?.Length ?? 0));
#endif
            if (s == null)
                return;

            Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).IndexOf(toSearch));
            foreach (StringComparison stringComparison in Enum<StringComparison>.GetValues())
            {
                Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).IndexOf(toSearch, 0, s.Length, stringComparison));
                Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).IndexOf(toSearch.AsSegment(), 0, s.Length, stringComparison));
                Assert.AreEqual(expectedResult, (" " + s + " ").AsSegment(1, s.Length).IndexOf(toSearch, 0, s.Length, stringComparison));
                Assert.AreEqual(expectedResult, (" " + s + " ").AsSegment(1, s.Length).IndexOf(toSearch.AsSegment(), 0, s.Length, stringComparison));
                AssertAreEqual(expectedResult >= 0, (" " + s + " ").AsSegment(1, s.Length).Contains(toSearch, stringComparison));
                AssertAreEqual(expectedResult >= 0, (" " + s + " ").AsSegment(1, s.Length).Contains(toSearch.AsSegment(), stringComparison));

                if (toSearch.Length == 1)
                {
                    Assert.AreEqual(expectedResult, (" " + s + " ").AsSegment(1, s.Length).IndexOf(toSearch[0], stringComparison));
                    AssertAreEqual(expectedResult >= 0, (" " + s + " ").AsSegment(1, s.Length).Contains(toSearch[0], stringComparison));
                    Assert.AreEqual(expectedResult, (" " + s + " ").AsSegment(1, s.Length).IndexOf(toSearch[0], 0, stringComparison));
                    Assert.AreEqual(expectedResult, (" " + s + " ").AsSegment(1, s.Length).IndexOf(toSearch[0], 0, s.Length, stringComparison));
                }
            }
        }

        [TestCase(0, " ", " ")]
        [TestCase(2, " ,, ", ",")]
        [TestCase(2, " ,, ", ", ")]
        [TestCase(3, " ,., ", ",")]
        [TestCase(3, " ,., ", ", ")]
        [TestCase(-1, " ,.", ", ")]
        public void LastIndexOf(int expectedResult, string s, string toSearch)
        {
            Assert.AreEqual(expectedResult, s.AsSegment().LastIndexOf(toSearch));
            Assert.AreEqual(expectedResult, s.AsSegment().LastIndexOf(toSearch.AsSegment()));
            Assert.AreEqual(expectedResult, s.AsSegment().LastIndexOf(toSearch, 0, s.Length));
            Assert.AreEqual(expectedResult, s.AsSegment().LastIndexOf(toSearch.AsSegment(), 0, s.Length));
            Assert.AreEqual(expectedResult, s.AsSegment().LastIndexOf((" " + toSearch).AsSegment(1), 0, s.Length));
            Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).LastIndexOf(toSearch));
            Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).LastIndexOf(toSearch.AsSegment()));
            Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).LastIndexOf((" " + toSearch).AsSegment(1)));
#if NETCOREAPP2_1_OR_GREATER
            Assert.AreEqual(expectedResult, s.AsSegment().LastIndexOf(toSearch.AsSpan(), 0, s?.Length ?? 0));
            Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).LastIndexOf(toSearch.AsSpan(), 0, s?.Length ?? 0));
#endif
            if (toSearch.Length == 1)
            {
                Assert.AreEqual(expectedResult, s.AsSegment().LastIndexOf(toSearch[0]));
                Assert.AreEqual(expectedResult, s.AsSegment().LastIndexOf(toSearch[0], 0));
                Assert.AreEqual(expectedResult, s.AsSegment().LastIndexOf(toSearch[0], 0, s.Length));
            }

            foreach (StringComparison stringComparison in Enum<StringComparison>.GetValues())
            {
                Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).LastIndexOf(toSearch, 0, s.Length, stringComparison));
                Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).LastIndexOf(toSearch.AsSegment(), 0, s.Length, stringComparison));
                Assert.AreEqual(expectedResult, (" " + s).AsSegment(1).LastIndexOf(toSearch.AsSegment(), 0, stringComparison));
                Assert.AreEqual(expectedResult, (" " + s + " ").AsSegment(1, s.Length).LastIndexOf(toSearch, 0, s.Length, stringComparison));
                Assert.AreEqual(expectedResult, (" " + s + " ").AsSegment(1, s.Length).LastIndexOf(toSearch.AsSegment(), 0, s.Length, stringComparison));

                if (toSearch.Length == 1)
                {
                    Assert.AreEqual(expectedResult, (" " + s + " ").AsSegment(1, s.Length).LastIndexOf(toSearch[0], stringComparison));
                    Assert.AreEqual(expectedResult, (" " + s + " ").AsSegment(1, s.Length).LastIndexOf(toSearch[0], 0, stringComparison));
                    Assert.AreEqual(expectedResult, (" " + s + " ").AsSegment(1, s.Length).LastIndexOf(toSearch[0], 0, s.Length, stringComparison));
                }
            }
        }

        [TestCase(true, " ", "")]
        [TestCase(true, " ", " ")]
        [TestCase(false, "", " ")]
        [TestCase(false, " ,, ", ",")]
        [TestCase(false, ",, ", ", ")]
        [TestCase(true, " ,, ", " ,")]
        public void StartsWith(bool expectedResult, string s, string value)
        {
            foreach (StringComparison stringComparison in Enum<StringComparison>.GetValues())
            {
                AssertAreEqual(expectedResult, s.AsSegment().StartsWith(value, stringComparison));
#if NETCOREAPP2_1_OR_GREATER
                AssertAreEqual(expectedResult, s.AsSegment().StartsWith(value.AsSpan(), stringComparison));
#endif
            }

            if (value.Length == 1)
                AssertAreEqual(expectedResult, s.AsSegment().StartsWith(value[0]));
        }

        [TestCase(true, " ", "")]
        [TestCase(true, " ", " ")]
        [TestCase(false, "", " ")]
        [TestCase(false, " ,, ", ",")]
        [TestCase(true, ",, ", ", ")]
        [TestCase(false, " ,, ", " ,")]
        public void EndsWith(bool expectedResult, string s, string value)
        {
            foreach (StringComparison stringComparison in Enum<StringComparison>.GetValues())
            {
                AssertAreEqual(expectedResult, s.AsSegment().EndsWith(value.AsSegment(), stringComparison));
#if NETCOREAPP2_1_OR_GREATER
                AssertAreEqual(expectedResult, s.AsSegment().EndsWith(value.AsSpan(), stringComparison));
#endif
            }

            if (value.Length == 1)
                AssertAreEqual(expectedResult, s.AsSegment().EndsWith(value[0]));
        }

        [TestCase("", "x")]
        [TestCase("x", "")]
        [TestCase("alpha", ",")]
        [TestCase("alpha,  beta", null)]
        [TestCase("alpha,  beta", "")]
        [TestCase("alpha,  beta", " ")]
        [TestCase("alpha,  beta", ",")]
        [TestCase("alpha,  beta", ", ")]
        [TestCase("alpha,  beta", "  ")]
        [TestCase("alpha,", ",")]
        [TestCase(",alpha", ",")]
        [TestCase(",alpha,", ",")]
        [TestCase(",,alpha", ",")]
        [TestCase("  ,,  ", null)]
        [TestCase("  ,,  ", "")]
        [TestCase("  ,,  ", " ")]
        [TestCase("  ,,  ", "  ")]
        [TestCase("  ,,  ", ",")]
        [TestCase("  ,,  ", ",,")]
        [TestCase("  ,,  ", "x")]

        public void SplitTest(string s, string separator)
        {
            static string[] SystemSplit(string s, string[] separators, StringSegmentSplitOptions options)
            {
#if NET7_0_OR_GREATER // TrimEntries exists since .NET 5 but it worked incorrectly before .NET 7: https://github.com/dotnet/runtime/issues/73194
                return s.Split(separators, (StringSplitOptions)options);
#else
                var sso = (StringSplitOptions)options;
                sso &= (StringSplitOptions)~StringSegmentSplitOptions.TrimEntries;
                string[] result = s.Split(separators, sso);
                if (options.IsTrim)
                    result = result.Select(s => s.Trim()).Where(s => !options.IsRemoveEmpty || s.Length != 0).ToArray();
                return result;
#endif
            }

            var optionsArray = new[]
            {
                StringSegmentSplitOptions.None,
                StringSegmentSplitOptions.RemoveEmptyEntries,
                StringSegmentSplitOptions.TrimEntries,
                StringSegmentSplitOptions.TrimEntries | StringSegmentSplitOptions.RemoveEmptyEntries
            };

            foreach (StringSegmentSplitOptions options in optionsArray)
            {
                // as string
                string[] strings = SystemSplit(s, new[] { separator }, options);
                string expected = strings.Join("|");

                IList<StringSegment> segments = s.AsSegment().Split(separator, options);
                string actual = segments.Join("|");

                Console.WriteLine($@"""{s}"" vs ""{separator ?? "null"}"" ({options}) => ""{actual}""");
                Assert.AreEqual(expected, actual);

                // as StringSegment
                segments = s.AsSegment().Split(separator.AsSegment(), options);
                actual = segments.Join("|");
                Assert.AreEqual(expected, actual);

#if NETCOREAPP2_1_OR_GREATER
                // as span
                segments = s.AsSegment().Split(separator.AsSpan(), options);
                actual = segments.Join("|");
                Assert.AreEqual(expected, actual);
#endif

                // as string array with multiple values
                strings = SystemSplit(s, new[] { separator, null }, options);
                expected = strings.Join("|");

                segments = s.AsSegment().Split(new[] { separator, null }, options);
                actual = segments.Join("|");
                Assert.AreEqual(expected, actual);

                // as StringSegment array with multiple values
                segments = s.AsSegment().Split(new StringSegment[] { separator, null }, options);
                actual = segments.Join("|");
                Assert.AreEqual(expected, actual);

                // no separator (splitting by whitespaces)
                strings = SystemSplit(s, default, options);
                expected = strings.Join("|");

                segments = s.AsSegment().Split(options);
                actual = segments.Join("|");

                Console.WriteLine($@"""{s}"" no separator ({options}) => ""{actual}""");
                Assert.AreEqual(expected, actual);

                if (separator?.Length == 1)
                {
                    // as char
                    strings = SystemSplit(s, new[] { separator[0].ToString() }, options);
                    expected = strings.Join("|");

                    segments = s.AsSegment().Split(separator[0], options);
                    actual = segments.Join("|");

                    Console.WriteLine($@"""{s}"" vs '{separator[0]}' (remove empty: {options}) => ""{actual}""");
                    Assert.AreEqual(expected, actual);

                    // as char array
                    strings = SystemSplit(s, new[] { separator[0].ToString(), '\0'.ToString() }, options);
                    expected = strings.Join("|");

                    segments = s.AsSegment().Split(new[] { separator[0], '\0' }, options);
                    actual = segments.Join("|");

                    Assert.AreEqual(expected, actual);
                }
            }
        }

        [TestCase("", "x")]
        [TestCase("x", "")]
        [TestCase("alpha", ",")]
        [TestCase("alpha,  beta", null)]
        [TestCase("alpha,  beta", "")]
        [TestCase("alpha,  beta", " ")]
        [TestCase("alpha,  beta", ",")]
        [TestCase("alpha,  beta", ", ")]
        [TestCase("alpha,  beta", "  ")]
        [TestCase("alpha,", ",")]
        [TestCase(",alpha", ",")]
        [TestCase(",alpha,", ",")]
        [TestCase(",,alpha", ",")]
        [TestCase("  ,,  ", null)]
        [TestCase("  ,,  ", "")]
        [TestCase("  ,,  ", " ")]
        [TestCase("  ,,  ", "  ")]
        [TestCase("  ,,  ", ",")]
        [TestCase("  ,,  ", ",,")]
        [TestCase("  ,,  ", "x")]
        public void SplitTestWithLength(string s, string separator)
        {
            static string[] SystemSplit(string s, string[] separators, int count, StringSegmentSplitOptions options)
            {
                // TrimEntries exists since .NET 5 but it worked incorrectly before .NET 7: https://github.com/dotnet/runtime/issues/73194
                // And in .NET 7 String.Split with no separators (splitting by whitespace) was still wrong
#if NET8_0_OR_GREATER 
                return s.Split(separators, count, (StringSplitOptions)options);
#else
                var sso = (StringSplitOptions)options;
                sso &= (StringSplitOptions)~StringSegmentSplitOptions.TrimEntries;
                string[] result = s.Split(separators, count, sso);
                if (options.IsTrim && count > 0 && result.Length > 0)
                    result = count == 1
                        ? result[0].Trim() is { } trimmed && options.IsRemoveEmpty && trimmed.Length == 0
                            ? Reflector.EmptyArray<string>()
                            : new[] { result[0].Trim() }
                        : result.Select(s => s.Trim()).Where(s => !options.IsRemoveEmpty || s.Length != 0).ToArray();

                return result;
#endif
            }

            for (int count = 0; count < 4; count++)
            {
                var optionsArray = new[]
                {
                    StringSegmentSplitOptions.None,
                    StringSegmentSplitOptions.RemoveEmptyEntries,
                    StringSegmentSplitOptions.TrimEntries,
                    StringSegmentSplitOptions.TrimEntries | StringSegmentSplitOptions.RemoveEmptyEntries
                };

                foreach (StringSegmentSplitOptions options in optionsArray)
                {
                    // as string
                    string[] strings = SystemSplit(s, new[] { separator }, count, options);
                    string expected = strings.Join("|");

                    IList<StringSegment> segments = s.AsSegment().Split(separator, count, options);
                    string actual = segments.Join("|");

                    Console.WriteLine($@"""{s}"" vs ""{separator ?? "null"}"" (count: {count}; options: {options}) => ""{actual}""");
                    Assert.AreEqual(expected, actual);

                    // as StringSegment
                    segments = s.AsSegment().Split(separator.AsSegment(), count, options);
                    actual = segments.Join("|");
                    Assert.AreEqual(expected, actual);

                    // as string array with multiple values
                    strings = SystemSplit(s, new[] { separator, null }, count, options);
                    expected = strings.Join("|");

                    segments = s.AsSegment().Split(new[] { separator, null }, count, options);
                    actual = segments.Join("|");

                    Assert.AreEqual(expected, actual);

                    // as StringSegment array with multiple values
                    segments = s.AsSegment().Split(new StringSegment[] { separator, null }, count, options);
                    actual = segments.Join("|");
                    Assert.AreEqual(expected, actual);

                    // no separator (splitting by whitespaces)
                    strings = SystemSplit(s, default, count, options);
                    expected = strings.Join("|");

                    segments = s.AsSegment().Split(count, options);
                    actual = segments.Join("|");

                    Console.WriteLine($@"""{s}"" no separator (count: {count}; options: {options}) => ""{actual}""");
                    Assert.AreEqual(expected, actual);

                    if (separator?.Length == 1)
                    {
                        // as char
                        strings = SystemSplit(s, new[] { separator[0].ToString() }, count, options);
                        expected = strings.Join("|");

                        segments = s.AsSegment().Split(separator[0], count, options);
                        actual = segments.Join("|");
                        Console.WriteLine($@"""{s}"" vs '{separator[0]}' (count: {count}; options: {options}) => ""{actual}""");
                        Assert.AreEqual(expected, actual);

                        // as char array
                        strings = SystemSplit(s, new[] { separator[0].ToString(), '\0'.ToString() }, count, (StringSplitOptions)options);
                        expected = strings.Join("|");

                        segments = s.AsSegment().Split(new[] { separator[0], '\0' }, count, options);
                        actual = segments.Join("|");

                        Assert.AreEqual(expected, actual);
                    }
                }
            }
        }

        [TestCase("alpha")]
        public void SubstringTest(string s)
        {
            Assert.AreEqual(s.Substring(1), s.AsSegment().Substring(1).ToString());
            Assert.AreEqual(s.Substring(1).Substring(1), s.AsSegment().Substring(1).Substring(1).ToString());
            AssertAreEqual(s.Substring(1, s.Length - 2), s.AsSegment().Substring(1, s.Length - 2));
        }

        [TestCase(null, null)]
        [TestCase("", null)]
        [TestCase(null, "")]
        [TestCase("", "")]
        [TestCase(" ", null)]
        [TestCase(" x ", null)]
        [TestCase(" x ", "")]
        [TestCase(" x ", " ")]
        [TestCase("abcab", "ab")]
        public void TrimTest(string s, string trimChars)
        {
            char[] chars = trimChars?.ToCharArray();
            StringSegment segment = s;

            // no reference case
            if (s == null)
            {
                AssertAreEqual(segment, segment.Trim(chars));
#if NETCOREAPP2_1_OR_GREATER
                AssertAreEqual(segment, segment.Trim(chars.AsSpan()));
#endif
                return;
            }

            string expected = s.Trim(chars);
            AssertAreEqual(expected, segment.Trim(chars));
            if (chars?.Length == 1)
                AssertAreEqual(expected, segment.Trim(chars[0]));
#if NETCOREAPP2_1_OR_GREATER
            AssertAreEqual(expected, segment.Trim(chars.AsSpan()));
#endif
        }

#if NETFRAMEWORK
        [Test]
        [SecuritySafeCritical]
        public void StringSegmentTest_PartiallyTrusted()
        {
            // These permissions are just for a possible attached VisualStudio when the test fails. The code does not require any special permissions.
            var domain = CreateSandboxDomain(
                new ReflectionPermission(ReflectionPermissionFlag.MemberAccess),
                new SecurityPermission(SecurityPermissionFlag.UnmanagedCode),
                new FileIOPermission(PermissionState.Unrestricted));
            var handle = Activator.CreateInstance(domain, Assembly.GetExecutingAssembly().FullName, typeof(Sandbox).FullName!);
            var sandbox = (Sandbox)handle.Unwrap();
            try
            {
                sandbox.DoTest();
            }
            catch (SecurityException e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
#endif

#if NET9_0_OR_GREATER
        [Test]
        public void AlternateComparerTest()
        {
            var dictDefault = new Dictionary<string, string>(StringComparer.Ordinal);
            dictDefault[""] = "Empty";
            dictDefault["1"] = "One";

            var dictCustom = new Dictionary<string, string>(dictDefault, StringSegmentComparer.Ordinal);

            Dictionary<string, string>.AlternateLookup<ReadOnlySpan<char>> dictDefaultSpan = dictDefault.GetAlternateLookup<ReadOnlySpan<char>>();
            Dictionary<string, string>.AlternateLookup<ReadOnlySpan<char>> dictCustomSpan = dictCustom.GetAlternateLookup<ReadOnlySpan<char>>();

            // Span: empty string and null are considered equal
            Assert.AreEqual("Empty", dictDefaultSpan[""]);
            Assert.AreEqual("Empty", dictDefaultSpan[default]);
            Assert.AreEqual("Empty", dictCustomSpan[""]);
            Assert.AreEqual("Empty", dictCustomSpan[default]);

            // StringSegment: they can be considered different because there are exposed publicly in different ways
            var dictCustomSegment = dictCustom.GetAlternateLookup<StringSegment>();
            Assert.AreEqual("Empty", dictCustomSegment[StringSegment.Empty]);
            Assert.IsFalse(dictCustomSegment.ContainsKey(StringSegment.Null));

            // HashSet: allows null
            var set = new HashSet<string>(StringSegmentComparer.Ordinal);
            var setAsSegment = set.GetAlternateLookup<StringSegment>();
            Assert.IsTrue(setAsSegment.Add(StringSegment.Null));
            Assert.IsTrue(setAsSegment.Add(StringSegment.Empty));
            Assert.AreEqual(2, set.Count);
            Assert.IsTrue(setAsSegment.Contains(StringSegment.Null));
            Assert.IsTrue(setAsSegment.Contains(StringSegment.Empty));
            Assert.IsTrue(set.Contains(null));
            Assert.IsTrue(set.Contains(""));
        }
#endif

        #endregion
    }
}