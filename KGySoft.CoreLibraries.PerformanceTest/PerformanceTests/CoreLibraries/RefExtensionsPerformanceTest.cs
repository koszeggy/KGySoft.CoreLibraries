#region Copyright

///////////////////////////////////////////////////////////////////////////////
//  File: RefExtensionsPerformanceTest.cs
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

#if NETCOREAPP3_0_OR_GREATER
using System.Runtime.CompilerServices;
#endif

#region Used Namespaces

using System;
using System.Runtime.InteropServices;

using KGySoft.Reflection;

using NUnit.Framework;

#endregion

#endregion

namespace KGySoft.CoreLibraries.PerformanceTests.CoreLibraries
{
    [TestFixture]
    public class RefExtensionsPerformanceTest
    {
        #region Nested structs

        #region Word struct

        [StructLayout(LayoutKind.Sequential, Size = 2)]
        private readonly struct Word
        {
            #region Fields

            private readonly ushort value;

            #endregion
        }

        #endregion

        #region DWord struct

        [StructLayout(LayoutKind.Sequential, Size = 4)]
        private readonly struct DWord
        {
            #region Fields

            private readonly uint value;

            #endregion
        }

        #endregion

        #region QWord struct

        [StructLayout(LayoutKind.Sequential, Size = 8)]
        private readonly struct QWord
        {
            #region Fields

            private readonly ulong value;

            #endregion
        }

        #endregion

        #endregion

        #region Methods

        #region Static Methods

        private static T Baseline_0_UnsafeOrNative<T>(ref byte source)
            where T : struct
        {
#if NETCOREAPP3_0_OR_GREATER
            return Unsafe.ReadUnaligned<T>(ref source);
#else
            unsafe
            {
                fixed (byte* p = &source)
                {
                    // this may throw DataMisalignedException on some CPUs
                    return *(T*)p;
                }
            }
#endif

        }

        private unsafe static T ReadUnaligned_1_AsLocal<T>(ref byte source)
            where T : struct
        {
            fixed (byte* p = &source)
            {
                // Happy path: source is properly aligned for T (in release build the false branches will be eliminated)
                if (sizeof(T) == 1 || !Reflector<T>.IsPrimitive
                    || sizeof(T) == 2 && ((nint)p & 1) == 0
                    || sizeof(T) == 4 && ((nint)p & 3) == 0
                    || sizeof(T) == 8 && ((nint)p & /*MemoryHelper.PointerSizeMask*/7) == 0)
                {
                    return *(T*)p;
                }

                // T is an unaligned primitive type here. Primitive types have to be properly aligned to avoid possible DataMisalignedException on some architectures (e.g. ARM)
                // See also ECMA-335 I.12.6.2 at https://github.com/stakx/ecma-335/blob/master/docs/i.12.6.2-alignment.md
                byte* result = stackalloc byte[sizeof(T)]; // up to 8 bytes
                for (int i = 0; i < sizeof(T); i++) // we could use MemoryHelper.CopyMemory(p, result, sizeof(T)); but for up to 8 bytes it would just be slower, and we already know that the data is misaligned here
                    result[i] = p[i];
                return *(T*)result;
            }
        }

        private unsafe static T ReadUnaligned_2_AsStruct<T>(ref byte source)
            where T : unmanaged
        {
            // Primitive types have to be properly aligned to avoid possible DataMisalignedException on some architectures (e.g. ARM)
            // See also ECMA-335 I.12.6.2 at https://github.com/stakx/ecma-335/blob/master/docs/i.12.6.2-alignment.md
            // The idea here is that for a primitive unaligned T we create a local variable of a non-primitive type of the same size,
            // that can be safely dereferenced at any address. The local variable is always properly aligned,
            // so finally it can be dereferenced as the requested primitive T.
            fixed (byte* p = &source)
            {
                // in release build the false branches will be eliminated
                if ((typeof(T) == typeof(short) || typeof(T) == typeof(ushort) || typeof(T) == typeof(char)) && ((nint)p & 1) != 0)
                {
                    var local = *(Word*)p;
                    return *(T*)&local;
                }

                if ((typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) && ((nint)p & 3) != 0)
                {
                    var local = *(DWord*)p;
                    return *(T*)&local;
                }

                // IntPtr.Size does not seem to be intrinsic on .NET Framework, so using sizeof instead
                if (sizeof(IntPtr) == 4)
                {
                    if ((typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) && ((nint)p & 3) != 0)
                    {
                        var local = *(QWord*)p;
                        return *(T*)&local;
                    }

                    if ((typeof(T) == typeof(nint) || typeof(T) == typeof(nuint)) && ((nint)p & 3) != 0)
                    {
                        var local = *(DWord*)p;
                        return *(T*)&local;
                    }
                }
                else if ((typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double) || typeof(T) == typeof(nint) || typeof(T) == typeof(nuint)) && ((nint)p & 7) != 0)
                {
                    var local = *(QWord*)p;
                    return *(T*)&local;
                }

                // here T is either a non-primitive type, or it is properly aligned
                return *(T*)p;
            }
        }

        #endregion

        #region Instance Methods

        [Test]
        public void UnalignedReadTest()
        {
            byte[] bytes = ThreadSafeRandom.Instance.NextBytes(1028);
            new IteratorPerformanceTest<int> { Iterations = 100_000_000, Repeat = 3 }
                .AddCase(i => Baseline_0_UnsafeOrNative<int>(ref bytes[(i & 1023) >> 2 << 2]), nameof(Baseline_0_UnsafeOrNative) + " aligned")
                .AddCase(i => Baseline_0_UnsafeOrNative<int>(ref bytes[((i & 1023) >> 2 << 2) | 1]), nameof(Baseline_0_UnsafeOrNative) + " unaligned")
                .AddCase(i => ReadUnaligned_1_AsLocal<int>(ref bytes[(i & 1023) >> 2 << 2]), nameof(ReadUnaligned_1_AsLocal) + " aligned")
                .AddCase(i => ReadUnaligned_1_AsLocal<int>(ref bytes[((i & 1023) >> 2 << 2) | 1]), nameof(ReadUnaligned_1_AsLocal) + " unaligned")
                .AddCase(i => ReadUnaligned_2_AsStruct<int>(ref bytes[(i & 1023) >> 2 << 2]), nameof(ReadUnaligned_2_AsStruct) + " aligned")
                .AddCase(i => ReadUnaligned_2_AsStruct<int>(ref bytes[((i & 1023) >> 2 << 2) | 1]), nameof(ReadUnaligned_2_AsStruct) + " unaligned")
                .DoTest()
                .DumpResults(Console.Out);
        }

        #endregion

        #endregion
    }
}
