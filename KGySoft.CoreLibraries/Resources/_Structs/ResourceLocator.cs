#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: ResourceLocator.cs
///////////////////////////////////////////////////////////////////////////////
//  Copyright (C) KGy SOFT, 2005-2026 - All Rights Reserved
//
//  You should have received a copy of the LICENSE file at the top-level
//  directory of this distribution.
//
//  Please refer to the LICENSE file if you want to use this source code.
///////////////////////////////////////////////////////////////////////////////

#endregion

namespace KGySoft.Resources
{
    internal struct ResourceLocator
    {
        #region Properties

        internal int DataPosition { get; }
        internal CompiledResourceItem? Value { get; set; }

        #endregion

        #region Constructors

        internal ResourceLocator(int dataPos) => DataPosition = dataPos;

        #endregion

        #region Methods

        public override string ToString() => Value?.ToString() ?? "<Unloaded>";

        #endregion
    }
}