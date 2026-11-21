#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: ResXCommon.cs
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
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text;
#if NETFRAMEWORK
using System.Runtime.Serialization;
#endif
using System.Xml;

using KGySoft.CoreLibraries;
using KGySoft.Reflection;

#endregion

#region Suppressions

#if !(NETSTANDARD2_1_OR_GREATER || NETCOREAPP3_0_OR_GREATER)
#pragma warning disable CS8825 // Return value must be non-null because parameter is non-null.
#endif

#endregion

namespace KGySoft.Resources
{
    internal static class ResXCommon
    {
        #region Constants

        #region Internal Constants

        internal const string TypeStr = "type";
        internal const string NameStr = "name";
        internal const string DataStr = "data";
        internal const string MetadataStr = "metadata";
        internal const string MimeTypeStr = "mimetype";
        internal const string ValueStr = "value";
        internal const string ResHeaderStr = "resheader";
        internal const string VersionStr = "version";
        internal const string ResMimeTypeStr = "resmimetype";
        internal const string ReaderStr = "reader";
        internal const string WriterStr = "writer";
        internal const string CommentStr = "comment";
        internal const string AssemblyStr = "assembly";
        internal const string AliasStr = "alias";

        internal const string XmlStr = "xml";
        internal const string SpaceStr = "space";
        internal const string PreserveStr = "preserve";

        internal const string ResXNullRefNameWinForms = "System.Resources.ResXNullRef, System.Windows.Forms";
        internal const string ResXFileRefNameWinForms = "System.Resources.ResXFileRef, System.Windows.Forms";
        internal const string ResXDataNodeNameWinForms = "System.Resources.ResXDataNode, System.Windows.Forms";
        internal const string ResXFileRefNameKGySoft = "KGySoft.Resources.ResXFileRef, KGySoft.CoreLibraries";
        internal const string ResXNullRefNameKGySoft = "KGySoft.Resources.ResXNullRef, KGySoft.CoreLibraries";
        internal const string ResXResourceReaderNameWinForms = "System.Resources.ResXResourceReader, System.Windows.Forms";
        internal const string ResXResourceWriterNameWinForms = "System.Resources.ResXResourceWriter, System.Windows.Forms";

        internal const string BinSerializedObjectMimeType = "application/x-microsoft.net.object.binary.base64";
        internal const string DefaultSerializedObjectMimeType = BinSerializedObjectMimeType;
        internal const string ByteArraySerializedObjectMimeType = "application/x-microsoft.net.object.bytearray.base64";
        internal const string KGySoftSerializedObjectMimeType = "text/kgysoft.net/object.binary.base64";
        internal const string ResMimeType = "text/microsoft-resx";

        internal const string Version = "2.0";

#if NET35
        internal const string WinFormsPostfix = ", Version=2.0.3500.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
#else
        internal const string WinFormsPostfix = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
#endif

        internal const string RequiresDynamicCodeMessage = "Natively not supported resource types that use binary serialization might require dynamic code generation.";
        internal const string RequiresUnreferencedCodeMessage = "Natively not supported resource types that use a type converter or binary serialization might not be trim compatible.";
        internal const string NewNodeFromObjectRequiresUnreferencedCode = "If value is a System.Resources.ResXDataNode or System.Resources.ResXFileRef instance from System.Windows.Forms, the conversion to KGy SOFT ResXDataNode/ResXFileRef types happens by reflection.";
        internal const string UnsafeReadRequiresDynamicCodeMessage = "In unsafe mode natively not supported types that use binary serialization might require dynamic code generation.";
        internal const string UnsafeReadRequiresUnreferencedCodeMessage = "In unsafe mode natively not supported types that use a type converter or binary serialization might not be trim compatible.";
        internal const string UnsafeEnumerationRequiresDynamicCodeMessage = "Though calling this method in itself is AOT-compatible, reading the Value or Entry properties of the returned enumerator " +
            "in unsafe mode might require dynamic code generation if an entry requires binary deserialization.";
        internal const string UnsafeEnumerationRequiresUnreferencedCodeMessage = "Though calling this method in itself is AOT-compatible, reading the Value or Entry properties of the returned enumerator " +
            "in unsafe mode might not be trim compatible if an entry has a natively not supported type that use a type converter or binary serialization.";

        #endregion

        #region Private Constants

        private const string beta2CompatSerializedObjectMimeType = "text/microsoft-urt/psuedoml-serialized/base64";
        private const string compatBinSerializedObjectMimeType = "text/microsoft-urt/binary-serialized/base64";

#if NETFRAMEWORK
        private const string soapSerializedObjectMimeType = "application/x-microsoft.net.object.soap.base64";
        private const string compatSoapSerializedObjectMimeType = "text/microsoft-urt/soap-serialized/base64";

        private const string soapFormatterTypeName = "System.Runtime.Serialization.Formatters.Soap.SoapFormatter, System.Runtime.Serialization.Formatters.Soap";
#endif

        #endregion

        #endregion

        #region Fields

        #region Internal Fields

        internal static readonly string[] BinSerializedMimeTypes = [BinSerializedObjectMimeType, beta2CompatSerializedObjectMimeType, compatBinSerializedObjectMimeType];

#if NETFRAMEWORK
        internal static readonly string[] SoapSerializedMimeTypes = [soapSerializedObjectMimeType, compatSoapSerializedObjectMimeType];
#endif

        #endregion

        #region Private Fields

        private static readonly char[] specialChars = [' ', '\r', '\n'];
#if NETFRAMEWORK
        private static IFormatter? soapFormatter;
#endif

        #endregion

        #endregion

        #region Methods

        /// <summary>
        /// Gets assembly info for the corresponding type. If the delegate is provided it is used to get this information.
        /// </summary>
        [return:NotNullIfNotNull(nameof(type))]
        internal static string? GetAssemblyQualifiedName(Type? type, Func<Type, string?>? typeNameConverter, bool compatibleFormat)
        {
            #region Local Methods

            static AssemblyName GetAssemblyName(Type t)
            {
                string? legacyName = AssemblyResolver.GetForwardedAssemblyName(t, false);
                return legacyName != null ? new AssemblyName(legacyName) : t.Assembly.GetName();
            }

            #endregion

            if (type is null)
                return null;

            string? result = null;

            if (typeNameConverter != null)
                result = typeNameConverter.Invoke(type);

            if (String.IsNullOrEmpty(result))
            {
                if (compatibleFormat)
                {
                    if (type == typeof(ResXFileRef))
                        result = ResXFileRefNameWinForms + WinFormsPostfix;
                    else if (type == Reflector.ByteArrayType)
                        return Reflector.ByteArrayType.GetName(TypeNameKind.ForcedAssemblyQualifiedName, GetAssemblyName, null); // byte[]: The System.ResXReader recognizes it only with AssemblyQualifiedName
                    else if (type == typeof(ResXNullRef))
                        result = ResXNullRefNameWinForms + WinFormsPostfix;
                    else if (type == typeof(ResXResourceReader))
                        result = ResXResourceReaderNameWinForms + WinFormsPostfix;
                    else if (type == typeof(ResXResourceWriter))
                        result = ResXResourceWriterNameWinForms + WinFormsPostfix;
                }

                result ??= type.GetName(TypeNameKind.AssemblyQualifiedName, GetAssemblyName, null);
            }

            return result;
        }

        internal static string ToBase64(byte[] value)
        {
            const int lineLength = 100;
            string valueData = value.ToBase64String(lineLength, 6);
            if (valueData.Length > lineLength)
                valueData = Environment.NewLine + valueData + Environment.NewLine + "    ";
            return valueData;
        }

        [return: NotNullIfNotNull(nameof(nodeInfo))]
        internal static byte[]? FromBase64(string text, DataNodeInfo? nodeInfo = null)
        {
            try
            {
                if (text.IndexOfAny(specialChars) == -1)
                    return Convert.FromBase64String(text);

                var sb = new StringBuilder(text.Length);
                for (int i = 0; i < text.Length; i++)
                {
                    switch (text[i])
                    {
                        case ' ':
                        case '\r':
                        case '\n':
                            break;
                        default:
                            sb.Append(text[i]);
                            break;
                    }
                }

                return Convert.FromBase64String(sb.ToString());
            }
            catch (Exception e) when (!e.IsCritical())
            {
                return nodeInfo != null ? Throw.SerializationException<byte[]>(Res.ResourcesInvalidBase64String(nodeInfo.Name, nodeInfo.Line, nodeInfo.Column), e) : null;
            }
        }

        internal static XmlException CreateXmlException(string message, int line, int pos, Exception? innerException = null)
            => new XmlException(message, innerException, line, pos);

#if NETFRAMEWORK
        internal static IFormatter? GetSoapFormatter()
        {
            if (soapFormatter == null)
            {
                try
                {
                    Type? type = Reflector.ResolveType(soapFormatterTypeName);

                    // no Reflector or Accessor is needed because this is a static instance so will be invoked once. In this case Reflector would be slower for that single run.
                    if (type != null)
                        soapFormatter = (IFormatter)Activator.CreateInstance(type)!;
                }
                catch (ReflectionException)
                {
                    return null;
                }
            }

            return soapFormatter;
        }
#endif

        #endregion
    }
}
