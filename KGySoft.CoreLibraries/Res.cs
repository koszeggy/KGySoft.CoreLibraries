#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: Res.cs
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
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;

using KGySoft.CoreLibraries;
using KGySoft.Reflection;
using KGySoft.Resources;
using KGySoft.Serialization.Binary;
using KGySoft.Serialization.Xml;

#endregion

namespace KGySoft
{
    /// <summary>
    /// Contains the string resources of the project.
    /// </summary>
    internal static class Res
    {
        #region Constants

        private const string unavailableResource = "Resource ID not found: {0}";
        private const string invalidResource = "Resource text is not valid for {0} arguments: {1}";

        #endregion

        #region Fields

        private static readonly DynamicResourceManager resourceManager = new DynamicResourceManager("KGySoft.CoreLibraries.Messages", AssemblyResolver.KGySoftCoreLibrariesAssembly)
        {
            SafeMode = true,
            UseLanguageSettings = true,
            ThrowException = false // prevents endless loop if Source is ResXOnly and trying to obtain missing resource for MissingManifestResourceException 
        };

        #endregion

        #region Properties

        #region General

        /// <summary>&lt;undefined&gt;</summary>
        internal static string Undefined => Get("General_Undefined");

        /// <summary>&lt;null&gt;</summary>
        internal static string Null => Get("General_Null");

        /// <summary>Value cannot be null.</summary>
        internal static string ArgumentNull => Get("General_ArgumentNull");

        /// <summary>Value cannot be empty.</summary>
        internal static string ArgumentEmpty => Get("General_ArgumentEmpty");

        /// <summary>The specified argument is invalid.</summary>
        internal static string ArgumentInvalid => Get("General_ArgumentInvalid");

        /// <summary>The collection contains no elements.</summary>
        internal static string CollectionEmpty => Get("General_CollectionEmpty");

        /// <summary>Specified argument contains a null element.</summary>
        internal static string ArgumentContainsNull => Get("General_ArgumentContainsNull");

        /// <summary>Specified argument was out of the range of valid values.</summary>
        internal static string ArgumentOutOfRange => Get("General_ArgumentOutOfRange");

        /// <summary>Index was outside the bounds of the array.</summary>
        internal static string IndexOutOfRange => Get("General_IndexOutOfRange");

        /// <summary>Cannot access a disposed object.</summary>
        internal static string ObjectDisposed => Get("General_ObjectDisposed");

        /// <summary>This operation is not supported.</summary>
        internal static string NotSupported => Get("General_NotSupported");

        /// <summary>The operation was canceled.</summary>
        internal static string OperationCanceled => Get("General_OperationCanceled");

        /// <summary>Input string contains an invalid value.</summary>
        internal static string ArgumentInvalidString => Get("General_ArgumentInvalidString");

        /// <summary>Maximum value must be greater than or equal to minimum value.</summary>
        internal static string MaxValueLessThanMinValue => Get("General_MaxValueLessThanMinValue");

        /// <summary>Maximum length must be greater than or equal to minimum length.</summary>
        internal static string MaxLengthLessThanMinLength => Get("General_MaxLengthLessThanMinLength");

        /// <summary>Yes</summary>
        internal static string Yes => Get("General_Yes");

        /// <summary>No</summary>
        internal static string No => Get("General_No");

        /// <summary>'</summary>
        internal static string QuoteStart => Get("General_QuoteStart");

        /// <summary>'</summary>
        internal static string QuoteEnd => Get("General_QuoteEnd");

        /// <summary>ms</summary>
        internal static string Millisecond => Get("General_Millisecond");

        /// <summary>Offset and length were out of bounds for the array.</summary>
        internal static string ArrayInvalidOffsLen => Get("Array_InvalidOffsLen");

        /// <summary>Enumeration has either not started or has already finished.</summary>
        internal static string IEnumeratorEnumerationNotStartedOrFinished => Get("IEnumerator_EnumerationNotStartedOrFinished");

        /// <summary>Collection was modified; enumeration operation may not execute.</summary>
        internal static string IEnumeratorCollectionModified => Get("IEnumerator_CollectionModified");

        /// <summary>The given key was not present in the dictionary.</summary>
        internal static string IDictionaryKeyNotFound => Get("IDictionary_KeyNotFound");

        /// <summary>An item with the same key has already been added.</summary>
        internal static string IDictionaryDuplicateKey => Get("IDictionary_DuplicateKey");

        /// <summary>Destination array is not long enough to copy all the items in the collection. Check array index and length.</summary>
        internal static string ICollectionCopyToDestArrayShort => Get("ICollection_CopyToDestArrayShort");

        /// <summary>Only single dimensional arrays are supported for the requested action.</summary>
        internal static string ICollectionCopyToSingleDimArrayOnly => Get("ICollection_CopyToSingleDimArrayOnly");

        /// <summary>Target array type is not compatible with the type of items in the collection.</summary>
        internal static string ICollectionArrayTypeInvalid => Get("ICollection_ArrayTypeInvalid");

        /// <summary>Modifying a read-only collection is not supported.</summary>
        internal static string ICollectionReadOnlyModifyNotSupported => Get("ICollection_ReadOnlyModifyNotSupported");

        /// <summary>Offset and length were out of bounds for the list or count is greater than the number of elements from index to the end of the source collection.</summary>
        internal static string IListInvalidOffsLen => Get("IList_InvalidOffsLen");

        /// <summary>Failed to compare two elements in the collection.</summary>
        internal static string IListComparerFail => Get("IList_ComparerFail");

        /// <summary>The comparer returned inconsistent results.</summary>
        internal static string IListInconsistentComparer => Get("IList_InconsistentComparer");

        /// <summary>The stream contains an invalid 7 bit encoded integer.</summary>
        internal static string FormatBad7BitInt => Get("Format_Bad7BitInt");

        /// <summary>Unable to read beyond the end of the stream.</summary>
        internal static string IOEndOfStream => Get("IO_EndOfStream");

        #endregion

        #region General Internal

        /// <summary>This operation is not supported in a partially trusted domain with the current security settings. You can try the following options:
        /// - Grant SecurityPermission with the SecurityPermissionFlag.SkipVerification flag when creating the restricted AppDomain.
        /// - Create the AppDomain with unrestricted permission set.</summary>
        internal static string UnsafeSecuritySettingsConflict => Get("Unsafe_SecuritySettingsConflict");

        #endregion

        #region ArraySection

        /// <summary>The underlying array is null.</summary>
        internal static string ArraySectionNull => Get("ArraySection_Null");

        /// <summary>The array section has no elements.</summary>
        internal static string ArraySectionEmpty => Get("ArraySection_Empty");

        /// <summary>The specified buffer has insufficient capacity.</summary>
        internal static string ArraySectionInsufficientCapacity => Get("ArraySection_InsufficientCapacity");

        #endregion

        #region BinarySerialization

        /// <summary>Invalid stream data.</summary>
        internal static string BinarySerializationInvalidStreamData => Get("BinarySerialization_InvalidStreamData");

        /// <summary>Deserialization of an IObjectReference instance has an unresolvable circular reference to itself.</summary>
        internal static string BinarySerializationCircularIObjectReference => Get("BinarySerialization_CircularIObjectReference");

        /// <summary>Unexpected id on deserialization. Serialization stream corrupted?</summary>
        internal static string BinarySerializationDeserializeUnexpectedId => Get("BinarySerialization_DeserializeUnexpectedId");

        /// <summary>Specified type must be a non-nullable value type.</summary>
        internal static string BinarySerializationValueTypeExpected => Get("BinarySerialization_ValueTypeExpected");

        /// <summary>Data length is too small.</summary>
        internal static string BinarySerializationDataLengthTooSmall => Get("BinarySerialization_DataLengthTooSmall");

        /// <summary>In safe mode no serialization surrogate is allowed to be used. To use surrogate selectors in a less secure mode, you can use the LegacySafeMode option instead.</summary>
        internal static string BinarySerializationSurrogateNotAllowedInSafeMode => Get("BinarySerialization_SurrogateNotAllowedInSafeMode");

        /// <summary>The specified serialization binder cannot be used in safe mode. Only ForwardedTypesSerializationBinder is allowed if its SafeMode property is set to true. To use binders in a less secure mode, you can enable the LegacySafeMode option instead.</summary>
        internal static string BinarySerializationBinderNotAllowedInSafeMode => Get("BinarySerialization_BinderNotAllowedInSafeMode");

        #endregion

        #region ByteArrayExtensions

        /// <summary>The separator contains invalid characters. Hex digits are not allowed in separator.</summary>
        internal static string ByteArrayExtensionsSeparatorInvalidHex => Get("ByteArrayExtensions_SeparatorInvalidHex");

        /// <summary>The separator is empty or contains invalid characters. Decimal digits are not allowed in separator.</summary>
        internal static string ByteArrayExtensionsSeparatorInvalidDec => Get("ByteArrayExtensions_SeparatorInvalidDec");

        #endregion

        #region Cache<TKey, TValue>

        /// <summary>Cache&lt;TKey, TValue&gt; was initialized without an item loader so elements must be added explicitly either by the Add method or by setting the indexer.</summary>
        internal static string CacheNullLoaderInvoke => Get("Cache_NullLoaderInvoke");

        /// <summary>The given key was not found in the cache.</summary>
        internal static string CacheKeyNotFound => Get("Cache_KeyNotFound");

        /// <summary>Minimum cache size is 1.</summary>
        internal static string CacheMinSize => Get("Cache_MinSize");

        #endregion

        #region CircularList<T>

        /// <summary>Capacity cannot be less than number of stored elements.</summary>
        internal static string CircularListCapacityTooSmall => Get("CircularList_CapacityTooSmall");

        #endregion

        #region CircularSortedList<T>

        /// <summary>Adding an element by index is not supported.</summary>
        internal static string CircularSortedListInsertByIndexNotSupported => Get("CircularSortedList_InsertByIndexNotSupported");

        #endregion

        #region ComponentModel

        /// <summary>Cannot add new item to the binding list because AllowNew is false.</summary>
        internal static string ComponentModelAddNewDisabled => Get("ComponentModel_AddNewDisabled");

        /// <summary>Cannot remove item from the binding list because AllowRemove is false.</summary>
        internal static string ComponentModelRemoveDisabled => Get("ComponentModel_RemoveDisabled");

        /// <summary>Cannot change ObservableBindingList during a CollectionChanged or ListChanged event.</summary>
        internal static string ComponentModelReentrancyNotAllowed => Get("ComponentModel_ReentrancyNotAllowed");

        /// <summary>Object is not in editing state.</summary>
        internal static string ComponentModelNotEditing => Get("ComponentModel_NotEditing");

        /// <summary>&lt;Missing property value&gt;</summary>
        internal static string ComponentModelMissingPropertyReference => Get("ComponentModel_MissingPropertyReference");

        /// <summary>The DoValidation method returned null.</summary>
        internal static string ComponentModelDoValidationNull => Get("ComponentModel_DoValidationNull");

        /// <summary>'Enabled' state must have a boolean value.</summary>
        internal static string ComponentModelEnabledMustBeBool => Get("ComponentModel_EnabledMustBeBool");

        /// <summary>Source must be an object instance for instance events and a Type for static events.</summary>
        internal static string ComponentModelInvalidCommandSource => Get("ComponentModel_InvalidCommandSource");

        /// <summary>Cannot add an already disposed binding to this collection.</summary>
        internal static string ComponentModelCannotAddDisposedBinding => Get("ComponentModel_CannotAddDisposedBinding");

        #endregion

        #region Enum/EnumComparer

        /// <summary>Type parameter is expected to be a System.Enum type.</summary>
        internal static string EnumTypeParameterInvalid => Get("Enum_TypeParameterInvalid");

        #endregion

        #region FastRandom

        /// <summary>At least one of the seeds must be nonzero.</summary>
        internal static string FastRandomZeroSeeds => Get("FastRandom_ZeroSeeds");

        #endregion

        #region PerformanceTest

        /// <summary>No test cases are added.</summary>
        internal static string PerformanceTestNoTestCases => Get("PerformanceTest_NoTestCases");

        /// <summary>item</summary>
        internal static string PerformanceTestItem => Get("PerformanceTest_Item");

        /// <summary>byte</summary>
        internal static string PerformanceTestByte => Get("PerformanceTest_Byte");

        /// <summary> No difference</summary>
        internal static string PerformanceTestNoDifference => Get("PerformanceTest_NoDifference");

        /// <summary>Performance Test</summary>
        internal static string PerformanceTestDefaultName => Get("PerformanceTest_DefaultName");

        /// <summary>size (shortest first)</summary>
        internal static string PerformanceTestSortBySize => Get("PerformanceTest_SortBySize");

        /// <summary>time (quickest first)</summary>
        internal static string PerformanceTestSortByTime => Get("PerformanceTest_SortByTime");

        /// <summary>fulfilled iterations (the most first)</summary>
        internal static string PerformanceTestSortByIterations => Get("PerformanceTest_SortByIterations");

        /// <summary>--------------------------------------------------</summary>
        internal static string PerformanceTestSeparator => Get("PerformanceTest_Separator");

        /// <summary>&#x9; &lt;---- Best</summary>
        internal static string PerformanceTestBestMark => Get("PerformanceTest_BestMark");

        /// <summary>&#x9; &lt;---- Worst</summary>
        internal static string PerformanceTestWorstMark => Get("PerformanceTest_WorstMark");

        /// <summary>  Worst-Best difference: </summary>
        internal static string PerformanceTestWorstBestDiff => Get("PerformanceTest_WorstBestDiff");

        /// <summary>Dumped result:</summary>
        internal static string PerformanceTestDumpedResult => Get("PerformanceTest_DumpedResult");

        /// <summary>Error dump:</summary>
        internal static string PerformanceTestDumpedError => Get("PerformanceTest_DumpedError");

        #endregion

        #region Profiler

        /// <summary>&lt;Uncategorized&gt;</summary>
        internal static string ProfilerUncategorized => Get("Profiler_Uncategorized");

        #endregion

        #region Reflection

        /// <summary>MethodInfo or ConstructorInfo expected.</summary>
        internal static string ReflectionInvalidMethodBase => Get("Reflection_InvalidMethodBase");

        /// <summary>Cannot treat method as a property setter.</summary>
        internal static string ReflectionCannotTreatPropertySetter => Get("Reflection_CannotTreatPropertySetter");

        /// <summary>Argument must be either Type or ConstructorInfo.</summary>
        internal static string ReflectionTypeOrCtorInfoExpected => Get("Reflection_TypeOrCtorInfoExpected");

        /// <summary>A ConstructorInfo of an instance constructor is expected.</summary>
        internal static string ReflectionInstanceCtorExpected => Get("Reflection_InstanceCtorExpected");

        /// <summary>Getting property via TypeDescriptor is not supported in this overload of GetProperty method.</summary>
        internal static string ReflectionGetPropertyTypeDescriptorNotSupported => Get("Reflection_GetPropertyTypeDescriptorNotSupported");

        /// <summary>Setting property via TypeDescriptor is not supported in this overload of SetProperty method.</summary>
        internal static string ReflectionSetPropertyTypeDescriptorNotSupported => Get("Reflection_SetPropertyTypeDescriptorNotSupported");

        /// <summary>A static property cannot be retrieved via TypeDescriptor.</summary>
        internal static string ReflectionCannotGetStaticPropertyTypeDescriptor => Get("Reflection_CannotGetStaticPropertyTypeDescriptor");

        /// <summary>A static property cannot be set via TypeDescriptor.</summary>
        internal static string ReflectionCannotSetStaticPropertyTypeDescriptor => Get("Reflection_CannotSetStaticPropertyTypeDescriptor");

        /// <summary>Indexer parameters are empty.</summary>
        internal static string ReflectionEmptyIndices => Get("Reflection_EmptyIndices");

        /// <summary>An indexer cannot be retrieved via TypeDescriptor.</summary>
        internal static string ReflectionGetIndexerTypeDescriptorNotSupported => Get("Reflection_GetIndexerTypeDescriptorNotSupported");

        /// <summary>An indexer cannot be set via TypeDescriptor.</summary>
        internal static string ReflectionSetIndexerTypeDescriptorNotSupported => Get("Reflection_SetIndexerTypeDescriptorNotSupported");

        /// <summary>Index parameters cannot be cast to integer values.</summary>
        internal static string ReflectionIndexParamsTypeMismatch => Get("Reflection_IndexParamsTypeMismatch");

        /// <summary>Instance is null for a non-static member.</summary>
        internal static string ReflectionInstanceIsNull => Get("Reflection_InstanceIsNull");

        /// <summary>The method to invoke is generic but no generic parameters were passed.</summary>
        internal static string ReflectionTypeParamsAreNull => Get("Reflection_TypeParamsAreNull");

        /// <summary>Could not create generic method. For details see inner exception.</summary>
        internal static string ReflectionCannotCreateGenericMethod => Get("Reflection_CannotCreateGenericMethod");

        /// <summary>Invoking a method via TypeDescriptor is not supported.</summary>
        internal static string ReflectionInvokeMethodTypeDescriptorNotSupported => Get("Reflection_InvokeMethodTypeDescriptorNotSupported");

        /// <summary>Invoking a constructor via TypeDescriptor is not supported in this overload of CreateInstance method.</summary>
        internal static string ReflectionInvokeCtorTypeDescriptorNotSupported => Get("Reflection_InvokeCtorTypeDescriptorNotSupported");

        /// <summary>A field cannot be set via TypeDescriptor.</summary>
        internal static string ReflectionSetFieldTypeDescriptorNotSupported => Get("Reflection_SetFieldTypeDescriptorNotSupported");

        /// <summary>A field cannot be retrieved via TypeDescriptor.</summary>
        internal static string ReflectionGetFieldTypeDescriptorNotSupported => Get("Reflection_GetFieldTypeDescriptorNotSupported");

        /// <summary>Expression is not a method call.</summary>
        internal static string ReflectionNotAMethod => Get("Reflection_NotAMethod");

        /// <summary>In this ResolveType overload the type name should not contain the assembly name.</summary>
        internal static string ReflectionTypeWithAssemblyName => Get("Reflection_TypeWithAssemblyName");

        /// <summary>DeclaringType of the provided member should not be null.</summary>
        internal static string ReflectionDeclaringTypeExpected => Get("Reflection_DeclaringTypeExpected");

        /// <summary>This operation is not supported if the executing assembly specifies both the AllowPartiallyTrustedCallersAttribute and the SecurityRulesAttribute with SecurityRuleSet.Level2 (which is the default if not defined). You can try the following options:
        /// - Use the SecurityRulesAttribute with SecurityRuleSet.Level1. This is the recommended solution.
        /// - Grant SecurityPermission with the SecurityPermissionFlag.SkipVerification flag when creating the restricted AppDomain.
        /// - Use the SecurityRulesAttribute with SkipVerificationInFullTrust = true. If used with SecurityRuleSet.Level2 this will not solve the problem from a partially trusted domain though.
        /// - Remove the AllowPartiallyTrustedCallersAttribute. This will not allow partially trusted callers to use your assembly though.</summary>
        internal static string ReflectionSecuritySettingsConflict => Get("Reflection_SecuritySettingsConflict");

        /// <summary>Generic access of indexers with more than one index parameters is not supported. Use the non-generic Get/Set methods to access such indexers.</summary>
        internal static string ReflectionIndexerGenericNotSupported => Get("Reflection_IndexerGenericNotSupported");

        /// <summary>Generic access of methods with more than four parameters is not supported. Use the non-generic Invoke method to access such methods.</summary>
        internal static string ReflectionMethodGenericNotSupported => Get("Reflection_MethodGenericNotSupported");

        /// <summary>Generic access of constructors with more than four parameters. Use the non-generic CreateInstance method to access such constructors.</summary>
        internal static string ReflectionCtorGenericNotSupported => Get("Reflection_CtorGenericNotSupported");

        /// <summary>Type or member with open generic arguments cannot be reflected.</summary>
        internal static string ReflectionGenericMember => Get("Reflection_GenericMember");

        /// <summary>Generic access of potentially mutating value type members with pointer parameters or pointer return value is not supported in the .NET Standard 2.0 version of this library. Use the non-generic access instead.</summary>
        internal static string ReflectionValueTypeWithPointersGenericNetStandard20 => Get("Reflection_ValueTypeWithPointersGenericNetStandard20");

        /// <summary>Generic access of potentially mutating value type members with pointer parameters or pointer return value is not supported in native AOT mode. Use the non-generic access instead.</summary>
        internal static string ReflectionValueTypeWithPointersGenericAot => Get("Reflection_ValueTypeWithPointersGenericAot");

        /// <summary>Resolving function pointers is not supported on this platform.</summary>
        internal static string ReflectionFunctionPointersNotSupported => Get("Reflection_FunctionPointersNotSupported");

        /// <summary>Getting function pointer fields in AOT mode requires targeting .NET 9.0 or later.</summary>
        internal static string ReflectionFunctionPointersNotSupportedAot => Get("Reflection_FunctionPointersNotSupportedAot");

        /// <summary>Setting static indexers with ref return value is not supported.</summary>
        internal static string ReflectionRefReturnStaticIndexerNotSupported => Get("Reflection_RefReturnStaticIndexerNotSupported");

        #endregion

        #region Resources

        /// <summary>Property can be changed only before the enumeration.</summary>
        internal static string ResourcesInvalidResXReaderPropertyChange => Get("Resources_InvalidResXReaderPropertyChange");

        /// <summary>Property can be changed only before adding a row or generating any content.</summary>
        internal static string ResourcesInvalidResXWriterPropertyChange => Get("Resources_InvalidResXWriterPropertyChange");

        /// <summary>Resource writer has already been saved. You may not edit it.</summary>
        internal static string ResourcesWriterSaved => Get("Resources_WriterSaved");

        /// <summary>This operation is invalid when Source is CompiledOnly.</summary>
        internal static string ResourcesHybridResSourceBinary => Get("Resources_HybridResSourceBinary");

        /// <summary>Setting this property is invalid when UseLanguageSettings is true.</summary>
        internal static string ResourcesInvalidDrmPropertyChange => Get("Resources_InvalidDrmPropertyChange");

        /// <summary>In safe mode it is not supported to resolve types by a type resolution service.</summary>
        internal static string ResourcesTypeResolverInSafeModeNotSupported => Get("Resources_TypeResolverInSafeModeNotSupported");

        /// <summary>The HybridResourceManager and DynamicResourceManager use System.ResourceManager for compiled resources, which is very limited in native AOT mode.
        /// The compiled resources must not contain any types other than string, byte array, memory stream or primitive types, whereas other types still can be used from .resx resource files.
        /// Please also note that for embedded byte arrays and memory streams the compiled resources tolerate assembly qualified names only (with no alias), using the mscorlib identity.</summary>
        internal static string ResourcesUnsupportedCompiledResourcesAot => Get("Resources_UnsupportedCompiledResourcesAot");

        /// <summary>The stream of the compiled resources is invalid or corrupted.</summary>
        internal static string ResourcesCompiledStreamInvalid => Get("Resources_CompiledStreamInvalid");

        #endregion

        #region Serialization (any ways)

        /// <summary>Serialization of function pointer types is not supported on this platform.</summary>
        internal static string SerializationFunctionPointerTypeNotSupported => Get("Serialization_FunctionPointerTypeNotSupported");

        /// <summary>In native AOT mode it is not supported to deserialize arrays with non-zero lower bounds.</summary>
        internal static string SerializationNonZeroBasedArrayAotNotSupported => Get("Serialization_NonZeroBasedArrayAotNotSupported");

        /// <summary>The selected way of serialization requires to target .NET 7.0 or later in native AOT mode.</summary>
        internal static string SerializationOrderedFieldsNotSupportedAot => Get("Serialization_OrderedFieldsNotSupportedAot");
        
        #endregion

        #region StreamExtensions

        /// <summary>Source stream cannot be read.</summary>
        internal static string StreamExtensionsStreamCannotRead => Get("StreamExtensions_StreamCannotRead");

        /// <summary>Destination stream cannot be written.</summary>
        internal static string StreamExtensionsStreamCannotWrite => Get("StreamExtensions_StreamCannotWrite");

        #endregion

        #region StringExtensions

        /// <summary>Separator is null or empty.</summary>
        internal static string StringExtensionsSeparatorNullOrEmpty => Get("StringExtensions_SeparatorNullOrEmpty");

        /// <summary>Source must consist of even amount of hex digits.</summary>
        internal static string StringExtensionsSourceLengthNotEven => Get("StringExtensions_SourceLengthNotEven");

        #endregion

        #region StringSegment

        /// <summary>The string segment represents a null string.</summary>
        internal static string StringSegmentNull => Get("StringSegment_Null");

        #endregion

        #region XmlSerialization

        /// <summary>Type of the root element is not specified.</summary>
        internal static string XmlSerializationRootTypeMissing => Get("XmlSerialization_RootTypeMissing");

        /// <summary>Array length or dimensions are not specified.</summary>
        internal static string XmlSerializationArrayNoLength => Get("XmlSerialization_ArrayNoLength");

        /// <summary>Corrupt array data: Bad CRC.</summary>
        internal static string XmlSerializationCrcError => Get("XmlSerialization_CrcError");

        /// <summary>Mixed compact and non-compact array content found.</summary>
        internal static string XmlSerializationMixedArrayFormats => Get("XmlSerialization_MixedArrayFormats");

        /// <summary>Key element not found in key/value pair element.</summary>
        internal static string XmlSerializationKeyValueMissingKey => Get("XmlSerialization_KeyValueMissingKey");

        /// <summary>Value element not found in key/value pair element.</summary>
        internal static string XmlSerializationKeyValueMissingValue => Get("XmlSerialization_KeyValueMissingValue");

        /// <summary>Multiple Key elements occurred in key-value element.</summary>
        internal static string XmlSerializationMultipleKeys => Get("XmlSerialization_MultipleKeys");

        /// <summary>Multiple Value elements occurred in key-value element.</summary>
        internal static string XmlSerializationMultipleValues => Get("XmlSerialization_MultipleValues");

        /// <summary>Unexpected end of XML content.</summary>
        internal static string XmlSerializationUnexpectedEnd => Get("XmlSerialization_UnexpectedEnd");

        #endregion

        #endregion

        #region Methods

        #region Internal Methods

        #region General

        /// <summary>
        /// Just an empty method to be able to trigger the static constructor without running any code other than field initializations.
        /// </summary>
        internal static void Initialize()
        {
        }

        /// <summary>Specified argument must be greater than {0}.</summary>
        internal static string ArgumentMustBeGreaterThan<T>(T limit) => Get("General_ArgumentMustBeGreaterThanFormat", limit);

        /// <summary>Specified argument must be greater than or equal to {0}.</summary>
        internal static string ArgumentMustBeGreaterThanOrEqualTo<T>(T limit) => Get("General_ArgumentMustBeGreaterThanOrEqualToFormat", limit);

        /// <summary>Specified argument must be less than {0}.</summary>
        internal static string ArgumentMustBeLessThan<T>(T limit) => Get("General_ArgumentMustBeGreaterThanFormat", limit);

        /// <summary>Specified argument must be less than or equal to {0}.</summary>
        internal static string ArgumentMustBeLessThanOrEqualTo<T>(T limit) => Get("General_ArgumentMustBeLessThanOrEqualToFormat", limit);

        /// <summary>Specified argument must be between {0} and {1}.</summary>
        internal static string ArgumentMustBeBetween<T>(T low, T high) => Get("General_ArgumentMustBeBetweenFormat", low, high);

        /// <summary>Property '{0}' must not be null.</summary>
        internal static string PropertyNull(string propertyName) => Get("General_PropertyNullFormat", propertyName);

        /// <summary>Property '{0}' must be greater than {1}.</summary>
        internal static string PropertyMustBeGreaterThan<T>(string propertyName, T limit) => Get("General_PropertyMustBeGreaterThanFormat", propertyName, limit);

        /// <summary>Property '{0}' must be greater than or equal to {1}.</summary>
        internal static string PropertyMustBeGreaterThanOrEqualTo<T>(string propertyName, T limit) => Get("General_PropertyMustBeGreaterThanOrEqualToFormat", propertyName, limit);

        /// <summary>Property '{0}' must be less than {1}.</summary>
        internal static string PropertyMustBeLessThan<T>(string propertyName, T limit) => Get("General_PropertyMustBeLessThanFormat", propertyName, limit);

        /// <summary>Property '{0}' must be less than or equal to {1}.</summary>
        internal static string PropertyMustBeLessThanOrEqualTo<T>(string propertyName, T limit) => Get("General_PropertyMustBeLessThanOrEqualToFormat", propertyName, limit);

        /// <summary>Property '{0}' must be between {1} and {2}.</summary>
        internal static string PropertyMustBeBetween<T>(string propertyName, T low, T high) => Get("General_PropertyMustBeBetweenFormat", propertyName, low, high);

        /// <summary>Property '{0}' must be greater than property '{1}'.</summary>
        internal static string PropertyMustBeGreaterThanProperty(string propertyGreater, string propertyLess) => Get("General_PropertyMustBeGreaterThanPropertyFormat", propertyGreater, propertyLess);

        /// <summary>Property '{0}' must be greater than or equal to property '{1}'.</summary>
        internal static string PropertyMustBeGreaterThanOrEqualToProperty(string propertyGreater, string propertyLess) => Get("General_PropertyMustBeGreaterThanOrEqualToPropertyFormat", propertyGreater, propertyLess);

        /// <summary>Property '{0}': {1}</summary>
        internal static string PropertyMessage(string propertyName, string message) => Get("General_PropertyMessageFormat", propertyName, message);

        /// <summary>Enum instance of '{0}' type must be one of the following values: {1}.</summary>
        internal static string EnumOutOfRangeWithValues<TEnum>(TEnum value = default) where TEnum : struct, Enum => Get("General_EnumOutOfRangeWithValuesFormat", value.GetType().Name, FormatEnumValues<TEnum>());

        /// <summary>Enum instance of '{0}' type must consist of the following flags: {1}.</summary>
        internal static string FlagsEnumOutOfRangeWithValues<TEnum>(TEnum value = default) where TEnum : struct, Enum => Get("General_FlagsEnumOutOfRangeWithValuesFormat", value.GetType().Name, FormatEnumFlags<TEnum>());

        /// <summary>Enum instance of '{0}' type must be one of the defined values.</summary>
        internal static string EnumOutOfRange<TEnum>(TEnum value = default) where TEnum : struct, Enum => Get("General_EnumOutOfRangeFormat", value.GetType().Name);

        /// <summary>Enum instance of '{0}' type must consist of the defined flags.</summary>
        internal static string FlagsEnumOutOfRange<TEnum>(TEnum value = default) where TEnum : struct, Enum => Get("General_FlagsEnumOutOfRangeFormat", value.GetType().Name);

        /// <summary>Specified argument is expected to be an instance of type {0}.</summary>
        internal static string NotAnInstanceOfType(Type type) => Get("General_NotAnInstanceOfTypeFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Element at index {0} is expected to be an instance of type {1}.</summary>
        internal static string ElementNotAnInstanceOfType(int index, Type type) => Get("General_ElementNotAnInstanceOfTypeFormat", index, type.GetName(TypeNameKind.LongName));

        /// <summary>Value "{0}" contains illegal path characters.</summary>
        internal static string ValueContainsIllegalPathCharacters(string path) => Get("General_ValueContainsIllegalPathCharactersFormat", path);

        /// <summary>Either the IAsyncResult object did not come from the corresponding '{0}' method, or the End method was called multiple times with the same IAsyncResult.</summary>
        internal static string InvalidAsyncResult(string beginMethodName) => Get("General_InvalidAsyncResultFormat", beginMethodName);

        /// <summary>The value "{0}" is not of type "{1}" and cannot be used in this generic collection.</summary>
        internal static string ICollectionNonGenericValueTypeInvalid(object? value, Type type) => Get("ICollection_NonGenericValueTypeInvalidFormat", value, type.GetName(TypeNameKind.LongName));

        /// <summary>The key "{0}" is not of type "{1}" and cannot be used in this generic collection.</summary>
        internal static string IDictionaryNonGenericKeyTypeInvalid(object key, Type type) => Get("IDictionary_NonGenericKeyTypeInvalidFormat", key, type.GetName(TypeNameKind.LongName));

        #endregion

        #region General Internal

        /// <summary>Internal Error: {0}</summary>
        /// <remarks>Use this method to avoid CA1303 for using string literals in internal errors that never supposed to occur.</remarks>
        internal static string InternalError(string msg) => Get("General_InternalErrorFormat", msg);

        /// <summary>Type '{0}' cannot be used as a type argument of generic type '{1}', because it contains references.</summary>
        internal static string UnmanagedTypeArgumentExpected<T>(Type genType) => Get("General_UnmanagedTypeArgumentExpectedFormat", typeof(T).GetName(TypeNameKind.LongName), genType.GetName(TypeNameKind.LongName));

        /// <summary>Type '{0}' cannot be the type argument of this method because it contains references.</summary>
        internal static string UnmanagedMethodTypeArgumentExpected<T>() => Get("General_UnmanagedMethodTypeArgumentExpectedFormat", typeof(T).GetName(TypeNameKind.LongName));

        /// <summary>Native code of the generic method '{0}' is missing for the following type argument(s): {2}.
        /// In native AOT mode you need to reference the constructed method in your code. You can fix it by adding the following snippet to your application initialization (apply the type arguments):
        /// {1}</summary>
        internal static string GenericMethodMissingAot(string methodName, string preserveExample, string typeArguments)
            => Get("General_GenericMethodMissingAotFormat", methodName, preserveExample, typeArguments);

        #endregion

        #region BinarySerialization

        /// <summary>Serialization of type {0} is not supported with following serialization options: {1}.
        /// You can try to enable the RecursiveSerializationAsFallback flag, though the serialized data will possibly not be able to be deserialized using the SafeMode flag.</summary>
        internal static string BinarySerializationNotSupported(Type type, BinarySerializationOptions options) => Get("BinarySerialization_NotSupportedFormat", type.GetName(TypeNameKind.LongName), options.ToString<BinarySerializationOptions>());

        /// <summary>Invalid enum base type: {0}. Serialization stream corrupted?</summary>
        internal static string BinarySerializationInvalidEnumBase(string dataType) => Get("BinarySerialization_InvalidEnumBaseFormat", dataType);

        /// <summary>Cannot deserialize as a standalone object: {0}</summary>
        internal static string BinarySerializationCannotDeserializeObject(string dataType) => Get("BinarySerialization_CannotDeserializeObjectFormat", dataType);

        /// <summary>Cannot deserialize type on this platform: {0}</summary>
        internal static string BinarySerializationTypePlatformNotSupported(string dataType) => Get("BinarySerialization_TypePlatformNotSupportedFormat", dataType);

        /// <summary>Type "{0}" cannot be deserialized because its type hierarchy has been changed since serialization. Use IgnoreObjectChanges option to suppress this exception.</summary>
        internal static string BinarySerializationObjectHierarchyChanged(Type type) => Get("BinarySerialization_ObjectHierarchyChangedFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Generic method with signature "{0}" was not found in type "{1}".</summary>
        internal static string BinarySerializationGenericMethodNotFound(string signature, Type type) => Get("BinarySerialization_GenericMethodNotFoundFormat", signature, type.GetName(TypeNameKind.LongName));

        /// <summary>Type "{0}" cannot be deserialized because it has no field "{1}". To call the deserialization constructor implement the ISerializable interface. Use IgnoreObjectChanges option to suppress this exception.</summary>
        internal static string BinarySerializationMissingField(Type type, string field) => Get("BinarySerialization_MissingFieldFormat", type.GetName(TypeNameKind.LongName), field);

        /// <summary>Type "{0}" cannot be deserialized in safe mode, because the serialization stream contains no data for field "{1}". If the field has been newly added since producing the serialization stream, and it is safe to omit this field, you can mark the field by the [OptionalField] attribute. To handle this issue in the deserialization constructor implement the ISerializable interface. Use IgnoreObjectChanges option to suppress this exception.</summary>
        internal static string BinarySerializationAddedField(Type type, string field) => Get("BinarySerialization_AddedFieldFormat", type.GetName(TypeNameKind.LongName), field);

        /// <summary>Type "{0}" cannot be deserialized because field "{1}" is missing. Use the IgnoreObjectChanges option to suppress this exception.
        /// You can prevent trimming the fields of a type by adding the following snippet to your application initialization:
        /// SerializedType _ = typeof(MySerializedType);
        ///
        /// Alternatively, you can include the type in the expectedTypes parameter at the deserialization methods, using the overloads where the element type of expectedTypes is SerializedType.
        /// </summary>
        internal static string BinarySerializationMissingFieldAot(Type type, string field) => Get("BinarySerialization_MissingFieldAotFormat", type.GetName(TypeNameKind.LongName), field);

        /// <summary>Type "{0}" cannot be deserialized because field "{1}" not found in type "{2}". Use IgnoreObjectChanges option to suppress this exception.</summary>
        internal static string BinarySerializationMissingFieldBase(Type type, string field, Type baseType) => Get("BinarySerialization_MissingFieldBaseFormat", type.GetName(TypeNameKind.LongName), field, baseType);

        /// <summary>Type "{0}" cannot be deserialized in safe mode, because the serialization stream contains no data for field "{1}" in type "{2}". If the field has been newly added since producing the serialization stream, and it is safe to omit this field, you can mark the field by the [OptionalField] attribute. To handle this issue in the deserialization constructor implement the ISerializable interface. Use IgnoreObjectChanges option to suppress this exception.</summary>
        internal static string BinarySerializationAddedFieldBase(Type type, string field, Type baseType) => Get("BinarySerialization_AddedFieldBaseFormat", type.GetName(TypeNameKind.LongName), field, baseType);

        /// <summary>Type "{0}" does not have a special constructor to deserialize it as ISerializable.</summary>
        internal static string BinarySerializationMissingISerializableCtor(Type type) => Get("BinarySerialization_MissingISerializableCtorFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>ISerializable special constructor was not found on type "{0}". 
        /// You can prevent trimming the special constructor of a type by adding the following snippet to your application initialization:
        /// SerializedType _ = typeof(MySerializedType);
        ///
        /// Alternatively, you can include the type in the expectedTypes parameter at the deserialization methods, using the overloads where the element type of expectedTypes is SerializedType.
        /// </summary>
        internal static string BinarySerializationMissingISerializableCtorAot(Type type) => Get("BinarySerialization_MissingISerializableCtorAotFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>The serialization surrogate has changed the reference of the result object, which prevented resolving circular references to itself. Object type: {0}</summary>
        internal static string BinarySerializationSurrogateChangedObject(Type type) => Get("BinarySerialization_SurrogateChangedObjectFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Could not decode data type: {0}. Serialization stream corrupted?</summary>
        internal static string BinarySerializationCannotDecodeDataType(string dataType) => Get("BinarySerialization_CannotDecodeDataTypeFormat", dataType);

        /// <summary>Could not decode collection type: {0}. Serialization stream corrupted?</summary>
        internal static string BinarySerializationCannotDecodeCollectionType(string dataType) => Get("BinarySerialization_CannotDecodeCollectionTypeFormat", dataType);

        /// <summary>Creating read-only collection of type "{0}" is not supported. Serialization stream corrupted?</summary>
        internal static string BinarySerializationReadOnlyCollectionNotSupported(string dataType) => Get("BinarySerialization_ReadOnlyCollectionNotSupportedFormat", dataType);

        /// <summary>Cannot resolve assembly in safe mode: "{0}".
        /// You may try to preload the assembly before deserialization or to disable SafeMode if the serialization stream is from a trusted source.</summary>
        internal static string BinarySerializationCannotResolveAssemblySafe(string name) => Get("BinarySerialization_CannotResolveAssemblySafeFormat", name);

        /// <summary>Unexpected type name "{0}".
        /// In safe mode you should specify the expected types in the expectedCustomTypes parameter of the deserialization methods.</summary>
        internal static string BinarySerializationCannotResolveExpectedTypeSafe(string dataType) => Get("BinarySerialization_CannotResolveExpectedTypeSafeFormat", dataType);

        /// <summary>Unexpected type name "{0}".
        /// If the expectedCustomTypes parameter was specified in the deserialization methods in legacy safe mode, then it should contain every type referred by the serialization stream.</summary>
        internal static string BinarySerializationCannotResolveExpectedTypeSafeLegacy(string dataType) => Get("BinarySerialization_CannotResolveExpectedTypeSafeLegacyFormat", dataType);

        /// <summary>Expected type name "{0}" must be unique in SafeMode if the serialization stream has omitted assembly names.</summary>
        internal static string BinarySerializationExpectedTypeOmittedAssemblyNameSafe(string dataType) => Get("BinarySerialization_ExpectedTypeOmittedAssemblyNameSafeFormat", dataType);

        /// <summary>Could not resolve type "{0}" in assembly "{1}".</summary>
        internal static string BinarySerializationCannotResolveTypeInAssembly(string typeName, string asmName) => Get("BinarySerialization_CannotResolveTypeInAssemblyFormat", typeName, asmName);

        /// <summary>Could not resolve type "{0}" in assembly "{1}".
        /// You may try to preload the assembly before deserialization or disable SafeMode if the serialization stream is from a trusted source.</summary>
        internal static string BinarySerializationCannotResolveTypeInAssemblySafe(string typeName, string asmName) => Get("BinarySerialization_CannotResolveTypeInAssemblySafeFormat", typeName, asmName);

        /// <summary>Unexpected type "{0}" in assembly "{1}".
        /// In safe mode you should specify the expected types in the expectedCustomTypes parameter of the deserialization methods.
        /// If assembly has a partial name or its identity has changed since the serialization you can use the ForwardedTypesSerializationBinder if you set its SafeMode to true.</summary>
        internal static string BinarySerializationCannotResolveExpectedTypeInAssemblySafe(string typeName, string asmName) => Get("BinarySerialization_CannotResolveExpectedTypeInAssemblySafeFormat", typeName, asmName);

        /// <summary>Unexpected element in serialization info: {0}. Maybe the instance was not serialized by NameInvariantSurrogateSelector.</summary>
        internal static string BinarySerializationUnexpectedSerializationInfoElement(string elementName) => Get("BinarySerialization_UnexpectedSerializationInfoElementFormat", elementName);

        /// <summary>Object hierarchy has been changed since serialization of type "{0}".</summary>
        internal static string BinarySerializationObjectHierarchyChangedSurrogate(Type type) => Get("BinarySerialization_ObjectHierarchyChangedSurrogateFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Number of serializable fields in type "{0}" has been decreased since serialization so cannot deserialize type "{1}".</summary>
        internal static string BinarySerializationMissingFieldSurrogate(Type baseType, Type type) => Get("BinarySerialization_MissingFieldSurrogateFormat", baseType, type.GetName(TypeNameKind.LongName));

        /// <summary>Fields might have been reordered since serialization. Cannot deserialize type "{0}" because cannot assign value "{1}" to field "{2}.{3}".</summary>
        internal static string BinarySerializationUnexpectedFieldType(Type type, object? value, Type declaringType, string fieldName) => Get("BinarySerialization_UnexpectedFieldTypeFormat", type.GetName(TypeNameKind.LongName), value, declaringType, fieldName);

        /// <summary>The current domain has insufficient permissions to create an empty instance of type "{0}" without a default constructor.</summary>
        internal static string BinarySerializationCannotCreateUninitializedObject(Type type) => Get("BinarySerialization_CannotCreateUninitializedObjectFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Could not create an empty instance of type "{0}" because the metadata is missing in AOT mode.
        /// You can prevent trimming the metadata of a type by adding the following snippet to your application initialization:
        /// SerializedType _ = typeof(MySerializedType);
        ///
        /// Alternatively, you can include the type in the expectedTypes parameter at the deserialization methods, using the overloads where the element type of expectedTypes is SerializedType.
        /// </summary>
        internal static string BinarySerializationCannotCreateUninitializedObjectAot(Type type) => Get("BinarySerialization_CannotCreateUninitializedObjectAotFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>In safe mode it is not supported to deserialize type "{0}". If it's because it is not marked by the SerializableAttribute you can try to enable the AllowNonSerializableExpectedCustomTypes option.</summary>
        internal static string BinarySerializationCannotCreateSerializableObjectSafe(Type type) => Get("BinarySerialization_CannotCreateSerializableObjectSafe", type.GetName(TypeNameKind.LongName));

        /// <summary>Type '{0}' was serialized as an IBinarySerializable instance though it is not IBinarySerializable now.</summary>
        internal static string BinarySerializationNotBinarySerializable(Type type) => Get("BinarySerialization_NotBinarySerializableFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Type '{0}' was serialized as a raw value type, though it is not a value type now.</summary>
        internal static string BinarySerializationNotAValueType(Type type) => Get("BinarySerialization_NotAValueTypeFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Type '{0}' was serialized as an enum type though it is not an enum now.</summary>
        internal static string BinarySerializationNotAnEnum(Type type) => Get("BinarySerialization_NotAnEnumFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Deserialization of an IObjectReference instance has an unresolvable circular reference to itself as an element in a collection of type '{0}'. Either try to use the ForceRecursiveSerializationOfSupportedTypes option on serialization, or avoid serializing circular references in the container object.</summary>
        internal static string BinarySerializationCircularIObjectReferenceCollection(Type type) => Get("BinarySerialization_CircularIObjectReferenceCollectionFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Could not deserialize the collection of type '{0}' because it has a circular reference to itself as an element, and the collection requires a proxy builder to populate.</summary>
        internal static string BinarySerializationCircularBuilderReferenceCollection(Type type) => Get("BinarySerialization_CircularBuilderReferenceCollectionFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>The stream contains a collection of type '{0}', which is not supported on this platform.</summary>
        internal static string BinarySerializationCollectionPlatformNotSupported(string dataType) => Get("BinarySerialization_CollectionPlatformNotSupportedFormat", dataType);

        /// <summary>Value type '{0}' cannot be deserialized from raw data in safe mode, because it contains references or unmanaged pointers. If the serialization stream is from a trusted source you may try to disable safe mode to attempt the deserialization anyway.</summary>
        internal static string BinarySerializationValueTypeContainsReferenceOrPointerSafe(Type type) => Get("BinarySerialization_ValueTypeContainsReferenceOrPointerSafeFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Value type '{0}' cannot be deserialized from raw data in safe mode. To avoid this exception in safe mode, disable the CompactSerializationOfStructures option on serialization. If the serialization stream belongs to an identical CPU architecture, you may try to enable the LegacySafeMode option instead of SafeMode.</summary>
        internal static string BinarySerializationValueTypeRawSafe(Type type) => Get("BinarySerialization_ValueTypeRawSafeFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>In native AOT mode it is not supported to deserialize value type '{0}' from raw data in safe mode, because it cannot be determined if the operation is safe.</summary>
        internal static string BinarySerializationValueTypeSafeAot(Type type) => Get("BinarySerialization_ValueTypeSafeAotFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>In safe mode it is not supported to set pointer field '{0}.{1}' to a non-null value by default object graph deserialization.</summary>
        internal static string BinarySerializationPointerFieldSafe(Type type, string fieldName) => Get("BinarySerialization_PointerFieldSafeFormat", type.GetName(TypeNameKind.LongName), fieldName);

        /// <summary>Type is not a simple runtime element type or generic type definition: {0}</summary>
        internal static string SerializationRootTypeExpected(Type t) => Get("Serialization_RootTypeExpectedFormat", t.GetName(TypeNameKind.LongName));

        /// <summary>Could not determine the managed size of type '{0}' in a non-generic way. In native AOT mode it requires targeting .NET 9.0 or later.</summary>
        internal static string BinarySerializationValueTypeSizeNotAvailableAot(Type t) => Get("BinarySerialization_ValueTypeSizeNotAvailableAotFormat", t.GetName(TypeNameKind.LongName));

        /// <summary>In native AOT mode it is not supported to safely copy the elements of an inline array of element type {0}, because it contains managed references, and the safe access requires dynamic code.</summary>
        internal static string BinarySerializationInlineArrayNotSupportedAot(Type type) => Get("BinarySerialization_InlineArrayNotSupportedAotFormat", type.GetName(TypeNameKind.LongName));

        #endregion

        #region Cache<TKey, TValue>

        /// <summary>Cache&lt;{0}, {1}&gt; cache statistics:
        /// <br/>Count: {2}
        /// <br/>Capacity: {3}
        /// <br/>Number of writes: {4}
        /// <br/>Number of reads: {5}
        /// <br/>Number of cache hits: {6}
        /// <br/>Number of deletes: {7}
        /// <br/>Hit rate: {8:P2}</summary>
        internal static string CacheStatistics(string keyName, string valueName, int count, int capacity, int writes, int reads, int hits, int deletes, float rate) => Get("Cache_StatisticsFormat", keyName, valueName, count, capacity, writes, reads, hits, deletes, rate);

        #endregion

        #region CastArray<TFrom, TTo>

        /// <summary>Length of buffer is too big to reinterpret it as type '{0}'.</summary>
        internal static string CastArrayBufferTooBigForCastLength(Type type) => Get("CastArray_BufferTooBigForCastLengthFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>When the underlying type is '{1}' and the cast type is '{2}', '{0}' cannot be used as a start index for slicing because it cannot be aligned with an element in the underlying array. You can try to use the AsSpan property and the MemoryMarshal.Cast method if spans and misaligned memory access are supported on the current platform.</summary>
        internal static string CastArraySliceWrongStartIndex(int index, Type from, Type to) => Get("CastArray_SliceWrongStartIndexFormat", index, from.GetName(TypeNameKind.LongName), to.GetName(TypeNameKind.LongName));

        #endregion

        #region CircularSortedList<T>

        /// <summary>Type of value should be either {0} or DictionaryEntry.</summary>
        internal static string CircularSortedListInvalidKeyValueType(Type type) => Get("CircularSortedList_InvalidKeyValueTypeFormat", type.GetName(TypeNameKind.LongName));

        #endregion

        #region ComponentModel

        /// <summary>Property '{0}' of descriptor type '{1}' does not belong to type '{2}'.</summary>
        internal static string ComponentModelInvalidProperty(PropertyDescriptor property, Type t) => Get("ComponentModel_InvalidPropertyFormat", property.Name, property.GetType(), t);

        /// <summary>Cannot add new item to the binding list because type '{0}' cannot be constructed without parameters. Subscribe the AddingNew event or override the AddNewCore or OnAddingNew methods to create a new item to add.</summary>
        internal static string ComponentModelCannotAddNewFastBindingList(Type t) => Get("ComponentModel_CannotAddNewFastBindingListFormat", t);

        /// <summary>No property descriptor found for property name '{0}' in type '{1}'.</summary>
        internal static string ComponentModelPropertyNotExists(string propertyName, Type type) => Get("ComponentModel_PropertyNotExistsFormat", propertyName, type.GetName(TypeNameKind.LongName));

        /// <summary>Cannot add new item to the binding list because type '{0}' cannot be constructed without parameters.</summary>
        internal static string ComponentModelCannotAddNewObservableBindingList(Type t) => Get("ComponentModel_CannotAddNewObservableBindingListFormat", t);

        /// <summary>The property binding command state does not contain the expected entry '{0}'.</summary>
        internal static string ComponentModelMissingState(string stateName) => Get("ComponentModel_MissingStateFormat", stateName);

        /// <summary>There is no event '{0}' in type '{1}'.</summary>
        internal static string ComponentModelMissingEvent(string eventName, Type type) => Get("ComponentModel_MissingEventFormat", eventName, type.GetName(TypeNameKind.LongName));

        /// <summary>Event '{0}' does not have regular event handler delegate type or accessors.</summary>
        internal static string ComponentModelInvalidEvent(string eventName) => Get("ComponentModel_InvalidEventFormat", eventName);

        /// <summary>Cannot get property '{0}'.</summary>
        internal static string ComponentModelCannotGetProperty(string propertyName) => Get("ComponentModel_CannotGetPropertyFormat", propertyName);

        /// <summary>Cannot set property '{0}'.</summary>
        internal static string ComponentModelCannotSetProperty(string propertyName) => Get("ComponentModel_CannotSetPropertyFormat", propertyName);

        /// <summary>The returned value is not compatible with type {0}</summary>
        internal static string ComponentModelReturnedTypeInvalid(Type type) => Get("ComponentModel_ReturnedTypeInvalidFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>No value exists for property '{0}'.</summary>
        internal static string ComponentModelPropertyValueNotExist(string propertyName) => Get("ComponentModel_PropertyValueNotExistFormat", propertyName);

        /// <summary>The type has no parameterless constructor and thus cannot be cloned: {0}</summary>
        internal static string ComponentModelObservableObjectHasNoDefaultCtor(Type type) => Get("ComponentModel_ObservableObjectHasNoDefaultCtorFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Failed to cast the command target '{0}' to type {1}.</summary>
        internal static string ComponentModelCannotCastCommandTarget(object? value, Type type) => Get("ComponentModel_CannotCastCommandTargetFormat", value ?? Null, type.GetName(TypeNameKind.LongName));

        /// <summary>Failed to cast the command parameter '{0}' to type {1}.</summary>
        internal static string ComponentModelCannotCastCommandParam(object? value, Type type) => Get("ComponentModel_CannotCastCommandParamFormat", value ?? Null, type.GetName(TypeNameKind.LongName));

        #endregion

        #region Enum

        /// <summary>Value '{0}' cannot be parsed as enumeration type {1}</summary>
        internal static string EnumValueCannotBeParsedAsEnum(string value, Type enumType) => Get("Enum_ValueCannotBeParsedAsEnumFormat", value, enumType);

        #endregion

        #region ObjectExtensions

        /// <summary>The specified argument cannot be converted to type {0}.</summary>
        internal static string ObjectExtensionsCannotConvertToType(Type type) => Get("ObjectExtensions_CannotConvertToTypeFormat", type.GetName(TypeNameKind.LongName));

        #endregion

        #region PerformanceTest

        /// <summary>Case #{0}</summary>
        internal static string PerformanceTestCaseDefaultName(int testCaseNo) => Get("PerformanceTest_CaseDefaultNameFormat", testCaseNo);

        /// <summary>{0}: </summary>
        internal static string PerformanceTestCaseName(string name) => Get("PerformanceTest_CaseNameFormat", name);

        /// <summary>==[{0} Results]================================================</summary>
        internal static string PerformanceTestHeader(string testName) => Get("PerformanceTest_HeaderFormat", testName);

        /// <summary>Iterations: {0:N0}</summary>
        internal static string PerformanceTestIterations(int iterations) => Get("PerformanceTest_IterationsFormat", iterations);

        /// <summary>Test Time: {0:N0} ms</summary>
        internal static string PerformanceTestTestTime(int testTime) => Get("PerformanceTest_TestTimeFormat", testTime);

        /// <summary>Warming up: {0}</summary>
        internal static string PerformanceTestWarmingUp(bool value) => Get("PerformanceTest_WarmingUpFormat", FormatBool(value));

        /// <summary>Test cases: {0}</summary>
        internal static string PerformanceTestTestCases(int count) => Get("PerformanceTest_TestCasesFormat", count);

        /// <summary>Repeats: {0}</summary>
        internal static string PerformanceTestRepeats(int count) => Get("PerformanceTest_RepeatsFormat", count);

        /// <summary>Calling GC.Collect: {0}</summary>
        internal static string PerformanceTestCallingGcCollect(bool value) => Get("PerformanceTest_CallingGcCollectFormat", FormatBool(value));

        /// <summary>Forced CPU Affinity: {0}</summary>
        internal static string PerformanceTestCpuAffinity(int? affinity) => Get("PerformanceTest_CpuAffinityFormat", affinity == null ? No : affinity);

        /// <summary>Cases are sorted by {0}</summary>
        internal static string PerformanceTestSortOfCases(string sort) => Get("PerformanceTest_SortOfCasesFormat", sort);

        /// <summary>average time: {0:N2} ms</summary>
        internal static string PerformanceTestCaseAverageTime(double msecs) => Get("PerformanceTest_CaseAverageTimeFormat", msecs);

        /// <summary>{0}. </summary>
        internal static string PerformanceTestCaseOrder(int order) => Get("PerformanceTest_CaseOrderFormat", order);

        /// <summary> ({0}{1:N2}{2} / {3:P2})</summary>
        internal static string PerformanceTestDifference(string sign, double diff, string unit, double currentPerBaseValue) => Get("PerformanceTest_DifferenceFormat", sign, diff, unit, currentPerBaseValue);

        /// <summary>{0:N0} iterations in {1:N2} ms. Adjusted for {2:N0} ms: {3:N2}</summary>
        internal static string PerformanceTestCaseIterations(int totalIterations, double totalMilliseconds, int testTime, double averageIterations) => Get("PerformanceTest_CaseIterationsFormat", totalIterations, totalMilliseconds, testTime, averageIterations);

        /// <summary>  #{0,-2} {1}</summary>
        internal static string PerformanceTestCaseRepetitionOrder(int order, string content) => Get("PerformanceTest_CaseRepetitionOrderFormat", order, content);

        /// <summary>{0,13:N2} ms</summary>
        internal static string PerformanceTestCaseRepetitionTime(double ms) => Get("PerformanceTest_CaseRepetitionTimeFormat", ms);

        /// <summary>{0:N0} iterations in {1:N2} ms. Adjusted: {2:N2}</summary>
        internal static string PerformanceTestCaseRepetitionIterations(int iterations, double totalMilliseconds, double averageIterationsPerTestTime) => Get("PerformanceTest_CaseRepetitionIterationsFormat", iterations, totalMilliseconds, averageIterationsPerTestTime);

        /// <summary>{0}: {1}</summary>
        internal static string PerformanceTestCaseError(Type type, string message) => Get("PerformanceTest_CaseErrorFormat", type.GetName(TypeNameKind.LongName), message);

        /// <summary>{0:N2} ms ({1:P2})</summary>
        internal static string PerformanceTestWorstBestDiffTime(double totalMilliseconds, double percent) => Get("PerformanceTest_WorstBestDiffTimeFormat", totalMilliseconds, percent);

        /// <summary>{0:N2} ({1:P2})</summary>
        internal static string PerformanceTestWorstBestDiffIteration(double diff, double percent) => Get("PerformanceTest_WorstBestDiffIterationFormat", diff, percent);

        /// <summary>  Result size: {0:N0} {1}</summary>
        internal static string PerformanceTestResultSize(int length, string unit) => Get("PerformanceTest_ResultSizeFormat", length, unit);

        /// <summary>{0}(s)</summary>
        internal static string PerformanceTestUnitPossiblePlural(string unit) => Get("PerformanceTest_UnitPossiblePluralFormat", unit);

        #endregion

        #region Profiler

        /// <summary>[{0}]{1}: Average Time: {2}; Total Time: {4}; First Call: {3}; Number of Calls: {5:N0}</summary>
        internal static string ProfilerMeasureItemToString(string category, string operation, TimeSpan averageTime, TimeSpan firstCall, TimeSpan totalTime, long calls) => Get("Profiler_MeasureItemToStringFormat", category, operation, averageTime, firstCall, totalTime, calls);

        #endregion

        #region Reflection

        /// <summary>The constant field cannot be set: {0}.{1}</summary>
        internal static string ReflectionCannotSetConstantField(Type? type, string memberName) => Get("Reflection_CannotSetConstantFieldFormat", type?.GetName(TypeNameKind.LongName), memberName);

        /// <summary>Member type {0} is not supported.</summary>
        internal static string ReflectionNotSupportedMemberType(MemberTypes memberType) => Get("Reflection_NotSupportedMemberTypeFormat", memberType);

        /// <summary>Property has no getter accessor: {0}.{1}</summary>
        internal static string ReflectionPropertyHasNoGetter(Type? type, string memberName) => Get("Reflection_PropertyHasNoGetterFormat", type?.GetName(TypeNameKind.LongName), memberName);

        /// <summary>Property has no setter accessor: {0}.{1}</summary>
        internal static string ReflectionPropertyHasNoSetter(Type? type, string memberName) => Get("Reflection_PropertyHasNoSetterFormat", type?.GetName(TypeNameKind.LongName), memberName);

        /// <summary>Value "{0}" cannot be resolved as a System.Type.</summary>
        internal static string ReflectionNotAType(string value) => Get("Reflection_NotATypeFormat", value);

        /// <summary>Property "{0}" not found and cannot be set via TypeDescriptor on type "{1}".</summary>
        internal static string ReflectionPropertyNotFoundTypeDescriptor(string propertyName, Type type) => Get("Reflection_PropertyNotFoundTypeDescriptorFormat", propertyName, type.GetName(TypeNameKind.LongName));

        /// <summary>No suitable instance property "{0}" found on type "{1}".</summary>
        internal static string ReflectionInstancePropertyDoesNotExist(string propertyName, Type type) => Get("Reflection_InstancePropertyDoesNotExistFormat", propertyName, type.GetName(TypeNameKind.LongName));

        /// <summary>No suitable static property "{0}" found on type "{1}".</summary>
        internal static string ReflectionStaticPropertyDoesNotExist(string propertyName, Type type) => Get("Reflection_StaticPropertyDoesNotExistFormat", propertyName, type.GetName(TypeNameKind.LongName));

        /// <summary>Expected number of parameters: {0}, but it was {1}.</summary>
        internal static string ReflectionParamsLengthMismatch(int expected, int actual) => Get("Reflection_ParamsLengthMismatchFormat", expected, actual);

        /// <summary>Expected number of indexer parameters: {0}, but it was {1}.</summary>
        internal static string ReflectionIndexerParamsLengthMismatch(int expected, int actual) => Get("Reflection_IndexerParamsLengthMismatchFormat", expected, actual);

        /// <summary>Expected number of array index arguments: {0}.</summary>
        internal static string ReflectionIndexParamsLengthMismatch(int length) => Get("Reflection_IndexParamsLengthMismatchFormat", length);

        /// <summary>No suitable indexer found on type "{0}" for the passed parameters.</summary>
        internal static string ReflectionIndexerNotFound(Type type) => Get("Reflection_IndexerNotFoundFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Property "{0}" not found and cannot be retrieved via TypeDescriptor on type "{1}".</summary>
        internal static string ReflectionCannotGetPropertyTypeDescriptor(string propertyName, Type type) => Get("Reflection_CannotGetPropertyTypeDescriptorFormat", propertyName, type.GetName(TypeNameKind.LongName));

        /// <summary>Expected number of generic parameters: {0}.</summary>
        internal static string ReflectionTypeArgsLengthMismatch(int length) => Get("Reflection_TypeArgsLengthMismatchFormat", length);

        /// <summary>No suitable instance method "{0}" found on type "{1}" for the given parameters.</summary>
        internal static string ReflectionInstanceMethodNotFound(string methodName, Type type) => Get("Reflection_InstanceMethodNotFoundFormat", methodName, type.GetName(TypeNameKind.LongName));

        /// <summary>No suitable static method "{0}" found on type "{1}" for the given parameters.</summary>
        internal static string ReflectionStaticMethodNotFound(string methodName, Type type) => Get("Reflection_StaticMethodNotFoundFormat", methodName, type.GetName(TypeNameKind.LongName));

        /// <summary>No suitable constructor found on type "{0}" for the given parameters.</summary>
        internal static string ReflectionCtorNotFound(Type type) => Get("Reflection_CtorNotFoundFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Instance field "{0}" not found on type "{1}".</summary>
        internal static string ReflectionInstanceFieldDoesNotExist(string fieldName, Type type) => Get("Reflection_InstanceFieldDoesNotExistFormat", fieldName, type.GetName(TypeNameKind.LongName));

        /// <summary>Static field "{0}" not found on type "{1}".</summary>
        internal static string ReflectionStaticFieldDoesNotExist(string fieldName, Type type) => Get("Reflection_StaticFieldDoesNotExistFormat", fieldName, type.GetName(TypeNameKind.LongName));

        /// <summary>No MemberInfo can be returned from expression type "{0}".</summary>
        internal static string ReflectionNotAMember(Type type) => Get("Reflection_NotAMemberFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Failed to load assembly by name: "{0}".</summary>
        internal static string ReflectionCannotLoadAssembly(string name) => Get("Reflection_CannotLoadAssemblyFormat", name);

        /// <summary>Cannot resolve assembly: "{0}".</summary>
        internal static string ReflectionCannotResolveAssembly(string name) => Get("Reflection_CannotResolveAssemblyFormat", name);

        /// <summary>Could not resolve type name "{0}".</summary>
        internal static string ReflectionCannotResolveType(string typeName) => Get("Reflection_CannotResolveTypeFormat", typeName);

        /// <summary>Assembly name is invalid: "{0}".</summary>
        internal static string ReflectionInvalidAssemblyName(string name) => Get("Reflection_InvalidAssemblyNameFormat", name);

        /// <summary>Ref pointer type '{0}' is not supported in the .NET Standard 2.0 version of this library. If possible, try to use the .NET Standard 2.1 version or any .NET Core/Framework versions instead.</summary>
        internal static string ReflectionRefPointerTypeNotSupportedNetStandard20(Type type) => Get("Reflection_RefPointerTypeNotSupportedNetStandard20Format", type.GetName(TypeNameKind.LongName));

        /// <summary>Ref pointer type '{0}' is not supported in native AOT mode.</summary>
        internal static string ReflectionRefPointerTypeNotSupportedAot(Type type) => Get("Reflection_RefPointerTypeNotSupportedAotFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Reflecting pointer type '{0}' is not supported on the Mono platform.</summary>
        internal static string ReflectionPointerTypeMonoNotSupported(Type type) => Get("Reflection_PointerTypeMonoNotSupportedFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Setting read-only field '{0}' of type '{1}' is not supported by the generic methods of FieldAccessor in the .NET Standard 2.0 version of this library. Use the non-generic Set method instead.</summary>
        internal static string ReflectionSetReadOnlyFieldGenericNetStandard20(string fieldName, Type? type) => Get("Reflection_SetReadOnlyFieldGenericNetStandard20Format", fieldName, type?.GetName(TypeNameKind.LongName));

        /// <summary>Setting read-only field '{0}' of type '{1}' is not supported by the generic methods of FieldAccessor in native AOT mode. Use the non-generic Set method instead.</summary>
        internal static string ReflectionSetReadOnlyFieldGenericAot(string fieldName, Type? type) => Get("Reflection_SetReadOnlyFieldGenericAotFormat", fieldName, type?.GetName(TypeNameKind.LongName));

        /// <summary>Ref return type '{0}' is not supported in the .NET Standard 2.0 version of this library. If possible, try to use the .NET Standard 2.1 version or any .NET Core/Framework versions instead.</summary>
        internal static string ReflectionRefReturnTypeNetStandard20(Type type) => Get("Reflection_RefReturnTypeNetStandard20Format", type.GetName(TypeNameKind.LongName));

        /// <summary>Setting a property with ref return type '{0}' is not supported in native AOT mode.</summary>
        internal static string ReflectionRefReturnSetPropertyAot(Type type) => Get("Reflection_RefReturnSetPropertyAotFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>This method can be used to access static properties but {0}.{1} is an instance property.</summary>
        internal static string ReflectionStaticPropertyExpectedGeneric(string propertyName, Type type) => Get("Reflection_StaticPropertyExpectedGenericFormat", type.GetName(TypeNameKind.LongName), propertyName);

        /// <summary>This method can be used to access instance properties but {0}.{1} is a static property.</summary>
        internal static string ReflectionInstancePropertyExpectedGeneric(string propertyName, Type? type) => Get("Reflection_InstancePropertyExpectedGenericFormat", type?.GetName(TypeNameKind.LongName), propertyName);

        /// <summary>Cannot access {0}.{1} property with the provided type arguments and/or parameters.</summary>
        internal static string ReflectionCannotInvokePropertyGeneric(string propertyName, Type? type) => Get("Reflection_CannotInvokePropertyGenericFormat", type?.GetName(TypeNameKind.LongName), propertyName);

        /// <summary>This method can be used to access static fields but {0}.{1} is an instance field.</summary>
        internal static string ReflectionStaticFieldExpectedGeneric(string fieldName, Type type) => Get("Reflection_StaticFieldExpectedGenericFormat", type.GetName(TypeNameKind.LongName), fieldName);

        /// <summary>This method can be used to access instance fields but {0}.{1} is a static field.</summary>
        internal static string ReflectionInstanceFieldExpectedGeneric(string fieldName, Type? type) => Get("Reflection_InstanceFieldExpectedGenericFormat", type?.GetName(TypeNameKind.LongName), fieldName);

        /// <summary>Cannot access {0}.{1} field with the provided type arguments and/or parameters.</summary>
        internal static string ReflectionCannotInvokeFieldGeneric(string propertyName, Type? type) => Get("Reflection_CannotInvokeFieldGenericFormat", type?.GetName(TypeNameKind.LongName), propertyName);

        /// <summary>This method can be used to access static methods but {0}.{1} is an instance method.</summary>
        internal static string ReflectionStaticMethodExpectedGeneric(string methodName, Type type) => Get("Reflection_StaticMethodExpectedGenericFormat", type.GetName(TypeNameKind.LongName), methodName);

        /// <summary>This method can be used to access instance methods but {0}.{1} is a static method.</summary>
        internal static string ReflectionInstanceMethodExpectedGeneric(string methodName, Type? type) => Get("Reflection_InstanceMethodExpectedGenericFormat", type?.GetName(TypeNameKind.LongName), methodName);

        /// <summary>Cannot access {0}.{1} method with the provided type arguments and/or parameters.</summary>
        internal static string ReflectionCannotInvokeMethodGeneric(string methodName, Type? type) => Get("Reflection_CannotInvokeMethodGenericFormat", type?.GetName(TypeNameKind.LongName), methodName);

        /// <summary>Cannot create an instance of type '{0}' with the provided type arguments and/or parameters.</summary>
        internal static string ReflectionCannotCreateInstanceGeneric(Type type) => Get("Reflection_CannotCreateInstanceGenericFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Cannot create an instance of type '{0}' because abstract classes, interfaces and open generic types cannot be instantiated.</summary>
        internal static string ReflectionCannotCreateInstanceOfType(Type type) => Get("Reflection_CannotCreateInstanceOfTypeFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Type '{0}' does not have a parameterless constructor. Obtain the CreateInstanceAccessor by a ConstructorInfo instead.</summary>
        internal static string ReflectionNoDefaultCtor(Type type) => Get("Reflection_NoDefaultCtorFormat", type.GetName(TypeNameKind.LongName));

        #endregion

        #region Resources

        /// <summary>Unexpected element: "{0}" at line {1}, position {2}.</summary>
        internal static string ResourcesUnexpectedElementAt(string elementName, int line, int pos) => Get("Resources_UnexpectedElementAtFormat", elementName, line, pos);

        /// <summary>Resource file not found: {0}</summary>
        internal static string ResourcesNeutralResourceFileNotFoundResX(string fileName) => Get("Resources_NeutralResourceFileNotFoundResXFormat", fileName);

        /// <summary>Could not find any resources appropriate for the specified culture or the neutral culture. Make sure "{0}" was correctly embedded or linked into assembly "{1}" at compile time, or that all the satellite assemblies required are loadable and fully signed.</summary>
        internal static string ResourcesNeutralResourceNotFoundCompiled(string baseNameField, string? fileName) => Get("Resources_NeutralResourceNotFoundCompiledFormat", baseNameField, fileName);

        /// <summary>Could not find any resources appropriate for the specified culture or the neutral culture. Make sure "{0}" was correctly embedded or linked into assembly "{1}" at compile time, or that all the satellite assemblies required are loadable and fully signed, or that XML resource file exists: {2}</summary>
        internal static string ResourcesNeutralResourceNotFoundHybrid(string baseNameField, string? assemblyFile, string resxFile) => Get("Resources_NeutralResourceNotFoundHybridFormat", baseNameField, assemblyFile, resxFile);

        /// <summary>Cannot find a name for the resource at line {0}, position {1}.</summary>
        internal static string ResourcesNoResXName(int line, int pos) => Get("Resources_NoResXNameFormat", line, pos);

        /// <summary>"{0}" attribute is missing at line {1}, position {2}.</summary>
        internal static string ResourcesMissingAttribute(string name, int line, int pos) => Get("Resources_MissingAttributeFormat", name, line, pos);

        /// <summary>Unsupported ResX header mime type "{0}" at line {1}, position {2}.</summary>
        internal static string ResourcesHeaderMimeTypeNotSupported(string mimeType, int line, int pos) => Get("Resources_HeaderMimeTypeNotSupportedFormat", mimeType, line, pos);

        /// <summary>Unsupported mime type "{0}" at line {1}, position {2}.</summary>
        internal static string ResourcesMimeTypeNotSupported(string mimeType, int line, int pos) => Get("Resources_MimeTypeNotSupportedFormat", mimeType, line, pos);

        /// <summary>Resource '{0}' was serialized by BinaryFormatter, which has been removed from the core .NET libraries in .NET 9.0.
        /// To be able to deserialize this resource in .NET 9.0 and above, you need to reference the System.Runtime.Serialization.Formatters package in your project,
        /// and enable the System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization app context switch. Deserialization of this resource will still not be supported in safe mode.</summary>
        internal static string ResourcesBinaryFormatterRemoved(string name) => Get("Resources_BinaryFormatterRemovedFormat", name);

        /// <summary>Resource '{0}' was serialized by BinaryFormatter, which is disabled by default in .NET 8.0 and above.
        /// To be able to deserialize this resource in .NET 8.0 and above, you need to enable the System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization app context switch.    
        /// Deserialization of this resource will still not be supported in safe mode.</summary>
        internal static string ResourcesBinaryFormatterDisabled(string name) => Get("Resources_BinaryFormatterDisabledFormat", name);

        /// <summary>In safe mode it is not allowed to deserialize resource "{0}", because it was serialized by BinaryFormatter.</summary>
        internal static string ResourcesBinaryFormatterSafeModeNotSupported(string name) => Get("Resources_BinaryFormatterSafeModeNotSupportedFormat", name);

        /// <summary>Unsupported ResX reader "{0}" at line {1}, position {2}.</summary>
        internal static string ResourcesResXReaderNotSupported(string reader, int line, int pos) => Get("Resources_ResXReaderNotSupportedFormat", reader, line, pos);

        /// <summary>Unsupported ResX writer "{0}" at line {1}, position {2}.</summary>
        internal static string ResourcesResXWriterNotSupported(string writer, int line, int pos) => Get("Resources_ResXWriterNotSupportedFormat", writer, line, pos);

        /// <summary>Could not resolve type "{0}" in the data at line {1}, position {2}.</summary>
        internal static string ResourcesTypeLoadExceptionAt(string typeName, int line, int pos) => Get("Resources_TypeLoadExceptionAtFormat", typeName, line, pos);

        /// <summary>Could not resolve type in safe mode "{0}" in the data at line {1}, position {2}.
        /// You may try to specify the expected type or use the unsafe GetValue if the resource is from a trusted source.</summary>
        internal static string ResourcesTypeLoadExceptionSafeAt(string typeName, int line, int pos) => Get("Resources_TypeLoadExceptionSafeAtFormat", typeName, line, pos);

        /// <summary>Could not resolve type "{0}".</summary>
        internal static string ResourcesTypeLoadException(string typeName) => Get("Resources_TypeLoadExceptionFormat", typeName);

        /// <summary>Could not resolve type in safe mode: "{0}".
        /// You may try to specify the expected type or use the unsafe GetValue if the resource is from a trusted source.</summary>
        internal static string ResourcesTypeLoadExceptionSafe(string typeName) => Get("Resources_TypeLoadExceptionSafeFormat", typeName);

        /// <summary>Type of resource "{0}" is not string - enable SafeMode or use GetObject instead.</summary>
        internal static string ResourcesNonStringResource(string name) => Get("Resources_NonStringResourceFormat", name);

        /// <summary>Type of resource "{0}" is not string but "{1}" - enable SafeMode or use GetObject instead.</summary>
        internal static string ResourcesNonStringResourceWithType(string name, string typeName) => Get("Resources_NonStringResourceWithTypeFormat", name, typeName);

        /// <summary>Type of resource "{0}" is not MemoryStream but "{1}" - enable SafeMode or use GetObject instead.</summary>
        internal static string ResourcesNonStreamResourceWithType(string name, Type type) => Get("Resources_NonStreamResourceWithTypeFormat", name, type.GetName(TypeNameKind.LongName));

        /// <summary>Attempting to convert type "{0}" from string on line {1}, position {2} has failed: {3}</summary>
        internal static string ResourcesConvertFromStringNotSupportedAt(string typeName, int line, int pos, string message) => Get("Resources_ConvertFromStringNotSupportedAtFormat", typeName, line, pos, message);

        /// <summary>Resource "{0}" requires a type converter to convert from string, which is not supported by {1}.</summary>
        internal static string ResourcesConvertFromStringNotSupported(string name, Type converterType) => Get("Resources_ConvertFromStringNotSupportedFormat", name, converterType);

        /// <summary>Attempting to convert type "{0}" from byte array on line {1}, position {2} has failed: {3}</summary>
        internal static string ResourcesConvertFromByteArrayNotSupportedAt(string typeName, int line, int pos, string message) => Get("Resources_ConvertFromByteArrayNotSupportedAtFormat", typeName, line, pos, message);

        /// <summary>Resource "{0}" requires a type converter to convert from byte array, which is not supported by {1}.</summary>
        internal static string ResourcesConvertFromByteArrayNotSupported(string name, Type converterType) => Get("Resources_ConvertFromByteArrayNotSupportedFormat", name, converterType);

        /// <summary>File in ResX file reference cannot be found: {0}. Is base path set correctly?</summary>
        internal static string ResourcesFileRefFileNotFound(string path) => Get("Resources_FileRefFileNotFoundFormat", path);

        /// <summary>Could not save a resource of type "{0}" in compatible format, because BinaryFormatter has been removed from the core .NET libraries in .NET 9.0.
        /// Either apply the TypeConverterAttribute for type "{0}" that can convert to and from byte array or string, or disable compatible format.
        /// If you still want to save the resource in compatible format with BinaryFormatter in .NET 9.0 or above, you need to reference the System.Runtime.Serialization.Formatters package in your project,
        /// and enable the System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization app context switch. Deserialization of this resource will not work in safe mode.</summary>
        internal static string ResourcesCompatibleFormatBinaryFormatterRemoved(Type type) => Get("Resources_CompatibleFormatBinaryFormatterRemovedFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Could not save a resource of type "{0}" in compatible format, because BinaryFormatter is disabled by default in .NET 8.0 and above.
        /// If you still want to save the resource in compatible format with BinaryFormatter in .NET 8.0 or above,
        /// you need to enable the System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization app context switch. Deserialization of this resource will not work in safe mode.</summary>
        internal static string ResourcesCompatibleFormatBinaryFormatterDisabled(Type type) => Get("Resources_CompatibleFormatBinaryFormatterDisabledFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>In safe mode it is not supported to deserialize file references. Resource name: {0}.</summary>
        internal static string ResourcesFileRefFileNotSupportedSafeMode(string name) => Get("Resources_FileRefFileNotSupportedSafeModeFormat", name);

        /// <summary>Custom resource reader is not supported for compiled resources: {0}.</summary>
        internal static string ResourcesCustomCompiledReaderNotSupported(string typeName) => Get("Resources_CustomCompiledReaderNotSupportedFormat", typeName);

        /// <summary>Custom resource set type is not supported for compiled resources: {0}.</summary>
        internal static string ResourcesCustomCompiledSetNotSupported(string typeName) => Get("Resources_CustomCompiledSetNotSupportedFormat", typeName);

        /// <summary>Compiled resource set version '{0}' is not supported.</summary>
        internal static string ResourcesCompiledSetVersionNotSupported(int version) => Get("Resources_CompiledSetVersionNotSupportedFormat", version);

        /// <summary>The type of resource '{0}' is expected to be {1}, but it was {2}.</summary>
        internal static string ResourcesTypeMismatch(string name, Type expected, Type actual) => Get("Resources_TypeMismatchFormat", name, expected.GetName(TypeNameKind.LongName), actual.GetName(TypeNameKind.LongName));

        /// <summary>The raw value of the of resource '{0}' is expected to be a valid base64 string at line {1}, position {2}.</summary>
        internal static string ResourcesInvalidBase64String(string name, int line, int col) => Get("Resources_InvalidBase64StringFormat", name, line, col);

        #endregion

        #region Serialization (any ways)

        /// <summary>Type "{0}" cannot be deserialized because it has no field "{1}". Set IgnoreNonExistingFields to true to suppress this exception.</summary>
        internal static string SerializationMissingField(Type type, string field) => Get("Serialization_MissingFieldFormat", type.GetName(TypeNameKind.LongName), field);

        /// <summary>Array of pointer type '{0}' is not supported.</summary>
        internal static string SerializationPointerArrayTypeNotSupported(Type type) => Get("Serialization_PointerArrayTypeNotSupportedFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>The deserialized value was null, which cannot be cast to {0}.</summary>
        internal static string SerializationNonNullResultExpected(Type type) => Get("Serialization_NonNullResultExpectedFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>The type of the result is expected to be {0}, but it was {1}.</summary>
        internal static string SerializationUnexpectedResult(Type expectedType, Type actualType) => Get("Serialization_UnexpectedResultFormat", expectedType.GetName(TypeNameKind.LongName), actualType.GetName(TypeNameKind.LongName));

        /// <summary>The type of the result is expected to be {0} but it was {1}.</summary>
        internal static string SerializationUnexpectedResult(Type expectedType, string actualTypeName) => Get("Serialization_UnexpectedResultFormat", expectedType.GetName(TypeNameKind.ForcedAssemblyQualifiedName), actualTypeName);

        /// <summary>Unexpected type name in safe mode: {0}.</summary>
        internal static string SerializationUnexpectedTypeSafe(string typeName) => Get("Serialization_UnexpectedTypeSafeFormat", typeName);

        /// <summary>In safe mode it is not supported to deserialize type "{0}".</summary>
        internal static string SerializationUnsafeType(Type type) => Get("Serialization_UnsafeTypeFormat", type.GetName(TypeNameKind.LongName));

        #endregion

        #region SpanExtensions
#if !(NETFRAMEWORK || NETSTANDARD2_0 || NETCOREAPP2_0)

        /// <summary>The specified span '{0}' cannot be parsed as type {1}.</summary>
        internal static string SpanExtensionsCannotParseAsType(string s, Type type) => Get("SpanExtensions_CannotParseAsTypeFormat", s, type.GetName(TypeNameKind.LongName));

#endif
        #endregion

        #region StringExtensions

        /// <summary>The specified string '{0}' cannot be parsed as type {1}.</summary>
        internal static string StringExtensionsCannotParseAsType(string s, Type type) => Get("StringExtensions_CannotParseAsTypeFormat", s, type.GetName(TypeNameKind.LongName));

        #endregion

        #region XmlSerialization

        /// <summary>Serializing type "{0}" is not supported with following options: {1}. You may either use fallback options (e.g. RecursiveSerializationAsFallback) or provide a type converter for the type.</summary>
        internal static string XmlSerializationSerializingTypeNotSupported(Type type, XmlSerializationOptions options) => Get("XmlSerialization_SerializingTypeNotSupportedFormat", type.GetName(TypeNameKind.LongName), options.ToString<XmlSerializationOptions>());

        /// <summary>Root named "object" expected but "{0}" found.</summary>
        internal static string XmlSerializationRootObjectExpected(string name) => Get("XmlSerialization_RootObjectExpectedFormat", name);

        /// <summary>Could not resolve type in safe mode: "{0}".
        /// In safe mode you must specify every non-natively supported type that are expected to be present in the XML stream.</summary>
        internal static string XmlSerializationCannotResolveTypeSafe(string typeName) => Get("XmlSerialization_CannotResolveTypeSafeFormat", typeName);

        /// <summary>Deserializing type "{0}" is not supported.</summary>
        internal static string XmlSerializationDeserializingTypeNotSupported(Type type) => Get("XmlSerialization_DeserializingTypeNotSupportedFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Content serialization of read-only collection type "{0}" is not supported because populating will not work at deserialization.
        /// If the collection has an initializer constructor, then using XmlSerializer.Serialize method overloads instead of SerializeContent can work.</summary>
        internal static string XmlSerializationSerializingReadOnlyCollectionNotSupported(Type type) => Get("XmlSerialization_SerializingReadOnlyCollectionNotSupportedFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Binary serialization of type "{0}" failed with options "{1}": {2}</summary>
        internal static string XmlSerializationBinarySerializationFailed(Type type, XmlSerializationOptions options, string errorMessage) => Get("XmlSerialization_BinarySerializationFailedFormat", type.GetName(TypeNameKind.LongName), options.ToString<XmlSerializationOptions>(), errorMessage);

        /// <summary>Cannot serialize collection "{0}" with following options: "{1}". You may either use fallback options (e.g. RecursiveSerializationAsFallback), provide a type converter or apply DesignerSerializationVisibilityAttribute with value Content on the container collection property or field.</summary>
        internal static string XmlSerializationCannotSerializeCollection(Type type, XmlSerializationOptions options) => Get("XmlSerialization_CannotSerializeCollectionFormat", type.GetName(TypeNameKind.LongName), options.ToString<XmlSerializationOptions>());

        /// <summary>Cannot serialize known collection "{0}" with following options: "{1}" because it has an unsupported comparer.
        /// You can force serialization by the RecursiveSerializationAsFallback option but then the comparer will be ignored and deserialization will use a default comparer.
        /// You can also use the BinarySerializationAsFallback option, which serializes also the comparer but the deserialization might not work in safe mode.</summary>
        internal static string XmlSerializationCannotSerializeUnsupportedComparer(Type type, XmlSerializationOptions options) => Get("XmlSerialization_CannotSerializeUnsupportedComparerFormat", type.GetName(TypeNameKind.LongName), options.ToString<XmlSerializationOptions>());

        /// <summary>Serialization of collection "{0}" is not supported with following options: "{1}", because it does not implement IList, IDictionary or ICollection&lt;T&gt; interfaces and has no initializer constructor that can accept an array or list.
        /// To force the recursive serialization of the collection enable both RecursiveSerializationAsFallback and ForcedSerializationOfReadOnlyMembersAndCollections options; however, deserialization will likely fail in this case. Using BinarySerializationAsFallback option may also work.</summary>
        internal static string XmlSerializationCannotSerializeUnsupportedCollection(Type type, XmlSerializationOptions options) => Get("XmlSerialization_CannotSerializeUnsupportedCollectionFormat", type.GetName(TypeNameKind.LongName), options.ToString<XmlSerializationOptions>());

        /// <summary>Could not serialize collection "{0}" in native AOT mode with the following options: "{1}". If it is because the required members have been trimmed, you can prevent that from happening by adding the following snippet to your application initialization:
        /// SerializedType _ = typeof(MySerializedType);</summary>
        internal static string XmlSerializationCannotSerializeUnsupportedCollectionAot(Type type, XmlSerializationOptions options) => Get("XmlSerialization_CannotSerializeUnsupportedCollectionAotFormat", type.GetName(TypeNameKind.LongName), options.ToString<XmlSerializationOptions>());

        /// <summary>Type "{0}" does not implement IXmlSerializable.</summary>
        internal static string XmlSerializationNotAnIXmlSerializable(Type type) => Get("XmlSerialization_NotAnIXmlSerializableFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Type "{0}" does not have a parameterless constructor so it can be (de-)serialized either as a root element by SerializeContent and DeserializeContent or as a public property/field value in a parent object if the member value is not null after creating the parent object.</summary>
        internal static string XmlSerializationNoDefaultCtor(Type type) => Get("XmlSerialization_NoDefaultCtorFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Parameterless constructor of type "{0}" is either missing or has been trimmed in native AOT mode. You can prevent trimming the required members of a type by adding the following snippet to your application initialization:
        /// SerializedType _ = typeof(MySerializedType);</summary>
        internal static string XmlSerializationNoDefaultCtorAot(Type type) => Get("XmlSerialization_NoDefaultCtorAotFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Property value of "{0}.{1}" is expected to be a type of "{2}" but was "{3}".</summary>
        internal static string XmlSerializationPropertyTypeMismatch(Type declaringType, string propertyName, Type expectedType, Type actualType) => Get("XmlSerialization_PropertyTypeMismatchFormat", declaringType, propertyName, expectedType, actualType);

        /// <summary>Collection "{0}" is read-only so its content cannot be restored.</summary>
        internal static string XmlSerializationCannotDeserializeReadOnlyCollection(Type type) => Get("XmlSerialization_CannotDeserializeReadOnlyCollectionFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Content serialization of collection type "{0}" is not supported because it cannot be populated by standard interfaces.
        /// If the collection has an initializer constructor, then using XmlSerializer.Serialize method overloads instead of SerializeContent can work.</summary>
        internal static string XmlSerializationSerializingNonPopulatableCollectionNotSupported(Type type) => Get("XmlSerialization_SerializingNonPopulatableCollectionNotSupportedFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Cannot restore property "{0}" in type "{1}" because it has no setter.</summary>
        internal static string XmlSerializationPropertyHasNoSetter(string propertyName, Type type) => Get("XmlSerialization_PropertyHasNoSetterFormat", propertyName, type.GetName(TypeNameKind.LongName));

        /// <summary>Cannot set null to non-null property "{0}" in type "{1}" because it has no setter.</summary>
        internal static string XmlSerializationPropertyHasNoSetterCantSetNull(string propertyName, Type type) => Get("XmlSerialization_PropertyHasNoSetterCantSetNullFormat", propertyName, type.GetName(TypeNameKind.LongName));

        /// <summary>Cannot restore property "{0}" in type "{1}" because it has no setter, and it returned null.</summary>
        internal static string XmlSerializationPropertyHasNoSetterGetsNull(string propertyName, Type type) => Get("XmlSerialization_PropertyHasNoSetterGetsNullFormat", propertyName, type.GetName(TypeNameKind.LongName));

        /// <summary>Collection item expected but "{0}" found.</summary>
        internal static string XmlSerializationItemExpected(string name) => Get("XmlSerialization_ItemExpectedFormat", name);

        /// <summary>Could not determine type of element in collection "{0}".</summary>
        internal static string XmlSerializationCannotDetermineElementType(Type type) => Get("XmlSerialization_CannotDetermineElementTypeFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Type "{0}" is not a regular collection so items cannot be added to it.</summary>
        internal static string XmlSerializationNotACollection(Type type) => Get("XmlSerialization_NotACollectionFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Type "{0}" has no public property or field "{1}".</summary>
        internal static string XmlSerializationHasNoMember(Type type, string name) => Get("XmlSerialization_HasNoMemberFormat", type.GetName(TypeNameKind.LongName), name);

        /// <summary>Serialized content of type "{0}" not found.</summary>
        internal static string XmlSerializationNoContent(Type type) => Get("XmlSerialization_NoContentFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Invalid array length: {0}</summary>
        internal static string XmlSerializationInvalidArrayLength(string value) => Get("XmlSerialization_InvalidArrayLengthFormat", value);

        /// <summary>Invalid array bounds: {0}</summary>
        internal static string XmlSerializationInvalidArrayBounds(string value) => Get("XmlSerialization_InvalidArrayBoundsFormat", value);

        /// <summary>Cannot restore array "{0}" because size does not match. Expected length: "{1}".</summary>
        internal static string XmlSerializationArraySizeMismatch(Type type, int length) => Get("XmlSerialization_ArraySizeMismatchFormat", type.GetName(TypeNameKind.LongName), length);

        /// <summary>Cannot restore array "{0}" because rank does not match. Expected rank: "{1}".</summary>
        internal static string XmlSerializationArrayRankMismatch(Type type, int rank) => Get("XmlSerialization_ArrayRankMismatchFormat", type.GetName(TypeNameKind.LongName), rank);

        /// <summary>Cannot restore array "{0}" because length of the {1}. dimension does not match.</summary>
        internal static string XmlSerializationArrayDimensionSizeMismatch(Type type, int length) => Get("XmlSerialization_ArrayDimensionSizeMismatchFormat", type.GetName(TypeNameKind.LongName), length);

        /// <summary>Cannot restore array "{0}" because lower bound of the {1}. dimension does not match.</summary>
        internal static string XmlSerializationArrayLowerBoundMismatch(Type type, int dimension) => Get("XmlSerialization_ArrayLowerBoundMismatchFormat", type.GetName(TypeNameKind.LongName), dimension);

        /// <summary>Array items length mismatch. Expected items: {0}, found items: {1}.</summary>
        internal static string XmlSerializationInconsistentArrayLength(int expected, int actual) => Get("XmlSerialization_InconsistentArrayLengthFormat", expected, actual);

        /// <summary>The crc attribute should be a hex value but "{0}" found.</summary>
        internal static string XmlSerializationCrcHexExpected(string content) => Get("XmlSerialization_CrcHexExpectedFormat", content);

        /// <summary>Unexpected element: "{0}".</summary>
        internal static string XmlSerializationUnexpectedElement(string elementName) => Get("XmlSerialization_UnexpectedElementFormat", elementName);

        /// <summary>Invalid escaped string content: "{0}".</summary>
        internal static string XmlSerializationInvalidEscapedContent(string content) => Get("XmlSerialization_InvalidEscapedContentFormat", content);

        /// <summary>Circular reference found during serialization. Object is already serialized: "{0}". To avoid circular references use DesignerSerializationVisibilityAttribute with Hidden value on members directly or indirectly reference themselves.</summary>
        internal static string XmlSerializationCircularReference(object obj) => Get("XmlSerialization_CircularReferenceFormat", obj);

        /// <summary>Value type "{0}" cannot be deserialized from raw data in safe mode because it contains references or unmanaged pointers. If the XML data is from a trusted source you may try to use unsafe mode to attempt the deserialization anyway.</summary>
        internal static string XmlSerializationValueTypeContainsReferenceOrPointerSafe(Type type) => Get("XmlSerialization_ValueTypeContainsReferenceOrPointerSafeFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Value type '{0}' cannot be deserialized from raw data in safe mode. To avoid this exception in safe mode, disable the CompactSerializationOfStructures option on serialization. If the XML data belongs to an identical CPU architecture, you might try to attempt the deserialization in non-safe mode.</summary>
        internal static string XmlSerializationValueTypeRawSafe(Type type) => Get("XmlSerialization_ValueTypeRawSafeFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>In native AOT mode it is supported to deserialize value type '{0}' from raw data only in unsafe mode, because it cannot be determined if the operation is safe.</summary>
        internal static string XmlSerializationValueTypeSafeAot(Type type) => Get("XmlSerialization_ValueTypeSafeAotFormat", type.GetName(TypeNameKind.LongName));

        /// <summary>Invalid comparer for collection type "{0}": {1}</summary>
        internal static string XmlSerializationInvalidComparer(Type type, string name) => Get("XmlSerialization_InvalidComparerFormat", type.GetName(TypeNameKind.LongName), name);

        /// <summary>In safe mode it is not supported to set pointer field '{0}.{1}' to a non-null value.</summary>
        internal static string XmlSerializationPointerFieldSafe(Type type, string fieldName) => Get("XmlSerialization_PointerFieldSafeFormat", type.GetName(TypeNameKind.LongName), fieldName);

        /// <summary>In safe mode it is not supported to set pointer property '{0}.{1}' to a non-null value.</summary>
        internal static string XmlSerializationPointerPropertySafe(Type type, string propertyName) => Get("XmlSerialization_PointerPropertySafeFormat", type.GetName(TypeNameKind.LongName), propertyName);


        #endregion

        #endregion

        #region Private Methods

        private static string Get(string id) => resourceManager.GetString(id, LanguageSettings.DisplayLanguage) ?? String.Format(CultureInfo.InvariantCulture, unavailableResource, id);

        private static string Get(string id, params object?[]? args)
        {
            string format = Get(id);
            return args == null ? format : SafeFormat(format, args);
        }

        private static string FormatEnumValues<TEnum>() where TEnum : struct, Enum
            => Enum<TEnum>.GetNames().Select(v => QuoteStart + v + QuoteEnd).Join(", ");

        private static string FormatEnumFlags<TEnum>() where TEnum : struct, Enum
            => Enum<TEnum>.GetFlags().Select(f => QuoteStart + f + QuoteEnd).Join(", ");

        private static string FormatBool(bool value) => value ? Yes : No;

        private static string SafeFormat(string format, object?[] args)
        {
            try
            {
                int i = Array.IndexOf(args, null);
                if (i >= 0)
                {
                    string nullRef = Null;
                    for (; i < args.Length; i++)
                        args[i] ??= nullRef;
                }

                return String.Format(LanguageSettings.FormattingLanguage, format, args);
            }
            catch (FormatException)
            {
                return String.Format(CultureInfo.InvariantCulture, invalidResource, args.Length, format);
            }
        }

        #endregion

        #endregion
    }
}
