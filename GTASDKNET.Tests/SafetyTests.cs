using System;
using System.Runtime.InteropServices;
using GTASDK;
using GTASDK.ViceCity;
using Xunit;

namespace GTASDKNET.Tests
{
    /// <summary>
    /// Pointer validation: the only defence against the access violations that .NET Framework 4
    /// cannot catch (a corrupted-state exception escapes <c>try/catch</c> and kills the game).
    /// These checks are what <see cref="Game"/> and the entity helpers rely on.
    /// </summary>
    public class SafetyTests
    {
        [Fact]
        public void NullAndUserSpaceLimitsAreRejected()
        {
            Assert.False(Memory.IsReadable(IntPtr.Zero, 4));
            Assert.False(Memory.IsReadable((IntPtr)0x10, 4));
            Assert.False(Memory.IsReadable(0, 4));
            Assert.False(Memory.IsReadable(unchecked((int)0x80000000), 4));   // kernel space
        }

        [Fact]
        public void ReadableMemoryIsAccepted()
        {
            IntPtr buffer = Marshal.AllocHGlobal(64);
            try
            {
                Assert.True(Memory.IsReadable(buffer, 4));
                Assert.True(Memory.IsReadable(buffer, 64));
                Assert.True(Memory.IsReadable(buffer.ToInt32(), 16));
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        [Fact]
        public void RangeLargerThanTheAllocationIsRejected()
        {
            IntPtr buffer = Marshal.AllocHGlobal(8);
            try
            {
                // The allocator rounds up, so a range that runs off the end of the process
                // address space is the only case that can be asserted portably... but asking
                // for more than the whole user space is definitely not readable.
                Assert.False(Memory.IsReadable(buffer, 0x7FFFFFF));
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        [Fact]
        public void TryReadPointerAcceptsAValidTargetAndRejectsNull()
        {
            IntPtr target = Marshal.AllocHGlobal(16);
            IntPtr holder = Marshal.AllocHGlobal(8);
            try
            {
                Memory.WriteInt32(holder.ToInt32(), target.ToInt32());

                int pointer;
                Assert.True(Memory.TryReadPointer(holder.ToInt32(), out pointer));
                Assert.Equal(target.ToInt32(), pointer);

                IntPtr asPointer;
                Assert.True(Memory.TryReadPointer(holder, out asPointer));
                Assert.Equal(target, asPointer);

                // A stored null is "no entity", not a valid pointer.
                Memory.WriteInt32(holder.ToInt32(), 0);
                Assert.False(Memory.TryReadPointer(holder.ToInt32(), out pointer));
                Assert.Equal(0, pointer);

                // A stored pointer to unmapped memory is garbage, not "some entity".
                Memory.WriteInt32(holder.ToInt32(), 0x1000);
                Assert.False(Memory.TryReadPointer(holder.ToInt32(), out pointer));
            }
            finally
            {
                Marshal.FreeHGlobal(holder);
                Marshal.FreeHGlobal(target);
            }
        }

        [Fact]
        public void ObjectValidationRequiresReadableVtable()
        {
            IntPtr entity = Marshal.AllocHGlobal(16);
            IntPtr vtable = Marshal.AllocHGlobal(16);
            try
            {
                // A game object starts with its vtable pointer; both halves must be readable.
                // (CEntity.IsValid delegates here: touching that type outside gta-vc.exe runs
                // its native static initialisers and kills the test host.)
                Memory.WriteInt32(entity.ToInt32(), vtable.ToInt32());
                Assert.True(Memory.IsValidObject(entity.ToInt32()));

                Memory.WriteInt32(entity.ToInt32(), 0x1000);
                Assert.False(Memory.IsValidObject(entity.ToInt32()));

                Assert.False(Memory.IsValidObject(0));
            }
            finally
            {
                Marshal.FreeHGlobal(entity);
                Marshal.FreeHGlobal(vtable);
            }
        }
    }
}
