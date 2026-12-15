using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// <c>CHud</c> (Vice City 1.0 EN): messages, help box, zone/vehicle names and the HUD
    /// state. Addresses and field offsets come from plugin-sdk <c>CHud.cpp</c> (10EN column,
    /// commit 15f15b6).
    ///
    /// <para>
    /// <b>Hard rule 10:</b> <c>CHud::SetZoneName</c> and <c>CHud::SetVehicleName</c> only store
    /// the pointer they receive (verified in the binary: <c>mov [0x97537C], eax</c> and
    /// <c>mov [0xA0FC98], eax</c>), so they must not receive a marshaler temporary. Every
    /// text entry point here copies the string into a persistent native UTF-16 buffer and
    /// passes that pointer.
    /// </para>
    /// </summary>
    public static class CHud
    {
        private const int DrawAddr = 0x557320;
        private const int DrawAfterFadeAddr = 0x5566E0;
        private const int DrawFadeStateAddr = 0x55BD20;
        private const int GetRidOfAllHudMessagesAddr = 0x55C200;
        private const int InitialiseAddr = 0x55C8A0;
        private const int IsHelpMessageBeingDisplayedAddr = 0x55BFB0;
        private const int ReInitialiseAddr = 0x55C440;
        private const int ResetWastedTextAddr = 0x556570;
        private const int SetBigMessageAddr = 0x5565B0;
        private const int SetHelpMessageAddr = 0x55BFC0;
        private const int SetMessageAddr = 0x5566A0;
        private const int SetPagerMessageAddr = 0x5565A0;
        private const int SetVehicleNameAddr = 0x55BFA0;
        private const int SetZoneNameAddr = 0x55C1F0;
        private const int ShutdownAddr = 0x55C7F0;

        // --- Static state offsets (10EN) ---
        private const int HelpMessageToPrintOffset = 0x78C5F8;
        private const int BigMessageOffset = 0x78CF00;
        private const int HelpMessageTextOffset = 0x939028;
        private const int MessageTextOffset = 0x814F28;
        private const int WantedStateOffset = 0x94DB40;
        private const int HelpMessageStateOffset = 0x94DBCC;
        private const int WantedTimerOffset = 0x94DD30;
        private const int HelpMessageTimerOffset = 0x94DD80;
        private const int HelpMessageDisplayTimeOffset = 0x975378;
        private const int ZoneNamePointerOffset = 0x97537C;
        private const int VehicleNameTimerOffset = 0x978E4C;
        private const int ZoneNameTimerOffset = 0x978590;
        private const int EnergyLostStateOffset = 0x9786D0;
        private const int WeaponTimerOffset = 0x97879C;
        private const int WeaponStateOffset = 0x978808;
        private const int ZoneStateOffset = 0x978D10;
        private const int ClockStateOffset = 0x9B6DEC;
        private const int HelpMessageFadeTimerOffset = 0x9B6DF0;
        private const int VehicleStateOffset = 0xA0CFD4;
        private const int VehicleFadeTimerOffset = 0xA0D9A0;
        private const int WantedFadeTimerOffset = 0xA0D9B0;
        private const int VehicleNamePointerOffset = 0xA0FC98;
        private const int ZoneFadeTimerOffset = 0xA10294;
        private const int SpriteBrightnessOffset = 0xA10980;
        private const int ItemToFlashOffset = 0xA10A44;
        private const int HelpMessageQuickOffset = 0xA10AB4;
        private const int ScriptDontDisplayRadarOffset = 0xA10AB6;
        private const int WantsToDraw3dMarkersOffset = 0xA10AFC;
        private const int HelpMessageDisplayForeverOffset = 0xA10B17;
        private const int WantsToDrawHudOffset = 0xA10B45;

        // --- Persistent UTF-16 buffers (hard rule 10) ---
        private static readonly object TextLock = new object();
        private static IntPtr _helpMessageBuffer;
        private static IntPtr _bigMessageBuffer;
        private static IntPtr _messageBuffer;
        private static IntPtr _pagerMessageBuffer;
        private static IntPtr _vehicleNameBuffer;
        private static IntPtr _zoneNameBuffer;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclVoid();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _CdeclBool();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclIntIntVoid(DRAW_FADE_STATE state, int value);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclTextFn(IntPtr text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclTextStyleFn(IntPtr text, ushort style);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclHelpFn(IntPtr text,
            [MarshalAs(UnmanagedType.U1)] bool quickMessage,
            [MarshalAs(UnmanagedType.U1)] bool permanent);

        private static _CdeclVoid _DrawStorage;
        private static _CdeclVoid _Draw =>
            _DrawStorage ?? (_DrawStorage = Memory.CallFunction<_CdeclVoid>(DrawAddr));
        private static _CdeclVoid _DrawAfterFadeStorage;
        private static _CdeclVoid _DrawAfterFade =>
            _DrawAfterFadeStorage ?? (_DrawAfterFadeStorage = Memory.CallFunction<_CdeclVoid>(DrawAfterFadeAddr));
        private static _CdeclIntIntVoid _DrawFadeStateStorage;
        private static _CdeclIntIntVoid _DrawFadeState =>
            _DrawFadeStateStorage ?? (_DrawFadeStateStorage = Memory.CallFunction<_CdeclIntIntVoid>(DrawFadeStateAddr));
        private static _CdeclVoid _GetRidOfAllHudMessagesStorage;
        private static _CdeclVoid _GetRidOfAllHudMessages =>
            _GetRidOfAllHudMessagesStorage ?? (_GetRidOfAllHudMessagesStorage = Memory.CallFunction<_CdeclVoid>(GetRidOfAllHudMessagesAddr));
        private static _CdeclVoid _InitialiseStorage;
        private static _CdeclVoid _Initialise =>
            _InitialiseStorage ?? (_InitialiseStorage = Memory.CallFunction<_CdeclVoid>(InitialiseAddr));
        private static _CdeclBool _IsHelpMessageBeingDisplayedStorage;
        private static _CdeclBool _IsHelpMessageBeingDisplayed =>
            _IsHelpMessageBeingDisplayedStorage ?? (_IsHelpMessageBeingDisplayedStorage = Memory.CallFunction<_CdeclBool>(IsHelpMessageBeingDisplayedAddr));
        private static _CdeclVoid _ReInitialiseStorage;
        private static _CdeclVoid _ReInitialise =>
            _ReInitialiseStorage ?? (_ReInitialiseStorage = Memory.CallFunction<_CdeclVoid>(ReInitialiseAddr));
        private static _CdeclVoid _ResetWastedTextStorage;
        private static _CdeclVoid _ResetWastedText =>
            _ResetWastedTextStorage ?? (_ResetWastedTextStorage = Memory.CallFunction<_CdeclVoid>(ResetWastedTextAddr));
        private static _CdeclTextStyleFn _SetBigMessageStorage;
        private static _CdeclTextStyleFn _SetBigMessage =>
            _SetBigMessageStorage ?? (_SetBigMessageStorage = Memory.CallFunction<_CdeclTextStyleFn>(SetBigMessageAddr));
        private static _CdeclHelpFn _SetHelpMessageStorage;
        private static _CdeclHelpFn _SetHelpMessage =>
            _SetHelpMessageStorage ?? (_SetHelpMessageStorage = Memory.CallFunction<_CdeclHelpFn>(SetHelpMessageAddr));
        private static _CdeclTextFn _SetMessageStorage;
        private static _CdeclTextFn _SetMessage =>
            _SetMessageStorage ?? (_SetMessageStorage = Memory.CallFunction<_CdeclTextFn>(SetMessageAddr));
        private static _CdeclTextFn _SetPagerMessageStorage;
        private static _CdeclTextFn _SetPagerMessage =>
            _SetPagerMessageStorage ?? (_SetPagerMessageStorage = Memory.CallFunction<_CdeclTextFn>(SetPagerMessageAddr));
        private static _CdeclTextFn _SetVehicleNameStorage;
        private static _CdeclTextFn _SetVehicleName =>
            _SetVehicleNameStorage ?? (_SetVehicleNameStorage = Memory.CallFunction<_CdeclTextFn>(SetVehicleNameAddr));
        private static _CdeclTextFn _SetZoneNameStorage;
        private static _CdeclTextFn _SetZoneName =>
            _SetZoneNameStorage ?? (_SetZoneNameStorage = Memory.CallFunction<_CdeclTextFn>(SetZoneNameAddr));
        private static _CdeclVoid _ShutdownStorage;
        private static _CdeclVoid _Shutdown =>
            _ShutdownStorage ?? (_ShutdownStorage = Memory.CallFunction<_CdeclVoid>(ShutdownAddr));

        private static IntPtr PinText(ref IntPtr buffer, int capacity, string text)
        {
            if (buffer == IntPtr.Zero)
                buffer = Memory.AllocateZeroed((uint)(capacity * sizeof(char)));

            int length = text == null ? 0 : text.Length;
            if (length > capacity - 1)
                length = capacity - 1;
            // Do not leave half a surrogate pair at the end.
            if (length > 0 && length < text.Length && char.IsHighSurrogate(text[length - 1]))
                length--;

            Memory.ZeroMemory(buffer, (uint)(capacity * sizeof(char)));
            for (int i = 0; i < length; i++)
                Marshal.WriteInt16(buffer, i * sizeof(char), (short)text[i]);
            return buffer;
        }

        /// <summary><c>CHud::Draw</c> (0x557320).</summary>
        public static void Draw() => _Draw();

        /// <summary><c>CHud::DrawAfterFade</c> (0x5566E0).</summary>
        public static void DrawAfterFade() => _DrawAfterFade();

        /// <summary><c>CHud::DrawFadeState</c> (0x55BD20).</summary>
        public static void DrawFadeState(DRAW_FADE_STATE fadeState, int value)
        {
            if ((int)fadeState < 0 || (int)fadeState > 3)
                return;
            _DrawFadeState(fadeState, value);
        }

        /// <summary><c>CHud::GetRidOfAllHudMessages</c> (0x55C200).</summary>
        public static void GetRidOfAllHudMessages() => _GetRidOfAllHudMessages();

        /// <summary><c>CHud::Initialise</c> (0x55C8A0).</summary>
        public static void Initialise() => _Initialise();

        /// <summary><c>CHud::ReInitialise</c> (0x55C440).</summary>
        public static void ReInitialise() => _ReInitialise();

        /// <summary><c>CHud::ResetWastedText</c> (0x556570).</summary>
        public static void ResetWastedText() => _ResetWastedText();

        /// <summary><c>CHud::IsHelpMessageBeingDisplayed</c> (0x55BFB0).</summary>
        public static bool IsHelpMessageBeingDisplayed() => _IsHelpMessageBeingDisplayed();

        /// <summary>
        /// Shows a help message (<c>CHud::SetHelpMessage</c>, 0x55BFC0). The text is copied into
        /// a persistent UTF-16 buffer before the call; the bool arguments are marshaled as U1.
        /// </summary>
        public static void SetHelpMessage(string message, bool quickMessage = false, bool permanentMessage = false)
        {
            lock (TextLock)
            {
                IntPtr text = PinText(ref _helpMessageBuffer, 256, message);
                _SetHelpMessage(text, quickMessage, permanentMessage);
            }
        }

        /// <summary><c>CHud::SetMessage</c> (0x5566A0). The native copies up to 255 chars.</summary>
        public static void SetMessage(string message)
        {
            lock (TextLock)
            {
                IntPtr text = PinText(ref _messageBuffer, 256, message);
                _SetMessage(text);
            }
        }

        /// <summary><c>CHud::SetBigMessage</c> (0x5565B0). Style is 0..5; text up to 127 chars.</summary>
        public static void SetBigMessage(string message, ushort style)
        {
            if (style >= 6)
                return;
            lock (TextLock)
            {
                IntPtr text = PinText(ref _bigMessageBuffer, 128, message);
                _SetBigMessage(text, style);
            }
        }

        /// <summary><c>CHud::SetPagerMessage</c> (0x5565A0; dummy in VC).</summary>
        public static void SetPagerMessage(string message)
        {
            lock (TextLock)
            {
                IntPtr text = PinText(ref _pagerMessageBuffer, 256, message);
                _SetPagerMessage(text);
            }
        }

        /// <summary>
        /// <c>CHud::SetVehicleName</c> (0x55BFA0). The native only stores the pointer, so the
        /// text lives in a persistent native buffer owned by this wrapper.
        /// </summary>
        public static void SetVehicleName(string name)
        {
            lock (TextLock)
            {
                IntPtr text = PinText(ref _vehicleNameBuffer, 256, name);
                _SetVehicleName(text);
            }
        }

        /// <summary>
        /// <c>CHud::SetZoneName</c> (0x55C1F0). The native only stores the pointer, so the text
        /// lives in a persistent native buffer owned by this wrapper.
        /// </summary>
        public static void SetZoneName(string name)
        {
            lock (TextLock)
            {
                IntPtr text = PinText(ref _zoneNameBuffer, 256, name);
                _SetZoneName(text);
            }
        }

        /// <summary><c>CHud::Shutdown</c> (0x55C7F0).</summary>
        public static void Shutdown() => _Shutdown();

        // --- HUD state (direct reads/writes, typed) ---

        public static uint WantedState
        {
            get => Memory.ReadUInt32(WantedStateOffset);
            set => Memory.WriteUInt32(WantedStateOffset, value);
        }

        public static uint HelpMessageState
        {
            get => Memory.ReadUInt32(HelpMessageStateOffset);
            set => Memory.WriteUInt32(HelpMessageStateOffset, value);
        }

        public static int WantedTimer
        {
            get => Memory.ReadInt32(WantedTimerOffset);
            set => Memory.WriteInt32(WantedTimerOffset, value);
        }

        public static int HelpMessageTimer
        {
            get => Memory.ReadInt32(HelpMessageTimerOffset);
            set => Memory.WriteInt32(HelpMessageTimerOffset, value);
        }

        public static float HelpMessageDisplayTime
        {
            get => Memory.ReadFloat(HelpMessageDisplayTimeOffset);
            set => Memory.WriteFloat(HelpMessageDisplayTimeOffset, value);
        }

        public static int HelpMessageFadeTimer
        {
            get => Memory.ReadInt32(HelpMessageFadeTimerOffset);
            set => Memory.WriteInt32(HelpMessageFadeTimerOffset, value);
        }

        public static bool HelpMessageQuick
        {
            get => Memory.Read1bBool(HelpMessageQuickOffset);
            set => Memory.Write1bBool(HelpMessageQuickOffset, value);
        }

        public static bool HelpMessageDisplayForever
        {
            get => Memory.Read1bBool(HelpMessageDisplayForeverOffset);
            set => Memory.Write1bBool(HelpMessageDisplayForeverOffset, value);
        }

        public static bool WantsToDrawHud
        {
            get => Memory.Read1bBool(WantsToDrawHudOffset);
            set => Memory.Write1bBool(WantsToDrawHudOffset, value);
        }

        public static bool WantsToDraw3dMarkers
        {
            get => Memory.Read1bBool(WantsToDraw3dMarkersOffset);
            set => Memory.Write1bBool(WantsToDraw3dMarkersOffset, value);
        }

        public static bool ScriptDontDisplayRadar
        {
            get => Memory.Read1bBool(ScriptDontDisplayRadarOffset);
            set => Memory.Write1bBool(ScriptDontDisplayRadarOffset, value);
        }

        public static int ZoneNameTimer
        {
            get => Memory.ReadInt32(ZoneNameTimerOffset);
            set => Memory.WriteInt32(ZoneNameTimerOffset, value);
        }

        public static int VehicleNameTimer
        {
            get => Memory.ReadInt32(VehicleNameTimerOffset);
            set => Memory.WriteInt32(VehicleNameTimerOffset, value);
        }

        public static uint ZoneState
        {
            get => Memory.ReadUInt32(ZoneStateOffset);
            set => Memory.WriteUInt32(ZoneStateOffset, value);
        }

        public static uint VehicleState
        {
            get => Memory.ReadUInt32(VehicleStateOffset);
            set => Memory.WriteUInt32(VehicleStateOffset, value);
        }

        public static int ZoneFadeTimer
        {
            get => Memory.ReadInt32(ZoneFadeTimerOffset);
            set => Memory.WriteInt32(ZoneFadeTimerOffset, value);
        }

        public static int VehicleFadeTimer
        {
            get => Memory.ReadInt32(VehicleFadeTimerOffset);
            set => Memory.WriteInt32(VehicleFadeTimerOffset, value);
        }

        public static int WantedFadeTimer
        {
            get => Memory.ReadInt32(WantedFadeTimerOffset);
            set => Memory.WriteInt32(WantedFadeTimerOffset, value);
        }

        public static uint ClockState
        {
            get => Memory.ReadUInt32(ClockStateOffset);
            set => Memory.WriteUInt32(ClockStateOffset, value);
        }

        public static uint EnergyLostState
        {
            get => Memory.ReadUInt32(EnergyLostStateOffset);
            set => Memory.WriteUInt32(EnergyLostStateOffset, value);
        }

        public static uint WeaponState
        {
            get => Memory.ReadUInt32(WeaponStateOffset);
            set => Memory.WriteUInt32(WeaponStateOffset, value);
        }

        public static int WeaponTimer
        {
            get => Memory.ReadInt32(WeaponTimerOffset);
            set => Memory.WriteInt32(WeaponTimerOffset, value);
        }

        public static short ItemToFlash
        {
            get => Memory.ReadInt16(ItemToFlashOffset);
            set => Memory.WriteInt16(ItemToFlashOffset, value);
        }

        public static short SpriteBrightness
        {
            get => Memory.ReadInt16(SpriteBrightnessOffset);
            set => Memory.WriteInt16(SpriteBrightnessOffset, value);
        }

        /// <summary>Pointer the game is currently using as the zone name (<c>m_pZoneName</c>).</summary>
        public static IntPtr ZoneNamePointer => (IntPtr)Memory.ReadInt32(ZoneNamePointerOffset);

        /// <summary>Pointer the game is currently using as the vehicle name (<c>m_pVehicleName</c>).</summary>
        public static IntPtr VehicleNamePointer => (IntPtr)Memory.ReadInt32(VehicleNamePointerOffset);

        /// <summary>Zone name currently assigned (<c>m_pZoneName</c>), or null.</summary>
        public static string ZoneName => Memory.ReadUnicodeString(ZoneNamePointer);

        /// <summary>Vehicle name currently assigned (<c>m_pVehicleName</c>), or null.</summary>
        public static string VehicleName => Memory.ReadUnicodeString(VehicleNamePointer);

        /// <summary>Text the game keeps in <c>m_HelpMessage</c> (0x939028, 256 wide chars).</summary>
        public static string HelpMessageText
        {
            get => ReadFixedWideString(HelpMessageTextOffset, 256);
        }

        /// <summary>Text the game keeps in <c>m_Message</c> (0x814F28, 256 wide chars).</summary>
        public static string MessageText
        {
            get => ReadFixedWideString(MessageTextOffset, 256);
        }

        /// <summary>First big message slot text (<c>m_BigMessage[0]</c>, 128 wide chars).</summary>
        public static string GetBigMessageText(int style)
        {
            if (style < 0 || style >= 6)
                throw new ArgumentOutOfRangeException(nameof(style), "0..5");
            return ReadFixedWideString(BigMessageOffset + style * 128 * sizeof(char), 128);
        }

        private static string ReadFixedWideString(int address, int capacity)
        {
            int length = 0;
            while (length < capacity)
            {
                short value = Memory.ReadInt16(address + length * sizeof(char));
                if (value == 0)
                    break;
                length++;
            }
            if (length == 0)
                return string.Empty;
            char[] chars = new char[length];
            for (int i = 0; i < length; i++)
                chars[i] = (char)(ushort)Memory.ReadInt16(address + i * sizeof(char));
            return new string(chars);
        }
    }
}
