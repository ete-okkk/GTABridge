using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// <c>CMessages</c> (Vice City 1.0 EN): mensajes pequeños y grandes en pantalla.
    ///
    /// <para>
    /// <b>Regla dura 10:</b> estas funciones <b>no copian</b> el texto. Guardan el puntero
    /// que reciben en sus propias estructuras (los mensajes grandes en
    /// <c>0x861010 + style*0xB0</c> y los pequeños en <c>0x9458D0 + slot*0x2C</c>) y lo leen
    /// al renderizar, varios frames después. Pasar un <see cref="string"/> de .NET deja un
    /// puntero colgante (el marshaler libera su buffer temporal al volver) y cuelga el juego.
    /// </para>
    ///
    /// <para>
    /// Por eso los métodos públicos copian el texto a un <b>buffer nativo persistente</b>
    /// (un anillo de <see cref="MessageBufferSlots"/> buffers que nunca se liberan; 4 KB cada
    /// uno). El juego guarda hasta 8 mensajes pequeños y unos pocos grandes a la vez, así que
    /// el anillo evita reutilizar un buffer que todavía se esté mostrando. Si necesitas más
    /// control, usa <see cref="PinMessage"/> y guarda el <see cref="IntPtr"/>.
    /// </para>
    /// </summary>
    public static class CMessages
    {
        // ----------------------------------------------------------------
        //  Buffers nativos persistentes (regla dura 10)
        // ----------------------------------------------------------------

        /// <summary>Número de buffers en el anillo; más que los mensajes simultáneos del juego.</summary>
        private const int MessageBufferSlots = 32;

        /// <summary>Capacidad en <c>wchar_t</c> de cada buffer (el juego trunca a 255).</summary>
        private const int MessageBufferChars = 2048;

        /// <summary>
        /// Longitud máxima (en caracteres) que conserva <see cref="PinMessage"/>; el resto se
        /// trunca. El juego, además, sólo muestra los primeros 255 caracteres.
        /// </summary>
        public const int MaxMessageLength = MessageBufferChars - 1;

        private static readonly IntPtr[] MessageBuffers = new IntPtr[MessageBufferSlots];
        private static readonly object MessageLock = new object();
        private static int _nextMessageBuffer;

        // Buffers más grandes y aparte para las utilidades que ESCRIBEN en el buffer
        // (InsertStringInString, InsertNumberInString, InsertPlayerControlKeysInString,
        // WideStringCopy): la inserción puede alargar el texto, así que necesitan margen.
        private const int WideBufferSlots = 4;
        private const int WideBufferChars = 8192;

        private static readonly IntPtr[] WideBuffers = new IntPtr[WideBufferSlots];
        private static int _nextWideBuffer;

        /// <summary>
        /// Copia <paramref name="text"/> a un buffer nativo persistente (UTF-16,
        /// null-terminated, truncado a <see cref="MaxMessageLength"/>) y devuelve su
        /// puntero. El buffer no se libera: el anillo entero son ~192 KB y así el juego
        /// nunca lee un puntero colgante.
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
        /// Escribe <paramref name="text"/> como UTF-16 null-terminated en
        /// <paramref name="buffer"/>. Limpia el buffer antes: un slot reciclado no puede
        /// dejar texto viejo detrás del terminador (las utilidades nativas leen el buffer y
        /// algunas escriben sin terminarlo). Trunca a <c>capacity - 1</c> caracteres.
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

        /// <summary>Clampa un recuento de <c>short</c> a <c>[0, max]</c> (un negativo se vuelve 0).</summary>
        private static uint Clamp(short value, int max)
        {
            if (value <= 0)
                return 0;
            return value > max ? (uint)max : (uint)value;
        }

        // ----------------------------------------------------------------
        //  Mensajes grandes
        // ----------------------------------------------------------------

        // (No se exponen delegados que reciban string: el marshaler libera su buffer al
        // volver y el juego lee el puntero después → AV. Todos los métodos de abajo usan
        // IntPtr a un buffer persistente.)

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrStringTimeFlagFn(IntPtr text, uint time, ushort flag);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrStringTimeFlag6Fn(
            IntPtr text, uint time, ushort flag,
            int n1, int n2, int n3, int n4, int n5, int n6);

        /// <summary>
        /// <c>CMessages::AddBigMessage</c> (0x584050). El texto se copia a un buffer persistente,
        /// así que este método es seguro (la versión que recibe un <see cref="string"/> y lo
        /// pasa directamente NO lo es; ver la nota de la clase).
        /// </summary>
        public static void AddBigMessage(string Message, int Time, short Style)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStringTimeFlagFn>(0x584050)(text, (uint)Time, (ushort)Style);
        }

        /// <summary><c>CMessages::AddBigMessageQ</c> (0x583F40), con buffer persistente.</summary>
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
        //  Mensajes pequeños
        // ----------------------------------------------------------------

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrStringTimeSmallFlagFn(IntPtr text, uint time, ushort flag);

        /// <summary><c>CMessages::AddMessage</c> (0x584410), con buffer persistente.</summary>
        public static void AddMessage(string Message, int Time, short Flag)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStringTimeSmallFlagFn>(0x584410)(text, (uint)Time, (ushort)Flag);
        }

        /// <summary><c>CMessages::AddMessageJumpQ</c> (0x584300), con buffer persistente.</summary>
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
        //  Limpieza / ciclo de vida
        // ----------------------------------------------------------------

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrStrFn(IntPtr text);

        /// <summary><c>CMessages::ClearThisBigPrint</c> (0x582CF0). Compara por contenido.</summary>
        public static void ClearThisBigPrint(string Message)
        {
            IntPtr text = PinMessage(Message);
            Memory.CallFunction<_PtrStrFn>(0x582CF0)(text);
        }

        /// <summary><c>CMessages::ClearThisPrint</c> (0x582FA0). Compara por contenido.</summary>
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
        //  Utilidades de cadenas
        // ----------------------------------------------------------------

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _InsertNumberFn(
            IntPtr text, int n1, int n2, int n3, int n4, int n5, int n6, IntPtr dest);

        /// <summary>
        /// <c>CMessages::InsertNumberInString</c> (0x583C80): sustituye los marcadores de
        /// <paramref name="Text"/> por números y devuelve el resultado. El destino es un buffer
        /// ancho del SDK (la inserción alarga el texto), así que no deja punteros colgantes.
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
        /// <c>CMessages::InsertPlayerControlKeysInString</c> (0x5836B0): el juego escribe en
        /// el buffer (sustituye los marcadores de teclas), por eso se copia a un buffer del
        /// anillo y se devuelve el texto resultante.
        /// </summary>
        public static string InsertPlayerControlKeysInString(string Text)
        {
            IntPtr buffer = Pin(Text, WideBuffers, ref _nextWideBuffer, WideBufferChars);
            Memory.CallFunction<_PtrStrWriteFn>(0x5836B0)(buffer);
            return Memory.ReadUnicodeString(buffer);
        }

        /// <summary>Alias con el nombre original (typo incluido) del SDK.</summary>
        public static string InsertPlayerControlerKeysInString(string String)
        {
            return InsertPlayerControlKeysInString(String);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _InsertStringFn(IntPtr text, IntPtr str);

        /// <summary>
        /// <c>CMessages::InsertStringInString</c> (0x583AF0): inserta <paramref name="Str"/> en
        /// <paramref name="Text"/> y devuelve el resultado. El primer argumento nativo es un
        /// buffer escribible; la versión vieja le pasaba un <see cref="string"/> de .NET.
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
        /// <c>CMessages::WideStringCompare</c> (0x5848D0). El wrapper viejo apuntaba a
        /// 0x583AF0 (<c>InsertStringInString</c>) y no devolvía nada.
        ///
        /// <para>
        /// A diferencia de <see cref="WideStringCopy"/>, aquí <paramref name="lengthToCompare"/>
        /// es el <b>número de caracteres a comparar</b> (el bucle compara con
        /// <c>i &lt; lengthToCompare</c>), no el tamaño de un buffer. Compara las longitudes
        /// completas y luego hasta <paramref name="lengthToCompare"/> caracteres.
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
        /// <c>CMessages::WideStringCopy</c> (0x584940): copia <paramref name="Source"/> a un
        /// buffer temporal y devuelve el resultado.
        ///
        /// <para>
        /// <b><paramref name="lengthToCopy"/> es el TAMAÑO del buffer destino</b>, no el número
        /// de caracteres a copiar: el original reserva un hueco para el terminador, así que
        /// copia como mucho <c>lengthToCopy - 1</c> caracteres y escribe el NUL en
        /// <c>[lengthToCopy - 1]</c> (verificado en el desensamblado: <c>dec ebp</c> sobre el
        /// argumento y el bucle sale con <c>i &gt;= lengthToCopy - 1</c>; los call-sites del
        /// juego pasan el tamaño del buffer, p.ej. <c>push 100h</c> para 256 <c>wchar_t</c>).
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
