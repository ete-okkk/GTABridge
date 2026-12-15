using EasyHook;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace GTABridge
{
    public static class Memory
    {
        public delegate void VoidDelegate();

        #region PInvoke
        [DllImport("kernel32.dll")]
        private static extern bool ReadProcessMemory
        (
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            byte[] lpBuffer,
            uint nSize,
            ref uint lpNumberOfBytesRead
        );

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory
        (
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            byte[] lpBuffer,
            uint nSize,
            out int lpNumberOfBytesWritten
        );
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAlloc(IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFree(IntPtr lpAddress, uint dwSize, uint dwFreeType);

        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_READWRITE = 0x04;

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryBasicInformation
        {
            public IntPtr BaseAddress;
            public IntPtr AllocationBase;
            public uint AllocationProtect;
            public IntPtr RegionSize;
            public uint State;
            public uint Protect;
            public uint Type;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern int VirtualQuery(IntPtr lpAddress, ref MemoryBasicInformation lpBuffer, int dwLength);

        private const uint PAGE_NOACCESS = 0x01;
        private const uint PAGE_GUARD = 0x100;
        #endregion

        #region Safety

        /// <summary>
        /// True when the range [<paramref name="address"/>, address + <paramref name="size"/>)
        /// is committed and readable in this process.
        ///
        /// <para>
        /// A native access violation is a corrupted-state exception that .NET Framework 4
        /// cannot catch, so <c>try/catch</c> is not a safety net: a pointer that comes from the
        /// game (a model, a ped, a list node) must be checked here <b>before</b> it is
        /// dereferenced. Every helper in the SDK that takes an address from the game goes
        /// through this method.
        /// </para>
        /// </summary>
        /// <param name="address">First byte of the range.</param>
        /// <param name="size">Length of the range in bytes. 0 checks only that the address is inside user space.</param>
        public static bool IsReadable(IntPtr address, int size)
        {
            long cursor = address.ToInt64();
            if (cursor <= 0 || cursor > 0x7FFFFFFF)
                return false;
            if (size <= 0)
                return true;
            if (cursor + size > 0x7FFFFFFF)
                return false;

            // A range may span two regions (the first one ends before the range does), so the
            // query is repeated from the end of each region instead of assuming one big block.
            long remaining = size;
            while (remaining > 0)
            {
                var info = new MemoryBasicInformation();
                if (VirtualQuery((IntPtr)cursor, ref info, Marshal.SizeOf(typeof(MemoryBasicInformation))) == 0)
                    return false;
                if (info.State != MEM_COMMIT ||
                    (info.Protect & PAGE_NOACCESS) != 0 ||
                    (info.Protect & PAGE_GUARD) != 0)
                    return false;

                long regionEnd = info.BaseAddress.ToInt64() + info.RegionSize.ToInt64();
                if (regionEnd <= cursor)
                    return false;

                long step = Math.Min(remaining, regionEnd - cursor);
                cursor += step;
                remaining -= step;
            }

            return true;
        }

        /// <summary>Convenience overload: the range [address, address + size) is readable.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsReadable(int address, int size) => IsReadable((IntPtr)address, size);

        /// <summary>
        /// True only when the current process has the Vice City 1.0 EN executable mapped at
        /// its fixed image base 0x400000 (PE signature plus the build timestamp and image
        /// size). Wrapper guards use it to stay inert outside gta-vc.exe even when a global
        /// address happens to fall inside mapped test-host memory.
        /// </summary>
        internal static bool IsViceCityImage()
        {
            const int imageBase = 0x400000;
            if (!IsReadable(imageBase, 0x40) || ReadUInt16(imageBase) != 0x5A4D)
                return false;
            int pe = ReadInt32(imageBase + 0x3C);
            if (pe <= 0 || pe > 0x1000 || !IsReadable(imageBase + pe, 0x58))
                return false;
            return ReadUInt32(imageBase + pe) == 0x00004550 &&
                   ReadUInt32(imageBase + pe + 8) == 0x504D6947 &&
                   ReadUInt32(imageBase + pe + 0x50) == 0x00614000;
        }

        /// <summary>
        /// Reads a 32-bit pointer stored at <paramref name="address"/> and verifies that the
        /// pointer itself is readable. Returns false (and a zero pointer) instead of handing
        /// back null or garbage, which is what a <c>new CEntity(ptr)</c> would then dereference.
        /// </summary>
        /// <param name="address">Where the pointer is stored.</param>
        /// <param name="pointer">Target address, or 0 when it is not usable.</param>
        public static bool TryReadPointer(int address, out int pointer)
        {
            return TryReadPointer(address, 4, out pointer);
        }

        /// <summary>Same as <see cref="TryReadPointer(int, out int)"/> for an <see cref="IntPtr"/>.</summary>
        public static bool TryReadPointer(IntPtr address, out IntPtr pointer)
        {
            int value;
            bool ok = TryReadPointer(address.ToInt32(), out value);
            pointer = (IntPtr)value;
            return ok;
        }

        /// <summary>
        /// Reads a 32-bit pointer stored at <paramref name="address"/> and verifies that the
        /// target is a usable object pointer: non-null, inside user space, aligned to
        /// <paramref name="alignment"/> and with <paramref name="targetSize"/> readable bytes.
        ///
        /// <para>
        /// The size matters for linked lists: checking only 4 bytes lets a node whose tail falls
        /// on an unmapped page pass the check and fault later when a field is read.
        /// </para>
        /// </summary>
        /// <param name="address">Where the pointer is stored.</param>
        /// <param name="targetSize">Bytes that must be readable at the target.</param>
        /// <param name="pointer">Target address, or 0 when it is not usable.</param>
        /// <param name="alignment">Required alignment of the target (1 disables the check).</param>
        public static bool TryReadPointer(int address, int targetSize, out int pointer, int alignment = 4)
        {
            pointer = 0;
            if (!IsReadable(address, 4))
                return false;

            int value = ReadInt32(address);
            if (!IsValidPointer(value, targetSize, alignment))
                return false;

            pointer = value;
            return true;
        }

        /// <summary>
        /// True when <paramref name="address"/> can be handed to a wrapper: it is not null,
        /// it is inside user space, it is aligned and <paramref name="size"/> bytes are readable.
        /// </summary>
        /// <param name="address">Address to validate.</param>
        /// <param name="size">Bytes that must be readable from <paramref name="address"/>.</param>
        /// <param name="alignment">Required alignment (1 disables the check).</param>
        public static bool IsValidPointer(int address, int size, int alignment = 4)
        {
            if (address < 0x10000 || address > 0x7FFFFFFF)
                return false;
            if (alignment > 1 && (address & (alignment - 1)) != 0)
                return false;
            return IsReadable(address, size);
        }

        /// <summary>Same as <see cref="IsValidPointer(int, int, int)"/> for an <see cref="IntPtr"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsValidPointer(IntPtr address, int size, int alignment = 4)
        {
            return IsValidPointer(address.ToInt32(), size, alignment);
        }

        /// <summary>Default safety cap for <see cref="WalkLinkedList"/>.</summary>
        public const int DefaultMaxListNodes = 65536;

        /// <summary>
        /// Walks a game linked list without ever dereferencing an unchecked pointer.
        ///
        /// <para>
        /// The head, every node (at least <paramref name="nodeSize"/> readable bytes) and every
        /// link are validated with <see cref="IsValidPointer(int, int, int)"/>. The walk stops on a null or
        /// corrupt link, when a node repeats (a cycle) and after <paramref name="maxNodes"/>
        /// nodes, so corrupt game data cannot hang the game or fault the process. The native
        /// access violation it would otherwise cause is a corrupted-state exception that
        /// .NET Framework 4 cannot catch (see the safety notes in <see cref="IsReadable(int, int)"/>).
        /// </para>
        /// </summary>
        /// <param name="head">First node address, or 0 for an empty list.</param>
        /// <param name="nodeSize">Bytes that must be readable at each node.</param>
        /// <param name="linkOffset">Offset of the "next node" pointer inside the node.</param>
        /// <param name="maxNodes">Hard cap on visited nodes.</param>
        public static IEnumerable<int> WalkLinkedList(int head, int nodeSize, int linkOffset,
            int maxNodes = DefaultMaxListNodes)
        {
            var visited = new HashSet<int>();
            int current = head;

            while (IsValidPointer(current, nodeSize))
            {
                // A repeat is a cycle; the cap bounds a corrupt chain that never repeats.
                if (visited.Count >= maxNodes || !visited.Add(current))
                    yield break;

                yield return current;

                // The link may legitimately be null (end of list), so it is read directly:
                // TryReadPointer treats null as "no target", which is the same stop here.
                if (!IsValidPointer(current + linkOffset, 4))
                    yield break;

                current = ReadInt32(current + linkOffset);
            }
        }

        /// <summary>
        /// True when <paramref name="address"/> looks like a live game object: the object and the
        /// vtable pointer it starts with are both readable.
        ///
        /// <para>
        /// This is the check behind <c>CEntity.IsValid</c>. It lives in <see cref="Memory"/> so
        /// it can be unit-tested: touching an entity type outside <c>gta-vc.exe</c> runs its
        /// static initialisers, which build delegates over unmapped addresses and kill the
        /// process (see the tests README).
        /// </para>
        /// </summary>
        public static bool IsValidObject(int address)
        {
            int vtable;
            return TryReadPointer(address, out vtable);
        }
        #endregion

        #region Reading & Writing
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Get<T>(int pointer)
        {
            return Marshal.PtrToStructure<T>((IntPtr)pointer);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Set<T>(int pointer, T obj)
        {
            // fDeleteOld must be false: the target is raw game memory holding no
            // managed/garbage-collected data, so "destroying" it would walk garbage pointers.
            Marshal.StructureToPtr<T>(obj, (IntPtr)pointer, false);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TDelegate CallFunction<TDelegate>(int pointer) where TDelegate : Delegate
        {
            // The delegate is cached per (delegate type, address): GetDelegateForFunctionPointer
            // allocates a new delegate (and its marshalling stub) on every call, and these
            // wrappers run from the Draw/GameProcess events, i.e. on every frame.
            return FunctionPointerCache<TDelegate>.GetOrCreate(pointer);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe TDelegate CallVirtualFunction<TDelegate>(int vtablePointer, uint offset) where TDelegate : Delegate
        {
            var vtable = *(void***)vtablePointer; // a list of function pointers
            // vtable is a void**, so indexing already scales by the pointer size (4 bytes on x86);
            // multiplying the offset as well would jump 16 bytes per slot.
            // The slot is re-read on every call (a patched vtable is honoured), the delegate is
            // cached by target address, so a virtual call does not allocate either.
            return FunctionPointerCache<TDelegate>.GetOrCreate((int)vtable[offset]);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe CVector ReadVector(int pointer) => *(CVector*)pointer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteVector(int pointer, CVector vector) => *(CVector*)pointer = vector;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe CVector2D ReadVector2D(int pointer) => *(CVector2D*)pointer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteVector2D(int pointer, CVector2D vector) => *(CVector2D*)pointer = vector;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe CRect ReadRect(int pointer) => *(CRect*)pointer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteRect(int pointer, CRect rect) => *(CRect*)pointer = rect;

        /// <summary>
        /// Reads a structure of an unmanaged type straight from game memory (no marshalling,
        /// no intermediate buffer). The type layout must match the native one
        /// (see <see cref="System.Runtime.InteropServices.StructLayoutAttribute"/>).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe T ReadStruct<T>(int pointer) where T : unmanaged => *(T*)pointer;

        /// <summary>Writes a structure of an unmanaged type straight into game memory.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteStruct<T>(int pointer, T value) where T : unmanaged => *(T*)pointer = value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void CopyRegion(int target, int source, uint length)
        {
            Buffer.MemoryCopy((void*)source, (void*)target, length, length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe int ReadInt32(int pointer) => *(int*)pointer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteInt32(int pointer, int value) => *(int*)pointer = value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe uint ReadUInt32(int pointer) => *(uint*)pointer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteUInt32(int pointer, uint value) => *(uint*)pointer = value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe short ReadInt16(int pointer) => *(short*)pointer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteInt16(int pointer, short value) => *(short*)pointer = value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe ushort ReadUInt16(int pointer) => *(ushort*)pointer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteUInt16(int pointer, ushort value) => *(ushort*)pointer = value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe byte ReadByte(int pointer) => *(byte*)pointer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteByte(int pointer, byte value) => *(byte*)pointer = value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe sbyte ReadSByte(int pointer) => *(sbyte*)pointer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteSByte(int pointer, sbyte value) => *(sbyte*)pointer = value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe float ReadFloat(int pointer) => *(float*)pointer;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteFloat(int pointer, float value) => *(float*)pointer = value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Read4bBool(int pointer)
        {
            return Convert.ToBoolean(ReadInt32(pointer));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Write4bBool(int pointer, bool value)
        {
            WriteInt32(pointer, Convert.ToInt32(value));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Read1bBool(int pointer) => Convert.ToBoolean(ReadByte(pointer));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Write1bBool(int pointer, bool value) => WriteByte(pointer, Convert.ToByte(value));


        // This is not necessarily a "read" method because changing the memory it points to will change it on the real thing as well.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe Span<T> GetSpan<T>(int pointer, int length) where T : unmanaged
        {
            return new Span<T>((void*)pointer, length);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteSpan<T>(int pointer, int length, Span<T> newSpan) where T : unmanaged
        {
            newSpan.CopyTo(GetSpan<T>(pointer, length));
        }

        public static byte[] ReadByteArray(int pointer, uint size)
        {
            byte[] array = new byte[size];
            if (size != 0)
                Marshal.Copy((IntPtr)pointer, array, 0, (int)size);
            return array;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteByteArray(int pointer, byte[] array)
        {
            if (array == null || array.Length == 0)
                return;
            Marshal.Copy(array, 0, (IntPtr)pointer, array.Length);
        }

        /// <summary>Returns an <paramref name="amount"/>-bit mask (bits counted from bit 0).</summary>
        private static int BitMask(int amount)
        {
            if (amount <= 0) return 0;
            if (amount >= 32) return -1; // 0xFFFFFFFF, "1 << 32" would shift back to 1
            return (1 << amount) - 1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe int ReadBitsInt32(int bytePointer, byte position, int amount)
        {
            var byteValue = *(int*)bytePointer;
            return (byteValue >> position) & BitMask(amount);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe byte ReadBitsInt8(int bytePointer, byte position, byte amount)
        {
            var byteValue = *(byte*)bytePointer;
            return (byte)((byteValue >> position) & BitMask(amount));
        }

        /// <summary>
        /// Clears the inclusive bit range [startBit, endBit] of <paramref name="number"/> and
        /// places <paramref name="value"/> (already shifted by the caller is NOT expected) there.
        /// </summary>
        private static byte SetBits8(byte number, byte value, byte startBit, byte endBit)
        {
            if (startBit > endBit)
                return number;

            const int allOnes = ~0;

            // Bits above endBit, kept as they are: 11111...10000...
            var left = allOnes << (endBit + 1);
            // Bits below startBit, kept as they are: ...000111
            var right = ((1 << startBit) - 1);

            var mask = left | right;          // everything outside [startBit, endBit]
            var nCleared = number & mask;
            var mShifted = value << startBit;

            return (byte)(nCleared | mShifted);
        }

        private static int SetBits32(int number, int value, byte startBit, byte endBit)
        {
            if (startBit > endBit)
                return number;

            const int allOnes = ~0;

            var left = allOnes << (endBit + 1);
            var right = ((1 << startBit) - 1);

            var mask = left | right;
            var nCleared = number & mask;
            var mShifted = value << startBit;

            return nCleared | mShifted;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteBitsInt8(int bytePointer, byte position, byte amount, byte value)
        {
            if (amount == 0)
                return;
            var existingValue = *(byte*)bytePointer;
            // SetBits8 takes an *inclusive* end bit, so the last bit is position + amount - 1.
            *(byte*)bytePointer = SetBits8(existingValue, value, position, (byte)(position + amount - 1));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteBitsInt32(int bytePointer, byte position, int amount, int value)
        {
            if (amount == 0)
                return;
            var existingValue = *(int*)bytePointer;
            *(int*)bytePointer = SetBits32(existingValue, value, position, (byte)(position + amount - 1));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe bool ReadBit(int bytePointer, byte bitIndex)
        {
            var byteValue = *(byte*)bytePointer;
            return (byteValue & (1 << bitIndex)) != 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteBit(int bytePointer, byte bitIndex, bool value)
        {
            var existingValue = *(byte*)bytePointer;
            var valueByte = *(byte*)&value; // convert bool to byte, we might as well make it fast :P
            *(byte*)bytePointer = (byte)(existingValue ^ (-valueByte ^ existingValue) & (1 << bitIndex));
        }
        /// <summary>
        /// Reads a fixed-size ASCII buffer. The returned string never contains the null
        /// terminator; a missing terminator is tolerated.
        /// </summary>
        public static string ReadString(int pointer, uint length)
        {
            byte[] bytes = ReadByteArray(pointer, length);
            int terminator = Array.IndexOf(bytes, (byte)0);
            if (terminator < 0)
                terminator = bytes.Length;
            return Encoding.ASCII.GetString(bytes, 0, terminator);
        }

        /// <summary>
        /// Reads a null-terminated UTF-16 (wchar_t) string from game memory. Returns null
        /// when <paramref name="pointer"/> is null.
        /// </summary>
        public static string ReadUnicodeString(IntPtr pointer)
        {
            if (pointer == IntPtr.Zero)
                return null;
            return Marshal.PtrToStringUni(pointer);
        }

        /// <summary>
        /// Writes a null-terminated ASCII string.
        /// </summary>
        /// <param name="pointer">Destination buffer.</param>
        /// <param name="value">Text to write; null is treated as an empty string.</param>
        /// <param name="maxLength">
        /// Size in bytes of the destination buffer (terminator included). 0 = unbounded,
        /// the terminator is written right after the text.
        /// </param>
        public static void WriteString(int pointer, string value, uint maxLength = 0)
        {
            if (value == null)
                value = string.Empty;

            byte[] bytearr = Encoding.ASCII.GetBytes(value);
            int count = bytearr.Length;

            if (maxLength > 0 && count > maxLength - 1)
                count = (int)maxLength - 1;

            if (count > 0)
                Marshal.Copy(bytearr, 0, (IntPtr)pointer, count);

            if (maxLength == 0 || count < maxLength)
                WriteByte(pointer + count, 0);
        }

        #endregion

        #region Patching
        /// <summary>
        /// Overwrites <paramref name="size"/> bytes with NOPs (0x90).
        /// </summary>
        /// <param name="pointer">First byte to overwrite.</param>
        /// <param name="size">How many bytes to overwrite.</param>
        /// <param name="returnOldBytes">
        /// When true, the replaced bytes are read first and returned so they can be restored later.
        /// </param>
        public static byte[] MakeNop(int pointer, uint size, bool returnOldBytes)
        {
            byte[] oldBytes = returnOldBytes ? ReadByteArray(pointer, size) : null;

            for (int i = 0; i < size; i++)
            {
                WriteByte(pointer + i, 0x90);
            }
            return oldBytes;
        }

        public static IntPtr Allocate(uint size)
        {
            return Marshal.AllocHGlobal((int)size);
        }

        /// <summary>
        /// Allocates <paramref name="size"/> bytes of zero-initialized, read/write memory.
        /// VirtualAlloc is used because committed pages come zero-filled, which avoids
        /// reading garbage the first time the memory is used as a game structure.
        /// </summary>
        /// <param name="size">Number of bytes to reserve.</param>
        /// <param name="requiredAbove">
        /// When not 0, the returned address is guaranteed to be greater than this value.
        /// </param>
        public static IntPtr AllocateZeroed(uint size, int requiredAbove = 0)
        {
            foreach (int preferred in new[] { 0x10000000, 0x20000000, 0x30000000, 0x50000000, 0x60000000 })
            {
                if (requiredAbove != 0 && preferred <= requiredAbove)
                    continue;

                IntPtr allocated = VirtualAlloc((IntPtr)preferred, size, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
                if (allocated == IntPtr.Zero)
                    continue;

                if (requiredAbove == 0 || allocated.ToInt32() > requiredAbove)
                    return allocated;

                VirtualFree(allocated, 0, MEM_RELEASE);
            }

            IntPtr fallback = VirtualAlloc(IntPtr.Zero, size, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
            if (fallback == IntPtr.Zero)
                throw new OutOfMemoryException(string.Format("VirtualAlloc failed to allocate {0} bytes.", size));

            if (requiredAbove != 0 && fallback.ToInt32() <= requiredAbove)
                throw new OutOfMemoryException(
                    string.Format("Could not allocate {0} bytes above 0x{1:X8}.", size, requiredAbove));

            return fallback;
        }

        /// <summary>
        /// Fills <paramref name="size"/> bytes with zeroes. Implemented without Span/T so
        /// it never drags System.Memory/System.Runtime.CompilerServices.Unsafe into the
        /// game's assembly binding (which has no config file to redirect it).
        /// </summary>
        public static unsafe void ZeroMemory(IntPtr AtAddress, uint size)
        {
            if (size == 0)
                return;

            int length = (int)size;
            int words = length / sizeof(int);

            int* currentWord = (int*)AtAddress;
            for (int i = 0; i < words; i++)
                currentWord[i] = 0;

            byte* currentByte = (byte*)AtAddress + words * sizeof(int);
            for (int i = words * sizeof(int); i < length; i++)
                currentByte[i] = 0;
        }
        #endregion

        #region Hooking
        /// <summary>
        /// Hooks installed through this method are kept alive for the lifetime of the
        /// process. EasyHook uninstalls a hook from its finalizer as soon as nothing
        /// references it, so discarding the returned handle would make the hook vanish
        /// after a garbage collection.
        /// </summary>
        private static readonly List<HookHandle> RetainedHooks = new List<HookHandle>();

        /// <summary>
        /// Installs a detour. The handler does <b>not</b> call the original function
        /// automatically: use <see cref="HookEx(IntPtr, Delegate)"/> when the hooked code must keep running.
        /// </summary>
        public static LocalHook Hook(IntPtr Address, Delegate functionDelegate)
        {
            HookHandle handle = HookEx(Address, functionDelegate);
            lock (RetainedHooks)
            {
                RetainedHooks.Add(handle);
            }
            return handle.Hook;
        }

        /// <summary>
        /// Installs a detour and exposes the trampoline of the original function so the
        /// handler can forward the call (see <see cref="HookHandle.GetOriginal{TDelegate}"/>).
        /// </summary>
        public static HookHandle HookEx(IntPtr Address, Delegate functionDelegate)
        {
            return HookEx(Address, functionDelegate, null);
        }

        /// <summary>
        /// Same as <see cref="HookEx(IntPtr, Delegate)"/> but <paramref name="beforeActivate"/>
        /// runs after the detour and its trampoline exist and <b>before</b> the hook starts
        /// intercepting threads. Bind the original function there: the handler can then never
        /// be entered with a missing trampoline. If the callback throws, the hook is never
        /// activated and the exception propagates to the caller (the game keeps running
        /// unhooked at that address).
        /// </summary>
        public static HookHandle HookEx(IntPtr Address, Delegate functionDelegate, Action<HookHandle> beforeActivate)
        {
            // EasyHook activates a detour through a global barrier (ThreadACL). Installing one from
            // a thread that is already executing another detour (a plugin ctor running inside a
            // hook, an event handler such as Tick/Draw, etc.) makes the new hook never intercept:
            // it silently stays inert. To make HookEx safe from ANY context, the hook is built and
            // activated on a dedicated, never-hooked thread and the caller waits for it, so the
            // synchronous contract (the returned handle is already live) is kept.
            return HookInstaller.Run(delegate
            {
                var hook = LocalHook.Create(Address, functionDelegate, null);
                var handle = new HookHandle(hook);
                if (beforeActivate != null)
                    beforeActivate(handle);
                // Intercept every thread (0 is only a placeholder that never matches a real thread).
                hook.ThreadACL.SetExclusiveACL(new int[] { 0 });
                return handle;
            });
        }

        /// <summary>
        /// Keeps the EasyHook handle alive together with the trampoline used to call
        /// the original (unhooked) function.
        /// </summary>
        public sealed class HookHandle : IDisposable
        {
            private readonly LocalHook _hook;
            private readonly object _sync = new object();
            private Delegate _original;

            internal HookHandle(LocalHook hook)
            {
                _hook = hook;
            }

            public LocalHook Hook { get { return _hook; } }

            /// <summary>Address of the trampoline that executes the original function.</summary>
            public IntPtr OriginalAddress { get { return _hook.HookBypassAddress; } }

            /// <summary>
            /// Returns a delegate bound to the original function. A hook has a single
            /// signature, so the delegate is created once and cached.
            /// </summary>
            public TDelegate GetOriginal<TDelegate>() where TDelegate : Delegate
            {
                if (_original == null)
                {
                    lock (_sync)
                    {
                        if (_original == null)
                            _original = Marshal.GetDelegateForFunctionPointer<TDelegate>(_hook.HookBypassAddress);
                    }
                }
                return (TDelegate)_original;
            }

            public void Dispose()
            {
                // Unhooking is sensitive to the same EasyHook barrier: route it through the
                // dedicated thread so it is safe to call from inside a hook (e.g. ExitGame).
                HookInstaller.Run(delegate { _hook.Dispose(); });
            }
        }

        /// <summary>
        /// Runs EasyHook install/uninstall work on a dedicated thread. EasyHook's activation
        /// barrier makes a detour installed from inside another detour never take effect, so every
        /// hook is built, activated and removed here. Callers block until the work is done, keeping
        /// the synchronous behaviour of <see cref="HookEx(IntPtr, Delegate)"/> and <see cref="HookHandle.Dispose"/>.
        /// </summary>
        private static class HookInstaller
        {
            private static readonly object Sync = new object();
            private static readonly Queue<Action> Pending = new Queue<Action>();
            private static readonly SemaphoreSlim Signal = new SemaphoreSlim(0);
            private static Thread _thread;

            public static T Run<T>(Func<T> work)
            {
                if (Thread.CurrentThread == _thread)
                    return work();

                T result = default(T);
                Exception error = null;
                using (var done = new ManualResetEventSlim(false))
                {
                    lock (Sync)
                    {
                        EnsureThread();
                        Pending.Enqueue(delegate
                        {
                            try { result = work(); }
                            catch (Exception ex) { error = ex; }
                            finally { done.Set(); }
                        });
                    }
                    Signal.Release();
                    done.Wait();
                }

                if (error != null)
                    throw new InvalidOperationException("EasyHook operation failed on the installer thread.", error);
                return result;
            }

            public static void Run(Action work)
            {
                Run<object>(delegate { work(); return null; });
            }

            private static void EnsureThread()
            {
                if (_thread != null)
                    return;
                _thread = new Thread(Loop)
                {
                    IsBackground = true,
                    Name = "GTABridge.HookInstaller"
                };
                _thread.Start();
            }

            private static void Loop()
            {
                while (true)
                {
                    Signal.Wait();
                    Action work;
                    lock (Sync)
                    {
                        if (Pending.Count == 0)
                            continue;
                        work = Pending.Dequeue();
                    }
                    work();
                }
            }
        }
        #endregion
    }
}