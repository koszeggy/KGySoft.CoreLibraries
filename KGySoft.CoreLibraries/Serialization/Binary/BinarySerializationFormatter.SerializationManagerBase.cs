#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: BinarySerializationFormatter.SerializationManagerBase.cs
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
#if NET8_0_OR_GREATER
using System.Collections;
using System.Collections.Frozen;
#endif
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
using System.Runtime.CompilerServices;
#endif
using System.Runtime.Serialization;
using System.Security;

using KGySoft.Collections;
using KGySoft.CoreLibraries; 
using KGySoft.Reflection;

#endregion

#region Suppressions

#if NET8_0_OR_GREATER
#pragma warning disable SYSLIB0050 // ISurrogateSelector/ISerializationSurrogate is obsolete - needed by IFormatter implementation, which is maintained for compatibility reasons
#endif

#endregion

namespace KGySoft.Serialization.Binary
{
    public sealed partial class BinarySerializationFormatter
    {
        private abstract class SerializationManagerBase
        {
            #region Constants

#if DEBUG
            protected const int ArrayAllocationThreshold = 8;
#else
            protected const int ArrayAllocationThreshold = 1 << 13;
#endif

            #endregion

            #region Nested Types

            #region Enumerations

            private protected enum GenericTypeSpecifier
            {
                TypeDefinition,
                ConstructedType,
                GenericParameter,
            }

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            private protected enum MemoryType
            {
                Null,
                Array,
                String,
                Manager
            }
#endif

            #region Nested Structs

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            private protected struct MemoryData
            {
                #region Fields

                internal object? Object;
                internal int Index;
                internal int Length;

                #endregion
            }
#endif

            #endregion

            #endregion

            #endregion

            #region Fields

            #region Static Fields

            private protected static readonly Assembly[] KnownAssemblies =
            [
                // Do not add more assemblies. We must stay consistent on different platforms.
                AssemblyResolver.CoreLibrariesAssembly, // and for compatibility, mscorlib maps also here on every platform
                AssemblyResolver.KGySoftCoreLibrariesAssembly
            ];

            /// <summary>
            /// These types are always dumped by index and are never passed to a binder.
            /// </summary>
            private protected static readonly Type[] KnownTypes =
            [
                Reflector.NullableType,
                //Reflector.ObjectType,

                // These types are just added for sparing 1 byte when they are stored for the fist time.
                // Other primitives (U/IntPtr) are also protected from binder, but they are stored as new type first
                Reflector.BoolType,
                Reflector.SByteType,
                Reflector.ByteType,
                Reflector.ShortType,
                Reflector.UShortType,
                Reflector.IntType,
                Reflector.UIntType,
                Reflector.LongType,
                Reflector.ULongType,
                Reflector.FloatType,
                Reflector.DoubleType,
                Reflector.CharType,
                Reflector.StringType,

                // Also for sparing. Other compressible types are added for the first time.
                // For native AOT mode the other non-enum compressible types are referenced in the static ctor.
                typeof(Compressible<short>),
                typeof(Compressible<ushort>),
                typeof(Compressible<int>),
                typeof(Compressible<uint>),
                typeof(Compressible<long>),
                typeof(Compressible<ulong>),
                typeof(Compressible<char>),

                // Technical helper types for special cases, must not be passed to binders
                compressibleType,
                genericMethodDefinitionPlaceholderType

                // Do not add new types. It would break compatibility. Instead, add them to cache on demand, or for new placeholder types add them to ManuallyBoundTypes.
            ];

            private protected static readonly Dictionary<Type, string> ManuallyBoundTypes = new()
            {
                { managedFunctionPointerPlaceholderType, TypeResolver.FunctionPointerPrefix },
                { unmanagedFunctionPointerPlaceholderType, TypeResolver.FunctionPointerUnmanagedPrefix }
            };

            /// <summary>
            /// A cache for types that have special support on the current platform, and it has some cost to determine this.
            /// The result is <see cref="DataTypes.Null"/> if the type is ignored or the special support is disabled for it
            /// so it must be determined by the regular ways if it can be serialized.
            /// </summary>
            [UnconditionalSuppressMessage("TrimAnalysis", "IL2026:RequiresUnreferencedCode",
                Justification = "Accessed via SerializationManager.GetDataType, which is annotated.")]
            [UnconditionalSuppressMessage("TrimAnalysis", "IL2111:DynamicallyAccessedMembersAttributeViaReflection",
                Justification = "Accessed via SerializationManager.GetDataType, which is annotated.")]
            private protected static readonly LockFreeCache<Type, DataTypes> SpecialSupportCache
                = new(DetermineSpecialSupport, null, LockFreeCacheOptions.Profile256);

            #endregion

            #region Instance Fields

            #region Private Protected Fields

            private protected readonly BinarySerializationOptions Options;
            private protected readonly StreamingContext Context;
            private protected readonly SerializationBinder? Binder;

            #endregion

            #region Private Fields

            private readonly ISurrogateSelector? surrogateSelector;
            private readonly Dictionary<Type, (ISerializationSurrogate? Surrogate, ISurrogateSelector? Selector)>? surrogates;
            private Dictionary<TypeIdentity, TypeAttributes>? typeAttributes;

            #endregion

            #endregion

            #endregion

            #region Properties

            private protected bool ForceRecursiveSerializationOfSupportedTypes => (Options & BinarySerializationOptions.ForceRecursiveSerializationOfSupportedTypes) != BinarySerializationOptions.None;
#pragma warning disable 618
            private protected bool ForcedSerializationValueTypesAsFallback => (Options & BinarySerializationOptions.ForcedSerializationValueTypesAsFallback) != BinarySerializationOptions.None;
#pragma warning restore 618
            private protected bool RecursiveSerializationAsFallback => (Options & BinarySerializationOptions.RecursiveSerializationAsFallback) != BinarySerializationOptions.None;
            private protected bool IgnoreSerializationMethods => (Options & BinarySerializationOptions.IgnoreSerializationMethods) != BinarySerializationOptions.None;
            private protected bool IgnoreIBinarySerializable => (Options & BinarySerializationOptions.IgnoreIBinarySerializable) != BinarySerializationOptions.None;
            private protected bool OmitAssemblyQualifiedNames => (Options & BinarySerializationOptions.OmitAssemblyQualifiedNames) != BinarySerializationOptions.None;
            private protected bool CompactSerializationOfStructures => (Options & BinarySerializationOptions.CompactSerializationOfStructures) != BinarySerializationOptions.None;
            private protected bool IgnoreISerializable => (Options & BinarySerializationOptions.IgnoreISerializable) != BinarySerializationOptions.None;
            private protected bool IgnoreIObjectReference => (Options & BinarySerializationOptions.IgnoreIObjectReference) != BinarySerializationOptions.None;
            private protected bool IgnoreObjectChanges => (Options & BinarySerializationOptions.IgnoreObjectChanges) != BinarySerializationOptions.None;
            private protected bool TryUseSurrogateSelectorForAnyType => (Options & BinarySerializationOptions.TryUseSurrogateSelectorForAnyType) != BinarySerializationOptions.None;
            private protected bool IgnoreTypeForwardedFromAttribute => (Options & BinarySerializationOptions.IgnoreTypeForwardedFromAttribute) != BinarySerializationOptions.None;
            private protected bool SafeModeStrict => (Options & BinarySerializationOptions.SafeMode) != BinarySerializationOptions.None;
            private protected bool SafeModeLegacy => (Options & BinarySerializationOptions.LegacySafeMode) != BinarySerializationOptions.None;
            private protected bool SafeMode => (Options & (BinarySerializationOptions.SafeMode | BinarySerializationOptions.LegacySafeMode)) != BinarySerializationOptions.None;
            private protected bool AllowNonSerializableExpectedCustomTypes => (Options & BinarySerializationOptions.AllowNonSerializableExpectedCustomTypes) != BinarySerializationOptions.None;
            private protected bool PreferInvokingDefaultCtor => (Options & BinarySerializationOptions.PreferInvokingDefaultConstructor) != BinarySerializationOptions.None;

            private protected Dictionary<TypeIdentity, TypeAttributes> TypeAttributesCache => typeAttributes ??= new Dictionary<TypeIdentity, TypeAttributes>();

            #endregion

            #region Constructors

            #region Static Constructors

#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            static SerializationManagerBase()
            {
                ReadOnlySpan<Type> _ = [typeof(Compressible<float>), typeof(Compressible<double>), typeof(Compressible<nint>), typeof(Compressible<nuint>)];
            }
#endif

            #endregion

            #region Instance Constructors

            private protected SerializationManagerBase(StreamingContext context, BinarySerializationOptions options, SerializationBinder? binder, ISurrogateSelector? surrogateSelector)
            {
                Options = options;
                if (SafeModeStrict && SafeModeLegacy)
                    Options &= ~BinarySerializationOptions.LegacySafeMode;
                Context = context;
                Binder = binder;
                this.surrogateSelector = surrogateSelector;
                if (surrogateSelector != null)
                    surrogates = new Dictionary<Type, (ISerializationSurrogate?, ISurrogateSelector?)>();
            }

            #endregion
            
            #endregion

            #region Methods

            #region Static Methods

            #region Private Protected Methods

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            [MethodImpl(MethodImpl.AggressiveInlining)]
            [SecurityCritical]
            private protected static ref MemoryData GetMemoryData(object obj) => ref obj.As<StrongBox<MemoryData>>().Value;
#endif

            #endregion

            #region Private Methods

            [UnconditionalSuppressMessage("TrimAnalysis", "IL2075:DynamicallyAccessedMembersReturnValueAnnotationMismatch",
                Justification = "False alarm, all methods include the methods of the base types as well.")]
            private static IEnumerable<MethodInfo>? GetMethodsWithAttribute(Type attribute, [DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllMethods)]Type type)
            {
                Dictionary<Type, IEnumerable<MethodInfo>?> cacheItem = methodsByAttributeCache[type];

                lock (cacheItem)
                {
                    if (cacheItem.TryGetValue(attribute, out IEnumerable<MethodInfo>? cachedResult))
                        return cachedResult;

                    var result = new List<MethodInfo>();
                    for (Type? t = type; t != null && t != Reflector.ObjectType; t = t.BaseType)
                    {
                        foreach (MethodInfo method in t.GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                        {
                            if (method.IsDefined(attribute, false))
                            {
                                ParameterInfo[] parameters = method.GetParameters();
                                if (parameters.Length == 1 && parameters[0].ParameterType == typeof(StreamingContext))
                                {
                                    result.Add(method);
                                }
                            }
                        }
                    }

                    // to make sure that most derived is considered first (could be a CircularList but a List consumes less memory)
                    if (result.Count > 1)
                        result.Reverse();

                    if (result.Count == 0)
                    {
                        cacheItem[attribute] = null;
                        return null;
                    }

                    cacheItem[attribute] = result;
                    return result;
                }
            }

            [RequiresUnreferencedCode("GetPropertyValue")]
            [DynamicDependency(nameof(EqualityComparer<>.Default), typeof(EqualityComparer<>))]
            [DynamicDependency(nameof(Comparer<>.Default), typeof(Comparer<>))]
            [DynamicDependency(nameof(EnumComparer<>.Comparer), typeof(EnumComparer<>))]
            private static DataTypes DetermineSpecialSupport([DynamicallyAccessedMembers(DynamicallyAccessedMembers.Interfaces)]Type type)
            {
                // When this method is called with an abstract type, then the result represents the abstract type itself
                // that can be used in type encodings, such as generic type arguments. We allow this only when every possible instance is supported.
                // When type is an implementation of a supported generic type, then we need to check whether we actually support that type.

#if NET8_0_OR_GREATER
                // Frozen collections: we support all derived types because the abstract constructor is internal,
                // so we can be sure that there is no 3rd party implementation of them
                if (typeof(IEnumerable).IsAssignableFrom(type))
                {
                    if (type.IsImplementationOfGenericType(typeof(FrozenSet<>)))
                        return DataTypes.FrozenSet;
                    if (type.IsImplementationOfGenericType(typeof(FrozenDictionary<,>)))
                        return DataTypes.FrozenDictionary;
                }
#endif

                // StringComparer: only subclasses. Otherwise, it's possible to encode a collection of StringComparer but a custom derived element cannot be saved.
                // Thus, the StringComparer type itself is always encoded as RecursiveObjectGraph
                if (type.IsSubclassOf(typeof(StringComparer)))
                {
                    // Well-known string comparers. Some of the items may have the same type on some platforms.
                    // CurrentCulture is not a supported singleton, it's queried for CultureAware solutions. Possible unrecognized inner structure in handled in WriteStringComparer
                    // TODO: add non-randomized - https://github.com/dotnet/runtime/issues/77679
                    return type == typeof(StringComparer) || type.In(StringComparer.Ordinal.GetType, StringComparer.OrdinalIgnoreCase.GetType, StringComparer.InvariantCulture.GetType, StringComparer.InvariantCultureIgnoreCase.GetType, StringComparer.CurrentCulture.GetType)
                        ? DataTypes.StringComparer
                        : DataTypes.Null;
                }

                // StringSegmentComparer - no need to check anything else because it cannot be derived in a 3rd party assembly due to the abstract private protected members.
                // Unlike StringComparer, it is allowed to be encoded as element types as well, hence IsAssignableFrom instead of IsSubclassOf.
                if (typeof(StringSegmentComparer).IsAssignableFrom(type))
                    return DataTypes.StringSegmentComparer;

                // EqualityComparer<T>.Default. As anyone can create custom derived types, this is similar to StringComparer
                if (type.IsSubclassOfGeneric(typeof(EqualityComparer<>), out Type? comparerType))
                    return type == comparerType || type == comparerType.GetPropertyValue(nameof(EqualityComparer<>.Default))!.GetType()
                        ? DataTypes.GenericEqualityComparerDefault
                        : DataTypes.Null;

                // Comparer<T>.Default. Like above.
                if (type.IsSubclassOfGeneric(typeof(Comparer<>), out comparerType))
                    return type == comparerType || type == comparerType.GetPropertyValue(nameof(Comparer<>.Default))!.GetType()
                        ? DataTypes.GenericComparerDefault
                        : DataTypes.Null;

                // EnumComparer<T>.Comparer. It also cannot be IsImplementationOfGenericType because the constructor must be protected
                // so the dynamic builder (which is technically a 3rd party assembly) can derive it, meaning that anyone else can derive it, too.
                if (type.IsSubclassOfGeneric(typeof(EnumComparer<>), out comparerType))
                    return type == comparerType || type == comparerType.GetPropertyValue(nameof(EnumComparer<>.Comparer))!.GetType()
                        ? DataTypes.EnumComparer
                        : DataTypes.Null;

                return DataTypes.Null;
            }

            #endregion

            #endregion

            #region Instance Methods

            #region Private Protected Methods

            /// <summary>
            /// Gets if a type can use a surrogate
            /// </summary>
            [SecurityCritical]
            private protected bool CanUseSurrogate(Type type)
            {
                if (surrogateSelector == null)
                    return false;

                if (type.IsPrimitive || type.IsArray || type == Reflector.StringType || type == Reflector.ObjectType || type.IsPointer() || type.IsByRef)
                    return false;

                return TryGetSurrogate(type, out var _, out var _);
            }

            /// <summary>
            /// Tries to get a surrogate for a type
            /// </summary>
            [SecurityCritical]
            private protected bool TryGetSurrogate(Type type, out ISerializationSurrogate? surrogate, out ISurrogateSelector? selector)
            {
                surrogate = null;
                selector = null;
                if (surrogateSelector == null)
                    return false;

                if (surrogates!.TryGetValue(type, out var result))
                {
                    if (result.Surrogate == null)
                        return false;

                    surrogate = result.Surrogate;
                    selector = result.Selector;
                    return true;
                }

                DoGetSurrogate(type, out surrogate, out selector);
                surrogates[type] = (surrogate, selector);
                return surrogate != null;
            }

            [RequiresUnreferencedCode(BinarySerializer.RequiresUnreferencedCodeMessage)]
            private protected void ExecuteMethodsOfAttribute(object obj, Type attributeType)
            {
                if (IgnoreSerializationMethods)
                    return;

                IEnumerable<MethodInfo>? methods = GetMethodsWithAttribute(attributeType, obj.GetType());
                if (methods == null)
                    return;
                foreach (MethodInfo method in methods)
                    Accessors.Invoke(method, obj, Context);
            }

            private protected bool IsValueType(DataTypeDescriptor descriptor)
            {
                TypeIdentity id = descriptor.GetIdentity();
                Debug.Assert(!IsImpureTypeButEnum(GetCollectionOrElementType(descriptor.DataType)) || TypeAttributesCache.ContainsKey(id), $"Attributes of type is not cached: {descriptor}");
                return IsImpureTypeButEnum(GetCollectionOrElementType(descriptor.DataType))
                    ? (TypeAttributesCache.GetValueOrDefault(id) & TypeAttributes.ValueType) != TypeAttributes.None
                    : descriptor.Type!.IsValueType;
            }

            private protected bool IsSealed(DataTypeDescriptor descriptor)
            {
                TypeIdentity id = descriptor.GetIdentity();
                Debug.Assert(!IsImpureTypeButEnum(GetCollectionOrElementType(descriptor.DataType)) || TypeAttributesCache.ContainsKey(id), $"Attributes of type is not cached: {descriptor}");
                return IsImpureTypeButEnum(GetCollectionOrElementType(descriptor.DataType))
                    ? (TypeAttributesCache.GetValueOrDefault(id) & TypeAttributes.Sealed) != TypeAttributes.None
                    : descriptor.Type!.IsSealed;
            }

            #endregion

            #region Private Methods

            [SecurityCritical]
            private void DoGetSurrogate(Type type, out ISerializationSurrogate? surrogate, out ISurrogateSelector? selector) =>
#if NETFRAMEWORK || NETSTANDARD2_0
                surrogate = surrogateSelector!.GetSurrogateSafe(type, Context, out selector);
#else
                surrogate = surrogateSelector!.GetSurrogate(type, Context, out selector);
#endif

            #endregion

            #endregion

            #endregion
        }
    }
}
