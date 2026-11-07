#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: SerializationHelper.cs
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

#region Used Namespaces

using System;
#if NETFRAMEWORK
using System.CodeDom.Compiler;
#endif
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.IO;
#if !NET35
using System.Collections;
#endif
using System.Globalization;
using System.Linq;
using System.Reflection;
#if (NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER) && !NET7_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

using KGySoft.Collections;
using KGySoft.CoreLibraries;
using KGySoft.Reflection;

#endregion

#region Used Aliases

using TypeExtensions = KGySoft.CoreLibraries.TypeExtensions;

#endregion

#endregion

#region Suppressions

#if NET8_0_OR_GREATER
#pragma warning disable SYSLIB0050 // Type.IsSerializable/FieldInfo.IsNotSerialized is obsolete - required by BinarySerializationFormatter, which still supports the original infrastructure
#endif

#endregion

namespace KGySoft.Serialization
{
    internal static class SerializationHelper
    {
        #region Fields

        [UnconditionalSuppressMessage("TrimAnalysis", "IL2026:RequiresUnreferencedCode",
            Justification = "Cannot apply RequiresUnreferencedCode to a field, but it's used in GetSerializableFields, which is annotated.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2070:TypeDynamicallyAccessedMemberTypesAnnotationMismatch",
            Justification = "Accessed via GetSerializableFields, where the type parameter is annotated.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2111:DynamicallyAccessedMembersAttributeViaReflection",
            Justification = "Cannot apply RequiresUnreferencedCode to a field, but it's used in GetSerializableFields, which is annotated.")]
        private static readonly LockFreeCache<Type, StringKeyedDictionary<FieldInfo>> serializableFieldsCache = new(DoGetSerializableFields, null, LockFreeCacheOptions.Profile256);

        private static readonly HashSet<Type> unsafeTypes =
        [
#if NETFRAMEWORK
            typeof(TempFileCollection), // can be used to delete files
#endif
#if !NET35
            StructuralComparisons.StructuralComparer.GetType(), // can be used for DoS attacks
            StructuralComparisons.StructuralEqualityComparer.GetType(), // can be used for DoS attacks
#endif
            // these are non-sealed types with overridable constructors, so their derived types should be handled explicitly as well
            typeof(Delegate), // even when an actual delegate is specified as an expected type, it can be mapped to any unverifiable code
            typeof(FileSystemInfo), // can be used to generate SMB requests with prepared short network paths
            typeof(DataSet), // if RemotingFormat is Binary, it uses a nested BinaryFormatter internally, and we cannot check its content
            typeof(DataTable), // DataSet/DataTable: even if RemotingFormat is Xml, the payload can be prepared to produce a DoS attack - https://learn.microsoft.com/en-us/dotnet/framework/data/adonet/dataset-datatable-dataview/security-guidance
        ];

        private static StringKeyedDictionary<Type>? knownSimpleTypes;

        #endregion

        #region Properties

        private static StringKeyedDictionary<Type> KnownSimpleTypes
        {
            get
            {
                if (knownSimpleTypes == null)
                {
                    var result = new StringKeyedDictionary<Type>();

                    // populating with full names only because assembly name is checked by the caller
                    foreach (Type type in TypeExtensions.GetNativelyParsedTypes().Concat([Reflector.ObjectType, Reflector.NullableType, Reflector.GuidType, Reflector.DictionaryEntryType, Reflector.KeyValuePairType, Reflector.VoidType]))
                        result[type.FullName!] = type;

                    knownSimpleTypes = result;
                }

                return knownSimpleTypes;
            }
        }

        #endregion

        #region Methods
        
        #region Internal Methods

        internal static StringKeyedDictionary<FieldInfo> GetSerializableFields([DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllFields)]Type t) => serializableFieldsCache[t];

        internal static ICollection<FieldInfo> GetSerializableFieldsInDeclarationOrder([DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllFields)]Type t, bool allowAlphabeticalOrder = false)
        {
#if (NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER) && !NET7_0_OR_GREATER
            if (RuntimeFeature.IsDynamicCodeSupported)
                return serializableFieldsCache[t].Values;

            if (!allowAlphabeticalOrder)
                Throw.PlatformNotSupportedException(Res.SerializationOrderedFieldsNotSupportedAot);

            FieldInfo[] result = serializableFieldsCache[t].Values.ToArray();
            Array.Sort(result, StringComparer.Ordinal);
            return result;
#else
            return serializableFieldsCache[t].Values;
#endif
        }

        [UnconditionalSuppressMessage("TrimAnalysis", "IL2072:ParameterDynamicallyAccessedMemberTypesCannotBeDetermined", Justification = "False alarm, t can only be the base types of type.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2075:DynamicallyAccessedMembersReturnValueAnnotationMismatch", Justification = "False alarm, t can only be the base types of type.")]
        internal static StringKeyedDictionary<FieldInfo> GetFieldsWithUniqueNames([DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllFields)]Type type, bool considerNonSerialized)
        {
            var result = new StringKeyedDictionary<(FieldInfo Field, int Count)>();

            // ReSharper disable once PossibleNullReferenceException
            for (Type t = type; t != Reflector.ObjectType; t = t.BaseType!)
            {
                // ReSharper disable once PossibleNullReferenceException
                ICollection<FieldInfo> fields = considerNonSerialized
                        ? GetSerializableFields(t).Values
                        : t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);

                foreach (FieldInfo field in fields)
                {
                    string name = field.Name;
                    if (!result.TryGetValue(name, out var entry))
                    {
                        result[name] = (field, 1);
                        continue;
                    }

                    // conflicting name 1st try: prefixing by type name
                    string prefixedName = field.DeclaringType!.Name + '+' + field.Name;
                    if (result.TryAdd(prefixedName, (field, 1)))
                        continue;

                    // 1st try didn't work, using numeric postfix
                    entry.Count += 1;
                    result[name] = entry;
                    name += entry.Count.ToString(CultureInfo.InvariantCulture);
                    result[name] = (field, 1);
                }
            }

            return result.ToStringKeyedDictionary(e => e.Key, e => e.Value.Field);
        }

        /// <summary>
        /// Restores target from source. Can be used for read-only properties when source object is already fully serialized.
        /// </summary>
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2075:DynamicallyAccessedMembersReturnValueAnnotationMismatch",
            Justification = "When T is object, the callers are annotated, or expected types should be specified. Otherwise, t can only be the base types of T.")]
        internal static void CopyFields<[DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllFields)]T>(T source, T target)
        {
            Debug.Assert(target != null! && source != null! && target.GetType() == source.GetType(), $"Same types are expected in {nameof(CopyFields)}.");
            Debug.Assert(!target!.GetType().IsArray, $"Arrays are not expected in {nameof(CopyFields)}.");

            for (Type? t = target.GetType(); t != null; t = t.BaseType)
            {
                foreach (FieldInfo field in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    field.Set(target, field.Get(source));
            }
        }

        internal static bool IsSafeType(Type type)
        {
            if (type.CanBeParsedNatively())
                return true;

            if (IsUnsafeType(type))
                return false;

            return type.IsSerializable;
        }

        internal static bool IsUnsafeType(Type type)
        {
            // unsafeTypes are serializable in the .NET Framework (some even in .NET Core) but still we must deny their deserialization
            // in SafeMode because they can be used for known attacks.
            return unsafeTypes.Contains(type)
                || type.IsSubclassOf(typeof(FileSystemInfo))
                || type.IsSubclassOf(typeof(DataSet))
                || type.IsSubclassOf(typeof(DataTable))
                || type.IsDelegate();
        }

        internal static bool TryGetKnownSimpleType(string typeName, [MaybeNullWhen(false)]out Type result)
        {
            Debug.Assert(!typeName.Contains(']') || typeName.IndexOf(',', typeName.LastIndexOf(']')) < 0, "Non-assembly qualified name expected");
            return KnownSimpleTypes.TryGetValue(typeName, out result);
        }

        /// <summary>
        /// Can be used in safe mode, when there is no expected type.
        /// Should be called from TypeResolver rather than calling ResolveKnownType directly,
        /// so modifiers (e.g. array), and possible assembly names in a type name are handled automatically.
        /// It throws an exception if the resolve was unsuccessful (can be suppressed by options), so no other than a set of known types will be resolved.
        /// </summary>
        internal static Type ResolveKnownType(AssemblyName? asmName, string typeName)
        {
            if (TryGetKnownSimpleType(typeName, out Type? result))
            {
                if (asmName == null)
                    return result;

#if NETFRAMEWORK
                // GetName requires FileIOPermission under .NET Framework
                AssemblyName actualAsmName = new AssemblyName(result.Assembly.FullName!);
#else
                AssemblyName actualAsmName = result.Assembly.GetName();
#endif
                if (AssemblyResolver.IdentityMatches(actualAsmName, asmName, false))
                    return result;

                var legacyName = AssemblyResolver.GetForwardedAssemblyName(result);
                if (legacyName.IsCoreIdentity && AssemblyResolver.IsCoreLibAssemblyName(asmName.Name)
                    || legacyName.ForwardedAssemblyName != null && AssemblyResolver.IdentityMatches(new AssemblyName(legacyName.ForwardedAssemblyName), asmName, true))
                {
                    return result;
                }
            }

            // Can be suppressed by TypeResolver but the caller will throw a customized exception for null
            throw new InvalidOperationException();
        }

        #endregion

        #region Private Methods

        private static StringKeyedDictionary<FieldInfo> DoGetSerializableFields([DynamicallyAccessedMembers(DynamicallyAccessedMembers.AllFields)]Type t)
        {
            IEnumerable<FieldInfo> fields = t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(f => !f.IsNotSerialized);

#if !NET7_0_OR_GREATER
#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
            // In native AOT mode the MetadataToken property throws an InvalidOperationException.
            // Starting with .NET 7 the ordering is deterministic based upon the metadata ordering anyway.
            // When trimming is used between .NET Core 3.0 and .NET 6, the ordering is not deterministic. This is not necessarily a problem,
            // because fields are identified by name, but the output of the serialization stream might not be identical between different builds.
            if (RuntimeFeature.IsDynamicCodeSupported)
#endif
            {
                fields = fields.OrderBy(f => f.MetadataToken);
            }
#endif

            // utilizing the StringKeyedDictionary preserves ordering as long as items are not deleted
            return fields.ToStringKeyedDictionary(f => f.Name);
        }

        #endregion

        #endregion
    }
}
