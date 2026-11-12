#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: IResourceSetInternal.cs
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

using System.Collections;
using System.Diagnostics.CodeAnalysis;

#endregion

namespace KGySoft.Resources
{
    internal interface IResourceSetInternal
    {
        #region Properties

        bool SafeMode { set; }
        bool CloneValues { set; }

        #endregion

        #region Methods

        [RequiresDynamicCode(ResXCommon.UnsafeReadRequiresDynamicCodeMessage)]
        [RequiresUnreferencedCode(ResXCommon.UnsafeReadRequiresUnreferencedCodeMessage)]
        object? GetResource(string name, bool ignoreCase, bool isString, bool asSafe, bool cloneValue);

        bool ContainsResource(string name, bool ignoreCase);

        IDictionaryEnumerator GetEnumerator();

        #endregion
    }
}
