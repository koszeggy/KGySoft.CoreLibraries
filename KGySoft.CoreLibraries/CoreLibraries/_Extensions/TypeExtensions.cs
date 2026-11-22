#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: TypeExtensions.cs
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
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
#if NET11_0_OR_GREATER
using System.Numerics;
#endif
using System.Reflection;
#if !NETSTANDARD2_0 && !NET9_0_OR_GREATER
using System.Reflection.Emit;
#endif
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;
#if NETCOREAPP3_0_OR_GREATER
using System.Text;
#endif
using System.Threading;

using KGySoft.Collections;
using KGySoft.Reflection;

#endregion

#region Suppressions

#if !NETCOREAPP3_0_OR_GREATER
#pragma warning disable CS1574 // the documentation contains types that are not available in every target
#endif

#endregion

namespace KGySoft.CoreLibraries
{
    /// <summary>
    /// Provides extension methods for the <see cref="Type"/> type.
    /// </summary>
    public static class TypeExtensions
    {
        #region Nested Types

        #region SizeOfHelper struct
#if !NETSTANDARD2_0 && !NET9_0_OR_GREATER

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct SizeOfHelper<T> // where T : struct // ISSUE: this prevents nullable structs
        {
            #region Fields

            public T Item1;
            public T Item2;

            #endregion
        }

#endif
        #endregion

        #endregion

        #region Fields

        private static readonly string collectionGenTypeName = Reflector.ICollectionGenType.Name;

        // When adding new types maintain the following places, too:
        // - ObjectExtensions.ToInvariantStringInternal
        //   - Test: ObjectExtensionsTest.ToInvariantStringRoundtripTest
        // - StringExtensions.Parser.knownTypes
        // - StringExtensions.Parser.TryParseKnownValueType<T>
        //   - Test: StringExtensionsTest.ParseTest
        //   - Docs: StringExtensions.Parse<T> Natively supported types
        // - SpanExtensions.Parser.knownTypes
        // - SpanExtensions.Parser.TryParseKnownValueType<T>
        //   - Test: SpanExtensionsTest.ParseTest
        //   - Docs: SpanExtensions.Parse<T> Natively supported types
        // - ResXDataNode.nonCompatibleModeNativeTypes (for compatible format)
        //   - Test: ResXResourceWriterTest
        //   - Docs: ResXResourceWriter.CompatibleFormat
        // - XmlSerializerBase.GetStringValue (only special cases if needed, escapedNativelySupportedTypes)
        //   - Test: XmlSerializerTest.Tests
        //   - Docs: XmlSerializer Natively supported types
        private static readonly HashSet<Type> nativelyParsedTypes =
            new HashSet<Type>
            {
                Reflector.StringType, Reflector.CharType, Reflector.ByteType, Reflector.SByteType,
                Reflector.ShortType, Reflector.UShortType, Reflector.IntType, Reflector.UIntType, Reflector.LongType, Reflector.ULongType,
                Reflector.FloatType, Reflector.DoubleType, Reflector.DecimalType, Reflector.BoolType,
                Reflector.DateTimeType, Reflector.DateTimeOffsetType, Reflector.TimeSpanType,
                Reflector.IntPtrType, Reflector.UIntPtrType,
#if !NET35
                Reflector.BigIntegerType,
#endif
#if NETCOREAPP3_0_OR_GREATER
                Reflector.RuneType,
#endif
#if NET5_0_OR_GREATER
                Reflector.HalfType,
#endif
#if NET6_0_OR_GREATER
                Reflector.DateOnlyType,
                Reflector.TimeOnlyType,
                typeof(NFloat),
#endif
#if NET7_0_OR_GREATER
                Reflector.Int128Type,
                Reflector.UInt128Type,
#endif
#if NET11_0_OR_GREATER
                typeof(BFloat16),
                typeof(Decimal32),
                typeof(Decimal64),
                typeof(Decimal128),
#endif
            };

        private static readonly Func<Type, ThreadSafeDictionary<Type, List<Delegate>>> conversionAddValueFactory = _ => new ThreadSafeDictionary<Type, List<Delegate>> { PreserveMergedKeys = true };

        /// <summary>
        /// The conversions used in <see cref="ObjectExtensions.Convert"/> and <see cref="StringExtensions.Parse"/> methods.
        /// Main key is the target type, the inner one is the source type. The inner value is practically a stack so always the last item is active.
        /// It is a list because any conversion can be removed by the UnregisterConversion method.
        /// It is always locked manually but race conditions are practically not expected for it, especially at that deep level.
        /// </summary>
        private static ThreadSafeDictionary<Type, ThreadSafeDictionary<Type, List<Delegate>>>? registeredConversions;

#if !NET9_0_OR_GREATER
        private static LockFreeCache<Type, int>? sizeOfCache;
#endif
        private static LockFreeCache<Type, bool>? hasReferenceCache;
        private static LockFreeCache<Type, bool>? hasPointerCache;
        private static LockFreeCache<(Type GenTypeDef, TypesKey TypeArgs), Type>? genericTypeCache;
        private static LockFreeCache<(MethodInfo GenMethodDef, TypesKey TypeArgs), MethodInfo>? genericMethodsCache;
        private static LockFreeCache<Type, ConstructorInfo?>? defaultCtorCache;
        private static LockFreeCache<Type, bool>? isDefaultGetHashCodeCache;
        private static LockFreeCache<(Type, string), bool>? matchesNameCache;
        private static LockFreeCache<Type, (bool? IsDictionary, ConstructorInfo? DefaultCtor, ConstructorInfo? CollectionCtor, Type? ElementType)>? isSupportedCollectionForReflectionCache;

        // Using TypeConverterAttribute in key instead of TypeConverter because its Equals is by value
        private volatile static LockingDictionary<(Type Type, TypeConverterAttribute Converter), (TypeDescriptionProvider Provider, int Count)>? registeredTypeConverters;

        #endregion

        #region Properties

        private static ThreadSafeDictionary<Type, ThreadSafeDictionary<Type, List<Delegate>>> Conversions
        {
            get
            {
                if (registeredConversions == null)
                    Interlocked.CompareExchange(ref registeredConversions, new ThreadSafeDictionary<Type, ThreadSafeDictionary<Type, List<Delegate>>> { PreserveMergedKeys = true }, null);
                return registeredConversions;
            }
        }

        #endregion

        #region Methods

        #region Public Methods

        /// <summary>
        /// Checks whether a <paramref name="value"/> can be an instance of <paramref name="type"/> when, for example,
        /// <paramref name="value"/> is passed to a method with <paramref name="type"/> parameter type.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <param name="value">The value, whose compatibility with the <paramref name="type"/> is checked.</param>
        /// <returns><see langword="true"/> if <paramref name="value"/> can be an instance of <paramref name="type"/>; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// <para><paramref name="type"/> can be a <see cref="Nullable{T}"/> type.</para>
        /// <para>If <paramref name="type"/> is passed by reference, then the element type is checked.</para>
        /// <para>If either <paramref name="type"/> or <paramref name="value"/> is <see langword="enum"/>, then its underlying type is also accepted because both can be unboxed from an <see cref="object"/> without casting errors.</para>
        /// </remarks>
        public static bool CanAcceptValue(this Type type, object? value)
        {
            if (type == null!)
                Throw.ArgumentNullException(Argument.type);

            // checking null value: if not reference or nullable, null is wrong
            if (value == null)
                return (!type.IsValueType || type.IsNullable());

            if (type.IsInstanceOfType(value))
                return true;

            if (type.IsNullable())
                type = type.GetGenericArguments()[0];

            // if parameter is passed by reference (ref, out modifiers) the element type must be checked
            if (type.IsByRef)
                type = type.GetElementType()!;

            // getting the type of the real instance
            Type instanceType = value.GetType();

            // same types
            if (type == instanceType)
                return true;

            // ReSharper disable once PossibleNullReferenceException - false alarm due to the Nullable.GetUnderlyingType and type.GetElementType calls above
            if (type.IsAssignableFrom(instanceType))
                return true;

            // When unboxing, enums are compatible with their underlying type
            if (value is Enum && type == Enum.GetUnderlyingType(instanceType) // eg. (int)objValueContainingEnum
                || type.BaseType == Reflector.EnumType && instanceType == Enum.GetUnderlyingType(type)) // eg. (MyEnum)objValueContainingInt
                return true;

            if (type.IsPointer())
                return instanceType == Reflector.IntPtrType;

            return false;
        }

        /// <summary>
        /// Gets whether given <paramref name="type"/> is a <see cref="Nullable{T}"/> type.
        /// </summary>
        /// <param name="type">The type to check</param>
        /// <returns><see langword="true"/>, if <paramref name="type"/> is a <see cref="Nullable{T}"/> type; otherwise, <see langword="false"/>.</returns>
        public static bool IsNullable(this Type type)
        {
            if (type == null!)
                Throw.ArgumentNullException(Argument.type);
            return type.IsGenericTypeOf(Reflector.NullableType);
        }

        /// <summary>
        /// Determines whether the specified <paramref name="type"/> is an <see cref="Enum">enum</see> and <see cref="FlagsAttribute"/> is defined on it.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <returns><see langword="true"/> if <paramref name="type"/> is a flags <see cref="Enum">enum</see>; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
        public static bool IsFlagsEnum(this Type type)
        {
            if (type == null!)
                Throw.ArgumentNullException(Argument.type);
            return type.IsEnum && type.IsDefined(typeof(FlagsAttribute), false);
        }

        /// <summary>
        /// Gets whether the specified <paramref name="type"/> is a delegate.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <returns><see langword="true"/> if the specified type is a delegate; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
        public static bool IsDelegate(this Type type)
        {
            if (type == null!)
                Throw.ArgumentNullException(Argument.type);
            return type == Reflector.DelegateType || type.IsSubclassOfInternal(Reflector.DelegateType);
        }

        /// <summary>
        /// Gets whether the given <paramref name="type"/> is a generic type of the specified <paramref name="genericTypeDefinition"/>.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <param name="genericTypeDefinition">The generic type definition.</param>
        /// <returns><see langword="true"/> if the given <paramref name="type"/> is a generic type of the specified <paramref name="genericTypeDefinition"/>; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> or <paramref name="genericTypeDefinition"/> is <see langword="null"/>.</exception>
        public static bool IsGenericTypeOf(this Type type, Type genericTypeDefinition)
        {
            if (type == null!)
                Throw.ArgumentNullException(Argument.type);
            if (genericTypeDefinition == null!)
                Throw.ArgumentNullException(Argument.genericTypeDefinition);
            return type.IsConstructedGenericType() && type.GetGenericTypeDefinition() == genericTypeDefinition;
        }

        /// <summary>
        /// Gets whether the given <paramref name="type"/>, its base classes or interfaces implement the specified <paramref name="genericTypeDefinition"/>.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <param name="genericTypeDefinition">The generic type definition.</param>
        /// <returns><see langword="true"/> if the given <paramref name="type"/> implements the specified <paramref name="genericTypeDefinition"/>; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> or <paramref name="genericTypeDefinition"/> is <see langword="null"/>.</exception>
        public static bool IsImplementationOfGenericType([DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]this Type type, Type genericTypeDefinition)
            => IsImplementationOfGenericType(type, genericTypeDefinition, out var _);

        /// <summary>
        /// Gets whether the given <paramref name="type"/>, its base classes or interfaces implement the specified <paramref name="genericTypeDefinition"/>.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <param name="genericTypeDefinition">The generic type definition.</param>
        /// <param name="genericType">When this method returns <see langword="true"/>, then this parameter contains the found implementation of the specified <paramref name="genericTypeDefinition"/>.</param>
        /// <returns><see langword="true"/> if the given <paramref name="type"/> implements the specified <paramref name="genericTypeDefinition"/>; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> or <paramref name="genericTypeDefinition"/> is <see langword="null"/>.</exception>
        public static bool IsImplementationOfGenericType([DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]this Type type,
            Type genericTypeDefinition, [MaybeNullWhen(false)]out Type genericType)
        {
            if (type == null!)
                Throw.ArgumentNullException(Argument.type);
            if (genericTypeDefinition == null!)
                Throw.ArgumentNullException(Argument.genericTypeDefinition);

            genericType = null;
            if (!genericTypeDefinition.IsGenericTypeDefinition)
                return false;

            string rootName = genericTypeDefinition.Name;
            if (genericTypeDefinition.IsInterface)
            {
                foreach (Type i in type.GetInterfaces())
                {
                    if (i.Name == rootName && i.IsGenericTypeOf(genericTypeDefinition))
                    {
                        genericType = i;
                        return true;
                    }
                }

                return false;
            }

            for (Type? t = type; t is not null; t = t.BaseType)
            {
                if (t.Name == rootName && t.IsGenericTypeOf(genericTypeDefinition))
                {
                    genericType = t;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Registers a type converter for a type.
        /// </summary>
        /// <typeparam name="TConverter">The <see cref="TypeConverter"/> to be registered.</typeparam>
        /// <param name="type">The <see cref="Type"/> to be associated with the new <typeparamref name="TConverter"/>.</param>
        /// <remarks>
        /// <para>After calling this method the <see cref="TypeDescriptor.GetConverter(Type)">TypeDescriptor.GetConverter</see>
        /// method will return the converter defined in <typeparamref name="TConverter"/>.</para>
        /// <para>To remove the registered converter and restore the previous one call
        /// the <see cref="UnregisterTypeConverter{TConverter}">UnregisterTypeConverter</see> method.</para>
        /// <note>If you want to permanently set a custom converter for a type, then it is recommended to register it at the start of your application
        /// or service. It is also possible to register a converter temporarily, and then restore the previous converter by calling
        /// the <see cref="UnregisterTypeConverter{TConverter}">UnregisterTypeConverter</see> method, but then you must make sure there is no
        /// running concurrent operation on a different thread that expects to use another converter for the same type.</note>
        /// </remarks>
        [SecuritySafeCritical]
        public static void RegisterTypeConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]TConverter>(this Type type)
            where TConverter : TypeConverter
        {
            if (type == null!)
                Throw.ArgumentNullException(Argument.type);
            var attr = new TypeConverterAttribute(typeof(TConverter));

            if (registeredTypeConverters == null)
                Interlocked.CompareExchange(ref registeredTypeConverters, new(), null);

            try
            {
                registeredTypeConverters.Lock();
                var key = (type, attr);
                if (registeredTypeConverters.TryGetValue(key, out var value))
                {
                    registeredTypeConverters[key] = (value.Provider, value.Count + 1);
                    return;
                }

                registeredTypeConverters[key] = (TypeDescriptor.AddAttributes(type, attr), 1);
                TypeDescriptor.Refresh(type);
            }
            finally
            {
                registeredTypeConverters.Unlock();
            }
        }

        /// <summary>
        /// Unregisters a type converter for a type that was registered by the <see cref="RegisterTypeConverter{TConverter}">RegisterTypeConverter</see> method.
        /// </summary>
        /// <typeparam name="TConverter">The <see cref="TypeConverter"/> to be unregistered.</typeparam>
        /// <param name="type">The <see cref="Type"/> to be associated with the <typeparamref name="TConverter"/> to unregister.</param>
        /// <returns><see langword="true"/> if the type converter was successfully unregistered; <see langword="false"/> if <typeparamref name="TConverter"/>
        /// was not registered by the <see cref="RegisterTypeConverter{TConverter}">RegisterTypeConverter</see> method.</returns>
        /// <remarks>
        /// <para>After calling this method the original type converter will be restored for the specified <paramref name="type"/>.</para>
        /// <para>If <see cref="RegisterTypeConverter{TConverter}">RegisterTypeConverter</see> was called multiple times for the same <paramref name="type"/>
        /// and <typeparamref name="TConverter"/>, then this method should be also called the same number of times to restore the original converter.</para>
        /// </remarks>
        [SecuritySafeCritical]
        public static bool UnregisterTypeConverter<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]TConverter>(this Type type)
            where TConverter : TypeConverter
        {
            if (type == null!)
                Throw.ArgumentNullException(Argument.type);

            if (registeredTypeConverters == null)
                return false;

            var attr = new TypeConverterAttribute(typeof(TConverter));

            try
            {
                registeredTypeConverters.Lock();
                var key = (type, attr);
                if (!registeredTypeConverters.TryGetValue(key, out var value))
                    return false;

                if (value.Count > 1)
                {
                    registeredTypeConverters[key] = (value.Provider, value.Count - 1);
                    return true;
                }

                TypeDescriptor.RemoveProvider(value.Provider, type);
                registeredTypeConverters.Remove(key);
                TypeDescriptor.Refresh(type);
                return true;
            }
            finally
            {
                registeredTypeConverters.Unlock();
            }
        }

        /// <summary>
        /// Registers a <see cref="ConversionAttempt"/> from the specified <paramref name="sourceType"/> to <paramref name="targetType"/>.
        /// </summary>
        /// <param name="sourceType">The source <see cref="Type"/> for which the <paramref name="conversion"/> can be called.</param>
        /// <param name="targetType">The result <see cref="Type"/> that <paramref name="conversion"/> produces.</param>
        /// <param name="conversion">A <see cref="ConversionAttempt"/> delegate, which is able to perform the conversion.</param>
        /// <remarks>
        /// <para>After calling this method the <see cref="O:KGySoft.CoreLibraries.ObjectExtensions.Convert">Convert</see>/<see cref="O:KGySoft.CoreLibraries.ObjectExtensions.TryConvert">TryConvert</see>&#160;<see cref="object"/>
        /// extension methods and <see cref="O:KGySoft.CoreLibraries.StringExtensions.Parse">Parse</see>/<see cref="O:KGySoft.CoreLibraries.StringExtensions.TryParse">TryParse</see>&#160;<see cref="string"/> extension methods
        /// will be able to use the registered <paramref name="conversion"/> between <paramref name="sourceType"/> and <paramref name="targetType"/>.</para>
        /// <para>Calling the <see cref="O:KGySoft.CoreLibraries.TypeExtensions.RegisterConversion">RegisterConversion</see> methods for the same source and target types multiple times
        /// will override the old registered conversion with the new one.</para>
        /// <para><paramref name="sourceType"/> and <paramref name="targetType"/> can be interface, abstract or even a generic type definition.
        /// Preregistered conversions:
        /// <note type="tip">The registered conversions are tried to be used for intermediate conversion steps if possible. For example, if a conversion is registered from <see cref="long"/> to <see cref="IntPtr"/>,
        /// then conversions from other convertible types become automatically available using the <see cref="long"/> type as an intermediate conversion step.</note>
        /// <para>The <see cref="O:KGySoft.CoreLibraries.TypeExtensions.UnregisterConversion">UnregisterConversion</see> methods can be used to remove a registered conversion.
        /// Registered conversions can be removed in any order but always the lastly set will be the active one.</para>
        /// <note>If you want to permanently set a custom conversion, then it is recommended to register it at the start of your application
        /// or service. It is also possible to register a conversion temporarily, and then restore the previous one by calling
        /// the <see cref="O:KGySoft.CoreLibraries.TypeExtensions.UnregisterConversion">UnregisterConversion</see> methods, but then you must make sure there is no
        /// running concurrent operation on a different thread that suppose to use different conversion for the same type.</note>
        /// <list type="bullet">
        /// <item><see cref="KeyValuePair{TKey,TValue}"/> to another <see cref="KeyValuePair{TKey,TValue}"/></item>
        /// <item><see cref="KeyValuePair{TKey,TValue}"/> to <see cref="DictionaryEntry"/></item>
        /// <item><see cref="DictionaryEntry"/> to <see cref="KeyValuePair{TKey,TValue}"/></item>
        /// <item><see cref="IEnumerable{T}"/> of <see cref="char">char</see> to <see cref="IEnumerable{T}"/> of <see cref="Rune"/> (.NET Core 3.0 and above)</item>
        /// <item><see cref="IEnumerable{T}"/> of <see cref="Rune"/> to <see cref="IEnumerable{T}"/> of <see cref="char">char</see> (.NET Core 3.0 and above)</item>
        /// </list>
        /// </para>
        /// </remarks>
        public static void RegisterConversion(this Type sourceType, Type targetType, ConversionAttempt conversion)
            => DoRegisterConversion(sourceType, targetType, conversion);

        /// <summary>
        /// Registers a <see cref="Conversion"/> from the specified <paramref name="sourceType"/> to <paramref name="targetType"/>.
        /// </summary>
        /// <param name="sourceType">The source <see cref="Type"/> for which the <paramref name="conversion"/> can be called.</param>
        /// <param name="targetType">The result <see cref="Type"/> that <paramref name="conversion"/> produces.</param>
        /// <param name="conversion">A <see cref="Conversion"/> delegate, which is able to perform the conversion.</param>
        /// <remarks>
        /// <para>After calling this method the <see cref="O:KGySoft.CoreLibraries.ObjectExtensions.Convert">Convert</see>/<see cref="O:KGySoft.CoreLibraries.ObjectExtensions.TryConvert">TryConvert</see>&#160;<see cref="object"/>
        /// extension methods and <see cref="O:KGySoft.CoreLibraries.StringExtensions.Parse">Parse</see>/<see cref="O:KGySoft.CoreLibraries.StringExtensions.TryParse">TryParse</see>&#160;<see cref="string"/> extension methods
        /// will be able to use the registered <paramref name="conversion"/> between <paramref name="sourceType"/> and <paramref name="targetType"/>.</para>
        /// <para>Calling the <see cref="O:KGySoft.CoreLibraries.TypeExtensions.RegisterConversion">RegisterConversion</see> methods for the same source and target types multiple times
        /// will override the old registered conversion with the new one.</para>
        /// <para><paramref name="sourceType"/> and <paramref name="targetType"/> can be interface, abstract or even a generic type definition.
        /// Preregistered conversions:
        /// <note type="tip">The registered conversions are tried to be used for intermediate conversion steps if possible. For example, if a conversion is registered from <see cref="long"/> to <see cref="IntPtr"/>,
        /// then conversions from other convertible types become automatically available using the <see cref="long"/> type as an intermediate conversion step.</note>
        /// <para>The <see cref="O:KGySoft.CoreLibraries.TypeExtensions.UnregisterConversion">UnregisterConversion</see> methods can be used to remove a registered conversion.
        /// Registered conversions can be removed in any order but always the lastly set will be the active one.</para>
        /// <note>If you want to permanently set a custom conversion, then it is recommended to register it at the start of your application
        /// or service. It is also possible to register a conversion temporarily, and then restore the previous one by calling
        /// the <see cref="O:KGySoft.CoreLibraries.TypeExtensions.UnregisterConversion">UnregisterConversion</see> methods, but then you must make sure there is no
        /// running concurrent operation on a different thread that suppose to use different conversion for the same type.</note>
        /// <list type="bullet">
        /// <item><see cref="KeyValuePair{TKey,TValue}"/> to another <see cref="KeyValuePair{TKey,TValue}"/></item>
        /// <item><see cref="KeyValuePair{TKey,TValue}"/> to <see cref="DictionaryEntry"/></item>
        /// <item><see cref="DictionaryEntry"/> to <see cref="KeyValuePair{TKey,TValue}"/></item>
        /// <item><see cref="IEnumerable{T}"/> of <see cref="char">char</see> to <see cref="IEnumerable{T}"/> of <see cref="Rune"/> (.NET Core 3.0 and above)</item>
        /// <item><see cref="IEnumerable{T}"/> of <see cref="Rune"/> to <see cref="IEnumerable{T}"/> of <see cref="char">char</see> (.NET Core 3.0 and above)</item>
        /// </list>
        /// </para>
        /// </remarks>
        public static void RegisterConversion(this Type sourceType, Type targetType, Conversion conversion)
            => DoRegisterConversion(sourceType, targetType, conversion);

        /// <summary>
        /// Unregisters a conversion previously set by the <see cref="RegisterConversion(Type,Type,ConversionAttempt)"/> method.
        /// <br/>See the <strong>Remarks</strong> section of the <see cref="RegisterConversion(Type,Type,ConversionAttempt)"/> method for details.
        /// </summary>
        /// <param name="sourceType">The source <see cref="Type"/> of the <paramref name="conversion"/> to remove.</param>
        /// <param name="targetType">The result <see cref="Type"/> of the <paramref name="conversion"/> to remove.</param>
        /// <param name="conversion">The <see cref="ConversionAttempt"/> delegate to remove.</param>
        /// <returns><see langword="true"/> if the conversion was successfully unregistered; <see langword="false"/> if <paramref name="conversion"/>
        /// was not registered by the <see cref="RegisterConversion(Type,Type,ConversionAttempt)"/> method.</returns>
        public static bool UnregisterConversion(this Type sourceType, Type targetType, ConversionAttempt conversion)
            => DoUnregisterConversion(sourceType, targetType, conversion);

        /// <summary>
        /// Unregisters a conversion previously set by the <see cref="RegisterConversion(Type,Type,Conversion)"/> method.
        /// <br/>See the <strong>Remarks</strong> section of the <see cref="RegisterConversion(Type,Type,Conversion)"/> method for details.
        /// </summary>
        /// <param name="sourceType">The source <see cref="Type"/> of the <paramref name="conversion"/> to remove.</param>
        /// <param name="targetType">The result <see cref="Type"/> of the <paramref name="conversion"/> to remove.</param>
        /// <param name="conversion">The <see cref="Conversion"/> delegate to remove.</param>
        /// <returns><see langword="true"/> if the conversion was successfully unregistered; <see langword="false"/> if <paramref name="conversion"/>
        /// was not registered by the <see cref="RegisterConversion(Type,Type,Conversion)"/> method.</returns>
        public static bool UnregisterConversion(this Type sourceType, Type targetType, Conversion conversion)
            => DoUnregisterConversion(sourceType, targetType, conversion);

        /// <summary>
        /// Gets the name of the <paramref name="type"/> by the specified <paramref name="kind"/>.
        /// </summary>
        /// <param name="type">The type whose name is to be obtained.</param>
        /// <param name="kind">The formatting kind for the name to be retrieved.</param>
        /// <returns>The name of the <paramref name="type"/> by the specified <paramref name="kind"/>.</returns>
        /// <remarks>
        /// <para>See the values of the <see cref="TypeNameKind"/>&#160;<see langword="enum"/> for the detailed differences
        /// from <see cref="Type"/> members such as <see cref="MemberInfo.Name"/>, <see cref="Type.FullName"/> and <see cref="Type.AssemblyQualifiedName"/>.</para>
        /// <para>Unlike the <see cref="Type"/> properties, the names produced by this method are never <see langword="null"/> for runtime types.</para>
        /// <para>This method always provides parseable type names by using the <see cref="TypeNameKind.AssemblyQualifiedName"/> kind.
        /// If the type contains generic arguments or function pointers, then the result will be able to be parsed only by
        /// the <see cref="Reflector.ResolveType(string,ResolveTypeOptions)">Reflector.ResolveType</see> and <see cref="Reflector.ReformatTypeName(string,TypeNameKind)">Reflector.ReformatTypeName</see> methods.</para>
        /// </remarks>
        /// <seealso cref="TypeNameKind"/>
        /// <seealso cref="Reflector.ResolveType(string,ResolveTypeOptions)">Reflector.ResolveType</seealso>
        public static string GetName(this Type type, TypeNameKind kind)
            => TypeResolver.GetName(type, kind, null, null);

        /// <summary>
        /// Gets the name of the <paramref name="type"/> by the specified <paramref name="kind"/> using custom callbacks
        /// for resolving the assembly and type names.
        /// <br/>See the <strong>Remarks</strong> section of the <see cref="GetName(Type,TypeNameKind)"/> overload for details.
        /// </summary>
        /// <param name="type">The type whose name is to be obtained.</param>
        /// <param name="kind">The formatting kind for the name to be retrieved. Determines the fallback names if the callbacks return <see langword="null"/>,
        /// and whether the <paramref name="assemblyNameResolver"/> will be called.</param>
        /// <param name="assemblyNameResolver">If not <see langword="null"/>, then will be called when the assembly identity of a type is requested.</param>
        /// <param name="typeNameResolver">If not <see langword="null"/>, then will be called for each ultimate element type and generic type definitions from
        /// which <paramref name="type"/> consists of.</param>
        /// <returns>The name of the <paramref name="type"/> by the specified <paramref name="kind"/> using the specified custom callbacks.</returns>
        /// <seealso cref="TypeNameKind"/>
        /// <seealso cref="Reflector.ResolveType(string,ResolveTypeOptions)">Reflector.ResolveType</seealso>
        public static string GetName(this Type type, TypeNameKind kind, Func<Type, AssemblyName?>? assemblyNameResolver, Func<Type, string?>? typeNameResolver)
            => TypeResolver.GetName(type, kind, assemblyNameResolver, typeNameResolver);

        #endregion

        #region Internal Methods

        /// <summary>
        /// Gets whether <paramref name="type"/> can be parsed by the Parse methods in the <see cref="StringExtensions"/> class.
        /// </summary>
        internal static bool CanBeParsedNatively(this Type type)
            => type.IsEnum || nativelyParsedTypes.Contains(type) || type.IsRuntimeType();

        internal static Type? GetCollectionElementType([DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]this Type type)
        {
            // Array
            if (type.IsArray)
                return type.GetElementType()!;

            // not IEnumerable
            if (!typeof(IEnumerable).IsAssignableFrom(type))
                return null;

            if (type.IsImplementationOfGenericType(typeof(IEnumerable<>), out Type? genericEnumerableType))
                return genericEnumerableType.GetGenericArguments()[0];
            return typeof(IDictionary).IsAssignableFrom(type) ? typeof(DictionaryEntry)
                : type == typeof(BitArray) ? typeof(bool)
                : type == typeof(StringCollection) ? typeof(string)
                : typeof(object);
        }
        
        /// <summary>
        /// Gets whether <paramref name="type"/> is supported collection to populate by reflection.
        /// If <see langword="true"/> is returned one of the constructors are not <see langword="null"/> or <paramref name="type"/> is an array or a value type.
        /// If default constructor is used the collection still can be read-only or fixed size.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <param name="defaultCtor">The default constructor or <see langword="null"/>. Non-null is returned only if the collection can be populated as an IList or generic Collection.</param>
        /// <param name="collectionCtor">The constructor to be initialized by collection or <see langword="null"/>. Can accept list, array or dictionary of element type.</param>
        /// <param name="elementType">The element type. For non-generic collections it is <see cref="object"/>.</param>
        /// <param name="isDictionary"><see langword="true"/>&#160;<paramref name="type"/> is a dictionary.</param>
        /// <returns><see langword="true"/> if <paramref name="type"/> is a supported collection to populate by reflection; otherwise, <see langword="false"/>.</returns>
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2111:DynamicallyAccessedMembersAttributeViaReflection",
            Justification = "False alarm, GetIfSupportedCollectionForReflection is called with the type parameter, which is annotated.")]
        [RequiresDynamicCode(nameof(GetIfSupportedCollectionForReflection))]
        [RequiresUnreferencedCode(nameof(GetIfSupportedCollectionForReflection))]
        internal static bool IsSupportedCollectionForReflection([DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllConstructors | DynamicallyAccessedMembers.Interfaces)]this Type type,
            out ConstructorInfo? defaultCtor, out ConstructorInfo? collectionCtor, [MaybeNullWhen(false)]out Type elementType, out bool isDictionary)
        {
            if (isSupportedCollectionForReflectionCache == null)
            {
                Interlocked.CompareExchange(ref isSupportedCollectionForReflectionCache,
                    new LockFreeCache<Type, (bool?, ConstructorInfo?, ConstructorInfo?, Type?)>(GetIfSupportedCollectionForReflection, null, LockFreeCacheOptions.Profile128),
                    null);
            }

            var result = isSupportedCollectionForReflectionCache[type];
            defaultCtor = result.DefaultCtor;
            collectionCtor = result.CollectionCtor;
            elementType = result.ElementType;
            isDictionary = result.IsDictionary == true;
            return result.IsDictionary != null;
        }

        /// <summary>
        /// Creates an initializer collection for types for which <see cref="IsSupportedCollectionForReflection"/> returns <see langword="true"/> and returns a non-<see langword="null"/> collection initializer constructor.
        /// After the collection is populated call <see cref="EnumerableExtensions.AdjustInitializerCollection"/> before calling the constructor.
        /// </summary>
        [RequiresDynamicCode(nameof(GetGenericType))]
        [RequiresUnreferencedCode(nameof(GetGenericType))]
        internal static IEnumerable CreateInitializerCollection([DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllConstructors)]this Type collectionElementType, bool isDictionary)
            => isDictionary
                ? (IEnumerable)(collectionElementType.IsGenericType
                    ? CreateInstanceAccessor.GetAccessor(Reflector.DictionaryGenType.GetGenericType(collectionElementType.GetGenericArguments())).CreateInstance()
                    : new Dictionary<object, object>())
                : (IEnumerable)CreateInstanceAccessor.GetAccessor(Reflector.ListGenType.GetGenericType(collectionElementType)).CreateInstance();

        /// <summary>
        /// Gets whether given type is a collection type and is capable to add/remove/clear items
        /// either by generic or non-generic way.
        /// </summary>
        /// <param name="type">The type to test</param>
        /// <returns>True if <paramref name="type"/> is a collection type: implements <see cref="IList"/> or <see cref="ICollection{T}"/></returns>
        internal static bool IsCollection([DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]this Type type)
        {
            return Reflector.IListType.IsAssignableFrom(type) || Reflector.IDictionaryType.IsAssignableFrom(type)
                || type.IsGenericTypeOf(Reflector.ICollectionGenType) || type.GetInterfaces().Any(i => i.Name == collectionGenTypeName && i.IsGenericTypeOf(Reflector.ICollectionGenType));
        }

        /// <summary>
        /// Gets whether given instance of type is a non-read-only collection
        /// either by generic or non-generic way.
        /// </summary>
        /// <param name="type">The type to test</param>
        /// <param name="instance">The object instance to test</param>
        /// <returns><see langword="true"/> if <paramref name="type"/> is a collection type: implements <see cref="IList"/> or <see cref="ICollection{T}"/> and <c><paramref name="instance"/>.IsReadOnly</c> returns <see langword="false"/>.</returns>
        [RequiresUnreferencedCode("IsGenericReadWriteCollection")]
        internal static bool IsReadWriteCollection([DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]this Type type, object? instance)
        {
            if (instance == null)
                return false;

            if (!type.IsInstanceOfType(instance))
                Throw.ArgumentException(Argument.instance, Res.NotAnInstanceOfType(type));

            // not instance is IList test because type could be even object
            if (Reflector.IListType.IsAssignableFrom(type) && instance is IList list)
                return !list.IsReadOnly;
            if (Reflector.IDictionaryType.IsAssignableFrom(type))
                return !((IDictionary)instance).IsReadOnly;

            return IsGenericReadWriteCollection(type, instance);
        }

        /// <summary>
        /// Almost the same as <see cref="IsReadWriteCollection"/> but returns false for fixed size collections making sure that Add/Clear methods work.
        /// </summary>
        [RequiresUnreferencedCode("IsGenericReadWriteCollection")]
        internal static bool IsPopulatableCollection([DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]this Type type, object? instance)
        {
            if (instance == null)
                return false;

            if (!type.IsInstanceOfType(instance))
                Throw.ArgumentException(Argument.instance, Res.NotAnInstanceOfType(type));

            // not instance is IList test because type could be even object
            if (Reflector.IListType.IsAssignableFrom(type) && instance is IList list)
                return !list.IsReadOnly && !list.IsFixedSize;
            if (Reflector.IDictionaryType.IsAssignableFrom(type))
                return !((IDictionary)instance).IsReadOnly;

            return IsGenericReadWriteCollection(type, instance);
        }

        [UnconditionalSuppressMessage("TrimAnalysis", "IL2070:TypeDynamicallyAccessedMemberTypesAnnotationMismatch",
            Justification = "We could annotate the lambda parameter accordingly, but that would then cause IL2111. And the type parameter of the wrapper method is annotated anyway.")]
        internal static ConstructorInfo? GetDefaultConstructor([DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllConstructors)]this Type type)
        {
            if (defaultCtorCache == null)
            {
                Interlocked.CompareExchange(ref defaultCtorCache,
                    new LockFreeCache<Type, ConstructorInfo?>(t => t.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null),
                        null, LockFreeCacheOptions.Profile128), null);
            }

            return defaultCtorCache[type];
        }

        internal static bool CanBeCreatedWithoutParameters([DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllConstructors)]this Type type)
            => type.IsValueType || type.GetDefaultConstructor() != null;

        /// <summary>
        /// Gets the size of a type in a nongeneric way. 
        /// </summary>
        /// <param name="type">The type to get the size of.</param>
        /// <param name="allowEstimation">When <see langword="true"/>, the result must not be trusted as the managed size of the type.
        /// When <see langword="false"/>, and the actual managed runtime size cannot be determined on the current platform, the result will be 0.</param>
        /// <returns>The size of the type, or 0 if the actual managed runtime size cannot be determined on the current platform, and <paramref name="allowEstimation"/> is <see langword="false"/>.</returns>
        [MethodImpl(MethodImpl.AggressiveInlining)]
#if !NET9_0_OR_GREATER
        [RequiresDynamicCode(nameof(GetSize))]
#endif
        internal static int SizeOf(this Type type, bool allowEstimation)
        {
#if NET9_0_OR_GREATER
            return RuntimeHelpers.SizeOf(type.TypeHandle);
#else
            if (sizeOfCache == null)
                Interlocked.CompareExchange(ref sizeOfCache, new LockFreeCache<Type, int>(GetSize, null, LockFreeCacheOptions.Profile128), null);

            int result = sizeOfCache[type];
            return result > 0 ? result
                : allowEstimation ? -result
                : 0;
#endif
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        [RequiresDynamicCode("In native AOT mode the generic RuntimeHelpers.IsReferenceOrContainsReferences<T>() is called by reflection for non-primitive types.")]
        internal static bool IsManaged(this Type type)
        {
            if (hasReferenceCache == null)
                Interlocked.CompareExchange(ref hasReferenceCache, new LockFreeCache<Type, bool>(GetHasReference, null, LockFreeCacheOptions.Profile128), null);
            return hasReferenceCache[type];
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2026:RequiresUnreferencedCode", Justification = "This method is not called in AOT mode.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2067:TargetArgumentDynamicallyAccessedMemberTypesAnnotationMismatch", Justification = "This method is not called in AOT mode.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL3050:RequiresDynamicCode", Justification = "This method is not called in AOT mode.")]
        internal static bool HasReferenceOrPointer(this Type type)
        {
            Debug.Assert(RuntimeFeature.IsDynamicCodeSupported, "In AOT mode HasReferenceOrPointer should not be used");
            if (type.IsManaged())
                return true;

            if (hasPointerCache == null)
                Interlocked.CompareExchange(ref hasPointerCache, new LockFreeCache<Type, bool>(GetHasPointer, null, LockFreeCacheOptions.Profile16), null);
            return hasPointerCache[type];
        }

        internal static IList<Delegate> GetConversions([DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]this Type sourceType,
            [DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]Type targetType, bool? exactMatch)
        {
            // the exact match first
            ThreadSafeDictionary<Type, ThreadSafeDictionary<Type, List<Delegate>>>? conv = registeredConversions;
            if (conv == null)
                return Reflector.EmptyArray<Delegate>();

            Delegate? exactConversion = null;
            if (exactMatch != false)
            {
                if (conv.TryGetValue(targetType, out ThreadSafeDictionary<Type, List<Delegate>>? conversionsOfTarget)
                    && conversionsOfTarget.TryGetValue(sourceType, out List<Delegate>? conversionsOfSource))
                {
                    lock (conversionsOfSource)
                    {
                        if (conversionsOfSource.Count > 0)
                        {
                            exactConversion = conversionsOfSource[conversionsOfSource.Count - 1];
                            if (exactMatch == true)
                                return [exactConversion];
                        }
                    }
                }
            }

            if (exactMatch == true)
                return Reflector.EmptyArray<Delegate>();

            var result = new List<Delegate>();
            if (exactConversion != null)
                result.Add(exactConversion);

            // non-exact matches: targets can match generic type, sources can match also interfaces and abstract types
            foreach (KeyValuePair<Type, ThreadSafeDictionary<Type, List<Delegate>>> conversionsForTarget in conv)
            {
                if (conversionsForTarget.Key.IsAssignableFrom(targetType) || targetType.IsImplementationOfGenericType(conversionsForTarget.Key))
                {
                    bool exactTarget = targetType == conversionsForTarget.Key;
                    foreach (KeyValuePair<Type, List<Delegate>> conversionsForSource in conversionsForTarget.Value)
                    {
                        if (exactTarget && conversionsForSource.Key == sourceType)
                            continue;
                        if (conversionsForSource.Key.IsAssignableFrom(sourceType) || sourceType.IsImplementationOfGenericType(conversionsForSource.Key))
                        {
                            lock (conversionsForSource.Value)
                            {
                                if (conversionsForSource.Value.Count > 0)
                                    result.Add(conversionsForSource.Value[conversionsForSource.Value.Count - 1]);
                            }
                        }
                    }
                }
            }

            return result;
        }

        internal static ICollection<Type> GetConversionSourceTypes(this Type targetType)
        {
            ThreadSafeDictionary<Type, ThreadSafeDictionary<Type, List<Delegate>>>? conv = registeredConversions;
            return conv == null ? Type.EmptyTypes
                : conv.TryGetValue(targetType, out var conversionsForTarget) ? conversionsForTarget.Keys
                : Type.EmptyTypes;
        }

        internal static ICollection<Type> GetNonExactConversionIntermediateTypes([DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]this Type sourceType,
            [DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]Type targetType)
        {
            var result = new HashSet<Type>();

            // iterating all conversions and adding possible intermediate types
            foreach (KeyValuePair<Type, ThreadSafeDictionary<Type, List<Delegate>>> conversionsForTarget in Conversions)
            {
                // skipping if key is the exact targetType (those conversions are returned by GetConversionSourceTypes)
                if (targetType == conversionsForTarget.Key)
                    continue;

                // non-exact target is compatible with target type: adding all sources
                if (conversionsForTarget.Key.IsAssignableFrom(targetType) || targetType.IsImplementationOfGenericType(conversionsForTarget.Key))
                {
                    result.AddRange(conversionsForTarget.Value.Keys);
                    continue;
                }

                // iterating the sources of the current target type and adding the non-exact target type if there is at least one match
                // ReSharper disable once LoopCanBeConvertedToQuery - performance, sparing an enumerator and delegate allocation
                foreach (KeyValuePair<Type, List<Delegate>> conversionsForSource in conversionsForTarget.Value)
                {
                    if (conversionsForSource.Key.IsAssignableFrom(sourceType) || sourceType.IsImplementationOfGenericType(conversionsForSource.Key))
                    {
                        result.Add(conversionsForTarget.Key);
                        break;
                    }
                }
            }

            // At last, we add the string type as an ultimate fallback. We exploit here that HashSet preserves order if there was no deletion so
            // string will be tried lastly, unless it was already added by the registered conversions.
            result.Add(Reflector.StringType);
            return result;
        }

        [RequiresDynamicCode(nameof(CreateGenericType))]
        [RequiresUnreferencedCode(nameof(CreateGenericType))]
        internal static Type GetGenericType(this Type genTypeDef, params Type[] typeArgs)
        {
            Debug.Assert(!typeArgs.IsNullOrEmpty());
            if (genericTypeCache == null)
                Interlocked.CompareExchange(ref genericTypeCache, new LockFreeCache<(Type, TypesKey), Type>(CreateGenericType, null, LockFreeCacheOptions.Profile256), null);
            return genericTypeCache[(genTypeDef, new TypesKey(typeArgs))];
        }

        [UnconditionalSuppressMessage("TrimAnalysis", "IL2026:RequiresUnreferencedCode", Justification = "It handles if the type is not available.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL3050:RequiresDynamicCode", Justification = "It handles if the type is not available")]
        internal static Type? TryGetGenericType(this Type genTypeDef, params Type[] typeArgs)
        {
            try
            {
                return genTypeDef.GetGenericType(typeArgs);
            }
            catch (Exception e) when (!e.IsCritical())
            {
                return null;
            }
        }

        [RequiresDynamicCode(nameof(CreateGenericMethod))]
        [RequiresUnreferencedCode(nameof(CreateGenericMethod))]
        internal static MethodInfo GetGenericMethod(this MethodInfo genMethodDef, params Type[] typeArgs)
        {
            Debug.Assert(!typeArgs.IsNullOrEmpty());
            if (genericMethodsCache == null)
                Interlocked.CompareExchange(ref genericMethodsCache, new LockFreeCache<(MethodInfo, TypesKey), MethodInfo>(CreateGenericMethod, null, LockFreeCacheOptions.Profile128), null);
            return genericMethodsCache[(genMethodDef, new TypesKey(typeArgs))];
        }

        /// <summary>
        /// Similar to the public <see cref="IsImplementationOfGenericType(Type,Type,out Type)"/> but:
        /// - Only subclass check
        /// - type can be constructed generic or generic type definition
        /// - The returned genericType can be either constructed (if type was constructed) or genericTypeDefinition
        /// </summary>
        internal static bool IsSubclassOfGeneric(this Type type, Type genericTypeDefinition, [MaybeNullWhen(false)]out Type genericType)
        {
            Debug.Assert(genericTypeDefinition.IsGenericTypeDefinition);
            string rootName = genericTypeDefinition.Name;
            for (Type? t = type.BaseType; t is not null; t = t.BaseType)
            {
                if (t.Name == rootName && t.IsGenericType && t.GetGenericTypeDefinition() == genericTypeDefinition)
                {
                    genericType = t;
                    return true;
                }
            }

            genericType = null;
            return false;
        }

        internal static bool IsZeroBasedArray(this Type type)
        {
            if (type == null!)
                Throw.ArgumentNullException(Argument.type);

#if NETFRAMEWORK
            return type.IsSzArray();
#elif NETSTANDARD2_0
            return type.IsArray && type.Name.EndsWith("[]", StringComparison.Ordinal);
#else
            return type.IsSZArray;
#endif
        }

        internal static Type GetRootType(this Type type)
        {
            if (type == null!)
                Throw.ArgumentNullException(Argument.type);

            while (type.HasElementType)
                type = type.GetElementType()!;
            if (type.IsConstructedGenericType())
                type = type.GetGenericTypeDefinition();
            return type;
        }

        internal static bool IsRuntimeType(this Type type)
        {
            if (type == Reflector.RuntimeType)
                return true;

#if (NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER) && !NET9_0_OR_GREATER
            // In AOT mode instead of System.RuntimeType there might be a lot of different actual types, e.g. in .NET 8.0 there are NativeFormatRuntimeNamedTypeInfo (for simple root types and generic type definitions),
            // RuntimeConstructedGenericTypeInfo, RuntimeByRefTypeInfo, RuntimePointerTypeInfo, RuntimeArrayTypeInfo, NativeFormatRuntimeGenericParameterTypeInfoForTypes and NativeFormatRuntimeGenericParameterTypeInfoForMethods.
            if (!RuntimeFeature.IsDynamicCodeSupported)
            {
                return type == Reflector.RuntimeTypeAot || type == Reflector.RuntimeTypeGeneric || type == Reflector.RuntimeTypeArray || type == Reflector.RuntimeTypeByRef || type == Reflector.RuntimeTypePointer
                    || type == Reflector.RuntimeTypeGenericTypeArg || type == Reflector.RuntimeTypeGenericMethodArg
#if NET8_0
                    || type == Reflector.RuntimeTypeFunctionPointer
#endif
                    ;
            }
#endif

            return false;
        }

        [MethodImpl(MethodImpl.AggressiveInlining)]
        internal static bool IsConstructedGenericType(this Type type) =>
#if NET35 || NET40
            type.IsGenericType && !type.IsGenericTypeDefinition;
#else
            type.IsConstructedGenericType;
#endif

        internal static bool IsPointer(this Type type) => type.IsPointer || type.IsFunctionPointer();

#if NET8_0_OR_GREATER
        internal static bool IsFunctionPointer(this Type type) => type.IsFunctionPointer;
#else
        internal static bool IsFunctionPointer(this Type type) => false;
#endif

        [SecuritySafeCritical]
        internal static object? GetDefaultValue([DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllConstructors)]this Type type) => type.IsValueType
            // Trying to avoid executing possible existing parameterless struct constructor
            ? Reflector.TryCreateUninitializedObject(type, out object? result) ? result : Activator.CreateInstance(type)
            : null;

        internal static bool IsSignedIntegerType(this Type type)
        {
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.SByte:
                case TypeCode.Int16:
                case TypeCode.Int32:
                case TypeCode.Int64:
                    return true;
                default:
                    return false;
            }
        }

        internal static ulong GetSizeMask(this Type type)
        {
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Boolean:
                case TypeCode.Byte:
                case TypeCode.SByte:
                    return Byte.MaxValue;
                case TypeCode.Char:
                case TypeCode.Int16:
                case TypeCode.UInt16:
                    return UInt16.MaxValue;
                case TypeCode.Int32:
                case TypeCode.UInt32:
                    return UInt32.MaxValue;
                case TypeCode.Int64:
                case TypeCode.UInt64:
                    return UInt64.MaxValue;
                default:
                    return Throw.InternalError<ulong>($"Unexpected enum base type code: {Type.GetTypeCode(type)}");
            }
        }

        [UnconditionalSuppressMessage("TrimAnalysis", "IL2070:TypeDynamicallyAccessedMemberTypesAnnotationMismatch",
            Justification = "If an overridden GetHashCode is trimmed in AOT mode, it means the type is actually not used in a hashing collection, in which case this method is not called. " +
                "Annotating by PublicMethods (along with the TKey arguments in the collections) would cause analyzer problems if the key is Type.")]
        internal static bool IsDefaultGetHashCode(this Type type)
        {
            #region Local Methods

            static bool LoadCacheItem(Type t)
            {
                if (!t.IsClass || !t.IsSealed)
                    return false;
                return t.GetMethod(nameof(GetHashCode), Type.EmptyTypes)?.DeclaringType == Reflector.ObjectType;
            }

            #endregion

            if (isDefaultGetHashCodeCache == null)
            {
                Interlocked.CompareExchange(ref isDefaultGetHashCodeCache,
                    new LockFreeCache<Type, bool>(LoadCacheItem, null, LockFreeCacheOptions.Profile128),
                    null);
            }

            return isDefaultGetHashCodeCache[type];
        }

        internal static IEnumerable<Type> GetNativelyParsedTypes() => nativelyParsedTypes;

        /// <summary>
        /// Gets whether name matches the type. Partial assembly match is not allowed because for now this is used in safeMode only.
        /// Otherwise, AssemblyResolver.IdentityMatches could be used as a fallback.
        /// Checks AssemblyQualifiedName, pure FullName for core types and considers possible forwarded identity.
        /// </summary>
        internal static bool MatchesName(this Type type, string? name)
        {
            if (name == null)
                return false;

            if (matchesNameCache == null)
            {
                Interlocked.CompareExchange(ref matchesNameCache,
                    new LockFreeCache<(Type, string), bool>(IsNameMatch, null, LockFreeCacheOptions.Profile128),
                    null);
            }

            return matchesNameCache[(type, name)];
        }

        internal static bool IsSubclassOfInternal(this Type @this, Type baseTypeCandidate)
        {
#if !NETFRAMEWORK
            return @this.IsSubclassOf(baseTypeCandidate);
#else
            if (!EnvironmentHelper.IsMono)
                return @this.IsSubclassOf(baseTypeCandidate);

            // On Mono IsSubclassOf may cause a stack overflow in unmanaged code if @this has a function pointer field
            for (Type? t = @this.BaseType; t != null; t = t.BaseType)
            {
                if (t == baseTypeCandidate)
                    return true;
            }

            return false;
#endif
        }

        internal static bool IsAssignableFromInternal(this Type @this, Type? candidate)
        {
#if !NETFRAMEWORK
            return @this.IsAssignableFrom(candidate);
#else
            if (!EnvironmentHelper.IsMono)
                return @this.IsAssignableFrom(candidate);

            // On Mono IsAssignableFromInternal may cause a stack overflow in unmanaged code if @this has a function pointer field
            if (candidate == null)
                return false;
            if (@this == candidate)
                return true;
            Type underlyingSystemType = @this.UnderlyingSystemType;
            if (underlyingSystemType != @this)
                return underlyingSystemType.IsAssignableFromInternal(candidate);
            if (candidate.IsSubclassOfInternal(@this))
                return true;
            if (@this.IsInterface)
                return candidate.ImplementsInterface(@this);
            if (!@this.IsGenericParameter)
                return false;

            foreach (Type parameterConstraint in @this.GetGenericParameterConstraints())
            {
                if (!parameterConstraint.IsAssignableFromInternal(candidate))
                    return false;
            }

            return true;
#endif
        }

#if NETFRAMEWORK
        internal static bool ImplementsInterface(this Type @this, Type interfaceType)
        {
            for (Type? type = @this; type != null; type = type.BaseType)
            {
                Type[] interfaces = type.GetInterfaces();
                foreach (Type i in interfaces)
                {
                    if (i == interfaceType || i.ImplementsInterface(interfaceType))
                        return true;
                }
            }

            return false;
        }
#endif

#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
        /// <summary>
        /// Ensures the type in native AOT mode (expected to be called on a typeof() expression).
        /// The call itself is a NOP, and will be eliminated by the compiler (except the .NET Framework JIT compiler in 32 bit mode, so always called in #if to exclude .NET Framework).
        /// </summary>
        internal static void EnsureType(this Type type) { } 
#endif

        [UnconditionalSuppressMessage("TrimAnalysis", "IL3050:RequiresDynamicCode", Justification = "IsManaged is not called in AOT mode.")]
        internal static bool CanOmitCloning(this Type type)
            => type.IsPrimitive
            || type == Reflector.StringType
            || type.IsEnum
            || type.IsDelegate()
            || type.IsRuntimeType()
            || (RuntimeFeature.IsDynamicCodeSupported && !type.IsManaged()); // in AOT mode not checking IsManaged because IsReferenceOrContainsReferences<T> may fail for internal types

        #endregion

        #region Private Methods

        [RequiresDynamicCode("MakeArrayType, GetGenericType")]
        [RequiresUnreferencedCode("GetGenericType")]
        private static (bool? IsDictionary, ConstructorInfo? DefaultCtor, ConstructorInfo? CollectionCtor, Type? ElementType) GetIfSupportedCollectionForReflection(
            [DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllConstructors | DynamicallyAccessedMembers.Interfaces)]Type type)
        {
            // If IsDictionary is null, the result is not a supported collection, though element type and the constructors still can be retrieved.
            (bool? IsDictionary, ConstructorInfo? DefaultCtor, ConstructorInfo? CollectionCtor, Type? ElementType) result = default;

            // is IEnumerable
            if (!Reflector.IEnumerableType.IsAssignableFrom(type) || type.IsAbstract)
                return result;

            result.ElementType = type.GetCollectionElementType()!;

            // Array
            if (type.IsArray)
            {
                result.IsDictionary = false;
                return result;
            }

            try
            {
                result.IsDictionary = Reflector.IDictionaryType.IsAssignableFrom(type) || type.IsImplementationOfGenericType(Reflector.IDictionaryGenType);
                bool isPopulatableCollection = type.IsCollection();
                foreach (ConstructorInfo ctor in type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    ParameterInfo[] args = ctor.GetParameters();

                    // default constructor is ignored for non-populatable collections
                    if (args.Length == 0 && isPopulatableCollection)
                    {
                        result.DefaultCtor = ctor;
                        if (result.CollectionCtor is not null)
                            return result;
                    }
                    else if (args.Length == 1 && result.CollectionCtor is null)
                    {
                        Type paramType = args[0].ParameterType;

                        // Excluding string as it is also IEnumerable<char>.
                        if (paramType == Reflector.StringType)
                            continue;

                        // collectionCtor is OK if it can accept array or list of element type or dictionary of object or specified key-value element type
                        if (!result.IsDictionary.Value && (paramType.IsAssignableFrom(result.ElementType.MakeArrayType())
                                || paramType.IsAssignableFrom(Reflector.ListGenType.GetGenericType(result.ElementType)))
                            || result.IsDictionary.Value && paramType.IsAssignableFrom(Reflector.DictionaryGenType.GetGenericType(result.ElementType.IsGenericType
                                ? result.ElementType.GetGenericArguments()
                                : [Reflector.ObjectType, Reflector.ObjectType])))
                        {
                            result.CollectionCtor = ctor;
                            if (result.DefaultCtor is not null)
                                return result;
                        }
                    }
                }

                // We did not find both constructors. The type can be treated as a supported collection if it is populatable and has default ctor or when it has a collection ctor.
                if (!(isPopulatableCollection && (result.DefaultCtor is not null || type.IsValueType) || result.CollectionCtor is not null))
                    result.IsDictionary = null;
                return result;
            }
            catch (Exception e) when (!e.IsCriticalOr(RuntimeFeature.IsDynamicCodeSupported))
            {
                // If there is an error in AOT mode we simply report that the collection is not supported by reflection
                return default;
            }
        }

        [UnconditionalSuppressMessage("TrimAnalysis", "IL2026:RequiresUnreferencedCode",
            Justification = "ResolveType is used only for parsing, DoResolveType never returns null, so no actual type resolve happens.")]
        private static bool IsNameMatch((Type, string) key)
        {
            (Type type, string name) = key;
            string? aqn = type.AssemblyQualifiedName;

            // trivial match
            if (aqn == name)
                return true;

            // the type contains open generic parameters
            if (aqn == null)
                return false;

            // using TypeResolver just to parse the type name for possible generic types, but we do the actual resolve by ourselves
            var expectedTypes = new HashSet<Type>();
            AddExpectedTypes(type, expectedTypes);
            return TypeResolver.ResolveType(name, DoResolveType, ResolveTypeOptions.None) == type;

            #region LocalMethods

            static void AddExpectedTypes(Type type, ICollection<Type> expectedTypes)
            {
                while (type.HasElementType)
                    type = type.GetElementType()!;

                if (!type.IsConstructedGenericType())
                {
                    expectedTypes.Add(type);
                    return;
                }

                expectedTypes.Add(type.GetGenericTypeDefinition());
                foreach (Type genericArgument in type.GetGenericArguments())
                    AddExpectedTypes(genericArgument, expectedTypes);
            }

            // Never returning null to prevent the fallback to take over.
            // Thrown exceptions are suppressed by TypeResolver because no ThrowError flag is used
            Type DoResolveType(AssemblyName? asmName, string typeName)
            {
                // throwing an exception for unexpected types
                Type expectedType = expectedTypes.First(t => t.FullName == typeName);

                string? actualAsmName = expectedType.Assembly.FullName;
                if (actualAsmName == null)
                    throw new InvalidOperationException();

                // Only full name is specified: accepting only for core libraries
                if (asmName == null)
                {
                    if (AssemblyResolver.IsCoreLibAssemblyName(actualAsmName) || AssemblyResolver.GetForwardedAssemblyName(expectedType).IsCoreIdentity)
                        return expectedType;
                    throw new InvalidOperationException();
                }

                if (AssemblyResolver.IdentityMatches(new AssemblyName(actualAsmName), asmName, true))
                    return expectedType;

                var forwardedName = AssemblyResolver.GetForwardedAssemblyName(expectedType);
                if (forwardedName.ForwardedAssemblyName == null
                    ? forwardedName.IsCoreIdentity && AssemblyResolver.IsCoreLibAssemblyName(asmName.FullName)
                    : AssemblyResolver.IdentityMatches(new AssemblyName(forwardedName.ForwardedAssemblyName), asmName, true))
                {
                    return expectedType;
                }

                throw new InvalidOperationException();
            }

            #endregion
        }

        [RequiresUnreferencedCode("GetProperty")] // [DynamicDependency] may help, only if the element type is also preserved
        [DynamicDependency(nameof(ICollection<>.IsReadOnly), typeof(ICollection<>))]
        private static bool IsGenericReadWriteCollection([DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]Type type,
            object instance)
        {
            foreach (Type i in new[] { type }.Concat(type.GetInterfaces())) // including self type
            {
                if (i.Name != collectionGenTypeName)
                    continue;
                if (i.IsGenericTypeOf(Reflector.ICollectionGenType))
                {
                    PropertyInfo? pi = i.GetProperty(nameof(ICollection<>.IsReadOnly));
                    return (bool?)pi?.Get(instance) == false;
                }
            }

            return false;
        }

        private static void DoRegisterConversion(Type sourceType, Type targetType, Delegate conversion)
        {
            if (sourceType == null!)
                Throw.ArgumentNullException(Argument.sourceType);
            if (targetType == null!)
                Throw.ArgumentNullException(Argument.targetType);
            if (conversion == null!)
                Throw.ArgumentNullException(Argument.conversion);

            List<Delegate> conversionsForSource = Conversions
                .GetOrAdd(targetType, conversionAddValueFactory)
                .GetOrAdd(sourceType, _ => new List<Delegate>(1));

            lock (conversionsForSource)
                conversionsForSource.Add(conversion);
        }

        private static bool DoUnregisterConversion(this Type sourceType, Type targetType, Delegate conversion)
        {
            if (sourceType == null!)
                Throw.ArgumentNullException(Argument.sourceType);
            if (targetType == null!)
                Throw.ArgumentNullException(Argument.targetType);
            if (conversion == null!)
                Throw.ArgumentNullException(Argument.conversion);

            if (registeredConversions?.TryGetValue(targetType, out ThreadSafeDictionary<Type, List<Delegate>>? conversionsForTarget) != true
                || !conversionsForTarget!.TryGetValue(sourceType, out List<Delegate>? conversionsForSource))
            {
                return false;
            }

            lock (conversionsForSource)
            {
                var i = conversionsForSource.LastIndexOf(conversion);
                if (i < 0)
                    return false;

                // never removing the list itself
                conversionsForSource.RemoveAt(i);
                return true;
            }
        }


#if !NET9_0_OR_GREATER
        [SecuritySafeCritical]
        [RequiresDynamicCode("Array.CreateInstance, GetSizeComplex")]
        private static int GetSize(Type type)
        {
            if (!type.IsValueType)
                return IntPtr.Size;

            if (type.IsPrimitive)
                return Buffer.ByteLength(Array.CreateInstance(type, 1));

#if NETSTANDARD2_0
            return GetSizeFallback(type);
#else

#if NETFRAMEWORK
            if (EnvironmentHelper.IsPartiallyTrustedDomain)
                return GetSizeFallback(type);
#endif
            // If TypedReference layout is not recognized on current platform, then using a slow/unreliable fallback
            return !Reflector.CanUseTypedReference ? GetSizeFallback(type) : GetSizeComplex(type);
#endif
        }

#if !NETSTANDARD2_0
        [SecurityCritical]
#if NETFRAMEWORK
        [MethodImpl(MethodImplOptions.NoInlining)]
#endif
        [RequiresDynamicCode("typeof(SizeOfHelper<>).MakeGenericType(type)")]
        private static int GetSizeComplex(Type type)
        {
            try
            {
                // Non-primitive struct: measuring the distance between two elements in a packed struct.
                // Unlike in Reflector<T> we cannot use an array here because we cannot obtain the address of the non strongly-typed items.
                Type helperType = typeof(SizeOfHelper<>).MakeGenericType(type); // not GetGenericType because GetSize result is also cached
                object instance = Activator.CreateInstance(helperType)!;

                // Pinning the created boxed object (not using GCHandle.Alloc because it is very slow and fails for non-blittable structs)
                // NOTE: would not be needed if we could access the ref byte of a field or non-generic array element so we could use Unsafe.ByteOffset
                unsafe
                {
                    fixed (byte* _ = &Reflector.GetRawData(instance))
                    {
                        // Now we can access the address of the fields safely. MakeTypedReference works here because primitive types are handled in the caller
                        TypedReference refItem1 = TypedReference.MakeTypedReference(instance, [helperType.GetField(nameof(SizeOfHelper<>.Item1))!]);
                        TypedReference refItem2 = TypedReference.MakeTypedReference(instance, [helperType.GetField(nameof(SizeOfHelper<>.Item2))!]);
                        Debug.Assert(__reftype(refItem1) == type && __reftype(refItem2) == type);

                        return (int)(Reflector.GetValueAddress(refItem2) - Reflector.GetValueAddress(refItem1));
                    }
                }
            }
            catch (Exception e) when (!e.IsCriticalOr(RuntimeFeature.IsDynamicCodeSupported))
            {
                return GetSizeFallback(type);
            }
        }
#endif

        [SecurityCritical]
        [RequiresDynamicCode("DynamicMethod, Marshal.SizeOf")]
        private static int GetSizeFallback(Type type)
        {
            Debug.Assert(type.IsValueType);
#if NETSTANDARD2_0
            if (!EnvironmentHelper.IsPartiallyTrustedDomain)
                return (int)typeof(Reflector<>).GetPropertyValue(type, nameof(Reflector<>.SizeOf))!; 

            // This can occur when the .NET Standard 2.0 build is used by .NET Framework in a partially trusted domain (not possible for NuGet references)
            // Retuning a negative value to indicate that the result is not necessarily the actual managed size, and it can be used only for estimations.
            try
            {
                // not SizeOf(Type) because that throws an exception for generics such as KeyValuePair<int, int>, whereas an instance of it works.
                return -Marshal.SizeOf(Activator.CreateInstance(type)!);
            }
            catch (ArgumentException)
            {
                // contains a reference or whatever - the arbitrary return value is alright here: the negative value indicates that the size may not be accurate
                return -IntPtr.Size;
            }
#else
            try
            {
                // Emitting the SizeOf OpCode for the type, compiling a delegate and execute it, which is quite slow
                var dm = new DynamicMethod(nameof(GetSize), Reflector.UIntType, Type.EmptyTypes, typeof(TypeExtensions), true);
                ILGenerator gen = dm.GetILGenerator();
                gen.Emit(OpCodes.Sizeof, type);
                gen.Emit(OpCodes.Ret);
                var method = (Func<uint>)dm.CreateDelegate(typeof(Func<uint>));
                return (int)method.Invoke();
            }
            catch (Exception e) when (!e.IsCriticalOr(RuntimeFeature.IsDynamicCodeSupported))
            {
                try
                {
                    // AOT mode: fallback to MarshalSizeOf. The negative value indicates that the result must not be used when an exact managed size is expected.
                    return -Marshal.SizeOf(type);
                }
                catch (Exception ex) when (!ex.IsCritical()) 
                {
                    // contains a reference or does not work in AOT mode - the arbitrary return value is alright here: the negative value indicates that the size may not be accurate
                    return -IntPtr.Size;
                }
            }
#endif
        }
#endif

#if NETCOREAPP || NETSTANDARD2_1_OR_GREATER
        [DynamicDependency(nameof(RuntimeHelpers.IsReferenceOrContainsReferences), typeof(RuntimeHelpers))]
#endif
        [RequiresDynamicCode("In native AOT mode making the generic method IsReferenceOrContainsReferences<type> may fail.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2026:RequiresUnreferencedCode",
            Justification = "Though Accessors.InvokeMethod calls MakeReferenceMethod, IsReferenceOrContainsReferences<T>() has no negative constraints, just allows ref struct")]
        private static bool GetHasReference(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type.IsPointer())
                return false;
            if (!type.IsValueType)
                return true;

#if NETCOREAPP || NETSTANDARD2_1_OR_GREATER
            try
            {
                return (bool)Accessors.InvokeMethod(typeof(RuntimeHelpers), nameof(RuntimeHelpers.IsReferenceOrContainsReferences), type)!;
            }
            catch (Exception e) when (!e.IsCriticalOr(RuntimeFeature.IsDynamicCodeSupported))
            {
                // AOT mode: calling the generic IsReferenceOrContainsReferences<T> method by reflection may fail.
                // TODO: if it will throw because IsReferenceOrContainsReferences has a non-generic overload, simply call that one from IsManaged in an #if instead of this cached method
                return Throw.NotSupportedException<bool>(Res.GenericMethodMissingAot($"{typeof(RuntimeHelpers)}.{nameof(RuntimeHelpers.IsReferenceOrContainsReferences)}<T>",
                    /*lang=c#*/"""
                                   using System.Runtime.CompilerServices;
                                   using KGySoft.Reflection;
                                   // [...]
                                   _ = Reflector.MemberOf(() => RuntimeHelpers.IsReferenceOrContainsReferences<MyType>());
                               """,
                    type.GetName(TypeNameKind.LongName)));
            }
#else
            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            foreach (FieldInfo field in fields)
            {
                if (GetHasReference(field.FieldType))
                    return true;
            }

            return false;
#endif
        }

        [UnconditionalSuppressMessage("TrimAnalysis", "IL2067:TargetArgumentDynamicallyAccessedMemberTypesAnnotationMismatch", Justification = "This method is not called in AOT mode.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2070:TypeDynamicallyAccessedMemberTypesAnnotationMismatch", Justification = "This method is not called in AOT mode.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL3050:RequiresDynamicCode", Justification = "This method is not called in AOT mode.")]
        private static bool GetHasPointer(Type type)
        {
            Debug.Assert(RuntimeFeature.IsDynamicCodeSupported, "GetHasPointer should not be called in AOT mode, because it could return a false negative result.");
            Debug.Assert(!type.IsManaged(), "GetHasPointer is expected to be called for unmanaged types only");
            if (type.IsPrimitive || type.IsEnum)
                return false;
            if (type.IsPointer())
                return true;

            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            foreach (FieldInfo field in fields)
            {
                if (GetHasPointer(field.FieldType))
                    return true;
            }

            return false;
        }

        [RequiresDynamicCode("MakeGenericType")]
        [RequiresUnreferencedCode("MakeGenericType")]
        private static Type CreateGenericType((Type GenTypeDef, TypesKey TypeArgs) key) => key.GenTypeDef.MakeGenericType(key.TypeArgs.Types);

        [RequiresDynamicCode("MakeGenericMethod")]
        [RequiresUnreferencedCode("MakeGenericMethod")]
        private static MethodInfo CreateGenericMethod((MethodInfo GenMethodDef, TypesKey TypeArgs) key) => key.GenMethodDef.MakeGenericMethod(key.TypeArgs.Types);

        #endregion

        #endregion
    }
}
