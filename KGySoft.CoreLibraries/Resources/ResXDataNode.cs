#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: ResXDataNode.cs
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
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
#if NET11_0_OR_GREATER
using System.Numerics;
#endif
using System.Reflection;
using System.Runtime.CompilerServices;
#if NET6_0_OR_GREATER
using System.Runtime.InteropServices;
#endif
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Xml;

using KGySoft.ComponentModel;
using KGySoft.CoreLibraries;
using KGySoft.Reflection;
using KGySoft.Serialization;
using KGySoft.Serialization.Binary;

#endregion

#region Used Aliases

using StringStream = KGySoft.IO.StringStream;

#endregion

#endregion

#region Suppressions

#if NET5_0_OR_GREATER
#pragma warning disable SYSLIB0011 // Type is obsolete - supporting BinaryFormatter-serialized resources for compatibility reasons in non-safe mode
#endif
#if NET8_0_OR_GREATER
#pragma warning disable SYSLIB0050 // Member is obsolete - Type.IsSerializable
#endif
#if !NETCOREAPP3_0_OR_GREATER
#pragma warning disable CS8604 // Possible null reference argument.
#endif

#endregion

namespace KGySoft.Resources
{
    /// <summary>
    /// Represents a resource or metadata element in an XML resource (.resx) file.
    /// <div style="display: none;"><br/>See the <a href="https://koszeggy.github.io/docs/corelibraries/html/T_KGySoft_Resources_ResXDataNode.htm">online help</a> for a more detailed description with an example.</div>
    /// </summary>
    /// <remarks>
    /// <note>This class is similar to <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a>
    /// in <c>System.Windows.Forms.dll</c>. See the <a href="#comparison">Comparison with System.Resources.ResXDataNode</a> section for the differences.</note>
    /// <para>The <see cref="ResXDataNode"/> class supports the representation of rich data types within a resource file. It can support the storage of any object in a resource file.</para>
    /// <para>You can create a <see cref="ResXDataNode"/> object by calling one of its overloaded class constructors.
    /// You can then add the resource item or element to a resource file by one of the following options:
    /// <list type="bullet">
    /// <item>Call the <see cref="ResXResourceWriter.AddResource(ResXDataNode)">ResXResourceWriter.AddResource(ResXDataNode)</see> or <see cref="ResXResourceWriter.AddMetadata(ResXDataNode)">ResXResourceWriter.AddMetadata(ResXDataNode)</see> method.</item>
    /// <item>Call the <see cref="ResXResourceSet.SetObject(string, object)">ResXResourceSet.SetObject(string, object)</see> or <see cref="ResXResourceSet.SetMetaObject(string, object)">ResXResourceSet.SetMetaObject(string, object)</see> method and then
    /// call the <see cref="O:KGySoft.Resources.ResXResourceSet.Save">Save</see> method on it.</item>
    /// <item>Call the <see cref="IExpandoResourceManager.SetObject">SetObject</see> or <see cref="IExpandoResourceManager.SetMetaObject">SetMetaObject</see> method on any <see cref="IExpandoResourceManager"/> implementation
    /// (such as <see cref="ResXResourceManager"/>, <see cref="HybridResourceManager"/>, <see cref="DynamicResourceManager"/>) and then call the <see cref="IExpandoResourceManager.SaveResourceSet">SaveResourceSet</see>
    /// or <see cref="IExpandoResourceManager.SaveAllResources">SaveAllResources</see> methods on them.</item>
    /// </list>
    /// <note>If you call any of the <c>SetObject</c> methods of the list above by any <see cref="object"/>, then a <see cref="ResXDataNode"/> instance will be implicitly created.
    /// A <see cref="ResXDataNode"/> instance should be explicitly created only if you want to set the <see cref="Comment"/> property.</note>
    /// </para>
    /// <para>To retrieve a <see cref="ResXDataNode"/> object from a resource you have the following options:
    /// <list type="bullet">
    /// <item>Enumerate the <see cref="ResXDataNode"/> objects in an XML (.resx file) by instantiating a <see cref="ResXResourceReader"/> object,
    /// setting the <see cref="ResXResourceReader.SafeMode">ResXResourceReader.SafeMode</see> property to <see langword="true"/>, and calling the
    /// <see cref="ResXResourceReader.GetEnumerator">ResXResourceReader.GetEnumerator</see> or <see cref="ResXResourceReader.GetMetadataEnumerator">ResXResourceReader.GetMetadataEnumerator</see> method to get an enumerator.
    /// See also the example below.</item>
    /// <item>Instantiate a new <see cref="ResXResourceSet"/> from a .resx file, set <see cref="ResXResourceSet.SafeMode">ResXResourceSet.SafeMode</see> to <see langword="true"/>,
    /// and call the <see cref="ResXResourceSet.GetObject(string)">ResXResourceSet.GetObject</see> or <see cref="ResXResourceSet.GetMetaObject">ResXResourceSet.GetMetaObject</see>
    /// methods with a key, which exists in the .resx file. You can use the <see cref="ResXResourceSet.GetEnumerator">ResXResourceSet.GetEnumerator</see> and <see cref="ResXResourceSet.GetMetadataEnumerator">ResXResourceSet.GetMetadataEnumerator</see>
    /// methods in a similar way as in case of the <see cref="ResXResourceReader"/> class.</item>
    /// <item>Instantiate a new <see cref="ResXResourceManager"/>/<see cref="HybridResourceManager"/> or <see cref="DynamicResourceManager"/> class, set <see cref="IExpandoResourceManager.SafeMode"/> to <see langword="true"/>,
    /// and call the <see cref="IExpandoResourceManager.GetObject">GetObject</see> or <see cref="IExpandoResourceManager.GetMetaObject">GetMetaObject</see>
    /// methods with a key, which exists in the .resx file.</item>
    /// </list>
    /// </para>
    /// </remarks>
    /// <example>
    /// The following example shows how to retrieve <see cref="ResXDataNode"/> instances from the <see cref="IDictionaryEnumerator"/> returned by <see cref="ResXResourceReader.GetEnumerator">ResXResourceReader.GetEnumerator</see>
    /// and <see cref="ResXResourceReader.GetMetadataEnumerator">ResXResourceReader.GetMetadataEnumerator</see> methods. Before the actual deserialization
    /// you can check the type information if the .resx file is from an untrusted source.
    /// <code lang="C#"><![CDATA[
    /// using System;
    /// using System.Collections;
    /// using System.IO;
    /// 
    /// using KGySoft.Resources;
    /// 
    /// public class Example
    /// {
    ///     private const string resx = @"<?xml version='1.0' encoding='utf-8'?>
    /// <root>
    ///   <data name='string'>
    ///     <value>Test string</value>
    ///     <comment>Default data type is string.</comment>
    ///   </data>
    /// 
    ///   <metadata name='meta string'>
    ///     <value>Meta String</value>
    ///   </metadata>
    /// 
    ///   <data name='int' type='System.Int32'>
    ///     <value>42</value>
    ///   </data>
    /// 
    ///   <assembly alias='CustomAlias' name='System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a' />
    /// 
    ///   <data name='color' type='System.Drawing.Color, CustomAlias'>
    ///     <value>Red</value>
    ///     <comment>When this entry is deserialized in an unsafe way, System.Drawing assembly will be loaded.</comment>
    ///   </data>
    /// 
    ///   <data name='bytes' type='System.Byte[]'>
    ///     <value>VGVzdCBieXRlcw==</value>
    ///   </data>
    ///   
    ///   <data name='dangerous' mimetype='application/x-microsoft.net.object.binary.base64'>
    ///     <value>YmluYXJ5</value>
    ///     <comment>BinaryFormatter will throw an exception for this invalid content.</comment>
    ///   </data>
    /// 
    /// </root>";
    /// 
    ///     public static void Main()
    ///     {
    ///         // In SafeMode the enumerator values will be ResXDataNode instances instead of deserialized objects
    ///         var reader = new ResXResourceReader(new StringReader(resx)) { SafeMode = true };
    /// 
    ///         Console.WriteLine("____Resources in .resx:____");
    ///         Dump(reader.GetEnumerator());
    /// 
    ///         Console.WriteLine("____Metadata in .resx:____");
    ///         Dump(reader.GetMetadataEnumerator());
    ///     }
    /// 
    ///     private static void Dump(IDictionaryEnumerator enumerator)
    ///     {
    ///         while (enumerator.MoveNext())
    ///         {
    ///             var node = (ResXDataNode)enumerator.Value;
    ///             Console.WriteLine($"Name: {node.Name}");
    ///             Console.WriteLine($"  Type:        {node.TypeName}");
    ///             Console.WriteLine($"  Alias value: {node.AssemblyAliasValue}");
    ///             Console.WriteLine($"  MIME type:   {node.MimeType}");
    ///             Console.WriteLine($"  Comment:     {node.Comment}");
    ///             Console.WriteLine($"  Raw value:   {node.ValueData}");
    ///             try
    ///             {
    ///                 var value = node.GetValueSafe();
    ///                 Console.WriteLine($"  Real value:  {value} ({value.GetType()})");
    ///             }
    ///             catch (Exception e)
    ///             {
    ///                 Console.WriteLine($"  Safe deserialization of the node threw an exception: {e.Message}");
    ///                 try
    ///                 {
    ///                     var value = node.GetValue();
    ///                     Console.WriteLine($"  Real value (unsafe):  {value} ({value.GetType()})");
    ///                 }
    ///                 catch (Exception ex)
    ///                 {
    ///                     Console.WriteLine($"  Unsafe deserialization of the node threw an exception: {ex.Message}");
    ///                 }
    ///             }
    ///             Console.WriteLine();
    ///         }
    ///     }
    /// }]]>
    /// 
    /// // The example displays the following output:
    /// //  ____Resources in .resx:____
    /// // Name: string
    /// //   Type:
    /// //   Alias value:
    /// //   MIME type:
    /// //   Comment:     Default data type is string.
    /// //   Raw value:   Test string
    /// //   Real value:  Test string (System.String)
    /// // 
    /// // Name: int
    /// //   Type:        System.Int32
    /// //   Alias value:
    /// //   MIME type:
    /// //   Comment:
    /// //   Raw value:   42
    /// //   Real value:  42 (System.Int32)
    /// // 
    /// // Name: color
    /// //   Type:        System.Drawing.Color, CustomAlias
    /// //   Alias value: System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a
    /// //   MIME type:
    /// //   Comment:     When this entry is deserialized in an unsafe way, System.Drawing assembly will be loaded.
    /// //   Raw value:   Red
    /// //   Safe deserialization of the node threw an exception: Type "System.Drawing.Color, System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" in the data at line 18, position 4 cannot be resolved.
    /// // You may try to specify the expected type or use the unsafe GetValue if the resource is from a trusted source.
    /// //   Real value (unsafe):  Color[Red] (System.Drawing.Color)
    /// // 
    /// // Name: bytes
    /// //  Type:        System.Byte[]
    /// //  Alias value:
    /// //   MIME type:
    /// //   Comment:
    /// //   Raw value:   VGVzdCBieXRlcw==
    /// //   Real value:  System.Byte[] (System.Byte[])
    /// // 
    /// // Name: dangerous
    /// //   Type:
    /// //   Alias value:
    /// //   MIME type:   application/x-microsoft.net.object.binary.base64
    /// //   Comment:     BinaryFormatter will throw an exception for this invalid content.
    /// //   Raw value:   YmluYXJ5
    /// //   Safe deserialization of the node threw an exception: In safe mode it is not allowed to deserialize resource "dangerous" because it was serialized by BinaryFormatter. Line 27, position 4.
    /// //   Unsafe deserialization of the node threw an exception: End of Stream encountered before parsing was completed.
    /// // 
    /// // ____Metadata in .resx:____
    /// // Name: meta string
    /// //   Type:
    /// //   Alias value:
    /// //   MIME type:
    /// //   Comment:
    /// //   Raw value:   Meta String
    /// //   Real value:  Meta String (System.String) </code>
    /// <h2>Comparison with System.Resources.ResXDataNode<a name="comparison">&#160;</a></h2>
    /// <para>
    /// If instantiated from a <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a> or <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxfileref" target="_blank">System.Resources.ResXFileRef</a>
    /// instance, an internal conversion into <see cref="ResXDataNode">KGySoft.Resources.ResXDataNode</see> and <see cref="ResXFileRef">KGySoft.Resources.ResXFileRef</see> automatically occurs.
    /// <note>The compatibility with <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a> is provided without any reference to <c>System.Windows.Forms.dll</c>, where that type is located.</note>
    /// </para>
    /// <para>Unlike <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a>, this <see cref="ResXDataNode"/> implementation
    /// really preserves the original information stored in the .resx file. No deserialization, assembly loading and type resolving occurs until a deserialization is explicitly
    /// requested by calling the <see cref="GetValue">GetValue</see> or <see cref="O:KGySoft.Resources.ResXDataNode.GetValueSafe">GetValueSafe</see> methods.</para>
    /// <note>When serialized in compatibility mode (see <see cref="ResXResourceWriter.CompatibleFormat">ResXResourceWriter.CompatibleFormat</see>, <see cref="O:KGySoft.Resources.ResXResourceSet.Save">ResXResourceSet.Save</see>, <see cref="ResXResourceManager.SaveResourceSet">ResXResourceManager.SaveResourceSet</see> and <see cref="ResXResourceManager.SaveAllResources">ResXResourceManager.SaveAllResources</see>),
    /// the result will be able to be parsed by the <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a> type, too.</note>
    /// <para><strong>Incompatibility</strong> with <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a>:
    /// <list type="bullet">
    /// <item><see cref="Name"/> property is read-only. If you want to use a new name, instantiate a new <see cref="ResXDataNode"/> instance by the <see cref="ResXDataNode(string,object)">ResXDataNode(string, object)</see> constructor and pass the new name and the original <see cref="ResXDataNode"/> as parameters.</item>
    /// <item>There are no <strong>GetValueTypeName</strong> methods. The problem with <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode.getvaluetypename" target="_blank">System.Resources.ResXDataNode.GetValueTypeName</a>
    /// methods is that they are unsafe as they may deserialize the inner object, load assemblies and can throw various unexpected exceptions.
    /// Instead, you can read the original type information stored in the .resx file by <see cref="TypeName"/> and <see cref="AssemblyAliasValue"/> properties. Based on the
    /// retrieved information you can decide whether you really want to deserialize the object by the <see cref="GetValue">GetValue</see> method.
    /// </item>
    /// <item>There is no <strong>GetValue</strong> method with <see cref="AssemblyName">AssemblyName[]</see> argument. That overload ended up using the obsolete
    /// <see cref="Assembly.LoadWithPartialName(string)">Assembly.LoadWithPartialName</see> method. The weakly referenced assemblies however are handled automatically
    /// by using <see cref="Reflector.ResolveType(string,ResolveTypeOptions)">Reflector.ResolveType</see> method so this overload is actually not needed.</item>
    /// <item>The <see cref="GetValue">GetValue</see> method has three parameters instead of one. But all of them are optional so if called from a regular C# code, the method is compatible with
    /// the <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode.getvalue" target="_blank">System.Resources.ResXDataNode.GetValue(ITypeResolutionService)</a> method.</item>
    /// <item>There are no public constructors with <see cref="Func{T,TResult}">Func&lt;Type, string&gt;</see> arguments. In the system version these <c>typeNameConverter</c> parameters are used exclusively by non-public methods, which are
    /// called by the <see cref="ResXResourceWriter"/> class. But you can pass such a custom <c>typeNameConverter</c> to the <see cref="ResXResourceWriter"/> constructors.</item>
    /// <item>There is no <strong>GetNodePosition</strong> method because it returned a <a href="https://learn.microsoft.com/en-us/dotnet/api/system.drawing.point" target="_blank">Point</a> structure
    /// from the <c>System.Drawing</c> assembly, which is not referenced by this library. Use <see cref="GetNodeLinePosition">GetNodeLinePosition</see> and <see cref="GetNodeColumnPosition">GetNodeColumnPosition</see> methods instead.</item>
    /// <item>The <see cref="FileRef"/> property returns the same reference during the lifetime of the <see cref="ResXDataNode"/> instance. This is alright as <see cref="ResXFileRef"/> is immutable.
    /// Unlike the system version, the <see cref="FileRef"/> property in this <see cref="ResXDataNode"/> contains exactly the same type information as the original .resx file.</item>
    /// <item>The <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode.getvalue" target="_blank">System.Resources.ResXDataNode.GetValue</a> method often throws <see cref="XmlException"/> if the node contains invalid data. In contrast,
    /// this <see cref="GetValue">GetValue</see> implementation may throw <see cref="XmlException"/>, <see cref="TypeLoadException"/>, <see cref="SerializationException"/> or <see cref="NotSupportedException"/> instead, depending on the actual issue.</item>
    /// </list></para>
    /// <para><strong>New features and improvements</strong> compared to <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a>:
    /// <list type="bullet">
    /// <item><term>Preserving original type information</term>
    /// <description>The originally stored type information, MIME type and the current assembly alias are preserved (see <see cref="TypeName"/>, <see cref="MimeType"/> and <see cref="AssemblyAliasValue"/> properties).
    /// The system version may replace type information with assembly qualified names when the .resx file is parsed. If the assembly qualified name is really needed, you can get it
    /// after explicit deserialization by calling <see cref="Type.AssemblyQualifiedName">GetType().AssemblyQualifiedName</see> on the <see cref="object"/> returned by the <see cref="GetValue">GetValue</see> method.</description></item>
    /// <item><term>Raw content</term><description>You can use the <see cref="ValueData"/> property to read the original raw <see cref="string"/> content stored in the .resx file for this element.</description></item>
    /// <item><term>Advanced string representation</term><description>The <see cref="ToString">ToString</see> method displays the string representation (either of the deserialized object if already cached, or the raw content) so can be used easily in a format argument and provides more debugging information.</description></item>
    /// <item><term>Security</term>
    /// <description>No deserialization, assembly loading and type resolving occurs until a deserialization is explicitly requested by calling the <see cref="GetValue">GetValue</see> method.
    /// Additionally, the <see cref="O:KGySoft.Resources.ResXDataNode.GetValueSafe">GetValueSafe</see> methods ensure that only the explicitly specified type or natively supported types are accepted
    /// and no assemblies are loaded even if a type is specified by its assembly qualified name. In safe mode resources serialized by <see cref="BinaryFormatter"/> are completely disabled.
    /// You can check the <see cref="TypeName"/>, <see cref="MimeType"/> and <see cref="AssemblyAliasValue"/> properties to get information
    /// about the type before obtaining the object. You can even check the raw string content by the <see cref="ValueData"/> property.
    /// </description></item>
    /// <item><term>Performance</term>
    /// <description>As there is no deserialization and assembly/type resolving during parsing a .resx file by the <see cref="ResXResourceReader"/> class, the parsing is
    /// much faster. This is true even if <see cref="ResXResourceReader.SafeMode">ResXResourceReader.SafeMode</see> is <see langword="false"/>, because there are always <see cref="ResXDataNode"/>
    /// instances stored internally and deserialization occurs only when a resource is actually accessed.</description></item>
    /// <item><term>Support of non-serializable types</term>
    /// <description>When serializing an object, the <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a> type
    /// throws an <see cref="InvalidOperationException"/> for non-serializable types. This implementation can serialize also such types (though in safe mode they must be explicitly specified as expected types).
    /// It is highly recommended to save such resources with compatible mode disabled (see <see cref="ResXResourceWriter.CompatibleFormat">ResXResourceWriter.CompatibleFormat</see> property and
    /// the <see cref="O:KGySoft.Resources.ResXResourceSet.Save">ResXResourceSet.Save</see> methods) so the <see cref="BinarySerializationFormatter"/> class can be used for the serialization.
    /// If the resource is saved in compatible format, then the legacy <see cref="BinaryFormatter"/> will used (not supported in .NET 8 and later and deserialization will be denied in safe mode)
    /// with an <see cref="CustomSerializerSurrogateSelector"/> instance to allow the serialization. Though the serialization stream will be compatible with .NET Framework the resource itself might
    /// not be able to be deserialized by the <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxresourcereader" target="_blank">System.Resources.ResXResourceReader</a> class.
    /// In order to serialize any object in .NET 8 or later, compatible mode must be disabled so the much safer <see cref="BinarySerializationFormatter"/> class can be used.</description></item>
    /// <item><term>Support of generics</term>
    /// <description>This <see cref="ResXDataNode"/> class uses a special <see cref="SerializationBinder"/> implementation, which supports generic types correctly.</description></item>
    /// </list></para>
    /// </example>
    /// <seealso cref="ResXFileRef"/>
    /// <seealso cref="ResXResourceReader"/>
    /// <seealso cref="ResXResourceWriter"/>
    /// <seealso cref="ResXResourceSet"/>
    /// <seealso cref="ResXResourceManager"/>
    /// <seealso cref="HybridResourceManager"/>
    /// <seealso cref="DynamicResourceManager"/>
    [DebuggerDisplay("{Name,nq} ({ToString(),nq})")]
    public sealed class ResXDataNode : ICloneable
    {
        #region Nested Types

        #region Enumerations

        [Flags]
        private enum BitFields
        {
            None = 0,

            /// <summary>
            /// Indicates if the <see cref="assemblyQualifiedName"/> is from a real type. It is cleared if the <see cref="assemblyQualifiedName"/> is created from a string or is FileRef.
            /// </summary>
            AqnValid = 1,

            /// <summary>
            /// Indicates that the <see cref="cachedValue"/> can be returned even when the <see cref="ResXDataNode.GetValueInternal"/> method (called from a resource set) requests a clone.
            /// Set for strings, primitive types, unmanaged value types and runtime types.
            /// </summary>
            IsCached = 1 << 1,

            /// <summary>
            /// The opposite of <see cref="IsCached"/>: Indicates that the resource needs to be cloned. This flag coexists with <see cref="IsCached"/> to avoid calling <see cref="TypeExtensions.CanOmitCloning"/> repeatedly in <see cref="GetValueInternal"/>.
            /// Even if this flag is set, <see cref="cachedValue"/> can be set for user resources, or when <c>cloneValue</c> is <see langword="false"/> in <see cref="GetValueInternal"/>.
            /// </summary>
            IsCloned = 1 << 2,

            /// <summary>
            /// Indicates that the resource is directly created by the user from an object instance, so the public <see cref="GetValue"/>[Safe] methods must return the <see cref="cachedValue"/>,regardless the <see cref="IsCloned"/> flag.
            /// </summary>
            UserResource = 1 << 3,

            /// <summary>
            /// Indicates that a DataNodeInfo cannot be generated. Relevant for safe mode operations that are not expected to fail.
            /// </summary>
            GenerateNodeInfoError = 1 << 4,

            // The possible types of the cachedRawData field
            
            /// <summary>
            /// Byte array. Can also be changed from other types after deserialization, though that is not expected.
            /// </summary>
            ByteArray = 1 << 5,

            /// <summary>
            /// Memory stream. Initialized as such directly only from object, file ref or compiled resource,
            /// but can be changed from other types after deserializing. Embedding a resource as memory stream is not supported officially.
            /// </summary>
            MemoryStream = 2 << 5,

            /// <summary>
            /// Binary formatter payload. Only as embedded. If the deserialized object is actually a byte array or memory stream, we can switch the type.
            /// </summary>
            BinaryFormatterStream = 3 << 5,

            /// <summary>
            /// Officially only for embedded resources, while file refs for the same types require a stream ctor.
            /// We support both for embedded resources, this type just means that a type converter is preferred, but we can switch.
            /// </summary>
            TypeConverterArray = 4 << 5,

            /// <summary>
            /// Officially only for file refs. When converting a file ref to an embedded resource, we keep this RawDataType as a preference,
            /// but if no such ctor is found, supporting type converter with byte[], too.
            /// </summary>
            StreamCtor = 5 << 5,

            /// <summary>
            /// Only in non-compatible mode, only as embedded.
            /// </summary>
            BinarySerializationFormatterStream = 6 << 5,

#if NETFRAMEWORK
            /// <summary>
            /// .NET Framework only, maintained for compatibility with System.Resources.ResXDataNode.
            /// </summary>
            SoapFormatterStream = 7 << 5,
#endif

            RawDataTypeMask = 0b111 << 5
        }

        #endregion

        #region Nested Classes

        /// <summary>
        /// A partial type resolver for the formatters for a custom <see cref="ITypeResolutionService"/> type resolver (deserialization) or
        /// a type name converter (serialization). For deserialization if there is no type resolver a <see cref="WeakAssemblySerializationBinder"/> is used instead.
        /// </summary>
        private sealed class ResXSerializationBinder : SerializationBinder, ISerializationBinder
        {
            #region Fields

            private readonly ITypeResolutionService? typeResolver; // deserialization

            private readonly Func<Type, string?>? typeNameConverter; // serialization
            private readonly bool compatibleFormat; // serialization

            #endregion

            #region Constructors

            /// <summary>
            /// This is the constructor for deserialization
            /// </summary>
            internal ResXSerializationBinder(ITypeResolutionService typeResolver) => this.typeResolver = typeResolver;

            /// <summary>
            /// This is the constructor for serialization
            /// </summary>
            internal ResXSerializationBinder(Func<Type, string?> typeNameConverter, bool compatibleFormat)
            {
                this.typeNameConverter = typeNameConverter;
                this.compatibleFormat = compatibleFormat;
            }

            #endregion

            #region Methods

#if !NET35
            override
#endif
            public void BindToName(Type serializedType, out string? assemblyName, out string? typeName)
            {
                // Actually the same as in the WinForms implementation but fixed for generics.
                assemblyName = null;
                typeName = null;

                if (typeNameConverter == null)
                    return;

                // ReSharper disable once VariableCanBeNotNullable - can be null if serializedType is null, which is not expected just tolerated so it is not marked as nullable
                string? assemblyQualifiedTypeName = ResXCommon.GetAssemblyQualifiedName(serializedType, typeNameConverter, compatibleFormat);
                if (String.IsNullOrEmpty(assemblyQualifiedTypeName))
                    return;

                int genericEnd = assemblyQualifiedTypeName.LastIndexOf(']');
                int asmNamePos = assemblyQualifiedTypeName.IndexOf(',', genericEnd + 1);
                if (asmNamePos > 0 && asmNamePos < assemblyQualifiedTypeName.Length - 1)
                {
                    assemblyName = assemblyQualifiedTypeName.Substring(asmNamePos + 1).TrimStart();
                    string newTypeName = assemblyQualifiedTypeName.Substring(0, asmNamePos);
                    if (newTypeName != serializedType.FullName)
                        typeName = newTypeName;
                }
            }

            [UnconditionalSuppressMessage("TrimAnalysis", "IL2062:MethodDynamicallyAccessedMemberTypesCannotBeDetermined",
                Justification = "Not a problem, returning null, when binding fails.")]
            [UnconditionalSuppressMessage("TrimAnalysis", "IL2067:TargetArgumentDynamicallyAccessedMemberTypesAnnotationMismatch",
                Justification = "Not a problem, returning null, when binding fails.")]
            [UnconditionalSuppressMessage("TrimAnalysis", "IL2072:ParameterDynamicallyAccessedMemberTypesCannotBeDetermined",
                Justification = "Not a problem, returning null, when binding fails.")]
            public override Type? BindToType(string assemblyName, string typeName)
            {
                Debug.Assert(typeResolver != null, "typeResolver must be assigned on deserialization");
                string aqnOrFullName = String.IsNullOrEmpty(assemblyName) ? typeName : typeName + ", " + assemblyName;

                Type? result = typeResolver!.GetType(aqnOrFullName);
                if (result != null)
                    return result;

                // The original WinForms version fails for generic types. We do the same in a working way: we strip either the version
                // or full assembly part from the type
                string strippedName = TypeResolver.StripName(aqnOrFullName, true);
                if (strippedName != aqnOrFullName)
                    result = typeResolver.GetType(strippedName);

                if (result != null)
                    return result;

                strippedName = TypeResolver.StripName(aqnOrFullName, false);
                if (strippedName != aqnOrFullName)
                    result = typeResolver.GetType(strippedName);

                // If it is still null, then the binder couldn't handle it. Letting the formatter take over (which is NOT in safe mode if this binder was used).
                return result;
            }

            #endregion
        }

        #endregion

        #endregion

        #region Fields

        #region Static Fields

        private static readonly Type[] nonCompatibleModeNativeTypes =
        {
            Reflector.IntPtrType,
            Reflector.UIntPtrType,
            Reflector.RuntimeType,
#if !NET35
            Reflector.BigIntegerType,
#endif
#if NETCOREAPP3_0_OR_GREATER
            Reflector.RuneType,
#endif
#if NET5_0_OR_GREATER && !NET7_0_OR_GREATER // starting with .NET 7 there is a HalfConverter
            Reflector.HalfType,
#endif
#if NET6_0 // only in .NET 6 because starting with .NET 7 there are DateOnlyConverter and TimeOnlyConverter
            Reflector.DateOnlyType,
            Reflector.TimeOnlyType,
#endif
#if NET6_0_OR_GREATER
            typeof(NFloat),
#endif
#if NET11_0_OR_GREATER
            typeof(BFloat16), typeof(Decimal32), typeof(Decimal64), typeof(Decimal128),
#endif
        };

        private static string? compatibleFileRefTypeName;

        #endregion

        #region Instance Fields

        private string? name;
        private string? comment;
        private string? fileRefBasePath;

        // In a valid ResXDataNode at least one of these must have a value:
        private object? cachedValue;
        private DataNodeInfo? nodeInfo;
        private ResXFileRef? fileRef;

        /// <summary>
        /// The cached assembly qualified name of the value. For FileRef it is initialized as FileRef and once the value
        /// is retrieved it returns the real type of the value.
        /// </summary>
        private string? assemblyQualifiedName;

        /// <summary>
        /// The cached bytes for base64 encoded values or for file references.
        /// </summary>
        private byte[]? cachedRawData;

        private BitFields state;

        #endregion

        #endregion

        #region Properties

        #region Static Properties

        private static string CompatibleFileRefTypeName => compatibleFileRefTypeName ??= ResXCommon.ResXFileRefNameWinForms + ResXCommon.WinFormsPostfix;

        #endregion

        #region Instance Properties

        #region Public Properties

        /// <summary>
        /// Gets or sets an arbitrary comment regarding this resource.
        /// </summary>
        public string? Comment
        {
            get => comment ?? nodeInfo?.Comment ?? String.Empty;
            set => comment = value;
        }

        /// <summary>
        /// Gets the name of this resource.
        /// </summary>
        public string Name => name ?? nodeInfo?.Name!;

        /// <summary>
        /// Gets the file reference for this resource, or <see langword="null"/>, if this resource does not have a file reference.
        /// </summary>
        public ResXFileRef? FileRef => fileRef;

        /// <summary>
        /// Gets the assembly name defined in the source .resx file if <see cref="TypeName"/> contains an assembly alias name,
        /// or <see langword="null"/>, if <see cref="TypeName"/> contains the assembly qualified name.
        /// If the resource does not contain the .resx information (that is, if the <see cref="ResXDataNode"/> was created from an object or the raw .resx data was removed on a <see cref="GetValue">GetValue</see> call), then this property returns <see langword="null"/>.
        /// </summary>
        public string? AssemblyAliasValue => nodeInfo?.AssemblyAliasValue;

        /// <summary>
        /// Gets the type information as <see cref="string">string</see> as it is stored in the source .resx file. It can be either an assembly qualified name,
        /// or a type name with or without an assembly alias name. If <see cref="AssemblyAliasValue"/> is not <see langword="null"/>, this property value
        /// contains an assembly alias name. The property returns <see langword="null"/>, if the <c>type</c> attribute is not defined in the .resx file.
        /// If the resource does not contain the .resx information (that is, if the <see cref="ResXDataNode"/> was created from an object or the raw .resx data was removed on a <see cref="GetValue">GetValue</see> call), then this property returns <see langword="null"/>.
        /// </summary>
        public string? TypeName => nodeInfo?.TypeName;

        /// <summary>
        /// Gets the MIME type as it is stored in the .resx file for this resource, or <see langword="null"/>, if the <c>mimetype</c> attribute was not defined in the .resx file.
        /// If the resource does not contain the .resx information (that is, if the <see cref="ResXDataNode"/> was created from an object or the raw .resx data was removed on a <see cref="GetValue">GetValue</see> call), then this property returns <see langword="null"/>.
        /// </summary>
        public string? MimeType => nodeInfo?.MimeType;

        /// <summary>
        /// Gets the raw value data as <see cref="string">string</see> as it was stored in the source .resx file.
        /// If the resource does not contain the .resx information (that is, if the <see cref="ResXDataNode"/> was created from an object or the raw .resx data was removed on a <see cref="GetValue">GetValue</see> call), then this property returns <see langword="null"/>.
        /// </summary>
        public string? ValueData => nodeInfo?.ValueData;

        #endregion

        #region Internal Properties

        internal object? ValueInternal => cachedValue;

        /// <summary>
        /// Gets the assembly qualified name of the node, or null, if type cannot be determined until it's deserialized.
        /// </summary>
        [DebuggerBrowsable(DebuggerBrowsableState.Never)] // preventing it from evaluation while debugging
        internal string? AssemblyQualifiedName
        {
            get
            {
                if (assemblyQualifiedName != null)
                    return assemblyQualifiedName;

                if (cachedValue != null)
                {
                    // not allowing derived memory stream types
                    assemblyQualifiedName = (cachedValue is MemoryStream ? typeof(MemoryStream) : cachedValue.GetType()).AssemblyQualifiedName;
                    AqnValid = true;
                }
                else if (nodeInfo != null)
                {
                    // if FileRef is not null and there is a nodeInfo, this property returns the AQN of the FileRef type,
                    // which is alright and is required in InitFileRef
                    AqnValid = false;
                    if (nodeInfo.AssemblyAliasValue == null)
                        assemblyQualifiedName = GetTypeName(nodeInfo);
                    else
                    {
                        string? fullName = GetTypeName(nodeInfo);
                        if (fullName == null)
                            return null;
                        int genericEnd = fullName.LastIndexOf(']');
                        int aliasPos = fullName.IndexOf(',', genericEnd + 1);

                        if (aliasPos >= 0)
                            fullName = fullName.Substring(0, aliasPos);

                        assemblyQualifiedName = fullName + ", " + nodeInfo.AssemblyAliasValue;
                    }
                }
                else if (fileRef != null)
                {
                    AqnValid = false;
                    assemblyQualifiedName = fileRef!.TypeName;
                }

                return assemblyQualifiedName;
            }
        }

        #endregion

        #region Private Properties

        private bool AqnValid
        {
            get => (state & BitFields.AqnValid) != 0;
            set => state = value ? state | BitFields.AqnValid : state & ~BitFields.AqnValid;
        }

        private bool IsCached
        {
            get => (state & BitFields.IsCached) != 0;
            set => state = value ? state | BitFields.IsCached : state & ~BitFields.IsCached;
        }

        private bool IsCloned
        {
            get => (state & BitFields.IsCloned) != 0;
            set => state = value ? state | BitFields.IsCloned : state & ~BitFields.IsCloned;
        }

        private bool UserResource
        {
            get => (state & BitFields.UserResource) != 0;
            set => state = value ? state | BitFields.UserResource : state & ~BitFields.UserResource;
        }

        private bool GenerateNodeInfoError
        {
            get => (state & BitFields.GenerateNodeInfoError) != 0;
            set => state = value ? state | BitFields.GenerateNodeInfoError : state & ~BitFields.GenerateNodeInfoError;
        }

        private BitFields RawDataType
        {
            get => state & BitFields.RawDataTypeMask;
            set => state = (state & ~BitFields.RawDataTypeMask) | (value & BitFields.RawDataTypeMask);
        }

        #endregion

        #endregion

        #endregion

        #region Constructors

        #region Public Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="ResXDataNode"/> class.
        /// </summary>
        /// <param name="name">The name of the resource.</param>
        /// <param name="value">The resource to store.</param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is a string of zero length.</exception>
        /// <remarks>
        /// <para>Unlike <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a>,
        /// <see cref="ResXDataNode">KGySoft.Resources.ResXDataNode</see> supports non-serializable types, too. See the details in the <strong>Remarks</strong>
        /// section of the <see cref="ResXDataNode"/>.</para>
        /// <para>If <paramref name="value"/> is another <see cref="ResXDataNode"/> instance, the new <see cref="ResXDataNode"/> instance will be a copy of it with a possibly new name specified in the <paramref name="name"/> parameter.
        /// A <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a> instance is also recognized.
        /// <note>The compatibility with <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxdatanode" target="_blank">System.Resources.ResXDataNode</a> is provided without any reference to <c>System.Windows.Forms.dll</c>, where that type is located.</note>
        /// </para>
        /// <para>If <paramref name="value"/> is a <see cref="ResXFileRef"/> instance, the new <see cref="ResXDataNode"/> will refer to a file reference.
        /// A <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxfileref" target="_blank">System.Resources.ResXFileRef</a> instance is also recognized.
        /// For <see cref="ResXFileRef"/> a <paramref name="value"/> with relative path you might want to use the <see cref="ResXDataNode(string,ResXFileRef,string)">ResXDataNode(string, ResXFileRef, string)</see> constructor where you can specify a base path.
        /// <note>The compatibility with <a href="https://learn.microsoft.com/en-us/dotnet/api/system.resources.resxfileref" target="_blank">System.Resources.ResXFileRef</a> is provided without any reference to <c>System.Windows.Forms.dll</c>, where that type is located.</note>
        /// <para>If value is a <see cref="CompiledResourceItem"/> instance, its content will be converted to a <see cref="ResXDataNode"/> instance with the new
        /// specified <paramref name="name"/>, without deserializing a possibly custom type.</para>
        /// </para>
        /// </remarks>
        [RequiresUnreferencedCode(ResXCommon.NewNodeFromObjectRequiresUnreferencedCode)]
        public ResXDataNode(string name, object? value)
        {
            if (name == null!)
                Throw.ArgumentNullException(Argument.name);
            if (name.Length == 0)
                Throw.ArgumentException(Argument.name, Res.ArgumentEmpty);

            this.name = name;

            // string - just an optimized hot path for it
            if (value is string str)
            {
                cachedValue = str;
                state = BitFields.IsCached;
                return;
            }

            // CompiledResourceItem - converting it to a .resx resource
            if (value is CompiledResourceItem compiled)
            {
                InitFrom(compiled);
                return;
            }

            // null - unlike the WinForms version, we use ResXNullRef to indicate a null value; otherwise, in GetValue we would always try to deserialize the null value
            if (value is null)
            {
                cachedValue = ResXNullRef.Value;
                state = BitFields.IsCached;
                return;
            }

            // another ResXDataNode - extracting its content
            if (value is ResXDataNode other)
            {
                InitFrom(other);
                return;
            }

            // ResXFileRef - simply taking it as it is
            if (value is ResXFileRef fr)
            {
                fileRef = fr;
                return;
            }

            // stream - trying to get it as memory stream, which has a special handling
            if (value is Stream stream)
            {
                MemoryStream? ms = stream.AsMemoryStream();
                cachedValue = ms ?? stream;
                if (ms?.TryGetInternalBuffer() is byte[] buf)
                {
                    // though as a user resource GetValue will directly return cachedValue, this helps when calling GetValueInternal/TryGetMemoryStreamDirect from a resource set
                    cachedRawData = buf;
                    state = BitFields.MemoryStream;
                }

                state |= BitFields.UserResource | BitFields.IsCloned;
                return;
            }

            Type type = value.GetType();

            // byte array
            if (value is byte[] bytes && type == Reflector.ByteArrayType) // double check is needed because of sbyte[]
            {
                // though as a user resource, GetValue will directly return cachedValue, this helps if calling GetValueInternal/TryGetMemoryStreamDirect from a resource set
                cachedValue = cachedRawData = bytes;
                state = BitFields.ByteArray | BitFields.UserResource | BitFields.IsCloned;
                return;
            }

#if !NETCOREAPP || NETCOREAPP3_0_OR_GREATER
            string? typeName = type.AssemblyQualifiedName;
            if (typeName != null)
            {
                // System ResXDataNode
                if (typeName.StartsWith(ResXCommon.ResXDataNodeNameWinForms, StringComparison.Ordinal))
                {
                    InitFromWinForms(value);
                    return;
                }

                // System ResXFileRef
                if (typeName.StartsWith(ResXCommon.ResXFileRefNameWinForms, StringComparison.Ordinal))
                {
                    fileRef = ResXFileRef.InitFromWinForms(value);
                    return;
                }
            }

            // just a small optimization if we already obtained the AQN - not a big deal for other targets if it's not initialized
            assemblyQualifiedName = typeName;
            AqnValid = typeName is not null;
#endif
            // other value
            cachedValue = value;
            UserResource = true;
            EnsureIsCached(value);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ResXDataNode"/> class with a reference to a resource file.
        /// </summary>
        /// <param name="name">The name of the resource.</param>
        /// <param name="fileRef">The file reference.</param>
        /// <param name="basePath">A default base path for the relative path defined in <paramref name="fileRef"/>. This can be overridden on calling the <see cref="GetValue">GetValue</see> method. This parameter is optional.
        /// <br/>Default value: <see langword="null"/>.</param>
        /// <exception cref="System.ArgumentNullException"><paramref name="name"/> or <paramref name="fileRef"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is a string of zero length.</exception>
        /// <exception cref="System.ArgumentException">name</exception>
        public ResXDataNode(string name, ResXFileRef fileRef, string? basePath = null)
        {
            if (name == null!)
                Throw.ArgumentNullException(Argument.name);
            if (name.Length == 0)
                Throw.ArgumentException(Argument.name, Res.ArgumentEmpty);
            if (fileRef == null!)
                Throw.ArgumentNullException(Argument.fileRef);

            this.fileRef = fileRef;
            this.name = name;
            fileRefBasePath = basePath;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ResXDataNode"/> class.
        /// </summary>
        /// <param name="name">The name of the resource.</param>
        /// <param name="value">The resource to store.</param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is a string of zero length.</exception>
        public ResXDataNode(string name, string? value)
        {
            if (name == null!)
                Throw.ArgumentNullException(Argument.name);
            if (name.Length == 0)
                Throw.ArgumentException(Argument.name, Res.ArgumentEmpty);

            this.name = name;
            cachedValue = value is null ? ResXNullRef.Value : value;
            state = BitFields.IsCached;
        }

        #endregion

        #region Internal Constructors

        /// <summary>
        /// Called by <see cref="ResXResourceReader"/>.
        /// </summary>
        internal ResXDataNode(DataNodeInfo nodeInfo, string? fileRefBasePath)
        {
            // No need to set name and comment fields here. They will be set if nodeInfo is cleared.
            this.nodeInfo = nodeInfo;
            InitFileRef(fileRefBasePath);
        }

        internal ResXDataNode(string name, object? value, bool userType) : this(name, value) => UserResource = userType;

        #endregion

        #region Private Constructors

        private ResXDataNode(ResXDataNode other) => InitFrom(other);

        #endregion

        #endregion

        #region Methods

        #region Static Methods

        /// <summary>
        /// Gets the type name stored in the node or string, which is the default type.
        /// </summary>
        private static string? GetTypeName(DataNodeInfo nodeInfo)
        {
            if (nodeInfo.TypeName != null)
                return nodeInfo.TypeName;

            // occurs when there is no <value> element in the .resx
            if (nodeInfo.ValueData == null)
                return typeof(ResXNullRef).AssemblyQualifiedName;

            if (nodeInfo.MimeType == null)
                return Reflector.StringType.AssemblyQualifiedName;

            return null;
        }

        private static bool IsFileRef(string? assemblyQualifiedName)
        {
            if (assemblyQualifiedName == null)
                return false;

            // the common scenario as it is saved by system .resx
            return assemblyQualifiedName.StartsWith(ResXCommon.ResXFileRefNameWinForms, StringComparison.Ordinal)
                   || assemblyQualifiedName.StartsWith(ResXCommon.ResXFileRefNameKGySoft, StringComparison.Ordinal);
        }

        private static bool IsNullRef(string? assemblyQualifiedName)
        {
            if (assemblyQualifiedName == null)
                return false;

            // the common scenario as it is saved by system .resx
            return assemblyQualifiedName.StartsWith(ResXCommon.ResXNullRefNameWinForms, StringComparison.Ordinal)
                   || assemblyQualifiedName.StartsWith(ResXCommon.ResXNullRefNameKGySoft, StringComparison.Ordinal);
        }

        [RequiresUnreferencedCode(TypeResolver.RequiresUnreferencedCode)]
        private static Type? ResolveType(string assemblyQualifiedName, ITypeResolutionService? typeResolver, bool safeMode, Type? expectedType)
        {
            // Mapping WinForms refs to KGySoft ones.
            if (IsFileRef(assemblyQualifiedName) && (expectedType is null || expectedType == typeof(ResXFileRef)))
                return typeof(ResXFileRef);

            if (IsNullRef(assemblyQualifiedName) && (expectedType is null || !expectedType.IsValueType || expectedType.IsNullable()))
                return typeof(ResXNullRef);

            Type? result = null;
            if (typeResolver != null)
            {
                // We have a type resolver: only in unsafe mode so we ignore expectedType from here, which can be specified in safe mode only.
                Debug.Assert(!safeMode && expectedType == null, "Type resolver is not expected to be used with expectedType or in safe mode.");
                result = typeResolver.GetType(assemblyQualifiedName, false);
            }

            if (result is null)
            {
                if (expectedType is not null)
                {
                    if (expectedType.MatchesName(assemblyQualifiedName))
                        result = expectedType;
                    else // throwing from here because if returning null, a TypeLoadException will be thrown instead
                        Throw.ArgumentException(Argument.expectedType, Res.SerializationUnexpectedResult(expectedType, assemblyQualifiedName));
                }
                else if (safeMode)
                    // immediate return because file ref/null ref is never accepted there
                    return TypeResolver.ResolveType(assemblyQualifiedName, SerializationHelper.ResolveKnownType, ResolveTypeOptions.None);
                else
                    result = TypeResolver.ResolveType(assemblyQualifiedName, null, ResolveTypeOptions.AllowPartialAssemblyMatch | ResolveTypeOptions.TryToLoadAssemblies);
            }

            if (result is null)
                return null;

            // Mapping WinForms refs to KGySoft ones (can happen in case of non-usual aliases or when expected type is actually the WinForms type)
            if (IsFileRef(result.AssemblyQualifiedName))
                return typeof(ResXFileRef);

            if (IsNullRef(result.AssemblyQualifiedName!))
                return typeof(ResXNullRef);

            return result;
        }

        private static bool CanConvertNatively(object instance, bool compatibleFormat)
        {
            Type type = instance.GetType();
            return type.CanBeParsedNatively() && (!compatibleFormat || !type.In(nonCompatibleModeNativeTypes));
        }

        #endregion

        #region Instance Methods

        #region Public Methods

        /// <summary>
        /// Retrieves the line position of the resource in the resource file.
        /// </summary>
        /// <returns>
        /// An <see cref="int"/> that specifies the line position of this resource in the resource file.
        /// If the resource does not contain the .resx information (that is, if the <see cref="ResXDataNode"/> was created from an object or the raw .resx data was removed on a <see cref="GetValue">GetValue</see> call), then this method returns 0.
        /// </returns>
        public int GetNodeLinePosition() => nodeInfo?.Line ?? 0;

        /// <summary>
        /// Retrieves the column position of the resource in the resource file.
        /// </summary>
        /// <returns>
        /// An <see cref="int"/> that specifies the column position of this resource in the resource file.
        /// If the resource does not contain the .resx information (that is, if the <see cref="ResXDataNode"/> was created from an object or the raw .resx data was removed on a <see cref="GetValue">GetValue</see> call), then this method returns 0.
        /// </returns>
        public int GetNodeColumnPosition() => nodeInfo?.Column ?? 0;

        /// <summary>
        /// Retrieves the object that is stored by this node.
        /// </summary>
        /// <returns>The object that corresponds to the stored value.</returns>
        /// <param name="typeResolver">A custom type resolution service to use for resolving type names. This parameter is optional.
        /// <br/>Default value: <see langword="null"/>.</param>
        /// <param name="basePath">Defines a base path for file reference values. Used when <see cref="FileRef"/> is not <see langword="null"/>.
        /// If this parameter is <see langword="null"/>, tries to use the original base path, if any. This parameter is optional.
        /// <br/>Default value: <see langword="null"/>.</param>
        /// <param name="cleanupRawData"><see langword="true"/> to free the underlying XML data once the value is deserialized; otherwise, <see langword="false"/>. This parameter is optional.
        /// <br/>Default value: <see langword="false"/>.</param>
        /// <exception cref="TypeLoadException">The corresponding type or its container assembly could not be loaded.</exception>
        /// <exception cref="SerializationException">An error occurred during the binary deserialization of the resource.</exception>
        /// <exception cref="FileNotFoundException">The resource is a file reference and the referenced file cannot be found.</exception>
        /// <exception cref="NotSupportedException">Unsupported MIME type or an appropriate type converter is not available.</exception>
        /// <remarks>
        /// <note type="security">When using this method make sure that the .resx data to be deserialized is from a trusted source.
        /// This method might load assemblies during type resolve and allows resolving file references.
        /// To disallow loading assemblies or resolving file references use the <see cref="O:KGySoft.Resources.ResXDataNode.GetValueSafe">GetValueSafe</see> methods instead.</note>
        /// <para>If the stored value currently exists in memory, it is returned directly.</para>
        /// <para>If the resource is a file reference, <see cref="GetValue">GetValue</see> tries to open the file and deserialize its content.</para>
        /// <para>If the resource is not a file reference, <see cref="GetValue">GetValue</see> tries to deserialize the value from the raw .resx string content.</para>
        /// </remarks>
        [RequiresDynamicCode(ResXCommon.RequiresDynamicCodeMessage)]
        [RequiresUnreferencedCode(ResXCommon.RequiresUnreferencedCodeMessage)]
        public object? GetValue(ITypeResolutionService? typeResolver = null, string? basePath = null, bool cleanupRawData = false)
            => DoGetValue(typeResolver, basePath, cleanupRawData, false, null);

        /// <summary>
        /// Retrieves the object that is stored by this node, not allowing loading assemblies during the possible deserialization.
        /// <br/>See the <strong>Remarks</strong> section of the other <see cref="O:KGySoft.Resources.ResXDataNode.GetValueSafe">GetValueSafe</see> overloads for details.
        /// </summary>
        /// <returns>The object that corresponds to the stored value.</returns>
        /// <param name="typeResolver">Starting with version 8.0.0 this parameter must be <see langword="null"/>.</param>
        /// <param name="basePath">Starting with version 8.0.0 this parameter is ignored because file references are not supported in safe mode. This parameter is optional.
        /// <br/>Default value: <see langword="null"/>.</param>
        /// <param name="cleanupRawData"><see langword="true"/> to free the underlying XML data once the value is deserialized; otherwise, <see langword="false"/>. This parameter is optional.
        /// <br/>Default value: <see langword="false"/>.</param>
        /// <exception cref="TypeLoadException">The corresponding type or its container assembly could not be loaded.</exception>
        /// <exception cref="SerializationException">An error occurred during the binary deserialization of the resource.</exception>
        /// <exception cref="FileNotFoundException">The resource is a file reference and the referenced file cannot be found.</exception>
        /// <exception cref="NotSupportedException">Unsupported MIME type or an appropriate type converter is not available.
        /// <br/>-or-<br/>
        /// <paramref name="typeResolver"/> is not <see langword="null"/>.
        /// <br/>-or-<br/>
        /// <see cref="FileRef"/> is not <see langword="null"/>.
        /// </exception>
        [Obsolete("In safe mode neither typeResolver nor file references are allowed")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2026:RequiresUnreferencedCode", Justification = "In safe mode without an expected type no unreferenced code is required.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL3050:RequiresDynamicCode", Justification = "In safe mode without an expected type no dynamic code is required.")]
        public object? GetValueSafe(ITypeResolutionService? typeResolver, string? basePath = null, bool cleanupRawData = false)
        {
            if (typeResolver != null)
                Throw.NotSupportedException(Res.ResourcesTypeResolverInSafeModeNotSupported);
            return DoGetValue(null, null, cleanupRawData, true, null);
        }

        /// <summary>
        /// Retrieves the object that is stored by this node, not allowing loading assemblies during the possible deserialization.
        /// If the resource is not a natively supported type, then you should use the other overloads.
        /// </summary>
        /// <returns>The object that corresponds to the stored value.</returns>
        /// <param name="cleanupRawData"><see langword="true"/> to free the underlying XML data once the value is deserialized; otherwise, <see langword="false"/>. This parameter is optional.
        /// <br/>Default value: <see langword="false"/>.</param>
        /// <exception cref="TypeLoadException">The corresponding type or its container assembly could not be loaded.</exception>
        /// <exception cref="SerializationException">An error occurred during the binary deserialization of the resource.</exception>
        /// <exception cref="FileNotFoundException">The resource is a file reference and the referenced file cannot be found.</exception>
        /// <exception cref="NotSupportedException">Unsupported MIME type or an appropriate type converter is not available.
        /// <br/>-or-<br/>
        /// The value has not been deserialized yet and <see cref="FileRef"/> is not <see langword="null"/>.
        /// </exception>
        /// <remarks>
        /// <note type="security">When using this method it is guaranteed that no new assembly is loaded during the deserialization.
        /// To allow loading assemblies or to use a custom <see cref="ITypeResolutionService"/> use the <see cref="GetValue">GetValue</see> method instead.</note>
        /// <para>If the stored value currently exists in memory, it is returned directly.</para>
        /// <para>If the resource is a file reference, and it has not been deserialized yet, then this method throws a <see cref="NotSupportedException"/>.
        /// You can only use the <see cref="GetValue">GetValue</see> method to deserialize a file reference.</para>
        /// </remarks>
        [UnconditionalSuppressMessage("TrimAnalysis", "IL2026:RequiresUnreferencedCode", Justification = "In safe mode without an expected type no unreferenced code is required.")]
        [UnconditionalSuppressMessage("TrimAnalysis", "IL3050:RequiresDynamicCode", Justification = "In safe mode without an expected type no dynamic code is required.")]
        public object? GetValueSafe(bool cleanupRawData = false) => DoGetValue(null, null, cleanupRawData, true, null);

        /// <summary>
        /// Retrieves the object that is stored by this node, specifying the expected type of the result.
        /// </summary>
        /// <returns>The object that corresponds to the stored value.</returns>
        /// <param name="expectedType">The expected type of the result. Can be <see langword="null"/> if the result is a natively supported type,
        /// or the result is already cached in this <see cref="ResXDataNode"/> instance.</param>
        /// <param name="cleanupRawData"><see langword="true"/> to free the underlying XML data once the value is deserialized; otherwise, <see langword="false"/>. This parameter is optional.
        /// <br/>Default value: <see langword="false"/>.</param>
        /// <exception cref="TypeLoadException">The corresponding type or its container assembly could not be loaded.</exception>
        /// <exception cref="ArgumentException"><paramref name="expectedType"/> is not <see langword="null"/>, and the actual type of the resource is not <paramref name="expectedType"/>.</exception>
        /// <exception cref="SerializationException">An error occurred during the binary deserialization of the resource.</exception>
        /// <exception cref="FileNotFoundException">The resource is a file reference and the referenced file cannot be found.</exception>
        /// <exception cref="NotSupportedException">Unsupported MIME type or an appropriate type converter is not available.
        /// <br/>-or-<br/>
        /// The value has not been deserialized yet and <see cref="FileRef"/> is not <see langword="null"/>.
        /// </exception>
        /// <remarks>
        /// <note type="security">When using this method it is guaranteed that no new assembly is loaded during the deserialization.
        /// To allow loading assemblies or to use a custom <see cref="ITypeResolutionService"/> use the <see cref="GetValue">GetValue</see> method instead.</note>
        /// <para>If the stored value currently exists in memory, it is returned directly.</para>
        /// <para>If the resource is a file reference, and it has not been deserialized yet, then this method throws a <see cref="NotSupportedException"/>.
        /// You can only use the <see cref="GetValue">GetValue</see> method to deserialize a file reference.</para>
        /// </remarks>
        [RequiresDynamicCode(ResXCommon.RequiresDynamicCodeMessage)]
        [RequiresUnreferencedCode(ResXCommon.RequiresUnreferencedCodeMessage)]
        public object? GetValueSafe([DynamicallyAccessedMembers(BinarySerializer.NeededMembers)]Type? expectedType, bool cleanupRawData = false)
        {
            object? result = DoGetValue(null, null, cleanupRawData, true, null, expectedType);
            if (result is not null && expectedType?.CanAcceptValue(result) == false)
                Throw.ArgumentException(Argument.expectedType, Res.ResourcesTypeMismatch(Name, expectedType, result.GetType()));
            return result;
        }

        /// <summary>
        /// Retrieves the object that is stored by this node, specifying the expected type of the result.
        /// </summary>
        /// <returns>An instance of <typeparamref name="T"/> that corresponds to the stored value.</returns>
        /// <typeparam name="T">The expected type of the result. For types that are not supported natively it should not be an interface or an abstract type
        /// but the exact type of the resource. Otherwise, if there is no cached result stored in this <see cref="ResXDataNode"/> instance
        /// the deserialization will fail due to an unexpected type.</typeparam>
        /// <param name="cleanupRawData"><see langword="true"/> to free the underlying XML data once the value is deserialized; otherwise, <see langword="false"/>. This parameter is optional.
        /// <br/>Default value: <see langword="false"/>.</param>
        /// <exception cref="TypeLoadException">The corresponding type or its container assembly could not be loaded.</exception>
        /// <exception cref="ArgumentException">The actual type of the resource is not <typeparamref name="T"/>.</exception>
        /// <exception cref="SerializationException">An error occurred during the binary deserialization of the resource.</exception>
        /// <exception cref="FileNotFoundException">The resource is a file reference and the referenced file cannot be found.</exception>
        /// <exception cref="NotSupportedException">Unsupported MIME type or an appropriate type converter is not available.
        /// <br/>-or-<br/>
        /// The value has not been deserialized yet and <see cref="FileRef"/> is not <see langword="null"/>.
        /// </exception>
        /// <remarks>
        /// <note type="security">When using this method it is guaranteed that no new assembly is loaded during the deserialization.
        /// To allow loading assemblies or to use a custom <see cref="ITypeResolutionService"/> use the <see cref="GetValue">GetValue</see> method instead.</note>
        /// <para>If the stored value currently exists in memory, it is returned directly.</para>
        /// <para>If the resource is a file reference, and it has not been deserialized yet, then this method throws a <see cref="NotSupportedException"/>.
        /// You can only use the <see cref="GetValue">GetValue</see> method to deserialize a file reference.</para>
        /// </remarks>
        [RequiresDynamicCode(ResXCommon.RequiresDynamicCodeMessage)]
        [RequiresUnreferencedCode(ResXCommon.RequiresUnreferencedCodeMessage)]
        public T? GetValueSafe<[DynamicallyAccessedMembers(BinarySerializer.NeededMembers)]T>(bool cleanupRawData = false)
        {
            var result = DoGetValue(null, null, cleanupRawData, true, null, typeof(T));
            if (result is null)
            {
                if (typeof(T).IsValueType && !typeof(T).IsNullable())
                    Throw.ArgumentException(Res.SerializationNonNullResultExpected(typeof(T)));
            }
            else if (result is not T)
                Throw.ArgumentException(Res.ResourcesTypeMismatch(Name, typeof(T), result.GetType()));

            return (T?)result;
        }

        /// <summary>
        /// Returns a string that represents the current object.
        /// </summary>
        /// <returns>The string representation of this <see cref="ResXDataNode"/>.</returns>
        public override string ToString()
        {
            if (fileRef != null)
                return fileRef.ToString();
            if (cachedValue is object value)
                return value.ToStringInternal(CultureInfo.InvariantCulture) ?? String.Empty;
            if (nodeInfo is DataNodeInfo { MimeType: null } info && !typeof(byte[]).MatchesName(info.TypeName))
                return info.ValueData ?? String.Empty;
            if (TypeName is string typeName)
                return typeName;
            if (cachedRawData != null)
                return RawDataType.ToString(EnumFormattingOptions.Auto);
            return Name;
        }

        /// <summary>
        /// Creates a new <see cref="ResXDataNode"/> that is a copy of the current instance.
        /// </summary>
        /// <returns>
        /// A new <see cref="ResXDataNode"/> instance that is a copy of this instance.
        /// </returns>
        /// <exception cref="NotImplementedException"></exception>
        public object Clone() => new ResXDataNode(this);

        #endregion

        #region Internal Methods

        /// <summary>
        /// Called from <see cref="ResXResourceSet"/> when <see cref="ResXResourceSet.SafeMode"/> is <see langword="false"/>.
        /// </summary>
        [RequiresDynamicCode("Relevant when getting a non-string resource, the data is not present, and obtaining it needs binary serialization.")]
        [RequiresUnreferencedCode("Relevant when getting a non-string resource, the data is not present, and obtaining it needs a type converter or binary serialization.")]
        internal object? GetValueInternal(ITypeResolutionService? typeResolver, bool isString, bool cloneValue, bool cleanup, string? basePath)
        {
            if (cachedValue == ResXNullRef.Value)
                return null;

            // from this path we never return a cached MemoryStream (cachedValue can be a MemoryStream when UserResource is true)
            if (IsCached || !cloneValue && cachedValue != null && cachedValue is not MemoryStream)
                return cachedValue;

            if (!isString)
                return DoGetValue(typeResolver, basePath, cleanup, false, cloneValue);

            // A string result is required below. Unlike in GetStringSafe, we throw if the resource is not an actual string.
            if (cachedValue != null)
                Throw.InvalidOperationException(Res.ResourcesNonStringResourceWithType(Name, cachedValue.GetType().GetName(TypeNameKind.LongName)));

            // result is not deserialized here yet

            // Omitting assembly because of the version. If we know before the serialization that result is not a string,
            // we can already throw an exception. But type is checked once again at the end, after deserialization.
            string stringName = Reflector.StringType.FullName!;
            string? aqn = AssemblyQualifiedName;
            if (aqn != null && !IsNullRef(aqn) && !aqn.StartsWith(stringName, StringComparison.Ordinal) && (fileRef == null || !fileRef.TypeName.StartsWith(stringName, StringComparison.Ordinal)))
                Throw.InvalidOperationException(Res.ResourcesNonStringResourceWithType(Name, fileRef == null ? aqn : fileRef.TypeName));

            Debug.Assert(fileRef != null || nodeInfo != null || cachedRawData != null);
            object? result;

            try
            {
                result = DoGetValue(typeResolver, basePath, cleanup, false, cloneValue);
                if (result is null or string)
                    return result;
            }
            catch (Exception e) when (e is not (NotSupportedException or SerializationException or TypeLoadException or FileNotFoundException) && !e.IsCriticalOr(RuntimeFeature.IsDynamicCodeSupported))
            {
                // In AOT mode if unsafe deserialization fails for a non-string resource while attempting to get as a string, ensuring the same exception as in JITed mode
                return Throw.InvalidOperationException<object>(Res.ResourcesNonStringResource(Name));
            }

            Throw.InvalidOperationException(Res.ResourcesNonStringResourceWithType(Name, result.GetType().GetName(TypeNameKind.LongName)));
            return null;
        }

        /// <summary>
        /// Called from <see cref="ResXResourceSet"/> when <see cref="ResXResourceSet.SafeMode"/> is <see langword="true"/>.
        /// </summary>
        [RequiresDynamicCode("Relevant when getting as a non-string resource with cloning, the XML data is not present, and generating it needs binary serialization.")]
        [RequiresUnreferencedCode("Relevant when getting as a non-string resource with cloning, the XML data is not present, and generating it needs a type converter or binary serialization.")]
        internal string? GetStringSafe()
        {
            if (cachedValue is string result)
                return result;

            if (nodeInfo is DataNodeInfo info)
                return info.ValueData;

            if (fileRef is ResXFileRef @ref)
                return @ref.ToString();

            // Here there is no available string data. In AOT mode not generating node info for unsupported types to prevent requiring [RDC]/[RUC] for strings
            Debug.Assert(cachedValue != null || cachedRawData != null, "If nodeInfo and fileRef are null, cachedValue or cachedRawData must not be null");

            // Generating nodeInfo. If it fails, it is a problem in itself when actually saving the resource, but getting as string in safe mode still must work here.
            TryGenerateNodeInfo();
            return nodeInfo?.ValueData ?? (cachedValue ?? RawDataType).ToStringInternal(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Trying to get the value as a memory stream. In safe mode returns null only if the resource is actually null;
        /// otherwise, it wraps whatever raw value into a stream (similarly to getting the value as a string).
        /// In non-safe mode returns null if there is no deserialized memory stream available - the caller should go for a 2nd attempt with GetValue/GetValueInternal.
        /// </summary>
        internal bool TryGetMemoryStreamDirect(bool safeMode, out MemoryStream? result)
        {
            // we already have a cached buffer - in non-safe mode we return it only if it is the actual deserialized value
            byte[]? buf;
            if ((buf = cachedRawData) != null && (safeMode || RawDataType is BitFields.MemoryStream or BitFields.ByteArray))
            {
                result = new MemoryStream(buf);
                return true;
            }

            // cached memory stream (including derived types) - trying to avoid reallocating the buffer
            if (cachedValue is MemoryStream ms)
            {
                result = new MemoryStream(ms.TryGetInternalBuffer() ?? ms.ToArray(), false);
                return true;
            }

            // the cached value is a byte array, and the raw data is not available: using the (possibly already mutated) byte array
            if (nodeInfo == null && cachedValue is byte[] bytes && bytes.GetType() == typeof(byte[])) // type check: to avoid sbyte[] match
            {
                result = new MemoryStream(bytes, false);
                return true;
            }

            // actual null resource
            if (cachedValue == ResXNullRef.Value || (cachedValue == null && fileRef == null && IsNullRef(AssemblyQualifiedName)))
            {
                result = null;
                return true;
            }

            // other value in non-safe mode: returning a null result, and expecting a follow-up call that deserializes the value
            if (!safeMode)
            {
                result = null;
                return false;
            }

            // Generating nodeInfo. If it fails, it is a problem in itself when actually saving the resource, but getting as stream in safe mode still must work here.
            EnsureCachedRawData();
            if ((buf = cachedRawData) != null)
            {
                result = new MemoryStream(buf);
                return true;
            }

            // SafeMode: always retuning anything as a valid stream to prevent crashing an application just by manipulating a resource.
            // NOTE: in safe mode file refs are not resolved (a manipulated file may cause even an OutOfMemoryException), so only
            //       embedded streams and byte arrays are actually returned. Also note that BinaryFormatter payloads are returned as
            //       raw streams, even if they contain a MemoryStream inside.
            Debug.Assert(MimeType != ResXCommon.ByteArraySerializedObjectMimeType && MimeType?.In(ResXCommon.BinSerializedMimeTypes) != true, "TryGenerateNodeInfo should have set cachedRawData");
            string data = ValueData
                ?? fileRef?.ToString()
                ?? (cachedValue == null
                    ? Throw.InvalidOperationException<string>(Res.InternalError("No value found"))
                    : cachedValue.ToStringInternal(CultureInfo.InvariantCulture) ?? String.Empty);

            result = new StringStream(data);
            return true;
        }

        /// <summary>
        /// Gets or (re)generates the nodeInfo. Parameters are not null only if called from a <see cref="ResXResourceWriter"/>.
        /// <paramref name="safeMode"/> is relevant only when <paramref name="compatibleFormat"/> is changed to true and there is no cached value yet.
        /// </summary>
        [RequiresDynamicCode("NodeInfoToObject, InitNodeInfo")]
        [RequiresUnreferencedCode("NodeInfoToObject, InitNodeInfo")]
        internal DataNodeInfo GetDataNodeInfo(Func<Type, string?>? typeNameConverter, bool? compatibleFormat, bool safeMode = true)
        {
            // Regenerating existing node info only if switching to compatible format because the other way is supported,
            // and nodeInfo.CompatibleFormat is true for most types anyway.
            bool toGenerate = nodeInfo == null || compatibleFormat == true && !nodeInfo.CompatibleFormat;
            DataNodeInfo result = nodeInfo ?? new DataNodeInfo { Name = name! };

            if (nodeInfo is { ValueData: null, TypeName: null })
            {
                // handling that <value> element can be missing in .resx:
                // configuring a regular null; otherwise, an empty string would be written next time
                result.TypeName = ResXCommon.GetAssemblyQualifiedName(typeof(ResXNullRef), typeNameConverter, compatibleFormat.GetValueOrDefault());
                result.AssemblyAliasValue = null;
                result.CompatibleFormat = compatibleFormat.GetValueOrDefault();
            }

            // comment is a mutable property so setting it in all cases
            result.Comment = Comment;

            // Though FileRef is a public property, it is immutable so there is no need to always refresh NodeInfo from fileRef
            if (!toGenerate)
                return result;

            // if we don't have a DataNodeInfo it could be either a direct object OR a FileRef
            if (fileRef != null)
            {
                // from fileRef
                result.ValueData = fileRef.ToString();
                result.MimeType = null;
                result.CompatibleFormat = compatibleFormat.GetValueOrDefault();
                if (compatibleFormat.GetValueOrDefault())
                {
                    if (String.IsNullOrEmpty(result.TypeName) || !result.TypeName!.StartsWith(ResXCommon.ResXFileRefNameWinForms, StringComparison.Ordinal))
                    {
                        result.TypeName = CompatibleFileRefTypeName;
                        result.AssemblyAliasValue = null;
                        AqnValid = false;
                        assemblyQualifiedName = null;
                    }
                }
                else if (String.IsNullOrEmpty(result.TypeName) || !result.TypeName!.StartsWith(ResXCommon.ResXFileRefNameKGySoft, StringComparison.Ordinal))
                {
                    result.TypeName = ResXCommon.GetAssemblyQualifiedName(typeof(ResXFileRef), typeNameConverter, compatibleFormat.GetValueOrDefault());
                    result.AssemblyAliasValue = null;
                    AqnValid = false;
                    assemblyQualifiedName = null;
                }
            }
            // generating the node info from existing binary raw data (if not compatible format is requested for a MemoryStream or KGy SOFT formatted object)
            else if (cachedRawData is byte[] bytes && !(compatibleFormat == true && (nodeInfo?.CompatibleFormat == false // e.g. when RawDataType is TypeConverterArray for a MemoryStream
                || RawDataType is BitFields.MemoryStream or BitFields.BinarySerializationFormatterStream)))
            {
                InitNodeInfoFromRawData(result, bytes, typeNameConverter, compatibleFormat.GetValueOrDefault());
            }
            // (Re)generating nodeInfo or switching to compatible format. Here we must have an instance.
            // If we don't have one, we must deserialize the possibly non-compatible format to recreate the nodeInfo in a compatible one.
            else
            {
                // taking the cached instance only if it is not needed to be cloned, or when there is no other data to generate the (changed) node data
                object? instance = IsCached ? cachedValue : null;
                Debug.Assert(cachedValue != null || nodeInfo != null || cachedRawData != null, "No data to create the DataNodeInfo from");
                Debug.Assert(cachedValue == null || (IsCached ^ IsCloned) && (cachedValue is ResXNullRef || cachedValue.GetType().CanOmitCloning() == IsCached), "IsCached/IsCloned is set incorrectly");
                if (instance == null)
                {
                    if (cachedRawData != null)
                    {
                        var rawDataType = RawDataType;
                        instance = DeserializeFromCachedRawData(ref cachedRawData, ref rawDataType, null, safeMode);
                        RawDataType = rawDataType;
                    }
                    else
                        instance = nodeInfo == null ? cachedValue! : NodeInfoToObject(null, safeMode, null);

                    if (EnsureIsCached(instance))
                        cachedValue = instance;
                }

                InitNodeInfoFromObject(result, instance, typeNameConverter, compatibleFormat.GetValueOrDefault());
            }

            return nodeInfo ??= result;
        }

        #endregion

        #region Private Methods

#if !NETCOREAPP || NETCOREAPP3_0_OR_GREATER
        [RequiresUnreferencedCode("Accessing WinForms ResXDataNode/ResXFileRef/DataNodeInfo properties by reflection")]
        private void InitFromWinForms(object other)
        {
            cachedValue = Accessors.ResXDataNode_GetValue(other);
            bool? isCached = cachedValue?.GetType().CanOmitCloning();
            if (isCached.HasValue)
            {
                if (isCached.Value)
                    IsCached = true;
                else
                    IsCloned = true;
            }

            comment = Accessors.ResXDataNode_GetComment(other);
            object? fileRefWinForms = Accessors.ResXDataNode_GetFileRef(other);
            if (fileRefWinForms != null)
                fileRef = ResXFileRef.InitFromWinForms(fileRefWinForms);
            object? nodeInfoWinForms = Accessors.ResXDataNode_GetNodeInfo(other);
            if (nodeInfoWinForms != null)
                nodeInfo = DataNodeInfo.InitFromWinForms(nodeInfoWinForms);

            // the WinForms version uses simply null instead of ResXNullRef
            if (cachedValue == null && fileRef == null && nodeInfo == null)
                cachedValue = ResXNullRef.Value;
        }
#endif

        private void InitFrom(ResXDataNode other)
        {
            name = other.name;
            comment = other.comment;
            fileRefBasePath = other.fileRefBasePath;
            fileRef = other.FileRef;
            cachedRawData = other.cachedRawData;
            assemblyQualifiedName = other.assemblyQualifiedName;
            state = other.state;
            nodeInfo = other.nodeInfo?.Clone();
            cachedValue = IsCached || UserResource || other is { fileRef: null, cachedRawData: null, nodeInfo: null } ? other.cachedValue : null;
        }

        private void InitFileRef(string? basePath)
        {
            if (!IsFileRef(AssemblyQualifiedName))
                return;

            if (ResXFileRef.TryParse(nodeInfo!.ValueData, out fileRef))
                fileRefBasePath = basePath;
        }

        private void InitFrom(CompiledResourceItem compiledRes)
        {
            switch (compiledRes.TypeCode)
            {
                case ResourceTypeCode.Null:
                    cachedValue = ResXNullRef.Value;
                    state = BitFields.IsCached;
                    return;

                // it is safe to deserialize the value
                case >= ResourceTypeCode.String and <= ResourceTypeCode.TimeSpan:
                    cachedValue = compiledRes.GetValue();
                    state = BitFields.IsCached;
                    return;

                // byte array: caching the raw data directly
                case ResourceTypeCode.ByteArray:
                    cachedValue = cachedRawData = (byte[])compiledRes.GetValue()!;
                    state = BitFields.IsCloned | BitFields.ByteArray;
                    return;

                // stream: unlike a byte array, not caching the raw data yet to avoid a possible extra byte[] allocation for UnmanagedMemoryStreams,
                // but as we set IsCloned instead of IsCached, the cached value will not be returned unless cloneValue is false in DoGetValue
                case ResourceTypeCode.Stream:
                    cachedValue = compiledRes.GetRawData().AsMemoryStream() ?? Throw.InvalidOperationException<MemoryStream>(Res.InternalError("Unexpected stream type from CompiledResourceSet.GetRawData"));
                    state = BitFields.IsCloned;
                    return;

                case ResourceTypeCode.UserType:
                    break;

                // The type code should have been validated in CompiledResourceItem ctor
                default:
                    Throw.InvalidOperationException(Res.InternalError($"Unexpected TypeCode: {compiledRes.TypeCode}"));
                    return;
            }

            // If we are here, the resource type is potentially malicious. We must do the conversion without deserializing the resource.
            byte[] rawData = compiledRes.GetRawData().ToArray();
            if (compiledRes.Format == CompiledResourceFormat.TypeConverterString
                // Special handling for byte[], if no assembly alias was specified in the .resx file, so the compiler created a TypeConverterString entry for it
                && !Reflector.ByteArrayType.MatchesName(compiledRes.TypeName))
            {
                nodeInfo = new DataNodeInfo
                {
                    Name = Name,
                    ValueData = Encoding.UTF8.GetString(rawData),
                    TypeName = compiledRes.TypeName,
                    CompatibleFormat = true
                };

                return;
            }

            cachedRawData = rawData;
            RawDataType = compiledRes.Format switch
            {
                CompiledResourceFormat.BinaryFormatter => BitFields.BinaryFormatterStream,
                CompiledResourceFormat.TypeConverterByteArray => BitFields.TypeConverterArray,
                CompiledResourceFormat.StreamConstructor => BitFields.StreamCtor,
                CompiledResourceFormat.TypeConverterString => BitFields.ByteArray, // see the special handling above - could also set IsCloned, but will be set on next DoGetValue
                _ => Throw.InvalidOperationException<BitFields>(Res.InternalError($"Unexpected compiled resource format: {compiledRes.Format}"))
            };
            assemblyQualifiedName = compiledRes.Format == CompiledResourceFormat.BinaryFormatter ? null : compiledRes.TypeName;
        }

        /// <summary>
        /// (Re)generates the nodeInfo from a value.
        /// </summary>
        [RequiresDynamicCode("Binary serialization in non-compatible format")]
        [RequiresUnreferencedCode("TypeDescriptor.GetConverter, serialization")]
        private void InitNodeInfoFromObject(DataNodeInfo info, object instance, Func<Type, string?>? typeNameConverter, bool compatibleFormat)
        {
            #region Local Methods

            void InitNodeInfoNative()
            {
                info.AssemblyAliasValue = null;
                if (instance is string str)
                {
                    info.CompatibleFormat = true;
                    info.ValueData = str;
                    return;
                }

                Type type = instance.GetType();
                info.TypeName = ResXCommon.GetAssemblyQualifiedName(type, typeNameConverter, false);
                info.ValueData = instance.ToStringInternal(CultureInfo.InvariantCulture);
                info.CompatibleFormat = !type.In(nonCompatibleModeNativeTypes);
            }

#if NET5_0_OR_GREATER
            [SuppressMessage("Security", "CS0618:Type or member is obsolete", Justification = "To provide compatible format, the result is not supported in safe mode")]
#endif
            void SerializeByBinaryFormatter(object value)
            {
                byte[]? serData = RawDataType == BitFields.BinaryFormatterStream ? cachedRawData : null;

                if (serData == null)
                {
                    Type type = value.GetType();

                    // in compatible mode converting any non-serializable derived MemoryStream type to an actual MemoryStream
                    if (value is MemoryStream stream && type != typeof(MemoryStream) && !type.IsSerializable)
                    {
                        type = typeof(MemoryStream);
                        value = new MemoryStream(stream.ToArray());
                    }

                    var binaryFormatter = new BinaryFormatter();
                    if (typeNameConverter != null)
                        binaryFormatter.Binder = new ResXSerializationBinder(typeNameConverter, true);

                    // When serializing, we allow unsafe handling. On deserialization safe mode can be specified.
                    using var ms = new MemoryStream();
                    CustomSerializerSurrogateSelector? surrogate = null;
                    if (!type.IsSerializable)
                    {
                        surrogate = new CustomSerializerSurrogateSelector();
                        binaryFormatter.SurrogateSelector = surrogate;
#if NETCOREAPP3_0_OR_GREATER || NETSTANDARD
                        // Special handling for MemoryStream. See SurrogateSelectorGettingFieldMemoryStream for details.
                        if (type == typeof(MemoryStream))
                            surrogate.GettingField += SurrogateSelectorGettingFieldMemoryStream;
#endif
                    }

                    try
                    {
                        binaryFormatter.Serialize(ms, value);
                    }
#if NET9_0_OR_GREATER
                    catch (PlatformNotSupportedException e)
                    {
                        Throw.PlatformNotSupportedException(Res.ResourcesCompatibleFormatBinaryFormatterRemoved(type), e);
                    }
#endif
#if NET8_0_OR_GREATER
                    catch (NotSupportedException e)
                    {
                        Throw.NotSupportedException(Res.ResourcesCompatibleFormatBinaryFormatterDisabled(type), e);
                    }
#endif
                    finally
                    {
                        surrogate?.Dispose();
                    }

                    serData = ms.ToArray();
                    if (cachedRawData == null)
                    {
                        cachedRawData = serData;
                        RawDataType = BitFields.BinaryFormatterStream;
                    }
                }

                info.ValueData = ResXCommon.ToBase64(serData);
                info.TypeName = null;
                info.MimeType = ResXCommon.DefaultSerializedObjectMimeType;
                info.CompatibleFormat = true;
            }

#if NETSTANDARD || NETCOREAPP3_0_OR_GREATER
            static void SurrogateSelectorGettingFieldMemoryStream(object? sender, GettingFieldEventArgs e)
            {
                // Special handling for non-derived MemoryStream in compatible format by BinaryFormatter, which used to be serializable, so we must provide compatibility for it,
                // because the designer may produce embedded MemoryStreams in .resx files: https://github.com/dotnet/runtime/issues/13349#issuecomment-528112760
                // So we just skip non-primitive or non-array fields (as of now there is only a Task<int>/CachedCompletedInt32Task field to skip).
                // Note: In .NET Core 2.x MemoryStream was already non-serializable but the Task field still had the [NonSerialized] property
                Debug.Assert(e.Object.GetType() == typeof(MemoryStream));
                Type fieldType = e.Field.FieldType;
                if (!fieldType.IsPrimitive && !fieldType.IsArray)
                    e.Handled = true;
            }
#endif

            #endregion

            // 1.) natively supported type
            if (CanConvertNatively(instance, compatibleFormat))
            {
                InitNodeInfoNative();
                return;
            }

            // 2.) byte[] (should not be checked by as cast because due to the CLR behavior that would allow sbyte[] as well)
            Type type = instance.GetType();
            byte[]? bytes;
            if (type == Reflector.ByteArrayType)
            {
                bytes = (byte[])instance;
                info.ValueData = ResXCommon.ToBase64(bytes);
                if (cachedRawData == null)
                {
                    cachedRawData = bytes;
                    RawDataType = BitFields.ByteArray;
                }

                info.TypeName = ResXCommon.GetAssemblyQualifiedName(Reflector.ByteArrayType, typeNameConverter, compatibleFormat);
                info.AssemblyAliasValue = null;
                info.CompatibleFormat = compatibleFormat;
                return;
            }

            // 3.) CultureInfo - because CultureInfoConverter sets the CurrentUICulture in a finally block
            if (instance is CultureInfo ci)
            {
                info.ValueData = ci.Name;
                info.TypeName = ResXCommon.GetAssemblyQualifiedName(typeof(CultureInfo), typeNameConverter, compatibleFormat);
                info.AssemblyAliasValue = null;
                info.CompatibleFormat = true;
                return;
            }

            // 4.) null
            if (instance is ResXNullRef)
            {
                info.ValueData = null;
                info.TypeName = ResXCommon.GetAssemblyQualifiedName(typeof(ResXNullRef), typeNameConverter, compatibleFormat);
                info.AssemblyAliasValue = null;
                info.CompatibleFormat = compatibleFormat;
                return;
            }

            // 5.) to string by TypeConverter
            TypeConverter tc = !compatibleFormat && (type == typeof(MemoryStream) || instance is MemoryStream && !type.IsSerializable)
                ? MemoryStreamConverter.Instance
                : TypeDescriptor.GetConverter(type);
            bool toString = tc.CanConvertTo(Reflector.StringType);
            bool fromString = tc.CanConvertFrom(Reflector.StringType);
            try
            {
                if (toString && fromString)
                {
                    info.ValueData = tc.ConvertToInvariantString(instance);
                    info.TypeName = ResXCommon.GetAssemblyQualifiedName(type, typeNameConverter, compatibleFormat);
                    info.AssemblyAliasValue = null;
                    info.CompatibleFormat = true;
                    return;
                }
            }
            catch (NotSupportedException)
            {
                // Some custom type converters will throw this in ConvertTo(string)
                // to indicate that this object should be serialized through ISerializable
                // instead of as a string. This is semi-wrong, but something we will have to
                // live with to allow user created Cursors to be serializable.
            }

            // 6.) to byte[] by TypeConverter
            bool toByteArray = tc.CanConvertTo(Reflector.ByteArrayType);
            bool fromByteArray = tc.CanConvertFrom(Reflector.ByteArrayType);
            if (toByteArray && fromByteArray)
            {
                bytes = RawDataType == BitFields.TypeConverterArray ? cachedRawData : null;
                bytes ??= (byte[])tc.ConvertTo(instance, Reflector.ByteArrayType)!;
                info.ValueData = ResXCommon.ToBase64(bytes);
                if (cachedRawData == null)
                {
                    cachedRawData = bytes;
                    RawDataType = BitFields.TypeConverterArray;
                }

                info.MimeType = ResXCommon.ByteArraySerializedObjectMimeType;
                info.TypeName = ResXCommon.GetAssemblyQualifiedName(instance is MemoryStream ? typeof(MemoryStream) : type, typeNameConverter, compatibleFormat);
                info.AssemblyAliasValue = null;
                info.CompatibleFormat = instance is not MemoryStream;
                return;
            }

            info.TypeName = null;
            info.AssemblyAliasValue = null;

            // 7.) to byte[] by system BinaryFormatter - NOTE: it cannot be deserialized in safe mode
            if (compatibleFormat)
            {
                SerializeByBinaryFormatter(instance);
                return;
            }

            // 8.) to byte[] by KGySoft BinarySerializationFormatter
            Debug.Assert(type != typeof(MemoryStream), "Non-compatible MemoryStream saving must be handled by TypeConverter");
            bytes = RawDataType == BitFields.BinarySerializationFormatterStream ? cachedRawData : null;
            if (bytes == null)
            {
                var serializer = new BinarySerializationFormatter(BinarySerializationOptions.RecursiveSerializationAsFallback);
                if (typeNameConverter != null)
                    serializer.Binder = new ResXSerializationBinder(typeNameConverter, false);
                bytes = serializer.Serialize(instance);
            }

            info.ValueData = ResXCommon.ToBase64(bytes);
            if (RawDataType != BitFields.BinarySerializationFormatterStream) // changing even BF stream
            {
                cachedRawData = bytes;
                RawDataType = BitFields.BinarySerializationFormatterStream;
            }

            info.MimeType = ResXCommon.KGySoftSerializedObjectMimeType;
            info.CompatibleFormat = false;
        }

        private void InitNodeInfoFromRawData(DataNodeInfo info, byte[] bytes, Func<Type, string?>? typeNameConverter, bool compatibleFormat)
        {
            info.ValueData = ResXCommon.ToBase64(bytes);
            info.AssemblyAliasValue = null;
            info.MimeType = null;

            switch (RawDataType)
            {
                case BitFields.ByteArray:
                    info.TypeName = ResXCommon.GetAssemblyQualifiedName(Reflector.ByteArrayType, typeNameConverter, compatibleFormat);
                    info.CompatibleFormat = compatibleFormat;
                    return;

                case BitFields.MemoryStream:
                    Debug.Assert(!compatibleFormat, "Embedded MemoryStream is not supported in compatible format");
                    info.TypeName = ResXCommon.GetAssemblyQualifiedName(typeof(MemoryStream), typeNameConverter, compatibleFormat);
                    info.MimeType = ResXCommon.ByteArraySerializedObjectMimeType;
                    info.CompatibleFormat = false;
                    break;

                case BitFields.BinaryFormatterStream:
                    info.TypeName = null;
                    info.MimeType = ResXCommon.DefaultSerializedObjectMimeType;
                    info.CompatibleFormat = true;
                    break;

                case BitFields.TypeConverterArray or BitFields.StreamCtor:
                    Debug.Assert(AssemblyQualifiedName is not null);
                    info.TypeName = AssemblyQualifiedName;
                    info.MimeType = ResXCommon.ByteArraySerializedObjectMimeType;
                    info.CompatibleFormat = true;
                    break;

                case BitFields.BinarySerializationFormatterStream:
                    info.TypeName = null;
                    info.MimeType = ResXCommon.KGySoftSerializedObjectMimeType;
                    info.CompatibleFormat = false;
                    break;

                default:
                    Throw.InvalidOperationException(Res.InternalError($"Unexpected raw data type {RawDataType}"));
                    break;
            }
        }

        /// <summary>
        /// The actual entry point for getting a cached value or initiating deserialization.
        /// </summary>
        /// <param name="typeResolver">Used from unsafe GetValue or enumerator, null from ResXResourceSet</param>
        /// <param name="basePath">Used for file references in unsafe mode only</param>
        /// <param name="cleanupRawData">Can be ignored for resources that need cloning, even when cloneValue is false</param>
        /// <param name="safeMode">Can be true only from GetValueSafe calls. SafeMode in resource sets return a ResXDataNode instance or call the GetStringSafe/TryGetMemoryStreamDirect methods</param>
        /// <param name="cloneValue">null for GetValue[Safe] calls from this class, meaning default handling and considering UserResource; set for GetValueInternal calls. Can be ignored for non-cloned types or specially handled types (ResXNullRef, MemoryStream)</param>
        /// <param name="expectedType">Only in safeMode from GetValueSafe methods</param>
        [RequiresDynamicCode("NodeInfoToObject")]
        [RequiresUnreferencedCode("fileRef.GetValue, NodeInfoToObject")]
        private object? DoGetValue(ITypeResolutionService? typeResolver, string? basePath, bool cleanupRawData, bool safeMode, bool? cloneValue, Type? expectedType = null)
        {
            object? result = null;

            // Returning the cached instance if the type does not need cloning, or when the call is from this class' GetValue[Safe],
            // and the resource was created by the user (instead of by parsing a .resx file).
            bool isCached = IsCached;
            Debug.Assert(cachedValue is null || (isCached ^ IsCloned), "If cachedValue is set, IsCached/IsCloned is expected to be initialized");

            // Here we have a cached value. Either because IsCached is set, or because this is a user created resource, or because cloneValue was false in a previous call.
            if (cachedValue is object obj)
            {
                // here we can even return a non-cloned MemoryStream if that was a user resource, and the call is from the public GetValue[Safe] methods off this class
                if (isCached || cloneValue == null && UserResource)
                    result = obj;
                // if cloning is explicitly disabled (calling from a resource set/manager), we return the forcibly cached non-MS instance
                else if (cloneValue == false && obj is not MemoryStream)
                    result = obj;
                else
                {
                    // Here cloning is needed, and we have a cached instance that we cannot return: if we don't have a nodeInfo, trying to generate the byte[] cache from the cached instance
                    if (cachedRawData == null && nodeInfo == null)
                        EnsureCachedRawData();

                    // Failed to create the raw data, so we cannot create a clone. As a fallback, returning the cached instance, because it is not expected from GetValue
                    // to serialize the resource. Such an error will still be propagated when attempting to save the resource.
                    if (cachedRawData == null && nodeInfo == null)
                        result = obj;
                }
            }

            if (result == null)
            {
                if (cachedRawData != null)
                {
                    BitFields rawDataType = RawDataType;
                    result = DeserializeFromCachedRawData(ref cachedRawData, ref rawDataType, typeResolver, safeMode, expectedType);
                    RawDataType = rawDataType; // it may change if we had e.g. a BinaryFormatter stream containing a MemoryStream
                }
                else if (fileRef != null)
                {
                    if (safeMode)
                        Throw.NotSupportedException(Res.ResourcesFileRefFileNotSupportedSafeMode(Name));

                    // fileRef.TypeName is always an AQN, so there is no need to play with the alias name.
                    Type? objectType = ResolveType(fileRef.TypeName, typeResolver, safeMode, expectedType);
                    if (objectType is null)
                    {
                        return Throw.TypeLoadException<object>(nodeInfo == null
                            ? safeMode
                                ? Res.ResourcesTypeLoadExceptionSafe(fileRef.TypeName)
                                : Res.ResourcesTypeLoadException(fileRef.TypeName)
                            : safeMode
                                ? Res.ResourcesTypeLoadExceptionSafeAt(fileRef.TypeName, nodeInfo.Line, nodeInfo.Column)
                                : Res.ResourcesTypeLoadExceptionAt(fileRef.TypeName, nodeInfo.Line, nodeInfo.Column));
                    }

                    result = fileRef.GetValue(objectType, basePath ?? fileRefBasePath, out cachedRawData);
                    RawDataType = result switch
                    {
                        byte[] => BitFields.ByteArray,
                        MemoryStream => BitFields.MemoryStream,
                        string => BitFields.None,
                        _ => BitFields.StreamCtor
                    };
                }
                else
                {
                    // it's embedded, we deserialize it
                    Debug.Assert(nodeInfo != null);
                    result = NodeInfoToObject(typeResolver, safeMode, expectedType);
                }

                // caching when allowed or forced, and the result is not a memory stream
                if (cachedValue == null && ((isCached = EnsureIsCached(result)) || cloneValue == false) && result is not MemoryStream)
                    cachedValue = result;
            }

            // cleaning up only if the type does not need cloning (can be cached), or when we have the raw data bytes cache
            if (cleanupRawData && (isCached || cachedRawData != null))
            {
                if (nodeInfo != null)
                {
                    name ??= nodeInfo.Name;
                    comment ??= nodeInfo.Comment;
                    nodeInfo = null;
                }

                if (cachedRawData != null && isCached)
                {
                    cachedRawData = null;
                    RawDataType = BitFields.None;
                }
            }

            // If AQN is already set, but not from the resulting type, resetting it with the real type of the value.
            // Setting it also when the value is not cached, so a possible next save will know the type even after a cleanup.
            if (!AqnValid && (assemblyQualifiedName is not null || cachedValue is null))
            {
                assemblyQualifiedName = result.GetType().AssemblyQualifiedName;
                AqnValid = true;
            }

            return result is ResXNullRef ? null : result;
        }

        private bool EnsureIsCached(object obj)
        {
            bool isCached = IsCached;
            if (!isCached && !IsCloned)
            {
                if (obj.GetType().CanOmitCloning())
                    IsCached = isCached = true;
                else
                    IsCloned = true;
            }

            return isCached;
        }

        private void EnsureCachedRawData()
        {
            // Here handling the trivial cachedRawData initializations only, others are covered in GetDataNodeInfo,
            // which may cause a possibly unnecessary conversion to base64 string, but it is done only once before setting cachedRawData.
            if (cachedRawData == null)
            {
                switch (cachedValue)
                {
                    case MemoryStream ms:
                        cachedRawData = ms.TryGetInternalBuffer() ?? ms.ToArray();
                        RawDataType = BitFields.MemoryStream;
                        return;

                    case byte[] bytes when cachedValue.GetType() == typeof(byte[]): // type check: to avoid sbyte[] match
                        cachedRawData = bytes;
                        RawDataType = BitFields.ByteArray;
                        return;
                }
            }

            DataNodeInfo info;
            if (nodeInfo is { ValueData: string, TypeName: string typeName } infoArray && Reflector.ByteArrayType.MatchesName(typeName))
                info = infoArray;
            else
            {
                TryGenerateNodeInfo();
                if (cachedRawData != null || nodeInfo is not { ValueData: not null } infoMime || MimeType is not string)
                    return;

                info = infoMime;
            }

            BitFields rawDataType = info.MimeType switch
            {
                null => BitFields.ByteArray,
                ResXCommon.ByteArraySerializedObjectMimeType => BitFields.TypeConverterArray,
                ResXCommon.KGySoftSerializedObjectMimeType => BitFields.BinarySerializationFormatterStream,
                _ => info.MimeType.In(ResXCommon.BinSerializedMimeTypes) ? BitFields.BinaryFormatterStream
#if NETFRAMEWORK
                    : info.MimeType.In(ResXCommon.SoapSerializedMimeTypes) ? BitFields.SoapFormatterStream
#endif
                    : Throw.NotSupportedException<BitFields>(Res.ResourcesMimeTypeNotSupported(info.MimeType, info.Line, info.Column))
            };

            cachedRawData = ResXCommon.FromBase64(info.ValueData);
            if (cachedRawData != null)
                RawDataType = rawDataType;
        }

        private void TryGenerateNodeInfo()
        {
            if (nodeInfo is not null)
                return;

            if ((RuntimeFeature.IsDynamicCodeSupported || cachedRawData is not object instance || CanConvertNatively(instance, false)) && !GenerateNodeInfoError)
            {
                try
                {
                    nodeInfo = GetDataNodeInfo(null, null);
                }
                catch (Exception e) when (!e.IsCritical())
                {
                    GenerateNodeInfoError = true;
                }
            }
        }

        [RequiresDynamicCode("NodeInfoToObjectByMime")]
        [RequiresUnreferencedCode("ResolveType, TypeConverter.GetConverter, NodeInfoToObjectByMime, StringExtensions.Parse")]
        private object NodeInfoToObject(ITypeResolutionService? typeResolver, bool safeMode, Type? expectedType)
        {
            Debug.Assert(nodeInfo != null);
            DataNodeInfo dataNodeInfo = nodeInfo!;

            // Handling that <value> can be missing in .resx.
            // If TypeName is not null, then a TypeConverter may handle null
            string? valueData = dataNodeInfo.ValueData;
            if (valueData == null && dataNodeInfo.TypeName == null)
                return ResXNullRef.Value;

            // default embedded string
            if (dataNodeInfo is { TypeName: null, MimeType: null })
                return valueData ?? String.Empty;

            // from MIME type
            if (!String.IsNullOrEmpty(dataNodeInfo.MimeType))
                return NodeInfoToObjectByMime(typeResolver, safeMode, expectedType);

            string typeName = AssemblyQualifiedName!;
            Debug.Assert(typeName != null!, "If there is no MIME type, typeName is expected to be string");

            // string: Even <value/> means an empty string. Null reference is encoded by ResXNullRef.
            if (typeName == null)
                return valueData ?? String.Empty;

            Type? type = ResolveType(typeName, typeResolver, safeMode, expectedType);
            if (type == null)
            {
                string newMessage = safeMode
                    ? Res.ResourcesTypeLoadExceptionSafeAt(typeName, dataNodeInfo.Line, dataNodeInfo.Column)
                    : Res.ResourcesTypeLoadExceptionAt(typeName, dataNodeInfo.Line, dataNodeInfo.Column);
                XmlException xml = ResXCommon.CreateXmlException(newMessage, dataNodeInfo.Line, dataNodeInfo.Column);
                Throw.TypeLoadException(newMessage, xml);
            }

            // Native type - type converter is slower and will not convert negative zeros, for example.
            if (type.CanBeParsedNatively())
            {
                if (type != Reflector.RuntimeType)
                    return valueData.Parse(type) ?? ResXNullRef.Value;

                // Here parsing runtime type. Parse would handle also runtime type, but we need a different behavior.
                // Passing null as expectedType so in safe mode only known types are accepted, whereas in unsafe mode even assembly loading is allowed
                object? result = valueData == null ? ResXNullRef.Value : ResolveType(valueData, typeResolver, safeMode, null);

                // Note that we throw ArgumentException just like Parse instead of TypeLoadException like for the resource type itself
                return result ?? Throw.ArgumentException<object>(safeMode
                    ? Res.ResourcesTypeLoadExceptionSafeAt(valueData!, dataNodeInfo.Line, dataNodeInfo.Column)
                    : Res.ResourcesTypeLoadExceptionAt(valueData!, dataNodeInfo.Line, dataNodeInfo.Column));
            }

            // null
            if (type == typeof(ResXNullRef))
                return ResXNullRef.Value;

            // byte[]
            if (type == Reflector.ByteArrayType)
            {
                if (valueData == null)
                    return ResXNullRef.Value;

                Debug.Assert(cachedRawData == null, "Result should have been returned by DeserializeFromCachedRawData");
                byte[] result = cachedRawData = ResXCommon.FromBase64(valueData, dataNodeInfo);
                RawDataType = BitFields.ByteArray;
                return result;
            }

#if !NETFRAMEWORK
            // CultureInfo - There is no CultureInfoConverter in .NET Core, but we handle it in InitNodeInfo
            if (type == typeof(CultureInfo))
                return valueData == null ? ResXNullRef.Value : new CultureInfo(valueData);
#endif

            // By TypeConverter from string. It may support also converting from null.
            TypeConverter tc = TypeDescriptor.GetConverter(type);
            if (!tc.CanConvertFrom(Reflector.StringType))
            {
                string message = Res.ResourcesConvertFromStringNotSupportedAt(typeName, dataNodeInfo.Line, dataNodeInfo.Column, Res.ResourcesConvertFromStringNotSupported(Name, tc.GetType()));
                XmlException xml = ResXCommon.CreateXmlException(message, dataNodeInfo.Line, dataNodeInfo.Column);
                Throw.NotSupportedException(message, xml);
            }

            try
            {
                return tc.ConvertFromInvariantString(valueData!) ?? ResXNullRef.Value;
            }
            catch (NotSupportedException e)
            {
                string message = Res.ResourcesConvertFromStringNotSupportedAt(typeName, dataNodeInfo.Line, dataNodeInfo.Column, e.Message);
                XmlException xml = ResXCommon.CreateXmlException(message, dataNodeInfo.Line, dataNodeInfo.Column, e);
                return Throw.NotSupportedException<object>(message, xml);
            }
            catch (Exception e) when (valueData == null && (e is ArgumentNullException || e is NullReferenceException))
            {
                // Handling that System serializer emits <value/> both for null and empty strings.
                return tc.ConvertFromInvariantString(String.Empty) ?? ResXNullRef.Value;
            }
        }

        private object NodeInfoToObjectByMime(ITypeResolutionService? typeResolver, bool safeMode, Type? expectedType)
        {
            Debug.Assert(nodeInfo != null);
            DataNodeInfo dataNodeInfo = nodeInfo!;
            string mimeType = nodeInfo!.MimeType!;
            var rawDataType = BitFields.None;

            // 1.) BinaryFormatter
            if (mimeType.In(ResXCommon.BinSerializedMimeTypes))
            {
                if (safeMode)
                    Throw.SerializationException(Res.ResourcesBinaryFormatterSafeModeNotSupported(dataNodeInfo.Name));
                rawDataType = BitFields.BinaryFormatterStream;
            }

            // 2.) By TypeConverter from byte[]
            else if (mimeType == ResXCommon.ByteArraySerializedObjectMimeType)
            {
                string? typeName = AssemblyQualifiedName;
                if (String.IsNullOrEmpty(typeName))
                    throw ResXCommon.CreateXmlException(Res.ResourcesMissingAttribute(ResXCommon.TypeStr, dataNodeInfo.Line, dataNodeInfo.Column), dataNodeInfo.Line, dataNodeInfo.Column);
                rawDataType = BitFields.TypeConverterArray;
            }

            // 3.) BinarySerializationFormatter
            else if (mimeType == ResXCommon.KGySoftSerializedObjectMimeType)
            {
                Debug.Assert(typeResolver == null || !safeMode, "No typeResolver is expected in safe mode");
                rawDataType = BitFields.BinarySerializationFormatterStream;
            }

            // 4.) SoapFormatter. We do not reference it explicitly. If it cannot be loaded, NotSupportedException will be thrown.
#if NETFRAMEWORK
            else if (!safeMode && mimeType.In(ResXCommon.SoapSerializedMimeTypes) && ResXCommon.GetSoapFormatter() != null)
                rawDataType = BitFields.SoapFormatterStream;
#endif
            else
                Throw.NotSupportedException(Res.ResourcesMimeTypeNotSupported(mimeType, dataNodeInfo.Line, dataNodeInfo.Column));

            byte[] rawBytes = ResXCommon.FromBase64(nodeInfo.ValueData ?? String.Empty, nodeInfo);
            object result = DeserializeFromCachedRawData(ref rawBytes, ref rawDataType, typeResolver, safeMode, expectedType);

            cachedRawData = rawBytes;
            RawDataType = rawDataType;
            return result;
        }

        private object DeserializeFromCachedRawData(ref byte[] buf, ref BitFields bufType, ITypeResolutionService? typeResolver, bool safeMode, Type? expectedType = null)
        {
            #region Local Methods

#if NET5_0_OR_GREATER
            [SuppressMessage("Security", "CS0618:Type or member is obsolete", Justification = "To provide compatibility format, not executed in safe mode")]
#endif
            object DeserializeByBinaryFormatter(byte[] buf)
            {
                using var surrogate = new CustomSerializerSurrogateSelector { IgnoreNonExistingFields = true };
                var binaryFormatter = new BinaryFormatter
                {
                    SurrogateSelector = surrogate,
                    Binder = typeResolver != null
                        ? new ResXSerializationBinder(typeResolver)
                        : new WeakAssemblySerializationBinder()
                };

                if (buf.Length == 0)
                    return ResXNullRef.Value;

                using var ms = new MemoryStream(buf);
#if NET8_0_OR_GREATER
                try
#endif
                {
                    // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract - it CAN be null, e.g. by IObjectReference.GetRealObject
                    return binaryFormatter.Deserialize(ms) ?? ResXNullRef.Value;
                }
#if NET9_0_OR_GREATER
                catch (PlatformNotSupportedException e)
                {
                    return Throw.PlatformNotSupportedException<object>(Res.ResourcesBinaryFormatterRemoved(Name), e);
                }
#endif
#if NET8_0_OR_GREATER
                catch (NotSupportedException e)
                {
                    return Throw.NotSupportedException<object>(Res.ResourcesBinaryFormatterDisabled(Name), e);
                }
#endif
            }

            [RequiresUnreferencedCode("TypeDescriptor.GetConverter")]
            object DeserializeFromByteArray(byte[] buf, ref BitFields bufType)
            {
                // TODO: prevent repeatedly resolving the type name (at least when typeResolver is null, but maybe always - assuming consistent resolver result). The message can be different once the type is cached: in the caller it's ResourcesTypeMismatch, in ResolveType SerializationUnexpectedResult.
                var dataNodeInfo = nodeInfo!;
                string typeName = fileRef?.TypeName ?? AssemblyQualifiedName!;
                Type? type = ResolveType(typeName, typeResolver, safeMode, expectedType);
                if (type == null)
                {
                    string newMessage = safeMode
                        ? Res.ResourcesTypeLoadExceptionSafeAt(typeName, dataNodeInfo.Line, dataNodeInfo.Column)
                        : Res.ResourcesTypeLoadExceptionAt(typeName, dataNodeInfo.Line, dataNodeInfo.Column);
                    XmlException xml = ResXCommon.CreateXmlException(newMessage, dataNodeInfo.Line, dataNodeInfo.Column);
                    Throw.TypeLoadException(newMessage, xml);
                }

                // NOTE: For file refs custom types (e.g. Bitmap or Icon) expected to have a stream constructor, and when choosing to embed the same resource,
                // the System strategy changes to expect a TypeConverter that can convert from byte[]. When such resources are compiled, these become two different format types.
                // We handle both approaches for both file ref and embedded resources, preserving the original logic as a preference, but overriding it when the default preference fails.
                Exception? error = null;
                IEnumerable<BitFields> order = [bufType, bufType == BitFields.TypeConverterArray ? BitFields.StreamCtor : BitFields.TypeConverterArray];
                foreach (BitFields strategy in order)
                {
                    try
                    {
                        object? result;
                        if (strategy == BitFields.TypeConverterArray)
                        {
                            TypeConverter byteArrayConverter = type == typeof(MemoryStream) ? MemoryStreamConverter.Instance : TypeDescriptor.GetConverter(type);
                            if (!byteArrayConverter.CanConvertFrom(Reflector.ByteArrayType))
                            {
                                string message = Res.ResourcesConvertFromByteArrayNotSupportedAt(typeName, dataNodeInfo.Line, dataNodeInfo.Column, Res.ResourcesConvertFromByteArrayNotSupported(dataNodeInfo.Name, byteArrayConverter.GetType()));
                                error ??= ResXCommon.CreateXmlException(message, dataNodeInfo.Line, dataNodeInfo.Column);
                                continue;
                            }

                            result = byteArrayConverter.ConvertFrom(buf);
                            bufType = BitFields.TypeConverterArray;
                            return result ?? ResXNullRef.Value;
                        }

                        Debug.Assert(strategy == BitFields.StreamCtor);
                        ConstructorInfo? ctor = type.GetConstructor([typeof(Stream)]);
                        if (ctor is null)
                        {
                            error ??= ResXCommon.CreateXmlException(Res.ReflectionCtorNotFound(type), dataNodeInfo.Line, dataNodeInfo.Column);
                            continue;
                        }

                        result = Reflector.CreateInstance(ctor, new MemoryStream(buf));
                        bufType = BitFields.StreamCtor;
                        return result;
                    }
                    catch (Exception e) when (!e.IsCritical())
                    {
                        error ??= e;
                    }
                }

                string msg = Res.ResourcesConvertFromByteArrayNotSupportedAt(typeName, dataNodeInfo.Line, dataNodeInfo.Column, error!.Message);
                return Throw.NotSupportedException<object>(msg, ResXCommon.CreateXmlException(msg, dataNodeInfo.Line, dataNodeInfo.Column, error));
            }

            [RequiresDynamicCode(BinarySerializer.RequiresDynamicCodeMessage)]
            [RequiresUnreferencedCode(BinarySerializer.RequiresUnreferencedCodeMessage)]
            object DeserializeByBinarySerializationFormatter(byte[] buf)
            {
                var options = safeMode ? BinarySerializationOptions.SafeMode : BinarySerializationOptions.None;
                if (safeMode && expectedType is not null)
                    options |= BinarySerializationOptions.AllowNonSerializableExpectedCustomTypes;
                var serializer = new BinarySerializationFormatter(options);
                if (typeResolver != null)
                {
                    Debug.Assert(!safeMode);
                    serializer.Binder = new ResXSerializationBinder(typeResolver);
                }
                else
                {
                    var binder = new ForwardedTypesSerializationBinder { SafeMode = safeMode };
                    if (expectedType is not null)
                    {
                        foreach (Type type in new RootTypeEnumerator(expectedType))
                            binder.AddType(type);
                    }

                    serializer.Binder = binder;
                }

                return (buf.Length == 0 ? null : serializer.Deserialize(buf)) ?? ResXNullRef.Value;
            }


#if NETFRAMEWORK
            static object DeserializeBySoapFormatter(byte[] buf)
            {
                if (buf.Length == 0)
                    return ResXNullRef.Value;
                Debug.Assert(ResXCommon.GetSoapFormatter() != null);
                using var ms = new MemoryStream(buf);
                return ResXCommon.GetSoapFormatter()!.Deserialize(ms) ?? ResXNullRef.Value;
            }
#endif

            #endregion

            var result = bufType switch
            {
                BitFields.ByteArray => (byte[])buf.Clone(),
                BitFields.MemoryStream => new MemoryStream(buf),
                BitFields.BinaryFormatterStream => DeserializeByBinaryFormatter(buf),
                BitFields.StreamCtor or BitFields.TypeConverterArray => DeserializeFromByteArray(buf, ref bufType),
                BitFields.BinarySerializationFormatterStream => DeserializeByBinarySerializationFormatter(buf),
#if NETFRAMEWORK
                BitFields.SoapFormatterStream => DeserializeBySoapFormatter(buf),
#endif
                _ => Throw.InvalidOperationException<object>(Res.InternalError($"Unexpected RawDataType {RawDataType}"))
            };

            if (bufType is BitFields.MemoryStream or BitFields.ByteArray)
                return result;

            // special handling if the deserialized value is in fact a MemoryStream or byte[]
            switch (result)
            {
                case MemoryStream ms when ms.GetType() == typeof(MemoryStream): // type check: for non-derived MemoryStream only
                    buf = ms.TryGetInternalBuffer() ?? ms.ToArray();
                    bufType = BitFields.MemoryStream;
                    return result;

                case byte[] bytes when result.GetType() == typeof(byte[]): // type check: to avoid sbyte[] match
                    buf = bytes;
                    bufType = BitFields.ByteArray;
                    return result;

                default:
                    return result;
            }
        }

        #endregion

        #endregion

        #endregion
    }
}
