using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using GTABridge;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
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

        [Fact]
        public void IsValidPointerRejectsNullUnalignedAndOutOfRange()
        {
            IntPtr block = Marshal.AllocHGlobal(64);
            try
            {
                int address = block.ToInt32();

                Assert.True(Memory.IsValidPointer(address, 16));
                Assert.True(Memory.IsValidPointer(block, 16));

                Assert.False(Memory.IsValidPointer(0, 4));
                Assert.False(Memory.IsValidPointer(0x10, 4));
                Assert.False(Memory.IsValidPointer(unchecked((int)0x80000000), 4)); // kernel space
                Assert.False(Memory.IsValidPointer(0x1000, 4));                    // unmapped

                // The wrappers expect 4-byte aligned objects; one byte past the start is a
                // corrupt pointer, not a valid node (it would misread every field).
                Assert.False(Memory.IsValidPointer(address + 1, 4));
                Assert.True(Memory.IsValidPointer(address + 1, 4, 1)); // alignment check disabled
            }
            finally
            {
                Marshal.FreeHGlobal(block);
            }
        }

        [Fact]
        public void TryReadPointerHonoursTheTargetSize()
        {
            IntPtr target = Marshal.AllocHGlobal(16);
            IntPtr holder = Marshal.AllocHGlobal(4);
            try
            {
                Memory.WriteInt32(holder.ToInt32(), target.ToInt32());

                int pointer;
                Assert.True(Memory.TryReadPointer(holder.ToInt32(), 4, out pointer));
                Assert.Equal(target.ToInt32(), pointer);

                // A node is only usable if the whole node is readable; a huge size can never
                // fit in user space, so the check must fail and return zero.
                Assert.False(Memory.TryReadPointer(holder.ToInt32(), 0x7FFFFFF0, out pointer));
                Assert.Equal(0, pointer);
            }
            finally
            {
                Marshal.FreeHGlobal(holder);
                Marshal.FreeHGlobal(target);
            }
        }

        [Fact]
        public void WalkLinkedListFollowsLinksAndStopsAtNull()
        {
            IntPtr nodes = Marshal.AllocHGlobal(3 * 0xC);
            try
            {
                int n0 = nodes.ToInt32();
                int n1 = n0 + 0xC;
                int n2 = n1 + 0xC;

                Memory.WriteInt32(n0 + 0x8, n1); // CPtrNode.m_pPrev
                Memory.WriteInt32(n1 + 0x8, n2);
                Memory.WriteInt32(n2 + 0x8, 0);  // end of list

                Assert.Equal(new[] { n0, n1, n2 },
                    new List<int>(Memory.WalkLinkedList(n0, 0xC, 0x8)).ToArray());
            }
            finally
            {
                Marshal.FreeHGlobal(nodes);
            }
        }

        [Fact]
        public void WalkLinkedListBreaksCyclesAndCapsTheWalk()
        {
            IntPtr nodes = Marshal.AllocHGlobal(3 * 0xC);
            try
            {
                int n0 = nodes.ToInt32();
                int n1 = n0 + 0xC;
                int n2 = n1 + 0xC;

                Memory.WriteInt32(n0 + 0x8, n1);
                Memory.WriteInt32(n1 + 0x8, n2);
                Memory.WriteInt32(n2 + 0x8, n0); // cycle back to the head

                var walked = new List<int>(Memory.WalkLinkedList(n0, 0xC, 0x8));
                Assert.Equal(3, walked.Count);
                Assert.Equal(3, walked.Distinct().Count());

                // A cap bounds a chain that is long but not cyclic.
                Memory.WriteInt32(n2 + 0x8, 0);
                Assert.Equal(2, new List<int>(Memory.WalkLinkedList(n0, 0xC, 0x8, 2)).Count);
            }
            finally
            {
                Marshal.FreeHGlobal(nodes);
            }
        }

        [Fact]
        public void WalkLinkedListRejectsInvalidHeadsAndLinks()
        {
            Assert.Empty(Memory.WalkLinkedList(0, 0xC, 0x8));
            Assert.Empty(Memory.WalkLinkedList(0x10, 0xC, 0x8));
            Assert.Empty(Memory.WalkLinkedList(0x1000, 0xC, 0x8));

            IntPtr node = Marshal.AllocHGlobal(0xC);
            try
            {
                int n = node.ToInt32();
                Memory.ZeroMemory(node, 0xC); // link must start as null, not allocator garbage
                Assert.Equal(new[] { n }, Memory.WalkLinkedList(n, 0xC, 0x8).ToArray());

                // The node itself is fine; the corrupt link stops the walk after yielding it.
                Memory.WriteInt32(n + 0x8, 0x1000);
                Assert.Equal(new[] { n }, Memory.WalkLinkedList(n, 0xC, 0x8).ToArray());

                // Unaligned head: rejected before any field is read.
                Assert.Empty(Memory.WalkLinkedList(n + 1, 0xC, 0x8));
            }
            finally
            {
                Marshal.FreeHGlobal(node);
            }
        }
    }
}
