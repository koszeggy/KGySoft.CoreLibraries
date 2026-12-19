#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: StringSegmentComparer.cs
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
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
#if NET35 || NET40 || NET45 || NETSTANDARD2_1 || NETCOREAPP2_1 || NETCOREAPP3_0
using System.Runtime.Serialization;
#endif
using System.Security;
#if NETCOREAPP3_0_OR_GREATER
using System.Text;
#endif

using KGySoft.Collections;

#endregion

#region Suppressions

#if !NET9_0_OR_GREATER
#pragma warning disable CS1574, CS1580 // the documentation contains types that are not available in every target
#endif

#endregion

namespace KGySoft.CoreLibraries
{
    /// <summary>
    /// Represents a string comparison operation that uses specific case and culture-based or ordinal comparison rules
    /// allowing comparing strings by <see cref="string">string</see>, <see cref="StringSegment"/> and <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> instances.
    /// <br/>See the static properties for more details.
    /// </summary>
    /// <remarks>
    /// <para>This class exists to support lookup operations by <see cref="StringSegment"/> and <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> instances
    /// for <see cref="IStringKeyedDictionary{TValue}"/> and <see cref="IStringKeyedReadOnlyDictionary{TValue}"/> implementations, such as the <see cref="StringKeyedDictionary{TValue}"/> class.</para>
    /// <para>Actually you can use this comparer anywhere where you would just use a <see cref="StringComparer"/>.
    /// Some members may provide bette performance or improved functionality than the regular <see cref="StringComparer"/> members, especially on older platforms.</para>
    /// <note type="tip">Starting with .NET 9.0 this class implements the <see cref="IAlternateEqualityComparer{TAlternate,T}"/> interface, supporting both <see cref="StringSegment"/>
    /// and <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> types. This makes possible to use a regular <see cref="Dictionary{TKey,TValue}"/> class
    /// with <see cref="StringSegment"/> lookup if you initialize it with a <see cref="StringSegmentComparer"/> instance (see the static members) and use
    /// the <see cref="Dictionary{TKey,TValue}.GetAlternateLookup{TAlternateKey}">GetAlternateLookup</see> method,
    /// specifying <see cref="StringSegment"/> for the <c>TAlternateKey</c> generic argument. Such a method exists for the <see cref="HashSet{T}"/> class, too.</note>
    /// </remarks>
    [Serializable]
    public abstract class StringSegmentComparer : IEqualityComparer<StringSegment>, IComparer<StringSegment>,
        IEqualityComparer<string>, IComparer<string>,
#if NET9_0_OR_GREATER
        IAlternateEqualityComparer<StringSegment, string?>, IAlternateEqualityComparer<ReadOnlySpan<char>, string?>,
#endif
        IEqualityComparer, IComparer
    {
        #region Nested classes

        #region StringSegmentOrdinalComparerBase class

        [Serializable]
        private abstract class StringSegmentOrdinalComparerBase : StringSegmentComparer
        {
            #region Properties

            public override CompareOptions CompareOptions => CompareOptions.Ordinal;

            #endregion

            #region Methods

            #region Public Methods

            public override bool Equals(string? x, string? y) => x == y;
            public override int Compare(string? x, string? y) => String.CompareOrdinal(x, y);

            public override bool Equals(StringSegment x, StringSegment y) => x.Equals(y);
            public override int Compare(StringSegment x, StringSegment y) => x.CompareTo(y);

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            public override bool Equals(ReadOnlySpan<char> x, ReadOnlySpan<char> y) => x.SequenceEqual(y);
            public override int Compare(ReadOnlySpan<char> x, ReadOnlySpan<char> y) => x.CompareTo(y, StringComparison.Ordinal);
#endif

            #endregion

            #region Internal Methods

            internal override bool Equals(StringSegment x, string? y) => x.Equals(y);
            internal override bool Equals(StringSegmentInternal x, string y) => x.Equals(y);

            #endregion

            #endregion
        }

        #endregion

        #region StringSegmentOrdinalComparer class

        [Serializable]
        private sealed class StringSegmentOrdinalComparer : StringSegmentOrdinalComparerBase
        {
            #region Fields

            internal static readonly StringSegmentOrdinalComparer Instance = new StringSegmentOrdinalComparer();

            // Using AppDomain level (.NET Core: process level) random seeds for the ordinal comparer.
            // No need to use SecureRandom, as we generate fewer bytes for these fields here than the 128-bit securely generated seed of ThreadSafeRandom.Instance.
            internal static uint Seed1 = (uint)HashHelper.GetNextPrime(ThreadSafeRandom.Instance.Next(3, HashHelper.MaxPrime + 1));
            internal static uint Seed2 = (uint)HashHelper.GetNextPrime(ThreadSafeRandom.Instance.Next(3, HashHelper.MaxPrime + 1));
            internal static uint Factor = ThreadSafeRandom.Instance.SampleUInt32() | 1;

            #endregion

            #region Methods

            #region Public Methods

            public override int GetHashCode(string obj)
            {
                if (obj == null!)
                    Throw.ArgumentNullException(Argument.obj);
                return GetHashCodeOrdinal(obj, Seed1, Seed2, Factor);
            }

            public override int GetHashCode(StringSegment obj) => obj.GetHashCode();

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            public override int GetHashCode(ReadOnlySpan<char> obj) => GetHashCodeOrdinal(obj, Seed1, Seed2, Factor);
#endif

            public override bool Equals(object? obj) => obj is StringSegmentOrdinalComparer;
            public override int GetHashCode() => typeof(StringSegmentOrdinalComparer).GetHashCode();

            #endregion

            #region Internal Methods

            internal override int GetHashCode(StringSegmentInternal obj) => obj.GetHashCode();

            #endregion

            #endregion
        }

        #endregion

        #region StringSegmentOrdinalIgnoreCaseComparerBase class

        [Serializable]
        private abstract class StringSegmentOrdinalIgnoreCaseComparerBase : StringSegmentComparer
        {
            #region Properties

            public override CompareOptions CompareOptions => CompareOptions.OrdinalIgnoreCase;

            #endregion

            #region Methods

            #region Public Methods

            public override bool Equals(string? x, string? y) => String.Equals(x, y, StringComparison.OrdinalIgnoreCase);
            public override int Compare(string? x, string? y) => String.Compare(x, y, StringComparison.OrdinalIgnoreCase);

            public override bool Equals(StringSegment x, StringSegment y) => StringSegment.EqualsOrdinalIgnoreCase(x, y);
            public override int Compare(StringSegment x, StringSegment y) => StringSegment.Compare(x, y, StringComparison.OrdinalIgnoreCase);

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            public override bool Equals(ReadOnlySpan<char> x, ReadOnlySpan<char> y) => x.Equals(y, StringComparison.OrdinalIgnoreCase);
            public override int Compare(ReadOnlySpan<char> x, ReadOnlySpan<char> y) => x.CompareTo(y, StringComparison.OrdinalIgnoreCase);
#endif

            #endregion

            #region Internal Methods

            internal override bool Equals(StringSegment x, string? y) => StringSegment.EqualsOrdinalIgnoreCase(x, y);
            internal override bool Equals(StringSegmentInternal x, string y) => x.EqualsOrdinalIgnoreCase(y);

            #endregion

            #endregion
        }

        #endregion

        #region StringSegmentOrdinalIgnoreCaseComparer class

        [Serializable]
        private sealed class StringSegmentOrdinalIgnoreCaseComparer : StringSegmentOrdinalIgnoreCaseComparerBase
        {
            #region Fields

            internal static readonly StringSegmentOrdinalIgnoreCaseComparer Instance = new StringSegmentOrdinalIgnoreCaseComparer();

            #endregion

            #region Methods

            #region Public Methods

            public override int GetHashCode(string obj)
            {
                if (obj == null!)
                    Throw.ArgumentNullException(Argument.obj);
                return GetHashCodeOrdinalIgnoreCase(obj, StringSegmentOrdinalComparer.Seed1, StringSegmentOrdinalComparer.Seed2, StringSegmentOrdinalComparer.Factor);
            }

            public override int GetHashCode(StringSegment obj) => obj.GetHashCodeOrdinalIgnoreCase();

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            public override int GetHashCode(ReadOnlySpan<char> obj)
                => GetHashCodeOrdinalIgnoreCase(obj, StringSegmentOrdinalComparer.Seed1, StringSegmentOrdinalComparer.Seed2, StringSegmentOrdinalComparer.Factor);
#endif

            public override bool Equals(object? obj) => obj is StringSegmentOrdinalIgnoreCaseComparer;
            public override int GetHashCode() => typeof(StringSegmentOrdinalIgnoreCaseComparer).GetHashCode();

            #endregion

            #region Internal Methods

            internal override int GetHashCode(StringSegmentInternal obj) => obj.GetHashCodeOrdinalIgnoreCase();

            #endregion

            #endregion
        }

        #endregion

        #region CultureAwareComparer class

        [Serializable]
        private sealed class StringSegmentCultureAwareComparer : StringSegmentComparer
        {
            #region Fields

            #region Static Fields

            internal static readonly StringSegmentCultureAwareComparer Invariant = new StringSegmentCultureAwareComparer(CultureInfo.InvariantCulture, false);
            internal static readonly StringSegmentCultureAwareComparer InvariantIgnoreCase = new StringSegmentCultureAwareComparer(CultureInfo.InvariantCulture, true);

            #endregion

            #region Instance Fields

            private readonly CompareInfo compareInfo;
            private readonly CompareOptions options;
#if NET35 || NET40 || NET45
            [NonSerialized]private StringComparer stringComparer = null!;
#endif
#if NETSTANDARD2_1 || NETCOREAPP2_1_OR_GREATER && !NET5_0_OR_GREATER
            [NonSerialized]private StringComparison? knownComparison;
#endif

            #endregion

            #endregion

            #region Properties

            public override CompareInfo CompareInfo => compareInfo;
            public override CompareOptions CompareOptions => options;

            #endregion

            #region Constructors

#if NET35 || NET40 || NET45
            internal StringSegmentCultureAwareComparer(CultureInfo culture, bool ignoreCase)
            {
                if (culture == null!)
                    Throw.ArgumentNullException(Argument.culture);
                compareInfo = culture.CompareInfo;
                options = ignoreCase ? CompareOptions.IgnoreCase : CompareOptions.None;
                InitComparer(culture, ignoreCase);
            }
#else
            internal StringSegmentCultureAwareComparer(CultureInfo culture, bool ignoreCase)
                : this(culture, ignoreCase ? CompareOptions.IgnoreCase : CompareOptions.None)
            {
            }

            internal StringSegmentCultureAwareComparer(CultureInfo culture, CompareOptions options)
            {
                if (culture == null!)
                    Throw.ArgumentNullException(Argument.culture);
                if (!options.AllFlagsDefined())
                    Throw.FlagsEnumArgumentOutOfRange(Argument.options, options);
                compareInfo = culture.CompareInfo;
                this.options = options;
#if NETSTANDARD2_1 || NETCOREAPP2_1 || NETCOREAPP3_0
                if (options is CompareOptions.None or CompareOptions.IgnoreCase)
                    InitComparison(culture, options == CompareOptions.IgnoreCase);
#endif
            }
#endif

            #endregion

            #region Methods

            #region Public Methods

            #region String

            public override bool Equals(string? x, string? y) => compareInfo.Compare(x, y, options) == 0;

            public override int GetHashCode(string obj)
            {
                if (obj == null!)
                    Throw.ArgumentNullException(Argument.obj);

#if NET35 || NET40 || NET45
                return stringComparer.GetHashCode(obj);
#else
                return compareInfo.GetHashCode(obj, options);
#endif
            }

            public override int Compare(string? x, string? y) => compareInfo.Compare(x, y, options);

            #endregion

            #region StringSegment

            public override bool Equals(StringSegment x, StringSegment y) => StringSegment.Compare(x, y, compareInfo, options) == 0;

            public override int GetHashCode(StringSegment obj)
            {
                if (obj.IsNull)
                    return 0;

#if NETCOREAPP3_0_OR_GREATER
                return compareInfo.GetHashCode(obj.AsSpan, options);
#elif NET46_OR_GREATER || NETCOREAPP || NETSTANDARD
                return compareInfo.GetHashCode(obj.ToString()!, options);
#else
                return stringComparer.GetHashCode(obj.ToString()!);
#endif
            }

            public override int Compare(StringSegment x, StringSegment y) => StringSegment.Compare(x, y, compareInfo, options);

            #endregion

            #region Span
#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER

            public override bool Equals(ReadOnlySpan<char> x, ReadOnlySpan<char> y)
            {
#if NET5_0_OR_GREATER
                return compareInfo.Compare(x, y, options) == 0;
#else
                return knownComparison != null
                    ? x.Equals(y, knownComparison.Value)
                    : compareInfo.Compare(x.ToString(), y.ToString(), options) == 0;
#endif
            }

            public override int GetHashCode(ReadOnlySpan<char> obj)
            {
#if NETCOREAPP3_0_OR_GREATER
                return compareInfo.GetHashCode(obj, options);
#else
                return compareInfo.GetHashCode(obj.ToString(), options);
#endif
            }

            public override int Compare(ReadOnlySpan<char> x, ReadOnlySpan<char> y)
            {
#if NET5_0_OR_GREATER
                return compareInfo.Compare(x, y, options);
#else
                return knownComparison != null
                    ? x.CompareTo(y, knownComparison.Value)
                    : compareInfo.Compare(x.ToString(), y.ToString(), options);
#endif
            }

#endif
            #endregion

            #region Object

            public override bool Equals(object? obj) => obj is StringSegmentCultureAwareComparer other
                && options == other.options
                && compareInfo.Equals(other.compareInfo);

            public override int GetHashCode() => compareInfo.GetHashCode() ^ (int)(options & CompareOptions.IgnoreCase);

            #endregion

            #endregion

            #region Internal Methods

            internal override bool Equals(StringSegment x, string? y) => StringSegment.Compare(x, y, compareInfo, options) == 0;
            internal override int GetHashCode(StringSegmentInternal obj) => Throw.InternalError<int>("Not expected to be called");
            internal override bool Equals(StringSegmentInternal x, string y) => Throw.InternalError<bool>("Not expected to be called");

            #endregion

            #region Private Methods

#if NET35 || NET40 || NET45
            private void InitComparer(CultureInfo culture, bool ignoreCase) => stringComparer = StringComparer.Create(culture, ignoreCase);

            [OnDeserialized]
            private void OnDeserialized(StreamingContext ctx)
                => InitComparer(CultureInfo.GetCultureInfo(compareInfo.Name), options == CompareOptions.IgnoreCase);
#endif

#if NETSTANDARD2_1 || NETCOREAPP2_1 || NETCOREAPP3_0
            private void InitComparison(CultureInfo culture, bool ignoreCase)
            {
                // span comparison is not supported with a custom culture even in .NET Core 3 so using StringComparison when possible
                knownComparison = culture.Equals(CultureInfo.InvariantCulture)
                    ? ignoreCase ? StringComparison.InvariantCultureIgnoreCase : StringComparison.InvariantCulture
                    : culture.Equals(CultureInfo.CurrentCulture)
                        ? ignoreCase ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture
                        : default(StringComparison?);
            }

            [OnDeserialized]
            private void OnDeserialized(StreamingContext ctx)
                => InitComparison(CultureInfo.GetCultureInfo(compareInfo.Name), options == CompareOptions.IgnoreCase);
#endif

            #endregion

            #endregion
        }

        #endregion

        #region StringSegmentOrdinalNonRandomizedComparer

        [Serializable]
        private sealed class StringSegmentOrdinalNonRandomizedComparer : StringSegmentOrdinalComparerBase
        {
            #region Constants

            internal const int Seed1 = 13;
            internal const int Seed2 = 397;
            internal const int Factor = 1_319_691_083; // happens to be a prime, but could be any odd number

            #endregion

            #region Fields

            internal static readonly StringSegmentOrdinalNonRandomizedComparer Instance = new StringSegmentOrdinalNonRandomizedComparer();

            #endregion

            #region Methods

            #region Public Methods

            public override int GetHashCode(string obj)
            {
                if (obj == null!)
                    Throw.ArgumentNullException(Argument.obj);
                return GetHashCodeOrdinalNonRandomized(obj);
            }

            public override int GetHashCode(StringSegment obj) => obj.IsNull ? 0
                : obj.Length == obj.UnderlyingString!.Length ? GetHashCodeOrdinalNonRandomized(obj.UnderlyingString)
                : GetHashCodeOrdinalNonRandomized(obj.UnderlyingString!, obj.Offset, obj.Length);

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            public override int GetHashCode(ReadOnlySpan<char> obj) => GetHashCodeOrdinalNonRandomized(obj);
#endif

            public override bool Equals(object? obj) => obj is StringSegmentOrdinalNonRandomizedComparer;
            public override int GetHashCode() => typeof(StringSegmentOrdinalNonRandomizedComparer).GetHashCode();

            #endregion

            #region Internal Methods

            internal override int GetHashCode(StringSegmentInternal obj) => obj.Length == obj.String.Length
                ? GetHashCodeOrdinalNonRandomized(obj.String)
                : GetHashCodeOrdinalNonRandomized(obj.String, obj.Offset, obj.Length);

            #endregion

            #endregion
        }

        #endregion

        #region StringSegmentOrdinalIgnoreCaseNonRandomizedComparer

        [Serializable]
        private sealed class StringSegmentOrdinalIgnoreCaseNonRandomizedComparer : StringSegmentOrdinalIgnoreCaseComparerBase
        {
            #region Fields

            internal static readonly StringSegmentOrdinalIgnoreCaseNonRandomizedComparer Instance = new StringSegmentOrdinalIgnoreCaseNonRandomizedComparer();

            #endregion

            #region Methods

            #region Public Methods

            public override int GetHashCode(string obj)
            {
                if (obj == null!)
                    Throw.ArgumentNullException(Argument.obj);
                return GetHashCodeOrdinalIgnoreCaseNonRandomized(obj);
            }

            public override int GetHashCode(StringSegment obj) => obj.IsNull ? 0 : GetHashCodeOrdinalIgnoreCaseNonRandomized(obj.UnderlyingString!, obj.Offset, obj.Length);

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            public override int GetHashCode(ReadOnlySpan<char> obj) => GetHashCodeOrdinalIgnoreCaseNonRandomized(obj);
#endif

            public override bool Equals(object? obj) => obj is StringSegmentOrdinalIgnoreCaseNonRandomizedComparer;
            public override int GetHashCode() => typeof(StringSegmentOrdinalIgnoreCaseNonRandomizedComparer).GetHashCode();

            #endregion

            #region Internal Methods

            internal override int GetHashCode(StringSegmentInternal obj) => GetHashCodeOrdinalIgnoreCaseNonRandomized(obj.String, obj.Offset, obj.Length);

            #endregion

            #endregion
        }

        #endregion

        #endregion

        #region Constants

        private const uint asciiPairToLowerMask = 0x0020_0020u;
        private const uint asciiCharToLowerMask = 0x0020u;

        #endregion

        #region Properties

        #region Static Properties

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> object that performs a case-sensitive ordinal string comparison.
        /// <br/>The methods of the returned <see cref="StringSegmentComparer"/> instance can be called with <see cref="string">string</see>, <see cref="StringSegment"/>
        /// and <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> parameter values, which will not allocate new strings on any platform.
        /// </summary>
        /// <remarks>
        /// <note>The comparer returned by this property generates hash codes that are stable only within the same process and <see cref="AppDomain"/>.
        /// Use the <see cref="OrdinalNonRandomized"/> property use non-randomized hash codes.</note>
        /// </remarks>
        public static StringSegmentComparer Ordinal => StringSegmentOrdinalComparer.Instance;

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> object that performs a case-insensitive ordinal string comparison.
        /// <br/>The methods of the returned <see cref="StringSegmentComparer"/> instance can be called with <see cref="string">string</see>, <see cref="StringSegment"/>
        /// and <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> parameter values, which will not allocate new strings on any platform.
        /// </summary>
        /// <remarks>
        /// <note>The comparer returned by this property generates hash codes that are stable only within the same process and <see cref="AppDomain"/>.
        /// Use the <see cref="OrdinalIgnoreCaseNonRandomized"/> property use non-randomized hash codes.</note>
        /// </remarks>
        public static StringSegmentComparer OrdinalIgnoreCase => StringSegmentOrdinalIgnoreCaseComparer.Instance;

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> object that performs a case-sensitive string comparison using the word comparison rules of the invariant culture.
        /// <br/>Depending on the targeted platform, the <see cref="GetHashCode(StringSegment)"/> method might allocate a new string.
        /// In .NET Core 3.0 and above none of the members of the returned <see cref="StringSegmentComparer"/> will allocate new strings.
        /// </summary>
        public static StringSegmentComparer InvariantCulture => StringSegmentCultureAwareComparer.Invariant;

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> object that performs a case-insensitive string comparison using the word comparison rules of the invariant culture.
        /// <br/>Depending on the targeted platform, the <see cref="GetHashCode(StringSegment)"/> method might allocate a new string.
        /// In .NET Core 3.0 and above none of the members of the returned <see cref="StringSegmentComparer"/> will allocate new strings.
        /// </summary>
        public static StringSegmentComparer InvariantCultureIgnoreCase => StringSegmentCultureAwareComparer.InvariantIgnoreCase;

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> object that performs a case-sensitive string comparison using the word comparison rules of the current culture.
        /// <br/>Depending on the targeted platform, the <see cref="GetHashCode(StringSegment)"/> method might allocate a new string.
        /// In .NET Core 3.0 and above none of the members of the returned <see cref="StringSegmentComparer"/> will allocate new strings.
        /// </summary>
        public static StringSegmentComparer CurrentCulture => new StringSegmentCultureAwareComparer(CultureInfo.CurrentCulture, false);

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> object that performs case-insensitive string comparisons using the word comparison rules of the current culture.
        /// <br/>Depending on the targeted platform, the <see cref="GetHashCode(StringSegment)"/> method might allocate a new string.
        /// In .NET Core 3.0 and above none of the members of the returned <see cref="StringSegmentComparer"/> will allocate new strings.
        /// </summary>
        public static StringSegmentComparer CurrentCultureIgnoreCase => new StringSegmentCultureAwareComparer(CultureInfo.CurrentCulture, true);

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> object that performs a case-sensitive ordinal string comparison.
        /// The returned comparer is functionally equivalent with <see cref="Ordinal"/>.
        /// </summary>
        [Obsolete("Since V11 it is the same as Ordinal.")]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static StringSegmentComparer OrdinalRandomized => Ordinal;

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> object that performs a case-insensitive ordinal string comparison.
        /// The returned comparer is functionally equivalent with <see cref="OrdinalIgnoreCase"/>.
        /// </summary>
        [Obsolete("Since V11 it is the same as OrdinalIgnoreCase.")]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static StringSegmentComparer OrdinalIgnoreCaseRandomized => OrdinalIgnoreCase;

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> object that performs a case-sensitive ordinal string comparison. The returned comparer is functionally equivalent
        /// with <see cref="Ordinal"/> but it ensures that the hash code of a specific string is always the same, regardless of the targeted platform or the length of the string.
        /// </summary>
        /// <remarks>
        /// <note type="security">Never use this comparer for a collection that can be populated by a publicly available service because it can be a target
        /// of hash collision attacks, which may radically degrade the performance.</note>
        /// </remarks>
        public static StringSegmentComparer OrdinalNonRandomized => StringSegmentOrdinalNonRandomizedComparer.Instance;

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> object that performs a case-insensitive ordinal string comparison. The returned comparer is functionally equivalent
        /// with <see cref="OrdinalIgnoreCase"/> but it ensures that the hash code of a specific string is stable only within the same process and <see cref="AppDomain"/>.
        /// </summary>
        /// <remarks>
        /// <note type="security">Never use this comparer for a collection that can be populated by a publicly available service because it can be a target
        /// of hash collision attacks, which may radically degrade the performance.</note>
        /// </remarks>
        public static StringSegmentComparer OrdinalIgnoreCaseNonRandomized => StringSegmentOrdinalIgnoreCaseNonRandomizedComparer.Instance;

        #endregion

        #region Instance Properties

        /// <summary>
        /// Gets a <see cref="System.Globalization.CompareInfo"/> that is associated with this <see cref="StringSegmentComparer"/>
        /// or <see langword="null"/> if this <see cref="StringSegmentComparer"/> is not a culture-aware one.
        /// </summary>
        public virtual CompareInfo? CompareInfo => null;

        /// <summary>
        /// Gets the <see cref="System.Globalization.CompareOptions"/> that is associated with this <see cref="StringSegmentComparer"/>.
        /// </summary>
        public abstract CompareOptions CompareOptions { get; }

        #endregion

        #endregion

        #region Methods

        #region Static Methods

        #region Public Methods

        /// <summary>
        /// Gets a <see cref="StringSegmentComparer"/> instance based on the specified <paramref name="comparison"/>.
        /// <br/>Please note that the returned <see cref="StringSegmentComparer"/> may allocate new strings in some cases. See the description of the properties for more details.
        /// </summary>
        /// <param name="comparison">A <see cref="StringComparison"/> value from which a <see cref="StringSegmentComparer"/> is about to be obtained.</param>
        /// <returns>A <see cref="StringSegmentComparer"/> instance representing the equivalent value of the specified <paramref name="comparison"/> instance.</returns>
        public static StringSegmentComparer FromComparison(StringComparison comparison)
        {
            switch (comparison)
            {
                case StringComparison.Ordinal:
                    return Ordinal;
                case StringComparison.OrdinalIgnoreCase:
                    return OrdinalIgnoreCase;
                case StringComparison.CurrentCulture:
                    return CurrentCulture;
                case StringComparison.CurrentCultureIgnoreCase:
                    return CurrentCultureIgnoreCase;
                case StringComparison.InvariantCulture:
                    return InvariantCulture;
                case StringComparison.InvariantCultureIgnoreCase:
                    return InvariantCultureIgnoreCase;
                default:
                    Throw.EnumArgumentOutOfRange(Argument.comparison, comparison);
                    return default;
            }
        }

        /// <summary>
        /// Creates a <see cref="StringSegmentComparer"/> object that compares strings according to the rules of a specified <paramref name="culture"/>.
        /// <br/>Please note that the returned <see cref="StringSegmentComparer"/> may allocate new strings in some cases when targeting older frameworks.
        /// See the <strong>Remarks</strong> section for details.
        /// </summary>
        /// <param name="culture">A culture whose linguistic rules are used to perform a comparison.</param>
        /// <param name="ignoreCase"><see langword="true"/> to specify that comparison operations be case-insensitive;
        /// <see langword="false"/> to specify that comparison operations be case-sensitive.</param>
        /// <returns>A new <see cref="StringSegmentComparer"/> object that performs string comparisons according to the comparison rules used by
        /// the <paramref name="culture"/> parameter and the case rule specified by the <paramref name="ignoreCase"/> parameter.</returns>
        /// <remarks>
        /// <para>If <paramref name="culture"/> is either the <see cref="CultureInfo.InvariantCulture"/> or the <see cref="CultureInfo.CurrentCulture"/>,
        /// then depending on the targeted platform, the <see cref="GetHashCode(StringSegment)"/> and <see cref="GetHashCode(ReadOnlySpan{char})"/> methods might allocate a new string.
        /// In .NET Core 3.0 and above none of the members of the returned <see cref="StringSegmentComparer"/> will allocate new strings.</para>
        /// <para>If <paramref name="culture"/> is any <see cref="CultureInfo"/> other than the <see cref="CultureInfo.InvariantCulture"/> and <see cref="CultureInfo.CurrentCulture"/>,
        /// then depending on the targeted platform, the <see cref="GetHashCode(StringSegment)"/>, <see cref="GetHashCode(ReadOnlySpan{char})"/>, <see cref="Equals(ReadOnlySpan{char}, ReadOnlySpan{char})"/>
        /// and <see cref="Compare(ReadOnlySpan{char}, ReadOnlySpan{char})"/> methods might allocate a new string. In .NET Core 3.0 and above
        /// none of the members with <see cref="StringSegment"/> parameters will allocate new strings. And methods with <see cref="ReadOnlySpan{T}"/> parameters
        /// (<see cref="Equals(ReadOnlySpan{char}, ReadOnlySpan{char})"/> and <see cref="Compare(ReadOnlySpan{char}, ReadOnlySpan{char})"/>) can avoid allocating strings when targeting .NET 5.0 or higher.</para>
        /// </remarks>
        public static StringSegmentComparer Create(CultureInfo culture, bool ignoreCase) => new StringSegmentCultureAwareComparer(culture, ignoreCase);

#if !(NET35 || NET40 || NET45) // because GetHashCode cannot respect CompareOptions on these platforms
        /// <summary>
        /// Creates a <see cref="StringSegmentComparer"/> object that compares strings according to the rules of a specified <paramref name="culture"/>.
        /// <br/>Please note that the returned <see cref="StringSegmentComparer"/> may allocate new strings in some cases when targeting older frameworks.
        /// See the <strong>Remarks</strong> section for details.
        /// </summary>
        /// <param name="culture">A culture whose linguistic rules are used to perform a comparison.</param>
        /// <param name="options">Specifies the options for the comparisons.</param>
        /// <returns>A new <see cref="StringSegmentComparer"/> object that performs string comparisons according to the comparison rules used by
        /// the <paramref name="culture"/> <paramref name="options"/> parameters.</returns>
        /// <remarks>
        /// <para>If <paramref name="culture"/> is either the <see cref="CultureInfo.InvariantCulture"/> or the <see cref="CultureInfo.CurrentCulture"/>,
        /// then depending on the targeted platform, the <see cref="GetHashCode(StringSegment)"/> and <see cref="GetHashCode(ReadOnlySpan{char})"/> methods might allocate a new string.
        /// In .NET Core 3.0 and above none of the members of the returned <see cref="StringSegmentComparer"/> will allocate new strings.</para>
        /// <para>If <paramref name="culture"/> is any <see cref="CultureInfo"/> other than the <see cref="CultureInfo.InvariantCulture"/> and <see cref="CultureInfo.CurrentCulture"/>,
        /// then depending on the targeted platform, the <see cref="GetHashCode(StringSegment)"/>, <see cref="GetHashCode(ReadOnlySpan{char})"/>, <see cref="Equals(ReadOnlySpan{char}, ReadOnlySpan{char})"/>
        /// and <see cref="Compare(ReadOnlySpan{char}, ReadOnlySpan{char})"/> methods might allocate a new string. In .NET Core 3.0 and above
        /// none of the members with <see cref="StringSegment"/> parameters will allocate new strings. And methods with <see cref="ReadOnlySpan{T}"/> parameters
        /// (<see cref="Equals(ReadOnlySpan{char}, ReadOnlySpan{char})"/> and <see cref="Compare(ReadOnlySpan{char}, ReadOnlySpan{char})"/>) can avoid allocating strings when targeting .NET 5.0 or higher.</para>
        /// </remarks>
        public static StringSegmentComparer Create(CultureInfo culture, CompareOptions options) => new StringSegmentCultureAwareComparer(culture, options);
#endif

        #endregion

        #region Internal Methods

        [MethodImpl(MethodImpl.AggressiveInlining)]
        internal static int GetHashCodeOrdinal(string s)
            => GetHashCodeOrdinal(s, StringSegmentOrdinalComparer.Seed1, StringSegmentOrdinalComparer.Seed2, StringSegmentOrdinalComparer.Factor);

        [MethodImpl(MethodImpl.AggressiveInlining)]
        internal static int GetHashCodeOrdinal(string s, int offset, int length)
            => GetHashCodeOrdinal(s, offset, length, StringSegmentOrdinalComparer.Seed1, StringSegmentOrdinalComparer.Seed2, StringSegmentOrdinalComparer.Factor);

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        [MethodImpl(MethodImpl.AggressiveInlining)]
        internal static int GetHashCodeOrdinal(ReadOnlySpan<char> s)
            => GetHashCodeOrdinal(s, StringSegmentOrdinalComparer.Seed1, StringSegmentOrdinalComparer.Seed2, StringSegmentOrdinalComparer.Factor);
#endif

        [MethodImpl(MethodImpl.AggressiveInlining)]
        internal static int GetHashCodeOrdinalIgnoreCase(string s)
            => GetHashCodeOrdinalIgnoreCase(s, StringSegmentOrdinalComparer.Seed1, StringSegmentOrdinalComparer.Seed2, StringSegmentOrdinalComparer.Factor);

        [MethodImpl(MethodImpl.AggressiveInlining)]
        internal static int GetHashCodeOrdinalIgnoreCase(string s, int offset, int length)
            => GetHashCodeOrdinalIgnoreCase(s, offset, length, StringSegmentOrdinalComparer.Seed1, StringSegmentOrdinalComparer.Seed2, StringSegmentOrdinalComparer.Factor);

        #endregion

        #region Private Methods

        #region Ordinal

        [SecuritySafeCritical]
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinal(string s, uint seed1, uint seed2, uint factor)
        {
#if NETFRAMEWORK || NETSTANDARD2_0
            if (EnvironmentHelper.IsPartiallyTrustedDomain)
                return GetHashCodeOrdinalPartiallyTrusted(s, 0, s.Length, seed1, seed2, factor);
#endif

            uint hash1 = seed1;
            uint hash2 = seed2;
            int len = s.Length;
            int rem = len;

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    // Exploiting that .NET strings are null terminated, so we may process also the null terminator.
                    Debug.Assert(ptrString[s.Length] == '\0', "Strings expected to be null terminated");
                    Debug.Assert(((int)ptrString & 3) == 0, "A managed string should start at 4 bytes boundary");

                    // Processing 4 chars (2 dword items) in one iteration. If length is 4x + 3, we consume the null terminator, too.
                    uint* posDword = (uint*)ptrString;
                    while (rem > 2)
                    {
                        rem -= 4;
                        hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ posDword[0];
                        hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ posDword[1];
                        posDword += 2;
                    }

                    // Last 1 or 2 chars. If length is 4x + 1, we consume the null terminator, too.
                    if (rem > 0)
                        hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ posDword[0];

                    // Making sure the last char affects the low 16 bits of the hash. It improves the quality of the hash for bitwise and hashing.
                    if (BitConverter.IsLittleEndian)
                    {
                        if ((len & 1) == 0 && len > 0)
                            hash2 ^= ptrString[len - 1];
                    }
                    else if ((len & 1) != 0 && len > 0)
                        hash2 ^= ptrString[len - 1];
                }
            }

            return (int)(hash1 + hash2 * factor);
        }

        [SecuritySafeCritical]
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinal(string s, int offset, int length, uint seed1, uint seed2, uint factor)
        {
#if NETFRAMEWORK || NETSTANDARD2_0
            if (EnvironmentHelper.IsPartiallyTrustedDomain)
                return GetHashCodeOrdinalPartiallyTrusted(s, offset, length, seed1, seed2, factor);
#endif

            uint hash1 = seed1;
            uint hash2 = seed2;

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    // This is a slower version of the full-string processing algorithm. Here we must not go beyond the specified section.
                    byte* pos = (byte*)(ptrString + offset);
                    char* end = (char*)pos + length - 4;
                    while (pos <= end)
                    {
                        hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ pos[0].ReadUnaligned<uint>();
                        hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ pos[4].ReadUnaligned<uint>();
                        pos += 8;
                    }

                    // The last 1-3 chars. Though little and big endian architectures produce a different result
                    // for the same seeds and factor, we need to be compatible with the optimized version when the null terminator is also processed.
                    // Also, making sure that the last character makes a difference on the low 16 bits just like in the optimized version.
                    switch (length & 3)
                    {
                        case 3:
                            hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ pos[0].ReadUnaligned<uint>();
                            if (BitConverter.IsLittleEndian)
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ *(char*)(pos + 4);
                            else
                            {
                                uint last = *(char*)(pos + 4);
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (last << 16);
                                hash2 ^= last;
                            }

                            break;
                        
                        case 2:
                            hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ pos[0].ReadUnaligned<uint>();
                            if (BitConverter.IsLittleEndian)
                                hash2 ^= *(char*)(pos + 2);
                            break;
                        
                        case 1:
                            if (BitConverter.IsLittleEndian)
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ *(char*)pos;
                            else
                            {
                                uint last = *(char*)pos;
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (last << 16);
                                hash2 ^= last;
                            }

                            break;

                        case 0 when BitConverter.IsLittleEndian && length > 0:
                            hash2 ^= *(char*)(pos - 2);
                            break;
                    }
                }
            }

            return (int)(hash1 + hash2 * factor);
        }

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        [SecuritySafeCritical]
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinal(ReadOnlySpan<char> s, uint seed1, uint seed2, uint factor)
        {
            // Same as the string version. Cannot remove the other one because the span version is not available on all platforms.
            uint hash1 = seed1;
            uint hash2 = seed2;
            int length = s.Length;

            // unlike for string, length check is needed, because in the fixed statement an empty span becomes a null pointer
            if (s.Length > 0)
            {
                unsafe
                {
                    fixed (char* ptrSpan = s)
                    {
                        byte* pos = (byte*)ptrSpan;
                        char* end = (char*)pos + length - 4;
                        while (pos <= end)
                        {
                            hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ pos[0].ReadUnaligned<uint>();
                            hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ pos[4].ReadUnaligned<uint>();
                            pos += 8;
                        }

                        switch (length & 3)
                        {
                            case 3:
                                hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ pos[0].ReadUnaligned<uint>();
                                if (BitConverter.IsLittleEndian)
                                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ *(char*)(pos + 4);
                                else
                                {
                                    uint last = *(char*)(pos + 4);
                                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (last << 16);
                                    hash2 ^= last;
                                }

                                break;

                            case 2:
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ pos[0].ReadUnaligned<uint>();
                                if (BitConverter.IsLittleEndian)
                                    hash2 ^= *(char*)(pos + 2);
                                break;

                            case 1:
                                if (BitConverter.IsLittleEndian)
                                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ *(char*)pos;
                                else
                                {
                                    uint last = *(char*)pos;
                                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (last << 16);
                                    hash2 ^= last;
                                }

                                break;

                            case 0 when BitConverter.IsLittleEndian:
                                hash2 ^= *(char*)(pos - 2);
                                break;
                        }
                    }
                }
            }

            return (int)(hash1 + hash2 * factor);
        }
#endif

#if NETFRAMEWORK || NETSTANDARD2_0
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalPartiallyTrusted(string s, int offset, int length, uint seed1, uint seed2, uint factor)
        {
            uint hash1 = seed1;
            uint hash2 = seed2;

            // The fallback implementation without using pointers. It always produces the same result as the pointer-using version on little-endian architectures.
            // Though it could be any custom algorithm, it ended up very similar to GetHashCodeOrdinalNonRandomizedCompatible (except that it does not demand real rotations),
            // as this is actually still faster than processing a single character in one iteration.
            int pos = offset;
            int end = pos + length - 4;
            while (pos <= end)
            {
                hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ (s[pos] | ((uint)s[pos + 1] << 16));
                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (s[pos + 2] | ((uint)s[pos + 3] << 16));
                pos += 4;
            }

            switch (length & 3)
            {
                case 3:
                    uint value1 = s[pos] | ((uint)s[pos + 1] << 16);
                    hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ value1;
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ s[pos + 2];
                    break;

                case 2:
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (s[pos] | ((uint)s[pos + 1] << 16));
                    hash2 ^= s[pos + 1];
                    break;

                case 1:
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ s[pos];
                    break;

                case 0 when length > 0:
                    hash2 ^= s[pos - 1];
                    break;
            }

            return (int)(hash1 + hash2 * factor);
        }
#endif

        #endregion

        #region OrdinalIgnoreCase

        [SecuritySafeCritical]
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCase(string s, uint seed1, uint seed2, uint factor)
        {
#if NETFRAMEWORK || NETSTANDARD2_0
            if (EnvironmentHelper.IsPartiallyTrustedDomain)
                return GetHashCodeOrdinalIgnoreCasePartiallyTrusted(s, 0, s.Length, seed1, seed2, factor);
#endif

            uint hash1 = seed1;
            uint hash2 = seed2;
            int len = s.Length;
            int rem = len;

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    // Exploiting that .NET strings are null terminated, so we may process also the null terminator.
                    Debug.Assert(ptrString[s.Length] == '\0', "Strings expected to be null terminated");
                    Debug.Assert(((int)ptrString & 3) == 0, "A managed string should start at 4 bytes boundary");

                    // Processing 4 chars (2 dword items) in one iteration. If length is 4x + 3, we consume the null terminator, too.
                    uint* posDword = (uint*)ptrString;
                    while (rem > 2)
                    {
                        uint value1 = posDword[0];
                        uint value2 = posDword[1];
                        if (!IsAsciiPair(value1 | value2))
                            goto NotAscii;

                        rem -= 4;
                        hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ (value1 | asciiPairToLowerMask);
                        hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (value2 | asciiPairToLowerMask);
                        posDword += 2;
                    }

                    // Last 1 or 2 chars. If length is 4x + 1, we consume the null terminator, too.
                    if (rem > 0)
                    {
                        uint value = posDword[0];
                        if (!IsAsciiPair(value))
                            goto NotAscii;

                        // NOTE: this applies the mask for the null terminator as well, which must be in sync with the non-optimized overload when 1 or 3 chars remain.
                        hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (value | asciiPairToLowerMask);
                    }

                    // Making sure the last char affects the low 16 bits of the hash. It improves the quality of the hash for bitwise and hashing.
                    if (BitConverter.IsLittleEndian)
                    {
                        if ((len & 1) == 0 && len > 0)
                            hash2 ^= ptrString[len - 1] | asciiCharToLowerMask;
                    }
                    else if ((len & 1) != 0 && len > 0)
                        hash2 ^= ptrString[len - 1] | asciiCharToLowerMask;

                    return (int)(hash1 + hash2 * factor);

                NotAscii:
#if NETCOREAPP3_0_OR_GREATER
                    // Using the pointer overload only in .NET Core 3+ where using Rune allows preventing a string allocation for each surrogate pairs.
                    return GetHashCodeOrdinalIgnoreCaseNotAscii((char*)posDword, rem, hash1, hash2, factor);
#else
                    return GetHashCodeOrdinalIgnoreCaseNotAscii(s, len - rem, rem, hash1, hash2, factor);
#endif
                }
            }
        }

        [SecuritySafeCritical]
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCase(string s, int offset, int length, uint seed1, uint seed2, uint factor)
        {
#if NETFRAMEWORK || NETSTANDARD2_0
            if (EnvironmentHelper.IsPartiallyTrustedDomain)
                return GetHashCodeOrdinalIgnoreCasePartiallyTrusted(s, offset, length, seed1, seed2, factor);
#endif

            uint hash1 = seed1;
            uint hash2 = seed2;

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    // This is a slower version of the full-string processing algorithm. Here we must not go beyond the specified section.
                    byte* pos = (byte*)(ptrString + offset);
                    char* end = (char*)pos + length - 4;
                    while (pos <= end)
                    {
                        uint value1 = pos[0].ReadUnaligned<uint>();
                        uint value2 = pos[4].ReadUnaligned<uint>();
                        if (!IsAsciiPair(value1 | value2))
                            goto NotAscii;

                        hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ (value1 | asciiPairToLowerMask);
                        hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (value2 | asciiPairToLowerMask);
                        pos += 8;
                    }


                    // The last 1-3 chars. Though little and big endian architectures produce a different result
                    // for the same seeds and factor, we need to be compatible with the optimized version when the null terminator is also processed.
                    // Also, making sure that the last character makes a difference on the low 16 bits just like in the optimized version.
                    switch (length & 3)
                    {
                        case 3:
                            uint pair = pos[0].ReadUnaligned<uint>();
                            uint last = *(char*)(pos + 4);
                            if (!IsAsciiPair(pair | last))
                                goto NotAscii;

                            hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ (pair | asciiPairToLowerMask);

                            // applying asciiPairToLowerMask instead of asciiCharToLowerMask to be compatible with the optimized overload that processes the null terminator
                            if (BitConverter.IsLittleEndian)
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                            else
                            {
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ ((last << 16) | asciiPairToLowerMask);
                                hash2 ^= last | asciiCharToLowerMask;
                            }

                            break;

                        case 2:
                            pair = pos[0].ReadUnaligned<uint>();
                            if (!IsAsciiPair(pair))
                                goto NotAscii;

                            pair |= asciiPairToLowerMask;
                            hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ pair;
                            if (BitConverter.IsLittleEndian)
                                hash2 ^= pair >> 16;
                            break;

                        case 1:
                            last = *(char*)pos;
                            if (!IsAsciiPair(last))
                                goto NotAscii;

                            // applying asciiPairToLowerMask instead of asciiCharToLowerMask to be compatible with the optimized overload that processes the null terminator
                            if (BitConverter.IsLittleEndian)
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                            else
                            {
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ ((last << 16) | asciiPairToLowerMask);
                                hash2 ^= last | asciiCharToLowerMask;
                            }

                            break;

                        case 0 when BitConverter.IsLittleEndian && length > 0:
                            hash2 ^= *(char*)(pos - 2) | asciiCharToLowerMask;
                            break;
                    }

                    return (int)(hash1 + hash2 * factor);

                NotAscii:
#if NETCOREAPP3_0_OR_GREATER
                    // Using the pointer overload only in .NET Core 3+ where using Rune allows preventing a string allocation for each surrogate pairs.
                    return GetHashCodeOrdinalIgnoreCaseNotAscii((char*)pos, (int)(end + 4 - (char*)pos), hash1, hash2, factor);
#else
                    return GetHashCodeOrdinalIgnoreCaseNotAscii(s, (int)((char*)pos - ptrString), (int)(end + 4 - (char*)pos), hash1, hash2, factor);
#endif
                }
            }
        }

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        [SecuritySafeCritical]
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCase(ReadOnlySpan<char> s, uint seed1, uint seed2, uint factor)
        {
            uint hash1 = seed1;
            uint hash2 = seed2;
            if (s.Length == 0)
                return (int)(hash1 + hash2 * factor);

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    // This is a slower version of the full-string processing algorithm. Here we must not go beyond the specified section.
                    byte* pos = (byte*)ptrString;
                    char* end = (char*)pos + s.Length - 4;
                    while (pos <= end)
                    {
                        uint value1 = pos[0].ReadUnaligned<uint>();
                        uint value2 = pos[4].ReadUnaligned<uint>();
                        if (!IsAsciiPair(value1 | value2))
                            goto NotAscii;

                        hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ (value1 | asciiPairToLowerMask);
                        hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (value2 | asciiPairToLowerMask);
                        pos += 8;
                    }


                    // The last 1-3 chars. Though little and big endian architectures produce a different result
                    // for the same seeds and factor, we need to be compatible with the optimized string version when the null terminator is also processed.
                    // Also, making sure that the last character makes a difference on the low 16 bits just like in the optimized version.
                    switch (s.Length & 3)
                    {
                        case 3:
                            uint pair = pos[0].ReadUnaligned<uint>();
                            uint last = *(char*)(pos + 4);
                            if (!IsAsciiPair(pair | last))
                                goto NotAscii;

                            hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ (pair | asciiPairToLowerMask);

                            // applying asciiPairToLowerMask instead of asciiCharToLowerMask to be compatible with the optimized overload that processes the null terminator
                            if (BitConverter.IsLittleEndian)
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                            else
                            {
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ ((last << 16) | asciiPairToLowerMask);
                                hash2 ^= last | asciiCharToLowerMask;
                            }

                            break;

                        case 2:
                            pair = pos[0].ReadUnaligned<uint>();
                            if (!IsAsciiPair(pair))
                                goto NotAscii;

                            pair |= asciiPairToLowerMask;
                            hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ pair;
                            if (BitConverter.IsLittleEndian)
                                hash2 ^= pair >> 16;
                            break;

                        case 1:
                            last = *(char*)pos;
                            if (!IsAsciiPair(last))
                                goto NotAscii;

                            // applying asciiPairToLowerMask instead of asciiCharToLowerMask to be compatible with the optimized overload that processes the null terminator
                            if (BitConverter.IsLittleEndian)
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                            else
                            {
                                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ ((last << 16) | asciiPairToLowerMask);
                                hash2 ^= last | asciiCharToLowerMask;
                            }

                            break;

                        case 0 when BitConverter.IsLittleEndian:
                            hash2 ^= *(char*)(pos - 2) | asciiCharToLowerMask;
                            break;
                    }

                    return (int)(hash1 + hash2 * factor);

                NotAscii:
                    return GetHashCodeOrdinalIgnoreCaseNotAscii((char*)pos, (int)(end + 4 - (char*)pos), hash1, hash2, factor);
                }
            }
        }
#endif

#if NETFRAMEWORK || NETSTANDARD2_0
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCasePartiallyTrusted(string s, int offset, int length, uint seed1, uint seed2, uint factor)
        {
            uint hash1 = seed1;
            uint hash2 = seed2;

            // The fallback implementation without using pointers. It always produces the same result as the pointer-using version on little-endian architectures.
            int pos = offset;
            int end = pos + length - 4;
            while (pos <= end)
            {
                uint pair1 = s[pos] | ((uint)s[pos + 1] << 16);
                uint pair2 = s[pos + 2] | ((uint)s[pos + 3] << 16);
                if (!IsAsciiPair(pair1 | pair2))
                    goto NotAscii;
                hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ (pair1 | asciiPairToLowerMask);
                hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (pair2 | asciiPairToLowerMask);
                pos += 4;
            }

            // The last 1-3 chars. Note that unlike in the pointer overload, we are allowed to apply asciiCharToLowerMask instead of asciiPairToLowerMask for the last char,
            // because in a partially trusted domain the null terminator-consuming optimized overload is never used.
            switch (length & 3)
            {
                case 3:
                    uint pair = s[pos] | ((uint)s[pos + 1] << 16);
                    uint last = s[pos + 2];
                    if (!IsAsciiPair(pair | last))
                        goto NotAscii;
                    hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ (pair | asciiPairToLowerMask);
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (last | asciiCharToLowerMask);
                    break;

                case 2:
                    pair = s[pos] | ((uint)s[pos + 1] << 16);
                    if (!IsAsciiPair(pair))
                        goto NotAscii;
                    pair |= asciiPairToLowerMask;
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ pair;
                    hash2 ^= pair >> 16;
                    break;

                case 1:
                    last = s[pos];
                    if (!IsAsciiPair(last))
                        goto NotAscii;
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ (last | asciiCharToLowerMask);
                    break;

                case 0 when length > 0:
                    hash2 ^= s[pos - 1] | asciiCharToLowerMask;
                    break;
            }

            return (int)(hash1 + hash2 * factor);

        NotAscii:
            return GetHashCodeOrdinalIgnoreCaseNotAscii(s, pos, end + 4 - pos, hash1, hash2, factor);
        }
#endif

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        private static unsafe int GetHashCodeOrdinalIgnoreCaseNotAscii(char* s, int length, uint hash1, uint hash2, uint factor)
        {
            Debug.Assert(length > 0);
            bool isOdd = true;
            bool takeLast = default;
            char* end = s + length;
            while (s < end)
            {
                uint value;
                takeLast = false;
                if (Char.IsHighSurrogate(s[0]) && s + 1 < end && Char.IsLowSurrogate(s[1]))
                {
#if NETCOREAPP3_0_OR_GREATER
                    value = (uint)Rune.ToLowerInvariant(new Rune(s[0], s[1])).Value;
#else
                    // .NET Core/Standard 2.1 issue: as there is no Char.IsUpper(char, char), allocating a string for all surrogate pairs
                    string lower = new String(s, 0, 2).ToLowerInvariant();
                    value = lower[0] | (uint)lower[1] << 16;
#endif
                    s += 2;
                }
                else
                {
                    value = s[0].ToLowerOrdinal();
                    if (s + 1 < end && !Char.IsHighSurrogate(s[1]))
                    {
                        value |= (uint)s[1].ToLowerOrdinal() << 16;
                        s += 2;
                        takeLast = true;
                    }
                    else
                        s += 1;
                }

                if (isOdd)
                    hash1 = (hash1.RotateOrShiftLeft(5) + hash1) ^ value;
                else
                    hash2 = (hash2.RotateOrShiftLeft(5) + hash2) ^ value;
                isOdd = !isOdd;
            }

            // Applying the last non-surrogate single char to make sure that the last char affects the low 16 bits.
            if (takeLast)
                hash2 ^= end[-1].ToLowerOrdinal();
            return (int)(hash1 + hash2 * factor);
        }
#endif

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseNotAscii(string s, int pos, int length, uint hash1, uint hash2, uint factor)
        {
            Debug.Assert(length > 0);
            bool isOdd = true;
            bool takeLast = default;
            int end = pos + length;
            while (pos < end)
            {
                uint value;
                takeLast = false;
                char c = s[pos];
                pos += 1;
                char low;
                if (Char.IsHighSurrogate(c) && pos < end && Char.IsLowSurrogate(low = s[pos]))
                {
                    pos += 1;
#if NETCOREAPP3_0_OR_GREATER
                    value = (uint)Rune.ToLowerInvariant(new Rune(c, low)).Value;
#else
                    if (Char.IsUpper(s, pos - 2))
                    {
                        string lower = new String([c, low]).ToLowerInvariant();
                        value = lower[0] | (uint)lower[1] << 16;
                    }
                    else
                        value = c | (uint)low << 16;
#endif
                }
                else
                {
                    value = c.ToLowerOrdinal();
                    if (pos < end && !Char.IsHighSurrogate(c = s[pos]))
                    {
                        pos += 1;
                        value |= (uint)c.ToLowerOrdinal() << 16;
                        takeLast = true;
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
            if (takeLast)
                hash2 ^= s[pos - 1].ToLowerOrdinal();
            return (int)(hash1 + hash2 * factor);
        }

        private static bool IsAsciiPair(uint value) => (value & ~0x007F_007Fu) == 0;

        #endregion

        #region OrdinalNonRandomized

        [SecuritySafeCritical]
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalNonRandomized(string s)
        {
            // This method is almost the same as the randomized ordinal hash code with fix seeds and factor, and is quite similar to the legacy .NET Framework string
            // hashing. But unlike in the randomized case, we use this optimized overload with the possible processing null-terminator on little endian CPUs only,
            // and calling the non-optimized compatible implementation otherwise to ensure the same result on every architecture.
            if (!BitConverter.IsLittleEndian
#if NETFRAMEWORK || NETSTANDARD2_0
                || EnvironmentHelper.IsPartiallyTrustedDomain
#endif
            )
            {
                return GetHashCodeOrdinalNonRandomizedCompatible(s, 0, s.Length);
            }

            uint hash1 = StringSegmentOrdinalNonRandomizedComparer.Seed1;
            uint hash2 = StringSegmentOrdinalNonRandomizedComparer.Seed2;
            int len = s.Length;
            int rem = len;

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    // Exploiting that .NET strings are null terminated, so we may process also the null terminator.
                    Debug.Assert(ptrString[s.Length] == '\0', "Strings expected to be null terminated");
                    Debug.Assert(((int)ptrString & 3) == 0, "A managed string should start at 4 bytes boundary");

                    // Processing 4 chars (2 dword items) in one iteration.
                    uint* posDword = (uint*)ptrString;
                    while (rem > 2)
                    {
                        // Note: unlike in the randomized case, we perform a real rotate on all platforms to ensure the same result.
                        rem -= 4;
                        hash1 = (hash1.RotateLeft(5) + hash1) ^ posDword[0];
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ posDword[1];
                        posDword += 2;
                    }

                    if (rem > 0)
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ posDword[0];

                    // Making sure the last char affects the low 16 bits of the hash. It improves the quality of the hash for bitwise and hashing.
                    if ((len & 1) == 0 && len > 0)
                        hash2 ^= ptrString[len - 1];
                }
            }

            return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);
        }

        [SecuritySafeCritical]
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalNonRandomized(string s, int offset, int length)
        {
            if (!BitConverter.IsLittleEndian
#if NETFRAMEWORK || NETSTANDARD2_0
                || EnvironmentHelper.IsPartiallyTrustedDomain // pointers
#endif
                )
            {
                return GetHashCodeOrdinalNonRandomizedCompatible(s, offset, length);
            }

            uint hash1 = StringSegmentOrdinalNonRandomizedComparer.Seed1;
            uint hash2 = StringSegmentOrdinalNonRandomizedComparer.Seed2;

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    byte* pos = (byte*)(ptrString + offset);
                    char* end = (char*)pos + length - 4;
                    while (pos <= end)
                    {
                        hash1 = (hash1.RotateLeft(5) + hash1) ^ pos[0].ReadUnaligned<uint>();
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ pos[4].ReadUnaligned<uint>();
                        pos += 8;
                    }

                    switch (length & 3)
                    {
                        case 3:
                            hash1 = (hash1.RotateLeft(5) + hash1) ^ pos[0].ReadUnaligned<uint>();
                            hash2 = (hash2.RotateLeft(5) + hash2) ^ *(char*)(pos + 4);
                            break;

                        case 2:
                            hash2 = (hash2.RotateLeft(5) + hash2) ^ pos[0].ReadUnaligned<uint>();
                            hash2 ^= *(char*)(pos + 2);
                            break;

                        case 1:
                            hash2 = (hash2.RotateLeft(5) + hash2) ^ *(char*)pos;
                            break;

                        case 0 when length > 0:
                            hash2 ^= *(char*)(pos - 2);
                            break;
                    }
                }
            }

            return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalNonRandomizedCompatible(string s, int offset, int length)
        {
            uint hash1 = StringSegmentOrdinalNonRandomizedComparer.Seed1;
            uint hash2 = StringSegmentOrdinalNonRandomizedComparer.Seed2;

            // The fallback implementation for any endianness without using pointers.
            int pos = offset;
            int end = pos + length - 4;
            while (pos <= end)
            {
                hash1 = (hash1.RotateLeft(5) + hash1) ^ (s[pos] | ((uint)s[pos + 1] << 16));
                hash2 = (hash2.RotateLeft(5) + hash2) ^ (s[pos + 2] | ((uint)s[pos + 3] << 16));
                pos += 4;
            }

            switch (length & 3)
            {
                case 3:
                    uint value1 = s[pos] | ((uint)s[pos + 1] << 16);
                    hash1 = (hash1.RotateLeft(5) + hash1) ^ value1;
                    hash2 = (hash2.RotateLeft(5) + hash2) ^ s[pos + 2];
                    break;

                case 2:
                    hash2 = (hash2.RotateLeft(5) + hash2) ^ (s[pos] | ((uint)s[pos + 1] << 16));
                    hash2 ^= s[pos + 1];
                    break;

                case 1:
                    hash2 = (hash2.RotateLeft(5) + hash2) ^ s[pos];
                    break;

                case 0 when length > 0:
                    hash2 ^= s[pos - 1];
                    break;
            }

            return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);
        }

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        [SecuritySafeCritical]
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalNonRandomized(ReadOnlySpan<char> s)
        {
            uint hash1 = StringSegmentOrdinalNonRandomizedComparer.Seed1;
            uint hash2 = StringSegmentOrdinalNonRandomizedComparer.Seed2;

            if (BitConverter.IsLittleEndian)
            {
                if (s.Length > 0)
                {
                    unsafe
                    {
                        fixed (char* ptrSpan = s)
                        {
                            byte* pos = (byte*)ptrSpan;
                            char* end = (char*)pos + s.Length - 4;
                            while (pos <= end)
                            {
                                hash1 = (hash1.RotateLeft(5) + hash1) ^ pos[0].ReadUnaligned<uint>();
                                hash2 = (hash2.RotateLeft(5) + hash2) ^ pos[4].ReadUnaligned<uint>();
                                pos += 8;
                            }

                            switch (s.Length & 3)
                            {
                                case 3:
                                    hash1 = (hash1.RotateLeft(5) + hash1) ^ pos[0].ReadUnaligned<uint>();
                                    hash2 = (hash2.RotateLeft(5) + hash2) ^ *(char*)(pos + 4);
                                    break;
                                case 2:
                                    hash2 = (hash2.RotateLeft(5) + hash2) ^ pos[0].ReadUnaligned<uint>();
                                    hash2 ^= *(char*)(pos + 2);
                                    break;
                                case 1:
                                    hash2 = (hash2.RotateLeft(5) + hash2) ^ *(char*)pos;
                                    break;
                                case 0:
                                    hash2 ^= *(char*)(pos - 2);
                                    break;

                            }
                        }
                    }
                }
            }
            else
            {
                // Not grouping chars to uint to ensure same result on little/big endian architectures.
                int pos = 0;
                int end = s.Length - 4;
                while (pos <= end)
                {
                    hash1 = (hash1.RotateLeft(5) + hash1) ^ (s[pos] | ((uint)s[pos + 1] << 16));
                    hash2 = (hash2.RotateLeft(5) + hash2) ^ (s[pos + 2] | ((uint)s[pos + 3] << 16));
                    pos += 4;
                }

                switch (s.Length & 3)
                {
                    case 3:
                        uint value1 = s[pos] | ((uint)s[pos + 1] << 16);
                        hash1 = (hash1.RotateLeft(5) + hash1) ^ value1;
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ s[pos + 2];
                        break;

                    case 2:
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ (s[pos] | ((uint)s[pos + 1] << 16));
                        hash2 ^= s[pos + 1];
                        break;

                    case 1:
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ s[pos];
                        break;

                    case 0 when s.Length > 0:
                        hash2 ^= s[pos - 1];
                        break;

                }
            }

            return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);
        }
#endif

        #endregion

        #region OrdinalIgnoreCaseNonRandomized

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseNonRandomized(string s)
        {
            // This method is almost the same as the randomized ordinal hash code with fix seeds and factor, and is quite similar to the legacy .NET Framework string
            // hashing. But unlike in the randomized case, we use this optimized overload with the possible processing null-terminator on little endian CPUs only,
            // and calling the non-optimized compatible implementation otherwise to ensure the same result on every architecture.
            if (!BitConverter.IsLittleEndian
#if NETFRAMEWORK || NETSTANDARD2_0
                || EnvironmentHelper.IsPartiallyTrustedDomain
#endif
            )
            {
                return GetHashCodeOrdinalIgnoreCaseNonRandomizedCompatible(s, 0, s.Length);
            }

            uint hash1 = StringSegmentOrdinalNonRandomizedComparer.Seed1;
            uint hash2 = StringSegmentOrdinalNonRandomizedComparer.Seed2;
            int len = s.Length;
            int rem = len;

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    // Exploiting that .NET strings are null terminated, so we may process also the null terminator.
                    Debug.Assert(ptrString[s.Length] == '\0', "Strings expected to be null terminated");
                    Debug.Assert(((int)ptrString & 3) == 0, "A managed string should start at 4 bytes boundary");

                    // Processing 4 chars (2 dword items) in one iteration. If length is 4x + 3, we consume the null terminator, too.
                    uint* posDword = (uint*)ptrString;
                    while (rem > 2)
                    {
                        uint value1 = posDword[0];
                        uint value2 = posDword[1];
                        if (!IsAsciiPair(value1 | value2))
                            goto NotAscii;

                        // Note: unlike in the randomized case, we perform a real rotate on all platforms to ensure the same result.
                        rem -= 4;
                        hash1 = (hash1.RotateLeft(5) + hash1) ^ (value1 | asciiPairToLowerMask);
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ (value2 | asciiPairToLowerMask);
                        posDword += 2;
                    }

                    // Last 1 or 2 chars. If length is 4x + 1, we consume the null terminator, too.
                    if (rem > 0)
                    {
                        uint value = posDword[0];
                        if (!IsAsciiPair(value))
                            goto NotAscii;

                        // NOTE: this applies the mask for the null terminator as well, which must be in sync with the non-optimized overload when 1 or 3 chars remain.
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ (value | asciiPairToLowerMask);
                    }

                    // Making sure the last char affects the low 16 bits of the hash. It improves the quality of the hash for bitwise AND hashing.
                    if ((len & 1) == 0 && len > 0)
                        hash2 ^= ptrString[len - 1] | asciiCharToLowerMask;

                    return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);

                NotAscii:
#if NETCOREAPP3_0_OR_GREATER
                    // Using the pointer overload only in .NET Core 3+ where using Rune allows preventing a string allocation for each surrogate pairs.
                    return GetHashCodeOrdinalIgnoreCaseNonRandomizedNotAscii((char*)posDword, rem, hash1, hash2);
#else
                    return GetHashCodeOrdinalIgnoreCaseNonRandomizedNotAscii(s, len - rem, rem, hash1, hash2);
#endif
                }
            }
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseNonRandomized(string s, int offset, int length)
        {
            if (!BitConverter.IsLittleEndian
#if NETFRAMEWORK || NETSTANDARD2_0
                || EnvironmentHelper.IsPartiallyTrustedDomain
#endif
            )
            {
                return GetHashCodeOrdinalIgnoreCaseNonRandomizedCompatible(s, offset, length);
            }

            uint hash1 = StringSegmentOrdinalNonRandomizedComparer.Seed1;
            uint hash2 = StringSegmentOrdinalNonRandomizedComparer.Seed2;

            unsafe
            {
                fixed (char* ptrString = s)
                {
                    // This is a slower version of the full-string processing algorithm. Here we must not go beyond the specified section.
                    byte* pos = (byte*)(ptrString + offset);
                    char* end = (char*)pos + length - 4;

                    while (pos <= end)
                    {
                        uint value1 = pos[0].ReadUnaligned<uint>();
                        uint value2 = pos[4].ReadUnaligned<uint>();
                        if (!IsAsciiPair(value1 | value2))
                            goto NotAscii;

                        hash1 = (hash1.RotateLeft(5) + hash1) ^ (value1 | asciiPairToLowerMask);
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ (value2 | asciiPairToLowerMask);
                        pos += 8;
                    }

                    // The last 1-3 chars. Making sure that the last character makes a difference on the low 16 bits just like in the optimized version.
                    switch (length & 3)
                    {
                        case 3:
                            uint pair = pos[0].ReadUnaligned<uint>();
                            uint last = *(char*)(pos + 4);
                            if (!IsAsciiPair(pair | last))
                                goto NotAscii;

                            hash1 = (hash1.RotateLeft(5) + hash1) ^ (pair | asciiPairToLowerMask);
                            hash2 = (hash2.RotateLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                            break;

                        case 2:
                            pair = pos[0].ReadUnaligned<uint>();
                            if (!IsAsciiPair(pair))
                                goto NotAscii;

                            pair |= asciiPairToLowerMask;
                            hash2 = (hash2.RotateLeft(5) + hash2) ^ pair;
                            hash2 ^= pair >> 16;
                            break;

                        case 1:
                            last = *(char*)pos;
                            if (!IsAsciiPair(last))
                                goto NotAscii;

                            // applying asciiPairToLowerMask instead of asciiCharToLowerMask to be compatible with the optimized overload that processes the null terminator
                            hash2 = (hash2.RotateLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                            break;

                        case 0 when length > 0:
                            hash2 ^= *(char*)(pos - 2) | asciiCharToLowerMask;
                            break;
                    }

                    return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);

                NotAscii:
#if NETCOREAPP3_0_OR_GREATER
                    // Using the pointer overload only in .NET Core 3+ where using Rune allows preventing a string allocation for each surrogate pairs.
                    return GetHashCodeOrdinalIgnoreCaseNonRandomizedNotAscii((char*)pos, (int)(end + 4 - (char*)pos), hash1, hash2);
#else
                    return GetHashCodeOrdinalIgnoreCaseNonRandomizedNotAscii(s, (int)((char*)pos - ptrString), (int)(end + 4 - (char*)pos), hash1, hash2);
#endif
                }
            }
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseNonRandomizedCompatible(string s, int offset, int length)
        {
            uint hash1 = StringSegmentOrdinalNonRandomizedComparer.Seed1;
            uint hash2 = StringSegmentOrdinalNonRandomizedComparer.Seed2;

            // The fallback implementation for any endianness without using pointers. It is almost the same as GetHashCodeOrdinalIgnoreCasePartiallyTrusted,
            // but with real rotation, and with using the asciiPairToLowerMask instead of asciiCharToLowerMask even for the last single character to remain
            // in sync with the optimized version that may process the null terminator.
            int pos = offset;
            int end = pos + length - 4;
            while (pos <= end)
            {
                uint pair1 = s[pos] | ((uint)s[pos + 1] << 16);
                uint pair2 = s[pos + 2] | ((uint)s[pos + 3] << 16);
                if (!IsAsciiPair(pair1 | pair2))
                    goto NotAscii;

                hash1 = (hash1.RotateLeft(5) + hash1) ^ (pair1 | asciiPairToLowerMask);
                hash2 = (hash2.RotateLeft(5) + hash2) ^ (pair2 | asciiPairToLowerMask);
                pos += 4;
            }

            switch (length & 3)
            {
                case 3:
                    uint pair = s[pos] | ((uint)s[pos + 1] << 16);
                    uint last = s[pos + 2];
                    if (!IsAsciiPair(pair | last))
                        goto NotAscii;
                    hash1 = (hash1.RotateLeft(5) + hash1) ^ (pair | asciiPairToLowerMask);
                    hash2 = (hash2.RotateLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                    break;

                case 2:
                    pair = s[pos] | ((uint)s[pos + 1] << 16);
                    if (!IsAsciiPair(pair))
                        goto NotAscii;
                    pair |= asciiPairToLowerMask;
                    hash2 = (hash2.RotateLeft(5) + hash2) ^ pair;
                    hash2 ^= pair >> 16;
                    break;

                case 1:
                    last = s[pos];
                    if (!IsAsciiPair(last))
                        goto NotAscii;
                    hash2 = (hash2.RotateLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                    break;

                case 0 when length > 0:
                    hash2 ^= s[pos - 1] | asciiCharToLowerMask;
                    break;
            }

            return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);

        NotAscii:
            return GetHashCodeOrdinalIgnoreCaseNonRandomizedNotAscii(s, pos, end + 4 - pos, hash1, hash2);
        }

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        [MethodImpl(MethodImpl.AggressiveInlining)]
        private static int GetHashCodeOrdinalIgnoreCaseNonRandomized(ReadOnlySpan<char> s)
        {
            uint hash1 = StringSegmentOrdinalNonRandomizedComparer.Seed1;
            uint hash2 = StringSegmentOrdinalNonRandomizedComparer.Seed2;

            if (BitConverter.IsLittleEndian)
            {
                if (s.Length == 0)
                    return (int)(hash1 + unchecked(hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor));

                unsafe
                {
                    fixed (char* ptrSpan = s)
                    {
                        byte* pos = (byte*)ptrSpan;
                        char* end = (char*)pos + s.Length - 4;
                        while (pos <= end)
                        {
                            uint value1 = pos[0].ReadUnaligned<uint>();
                            uint value2 = pos[4].ReadUnaligned<uint>();
                            if (!IsAsciiPair(value1 | value2))
                                goto NotAsciiLittleEndian;

                            hash1 = (hash1.RotateLeft(5) + hash1) ^ (value1 | asciiPairToLowerMask);
                            hash2 = (hash2.RotateLeft(5) + hash2) ^ (value2 | asciiPairToLowerMask);
                            pos += 8;
                        }

                        switch (s.Length & 3)
                        {
                            case 3:
                                uint pair = pos[0].ReadUnaligned<uint>();
                                uint last = *(char*)(pos + 4);
                                if (!IsAsciiPair(pair | last))
                                    goto NotAsciiLittleEndian;

                                hash1 = (hash1.RotateLeft(5) + hash1) ^ (pair | asciiPairToLowerMask);
                                hash2 = (hash2.RotateLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                                break;

                            case 2:
                                pair = pos[0].ReadUnaligned<uint>();
                                if (!IsAsciiPair(pair))
                                    goto NotAsciiLittleEndian;

                                pair |= asciiPairToLowerMask;
                                hash2 = (hash2.RotateLeft(5) + hash2) ^ pair;
                                hash2 ^= pair >> 16;
                                break;

                            case 1:
                                last = *(char*)pos;
                                if (!IsAsciiPair(last))
                                    goto NotAsciiLittleEndian;

                                // applying asciiPairToLowerMask instead of asciiCharToLowerMask to be compatible with the optimized overload that processes the null terminator
                                hash2 = (hash2.RotateLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                                break;

                            case 0:
                                hash2 ^= *(char*)(pos - 2) | asciiCharToLowerMask;
                                break;
                        }

                        return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);

                    NotAsciiLittleEndian:
                        return GetHashCodeOrdinalIgnoreCaseNonRandomizedNotAscii((char*)pos, (int)(end + 4 - (char*)pos), hash1, hash2);
                    }
                }
            }
            else
            {
                int pos = 0;
                int end = s.Length - 4;
                while (pos <= end)
                {
                    uint pair1 = s[pos] | ((uint)s[pos + 1] << 16);
                    uint pair2 = s[pos + 2] | ((uint)s[pos + 3] << 16);
                    if (!IsAsciiPair(pair1 | pair2))
                        goto NotAscii;

                    hash1 = (hash1.RotateLeft(5) + hash1) ^ (pair1 | asciiPairToLowerMask);
                    hash2 = (hash2.RotateLeft(5) + hash2) ^ (pair2 | asciiPairToLowerMask);
                    pos += 4;
                }

                switch (s.Length & 3)
                {
                    case 3:
                        uint pair = s[pos] | ((uint)s[pos + 1] << 16);
                        uint last = s[pos + 2];
                        if (!IsAsciiPair(pair | last))
                            goto NotAscii;
                        hash1 = (hash1.RotateLeft(5) + hash1) ^ (pair | asciiPairToLowerMask);
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                        break;

                    case 2:
                        pair = s[pos] | ((uint)s[pos + 1] << 16);
                        if (!IsAsciiPair(pair))
                            goto NotAscii;
                        pair |= asciiPairToLowerMask;
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ pair;
                        hash2 ^= pair >> 16;
                        break;

                    case 1:
                        last = s[pos];
                        if (!IsAsciiPair(last))
                            goto NotAscii;
                        hash2 = (hash2.RotateLeft(5) + hash2) ^ (last | asciiPairToLowerMask);
                        break;

                    case 0 when s.Length > 0:
                        hash2 ^= s[pos - 1] | asciiCharToLowerMask;
                        break;
                }

                return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);

            NotAscii:
                unsafe
                {
                    fixed (char* ptrSpan = s)
                        return GetHashCodeOrdinalIgnoreCaseNonRandomizedNotAscii(ptrSpan + pos, end + 4 - pos, hash1, hash2);
                }
            }
        }
#endif

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        private static unsafe int GetHashCodeOrdinalIgnoreCaseNonRandomizedNotAscii(char* s, int length, uint hash1, uint hash2)
        {
            Debug.Assert(length > 0);
            bool isOdd = true;
            bool takeLast = default;
            char* end = s + length;
            while (s < end)
            {
                uint value;
                takeLast = false;
                if (Char.IsHighSurrogate(s[0]) && s + 1 < end && Char.IsLowSurrogate(s[1]))
                {
#if NETCOREAPP3_0_OR_GREATER
                    value = ((uint)Rune.ToLowerInvariant(new Rune(s[0], s[1])).Value).AsUtf16();
#else
                    // .NET Core/Standard 2.1 issue: as there is no Char.IsUpper(char, char), allocating a string for all surrogate pairs
                    string lower = new String(s, 0, 2).ToLowerInvariant();
                    value = lower[0] | (uint)lower[1] << 16;
#endif
                    s += 2;
                }
                else
                {
                    value = s[0].ToLowerOrdinal();
                    if (s + 1 < end && !Char.IsHighSurrogate(s[1]))
                    {
                        value |= (uint)s[1].ToLowerOrdinal() << 16;
                        s += 2;
                        takeLast = true;
                    }
                    else
                        s += 1;
                }

                if (isOdd)
                    hash1 = (hash1.RotateLeft(5) + hash1) ^ value;
                else
                    hash2 = (hash2.RotateLeft(5) + hash2) ^ value;
                isOdd = !isOdd;
            }

            // Applying the last non-surrogate single char to make sure that the last char affects the low 16 bits.
            if (takeLast)
                hash2 ^= end[-1].ToLowerOrdinal();
            return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);
        }
#endif

        private static int GetHashCodeOrdinalIgnoreCaseNonRandomizedNotAscii(string s, int pos, int length, uint hash1, uint hash2)
        {
            Debug.Assert(length > 0);
            bool isOdd = true;
            bool takeLast = default;
            int end = pos + length;
            while (pos < end)
            {
                uint value;
                takeLast = false;
                char c = s[pos];
                pos += 1;
                char low;
                if (Char.IsHighSurrogate(c) && pos < end && Char.IsLowSurrogate(low = s[pos]))
                {
                    pos += 1;
#if NETCOREAPP3_0_OR_GREATER
                    value = ((uint)Rune.ToLowerInvariant(new Rune(c, low)).Value).AsUtf16();
#else
                    if (Char.IsUpper(s, pos - 2))
                    {
                        string lower = new String([c, low]).ToLowerInvariant();
                        value = lower[0] | (uint)lower[1] << 16;
                    }
                    else
                        value = c | (uint)low << 16;
#endif
                }
                else
                {
                    value = c.ToLowerOrdinal();
                    if (pos < end && !Char.IsHighSurrogate(c = s[pos]))
                    {
                        pos += 1;
                        value |= (uint)c.ToLowerOrdinal() << 16;
                        takeLast = true;
                    }
                }

                if (isOdd)
                    hash1 = (hash1.RotateLeft(5) + hash1) ^ value;
                else
                    hash2 = (hash2.RotateLeft(5) + hash2) ^ value;
                isOdd = !isOdd;
            }

            // Applying the last non-surrogate single char to make sure that the last char affects the low 16 bits.
            if (takeLast)
                hash2 ^= s[pos - 1].ToLowerOrdinal();
            return (int)(hash1 + hash2 * StringSegmentOrdinalNonRandomizedComparer.Factor);
        }

        #endregion

        #endregion

        #endregion

        #region Instance Methods

        #region Public Methods

        #region StringSegment

        /// <summary>
        /// When overridden in a derived class, indicates whether two <see cref="StringSegment"/> instances are equal.
        /// </summary>
        /// <param name="x">A <see cref="StringSegment"/> to compare to <paramref name="y"/>.</param>
        /// <param name="y">A <see cref="StringSegment"/> to compare to <paramref name="x"/>.</param>
        /// <returns><see langword="true"/> if <paramref name="x"/> and <paramref name="y"/> are equal; otherwise, <see langword="false"/>.</returns>
        public abstract bool Equals(StringSegment x, StringSegment y);

        /// <summary>
        /// When overridden in a derived class, gets the hash code for the specified <see cref="StringSegment"/>.
        /// </summary>
        /// <param name="obj">The <see cref="StringSegment"/> to get the hash code for.</param>
        /// <returns>
        /// A hash code for the <see cref="StringSegment"/>, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public abstract int GetHashCode(StringSegment obj);

        /// <summary>
        /// When overridden in a derived class, compares two <see cref="StringSegment"/> instances and returns an indication of their relative sort order.
        /// </summary>
        /// <param name="x">A <see cref="StringSegment"/> to compare to <paramref name="y"/>.</param>
        /// <param name="y">A <see cref="StringSegment"/> to compare to <paramref name="x"/>.</param>
        /// <returns>
        /// A signed integer that indicates the relative order of <paramref name="x" /> and <paramref name="y" />.
        /// </returns>
        public abstract int Compare(StringSegment x, StringSegment y);

        #endregion

        #region String

        /// <summary>
        /// When overridden in a derived class, indicates whether two <see cref="string">string</see> instances are equal.
        /// </summary>
        /// <param name="x">A <see cref="string">string</see> to compare to <paramref name="y"/>.</param>
        /// <param name="y">A <see cref="string">string</see> to compare to <paramref name="x"/>.</param>
        /// <returns><see langword="true"/> if <paramref name="x"/> and <paramref name="y"/> are equal; otherwise, <see langword="false"/>.</returns>
        public abstract bool Equals(string? x, string? y);

        /// <summary>
        /// When overridden in a derived class, gets the hash code for the specified <see cref="string">string</see>.
        /// </summary>
        /// <param name="obj">The <see cref="string">string</see> to get the hash code for.</param>
        /// <returns>
        /// A hash code for the <see cref="string">string</see>, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public abstract int GetHashCode(string obj);

        /// <summary>
        /// When overridden in a derived class, compares two <see cref="string">string</see> instances and returns an indication of their relative sort order.
        /// </summary>
        /// <param name="x">A <see cref="string">string</see> to compare to <paramref name="y"/>.</param>
        /// <param name="y">A <see cref="string">string</see> to compare to <paramref name="x"/>.</param>
        /// <returns>
        /// A signed integer that indicates the relative order of <paramref name="x" /> and <paramref name="y" />.
        /// </returns>
        public abstract int Compare(string? x, string? y);

        #endregion

        #region Object

        /// <summary>
        /// Indicates whether two objects are equal.
        /// </summary>
        /// <param name="x">An object to compare to <paramref name="y"/>.</param>
        /// <param name="y">An object to compare to <paramref name="x"/>.</param>
        /// <returns><see langword="true"/> if <paramref name="x"/> and <paramref name="y"/> refer to the same object, or <paramref name="x"/> and <paramref name="y"/> are both
        /// the same type of object and those objects are equal, or both <paramref name="x"/> and <paramref name="y"/> are <see langword="null"/>; otherwise, <see langword="false"/>.</returns>
        public new bool Equals(object? x, object? y)
        {
            if (x == y)
                return true;

            StringSegment a;
            if (x == null)
                a = StringSegment.Null;
            else if (x is StringSegment ss)
                a = ss;
            else if (x is string s)
                a = s;
            else
                return x.Equals(y);

            StringSegment b;
            if (y == null)
                b = StringSegment.Null;
            else if (y is StringSegment ss)
                b = ss;
            else if (y is string s)
                b = s;
            else
                return y.Equals(x);

            return Equals(a, b);
        }

        /// <summary>
        /// Gets the hash code for the specified object.
        /// </summary>
        /// <param name="obj">An object.</param>
        /// <returns>
        /// A 32-bit signed hash code calculated from the value of the <paramref name="obj"/> parameter.
        /// </returns>
        public int GetHashCode(object obj)
        {
            // Unlike in Equals, null is not accepted here. StringSegment.Null will still work.
            if (obj == null!)
                Throw.ArgumentNullException(Argument.obj);

            return obj switch
            {
                StringSegment ss => GetHashCode(ss),
                string s => GetHashCode(s),
                _ => obj.GetHashCode()
            };
        }

        /// <summary>
        /// Compares two objects and returns an indication of their relative sort order.
        /// </summary>
        /// <param name="x">An object to compare to <paramref name="y"/>.</param>
        /// <param name="y">An object to compare to <paramref name="x"/>.</param>
        /// <returns>
        /// A signed integer that indicates the relative order of <paramref name="x" /> and <paramref name="y" />.
        /// </returns>
        public int Compare(object? x, object? y)
        {
            if (x == y)
                return 0;

            StringSegment a;
            if (x == null)
                a = StringSegment.Null;
            else if (x is StringSegment ss)
                a = ss;
            else if (x is string s)
                a = s;
            else
                return (x as IComparable)?.CompareTo(y) ?? Throw.ArgumentException<int>(Argument.x, Res.NotAnInstanceOfType(typeof(IComparable)));

            StringSegment b;
            if (y == null)
                b = StringSegment.Null;
            else if (y is StringSegment ss)
                b = ss;
            else if (y is string s)
                b = s;
            else
                return (y as IComparable)?.CompareTo(x) ?? Throw.ArgumentException<int>(Argument.y, Res.NotAnInstanceOfType(typeof(IComparable)));

            return Compare(a, b);
        }

        #endregion

        #region Span
#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER

        /// <summary>
        /// When overridden in a derived class, indicates whether two <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> instances are equal.
        /// </summary>
        /// <param name="x">A <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> to compare to <paramref name="y"/>.</param>
        /// <param name="y">A <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> to compare to <paramref name="x"/>.</param>
        /// <returns><see langword="true"/> if <paramref name="x"/> and <paramref name="y"/> are equal; otherwise, <see langword="false"/>.</returns>
        public abstract bool Equals(ReadOnlySpan<char> x, ReadOnlySpan<char> y);

        /// <summary>
        /// When overridden in a derived class, gets the hash code for the specified <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see>.
        /// </summary>
        /// <param name="obj">The <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> to get the hash code for.</param>
        /// <returns>
        /// A hash code for the <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see>, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public abstract int GetHashCode(ReadOnlySpan<char> obj);

        /// <summary>
        /// When overridden in a derived class, compares two <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> instances and returns an indication of their relative sort order.
        /// </summary>
        /// <param name="x">A <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> to compare to <paramref name="y"/>.</param>
        /// <param name="y">A <see cref="ReadOnlySpan{T}"><![CDATA[ReadOnlySpan<char>]]></see> to compare to <paramref name="x"/>.</param>
        /// <returns>
        /// A signed integer that indicates the relative order of <paramref name="x" /> and <paramref name="y" />.
        /// </returns>
        public abstract int Compare(ReadOnlySpan<char> x, ReadOnlySpan<char> y);

#endif
        #endregion

        #endregion

        #region Internal Methods

        #region StringSegment

        internal abstract bool Equals(StringSegment x, string? y);

        #endregion

        #region StringSegmentInternal

        internal abstract bool Equals(StringSegmentInternal x, string y);
        internal abstract int GetHashCode(StringSegmentInternal obj);

        #endregion

        #endregion

        #region Explicitly Implemented Interface Methods

#if NET9_0_OR_GREATER
        bool IAlternateEqualityComparer<StringSegment, string?>.Equals(StringSegment x, string? y) => Equals(x, y);
        string? IAlternateEqualityComparer<StringSegment, string?>.Create(StringSegment x) => x.ToString();

        bool IAlternateEqualityComparer<ReadOnlySpan<char>, string?>.Equals(ReadOnlySpan<char> x, string? y) => Equals(x, y);
        string IAlternateEqualityComparer<ReadOnlySpan<char>, string?>.Create(ReadOnlySpan<char> x) => x.ToString();
#endif

        #endregion

        #endregion

        #endregion
    }
}
