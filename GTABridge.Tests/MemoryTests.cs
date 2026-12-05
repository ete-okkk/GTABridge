using System;
using System.Runtime.InteropServices;
using GTABridge;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>Raw memory access: the foundation every wrapper is built on.</summary>
    public class MemoryTests
    {
        [Fact]
        public void ScalarsRoundTrip()
        {
            IntPtr p = Marshal.AllocHGlobal(64);
            try
            {
                Memory.WriteInt32(p.ToInt32(), unchecked((int)0xDEADBEEF));
                Assert.Equal(unchecked((int)0xDEADBEEF), Memory.ReadInt32(p.ToInt32()));

                Memory.WriteFloat(p.ToInt32(), 3.14159f);
                Assert.Equal(3.14159f, Memory.ReadFloat(p.ToInt32()), 5);

                Memory.Write1bBool(p.ToInt32() + 8, true);
                Assert.True(Memory.Read1bBool(p.ToInt32() + 8));

                Memory.Write4bBool(p.ToInt32() + 12, true);
                Assert.True(Memory.Read4bBool(p.ToInt32() + 12));
                Memory.Write4bBool(p.ToInt32() + 12, false);
                Assert.False(Memory.Read4bBool(p.ToInt32() + 12));

                Memory.WriteBit(p.ToInt32() + 9, 5, true);
                Assert.True(Memory.ReadBit(p.ToInt32() + 9, 5));
                Memory.WriteBit(p.ToInt32() + 9, 5, false);
                Assert.False(Memory.ReadBit(p.ToInt32() + 9, 5));
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        [Fact]
        public void WriteStringTerminatesAndClamps()
        {
            IntPtr p = Marshal.AllocHGlobal(16);
            try
            {
                byte[] raw = new byte[16];
                for (int i = 0; i < raw.Length; i++) raw[i] = 0xFF;
                Marshal.Copy(raw, 0, p, 16);

                Memory.WriteString(p.ToInt32(), "gta-sdk", 8);
                Assert.Equal("gta-sdk", Memory.ReadString(p.ToInt32(), 7));
                Assert.Equal(0, Marshal.ReadByte(p, 7));

                // 10 characters into an 8 byte buffer must not overrun.
                Memory.WriteString(p.ToInt32(), "abcdefghij", 8);
                Assert.Equal(0, Marshal.ReadByte(p, 7));
                Assert.Equal("abcdefg", Memory.ReadString(p.ToInt32(), 7));
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        [Fact]
        public void MakeNopPatchesAndReturnsOldBytes()
        {
            IntPtr p = Marshal.AllocHGlobal(16);
            try
            {
                byte[] original = { 0x11, 0x22, 0x33, 0x44 };
                Marshal.Copy(original, 0, p, 4);

                byte[] old = Memory.MakeNop(p.ToInt32(), 4, true);

                Assert.NotNull(old);
                Assert.Equal(4, old.Length);
                Assert.Equal(0x11, old[0]);
                Assert.Equal(0x44, old[3]);

                for (int i = 0; i < 4; i++)
                    Assert.Equal(0x90, Marshal.ReadByte(p, i));
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        [Fact]
        public void BitFieldsRespectPositionAndAmount()
        {
            IntPtr p = Marshal.AllocHGlobal(16);
            try
            {
                Marshal.WriteByte(p, 0, 0);
                Memory.WriteBitsInt8(p.ToInt32(), 0, 3, 5);
                Assert.Equal(5, Marshal.ReadByte(p, 0));

                Marshal.WriteByte(p, 0, 0xFF);
                Memory.WriteBitsInt8(p.ToInt32(), 0, 3, 0);
                Assert.Equal(0xF8, Marshal.ReadByte(p, 0));

                Marshal.WriteByte(p, 0, 0x00);
                Memory.WriteBitsInt8(p.ToInt32(), 3, 5, 0x1F);
                Assert.Equal(0xF8, Marshal.ReadByte(p, 0));

                Marshal.WriteByte(p, 0, 0xB4); // 0b10110100
                Assert.Equal(0b100, Memory.ReadBitsInt8(p.ToInt32(), 0, 3));
                Assert.Equal(0b1101, Memory.ReadBitsInt8(p.ToInt32(), 2, 4));

                Marshal.WriteInt32(p, 0, 0x12345678);
                Assert.Equal(0x67, Memory.ReadBitsInt32(p.ToInt32(), 4, 8));

                Memory.WriteBitsInt32(p.ToInt32(), 4, 8, 0xAB);
                // bits 4..11 replaced by 0xAB keeps bits 12..15 (0x5) and bits 0..3 (0x8).
                Assert.Equal(unchecked((int)0x12345AB8), Memory.ReadInt32(p.ToInt32()));

                // amount 32 must not collapse to the mask of "1 << 32" == 1.
                Marshal.WriteInt32(p, 0, unchecked((int)0xFFFFFFFF));
                Assert.Equal(unchecked((int)0xFFFFFFFF), Memory.ReadBitsInt32(p.ToInt32(), 0, 32));
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        [Fact]
        public void StructHelpersAndZeroMemory()
        {
            IntPtr p = Marshal.AllocHGlobal(64);
            try
            {
                var v = new CVector { X = 1.5f, Y = -2.5f, Z = 9.25f };
                Memory.Set(p.ToInt32(), v);

                CVector back = Memory.Get<CVector>(p.ToInt32());
                Assert.Equal(1.5f, back.X);
                Assert.Equal(-2.5f, back.Y);
                Assert.Equal(9.25f, back.Z);

                Memory.ZeroMemory(p, 64);
                for (int i = 0; i < 64; i++)
                    Assert.Equal(0, Marshal.ReadByte(p, i));
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }

        [Fact]
        public void AllocateZeroedReturnsZeroedMemoryAboveHint()
        {
            // Memory.Allocate reserves its own region, so it must not be released with
            // Marshal.FreeHGlobal (the SDK owns it).
            IntPtr buffer = Memory.AllocateZeroed(256, 0x821280);

            Assert.True(buffer.ToInt32() > 0x821280);
            for (int i = 0; i < 256; i++)
                Assert.Equal(0, Marshal.ReadByte(buffer, i));
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int AddDelegate(int a, int b);

        private static int Add(int a, int b) { return a + b; }

        [Fact]
        public void CallVirtualFunctionReadsTheRightSlot()
        {
            IntPtr entries = Marshal.AllocHGlobal(3 * IntPtr.Size);
            IntPtr vtable = Marshal.AllocHGlobal(IntPtr.Size);

            // The delegate must stay rooted: the thunk returned by
            // GetFunctionPointerForDelegate dies with it, and the GC can collect a
            // method-group temporary before the indirect call (intermittent AV in CI).
            AddDelegate add = Add;
            IntPtr fn = Marshal.GetFunctionPointerForDelegate(add);
            try
            {
                for (int i = 0; i < 3; i++)
                    Marshal.WriteIntPtr(entries, i * IntPtr.Size, IntPtr.Zero);
                Marshal.WriteIntPtr(entries, IntPtr.Size, fn); // slot 1
                Marshal.WriteIntPtr(vtable, entries);

                var call = Memory.CallVirtualFunction<AddDelegate>(vtable.ToInt32(), 1);
                Assert.Equal(42, call(20, 22));
            }
            finally
            {
                Marshal.FreeHGlobal(entries);
                Marshal.FreeHGlobal(vtable);
                GC.KeepAlive(add);
            }
        }
    }
}
