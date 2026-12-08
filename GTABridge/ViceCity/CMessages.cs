using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// <c>CMessages</c> (Vice City 1.0 EN): small and big on-screen messages.
    ///
    /// <para>
    /// <b>Hard rule 10:</b> these functions <b>do not copy</b> the text. They store the pointer
    /// they receive in their own structures (big messages at
    /// <c>0x861010 + style*0xB0</c> and small ones at <c>0x9458D0 + slot*0x2C</c>) and read it
    /// when rendering, several frames later. Passing a .NET <see cref="string"/> leaves a
    /// dangling pointer (the marshaler frees its temporary buffer on return) and hangs the game.
    /// </para>
    ///
    /// <para>
    /// That is why the public methods copy the text to a <b>persistent native buffer</b>
    /// (a ring of <see cref="MessageBufferSlots"/> buffers that are never freed; 4 KB each).
    /// The game holds up to 8 small messages and a few big ones at once, so
    /// the ring avoids reusing a buffer that is still being shown. If you need more
    /// control, use <see cref="PinMessage"/> and keep the <see cref="IntPtr"/>.
    /// </para>
    /// </summary>
    public static class CMessages
    {
        // ----------------------------------------------------------------
        //  Persistent native buffers (hard rule 10)
        // ----------------------------------------------------------------

        /// <summary>Number of buffers in the ring; more than the game's simultaneous messages.</summary>
        private const int MessageBufferSlots = 32;

        /// <summary>Capacity in <c>wchar_t</c> of each buffer (the game truncates to 255).</summary>
        private const int MessageBufferChars = 2048;

        /// <summary>
        /// Maximum length (in characters) kept by <see cref="PinMessage"/>; the rest is
        /// truncated. The game also only shows the first 255 characters.
        /// </summary>
        public const int MaxMessageLength = MessageBufferChars - 1;

        private static readonly IntPtr[] MessageBuffers = new IntPtr[MessageBufferSlots];
        private static readonly object MessageLock = new object();
        private static int _nextMessageBuffer;

        // Bigger, separate buffers for the utilities that WRITE to the buffer
        // (InsertStringInString, InsertNumberInString, InsertPlayerControlKeysInString,
        // WideStringCopy): insertion can lengthen the text, so they need headroom.
        private const int WideBufferSlots = 4;
        private const int WideBufferChars = 8192;

        private static readonly IntPtr[] WideBuffers = new IntPtr[WideBufferSlots];
        private static int _nextWideBuffer;

        /// <summary>
        /// Copies <paramref name="text"/> to a persistent native buffer (UTF-16,
        /// null-terminated, truncated to <see cref="MaxMessageLength"/>) and returns its
        /// pointer. The buffer is not freed: the whole ring is ~192 KB and that way the game
        /// never reads a dangling pointer.
        /// </summary>
        public static IntPtr PinMessage(string text)
        {
            return Pin(text, MessageBuffers, ref _nextMessageBuffer, MessageBufferChars);
        }

        private static IntPtr Pin(string text, IntPtr[] ring, ref int cursor, int capacity)
        {
            lock (MessageLock)
            {
                int slot = cursor;
                cursor = (cursor + 1) % ring.Length;

                IntPtr buffer = ring[slot];
                if (buffer == IntPtr.Zero)
                {
                    buffer = Memory.AllocateZeroed((uint)(capacity * sizeof(char)));
                    ring[slot] = buffer;
                }

                WriteString(buffer, capacity, text);
                return buffer;
            }
        }

        /// <summary>
        /// Writes <paramref name="text"/> as UTF-16 null-terminated into
        /// <paramref name="buffer"/>. It clears the buffer first: a recycled slot cannot
        /// leave old text behind the terminator (the native utilities read the buffer and
        /// some write without terminating it). Truncates to <c>capacity - 1</c> characters.
        /// </summary>
        private static void WriteString(IntPtr buffer, int capacity, string text)
        {
            int length = text == null ? 0 : text.Length;
            if (length > capacity - 1)
                length = capacity - 1;

            // Zeroing also writes the terminating NUL (the whole buffer is zeroed).
            Memory.ZeroMemory(buffer, (uint)(capacity * sizeof(char)));

            for (int i = 0; i < length; i++)
                Marshal.WriteInt16(buffer, i * sizeof(char), (short)text[i]);
        }

        /// <summary>Clamps a <c>short</c> count to <c>[0, max]</c> (a negative becomes 0).</summary>
        private static uint Clamp(short value, int max)
        {
            if (value <= 0)
                return 0;
            return value > max ? (uint)max : (uint)value;
        }

        // ----------------------------------------------------------------
        //  Big messages
        // ----------------------------------------------------------------

        // (No delegates that receive string are exposed: the marshaler frees its buffer on
        // return and the game reads the pointer afterwards → AV. All methods below use
        // IntPtr to a persistent buffer.)

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrStringTimeFlagFn(IntPtr text, uint time, ushort flag);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrStringTimeFlag6Fn(
            IntPtr text, uint time, ushort flag,
            int n1, int n2, int n3, int n4, int n5, int n6);

        /// <summary>
        /// <c>CMessages::AddBigMessage</c> (0x584050). The text is copied to a persistent buffer,
        /// so this method is safe (the version that receives a <see cref="string"/> and passes it
        /// directly is NOT; see the class note).
        /// </summary>
        public static void AddBigMessage(string Message, int Time, short Style)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStringTimeFlagFn>(0x584050)(text, (uint)Time, (ushort)Style);
        }

        /// <summary><c>CMessages::AddBigMessageQ</c> (0x583F40), with a persistent buffer.</summary>
        public static void AddBigMessageQ(string Message, int Time, short Style)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStringTimeFlagFn>(0x583F40)(text, (uint)Time, (ushort)Style);
        }

        /// <summary><c>CMessages::AddBigMessageWithNumber</c> (0x583350).</summary>
        public static void AddBigMessageWithNumber(string Message, int Time, short Style,
            int number1, int number2, int number3, int number4, int number5, int number6)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStringTimeFlag6Fn>(0x583350)(
                text, (uint)Time, (ushort)Style,
                number1, number2, number3, number4, number5, number6);
        }

        // ----------------------------------------------------------------
        //  Small messages
        // ----------------------------------------------------------------

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrStringTimeSmallFlagFn(IntPtr text, uint time, ushort flag);

        /// <summary><c>CMessages::AddMessage</c> (0x584410), with a persistent buffer.</summary>
        public static void AddMessage(string Message, int Time, short Flag)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStringTimeSmallFlagFn>(0x584410)(text, (uint)Time, (ushort)Flag);
        }

        /// <summary><c>CMessages::AddMessageJumpQ</c> (0x584300), with a persistent buffer.</summary>
        public static void AddMessageJumpQ(string Message, int Time, short Flag)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStringTimeSmallFlagFn>(0x584300)(text, (uint)Time, (ushort)Flag);
        }

        /// <summary><c>CMessages::AddMessageWithNumber</c> (0x583560).</summary>
        public static void AddMessageWithNumber(string Message, int Time, short Flag,
            int number1, int number2, int number3, int number4, int number5, int number6)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStringTimeFlag6Fn>(0x583560)(
                text, (uint)Time, (ushort)Flag,
                number1, number2, number3, number4, number5, number6);
        }

        /// <summary><c>CMessages::AddMessageJumpQWithNumber</c> (0x583440).</summary>
        public static void AddMessageJumpQWithNumber(string Message, int Time, short Flag,
            int number1, int number2, int number3, int number4, int number5, int number6)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStringTimeFlag6Fn>(0x583440)(
                text, (uint)Time, (ushort)Flag,
                number1, number2, number3, number4, number5, number6);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _TwoStringsTimeFlagFn(IntPtr text, uint time, ushort flag, IntPtr text2);

        /// <summary><c>CMessages::AddMessageJumpQWithString</c> (0x583220).</summary>
        public static void AddMessageJumpQWithString(string Message1, int Time, short Flag, string Message2)
        {
            IntPtr text1 = PinMessage(Message1);
            IntPtr text2 = PinMessage(Message2);
            Memory.CallFunction<_TwoStringsTimeFlagFn>(0x583220)(text1, (uint)Time, (ushort)Flag, text2);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PreviousBriefFn(
            IntPtr text, int n1, int n2, int n3, int n4, int n5, int n6, IntPtr str);

        /// <summary><c>CMessages::AddToPreviousBriefArray</c> (0x583DE0).</summary>
        public static void AddToPreviousBriefArray(string Message,
            int n1, int n2, int n3, int n4, int n5, int n6, string Str)
        {
            IntPtr text = PinMessage(Message);
            IntPtr str = PinMessage(Str);
            Memory.CallFunction<_PreviousBriefFn>(0x583DE0)(text, n1, n2, n3, n4, n5, n6, str);
        }

        // ----------------------------------------------------------------
        //  Cleanup / lifecycle
        // ----------------------------------------------------------------

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrStrFn(IntPtr text);

        /// <summary><c>CMessages::ClearThisBigPrint</c> (0x582CF0). Compares by content.</summary>
        public static void ClearThisBigPrint(string Message)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStrFn>(0x582CF0)(text);
        }

        /// <summary><c>CMessages::ClearThisPrint</c> (0x582FA0). Compares by content.</summary>
        public static void ClearThisPrint(string Message)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStrFn>(0x582FA0)(text);
        }

        public static void ClearAllMessagesDisplayedByGame()
        {
            Memory.CallFunction<Memory.VoidDelegate>(0x582C70)();
        }

        public static void ClearMessages()
        {
            Memory.CallFunction<Memory.VoidDelegate>(0x5841E0)();
        }

        public static void ClearSmallMessagesOnly()
        {
            Memory.CallFunction<Memory.VoidDelegate>(0x584130)();
        }

        public static void Display()
        {
            Memory.CallFunction<Memory.VoidDelegate>(0x584550)();
        }

        public static void Init()
        {
            Memory.CallFunction<Memory.VoidDelegate>(0x5849C0)();
        }

        public static void Process()
        {
            Memory.CallFunction<Memory.VoidDelegate>(0x584650)();
        }

        // ----------------------------------------------------------------
        //  String utilities
        // ----------------------------------------------------------------

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _InsertNumberFn(
            IntPtr text, int n1, int n2, int n3, int n4, int n5, int n6, IntPtr dest);

        /// <summary>
        /// <c>CMessages::InsertNumberInString</c> (0x583C80): replaces the markers of
        /// <paramref name="Text"/> with numbers and returns the result. The destination is a wide
        /// SDK buffer (insertion lengthens the text), so it leaves no dangling pointers.
        /// </summary>
        public static string InsertNumberInString(string Text,
            int number1, int number2, int number3, int number4, int number5, int number6)
        {
            IntPtr source = PinMessage(Text);
            IntPtr dest = Pin(null, WideBuffers, ref _nextWideBuffer, WideBufferChars);
            Memory.CallFunction<_InsertNumberFn>(0x583C80)(
                source, number1, number2, number3, number4, number5, number6, dest);
            return Memory.ReadUnicodeString(dest);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrStrWriteFn(IntPtr text);

        /// <summary>
        /// <c>CMessages::InsertPlayerControlKeysInString</c> (0x5836B0): the game writes to
        /// the buffer (it replaces the key markers), so it is copied to a ring buffer
        /// and the resulting text is returned.
        /// </summary>
        public static string InsertPlayerControlKeysInString(string Text)
        {
            IntPtr buffer = Pin(Text, WideBuffers, ref _nextWideBuffer, WideBufferChars);
            Memory.CallFunction<_PtrStrWriteFn>(0x5836B0)(buffer);
            return Memory.ReadUnicodeString(buffer);
        }

        /// <summary>Alias with the SDK's original name (typo included).</summary>
        public static string InsertPlayerControlerKeysInString(string String)
        {
            return InsertPlayerControlKeysInString(String);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _InsertStringFn(IntPtr text, IntPtr str);

        /// <summary>
        /// <c>CMessages::InsertStringInString</c> (0x583AF0): inserts <paramref name="Str"/> into
        /// <paramref name="Text"/> and returns the result. The first native argument is a
        /// writable buffer; the old version passed it a .NET <see cref="string"/>.
        /// </summary>
        public static string InsertStringInString(string Text, string Str)
        {
            IntPtr text = Pin(Text, WideBuffers, ref _nextWideBuffer, WideBufferChars);
            IntPtr str = PinMessage(Str);
            Memory.CallFunction<_InsertStringFn>(0x583AF0)(text, str);
            return Memory.ReadUnicodeString(text);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _WideStringCompareFn(IntPtr str1, IntPtr str2, ushort lengthToCompare);

        /// <summary>
        /// <c>CMessages::WideStringCompare</c> (0x5848D0). The old wrapper pointed to
        /// 0x583AF0 (<c>InsertStringInString</c>) and returned nothing.
        ///
        /// <para>
        /// Unlike <see cref="WideStringCopy"/>, here <paramref name="lengthToCompare"/>
        /// is the <b>number of characters to compare</b> (the loop compares with
        /// <c>i &lt; lengthToCompare</c>), not the size of a buffer. It compares the full
        /// lengths and then up to <paramref name="lengthToCompare"/> characters.
        /// </para>
        /// </summary>
        public static bool WideStringCompare(string String1, string String2, short lengthToCompare)
        {
            IntPtr text1 = PinMessage(String1);
            IntPtr text2 = PinMessage(String2);
            uint length = Clamp(lengthToCompare, MaxMessageLength);
            return Memory.CallFunction<_WideStringCompareFn>(0x5848D0)(
                text1, text2, (ushort)length);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _WideStringCopyFn(IntPtr dest, IntPtr src, ushort lengthToCopy);

        /// <summary>
        /// <c>CMessages::WideStringCopy</c> (0x584940): copies <paramref name="Source"/> to a
        /// temporary buffer and returns the result.
        ///
        /// <para>
        /// <b><paramref name="lengthToCopy"/> is the SIZE of the destination buffer</b>, not the number
        /// of characters to copy: the original reserves room for the terminator, so it
        /// copies at most <c>lengthToCopy - 1</c> characters and writes the NUL at
        /// <c>[lengthToCopy - 1]</c> (verified in the disassembly: <c>dec ebp</c> on the
        /// argument and the loop exits with <c>i &gt;= lengthToCopy - 1</c>; the game's
        /// call-sites pass the buffer size, e.g. <c>push 100h</c> for 256 <c>wchar_t</c>).
        /// </para>
        /// </summary>
        public static string WideStringCopy(string Source, short lengthToCopy)
        {
            IntPtr source = PinMessage(Source);
            IntPtr dest = Pin(null, WideBuffers, ref _nextWideBuffer, WideBufferChars);
            uint length = Clamp(lengthToCopy, WideBufferChars);
            Memory.CallFunction<_WideStringCopyFn>(0x584940)(
                dest, source, (ushort)length);
            return Memory.ReadUnicodeString(dest);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate ushort _GetWideStringLengthFn(IntPtr text);

        /// <summary><c>CMessages::GetWideStringLength</c> (0x5849A0).</summary>
        public static short GetWideStringLength(string String)
        {
            IntPtr text = PinMessage(String);
            return (short)Memory.CallFunction<_GetWideStringLengthFn>(0x5849A0)(text);
        }
    }
}
