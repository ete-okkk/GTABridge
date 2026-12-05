using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Página del menú (plugin-sdk CMenuManager.h).</summary>
    public enum eMenuScreen
    {
        MENUPAGE_NONE = -1,
        MENUPAGE_STATS = 0,
        MENUPAGE_NEW_GAME = 1,
        MENUPAGE_BRIEFS = 2,
        MENUPAGE_SOUND_SETTINGS = 3,
        MENUPAGE_DISPLAY_SETTINGS = 4,
        MENUPAGE_LANGUAGE_SETTINGS = 5,
        MENUPAGE_MAP = 6,
        MENUPAGE_NEW_GAME_RELOAD = 7,
        MENUPAGE_CHOOSE_LOAD_SLOT = 8,
        MENUPAGE_CHOOSE_DELETE_SLOT = 9,
        MENUPAGE_LOAD_SLOT_CONFIRM = 10,
        MENUPAGE_DELETE_SLOT_CONFIRM = 11,
        MENUPAGE_LOADING_IN_PROGRESS = 12,
        MENUPAGE_DELETING_IN_PROGRESS = 13,
        MENUPAGE_DELETE_SUCCESSFUL = 14,
        MENUPAGE_CHOOSE_SAVE_SLOT = 15,
        MENUPAGE_SAVE_OVERWRITE_CONFIRM = 16,
        MENUPAGE_SAVING_IN_PROGRESS = 17,
        MENUPAGE_SAVE_SUCCESSFUL = 18,
        MENUPAGE_SAVE_CUSTOM_WARNING = 19,
        MENUPAGE_SAVE_CHEAT_WARNING = 20,
        MENUPAGE_SKIN_SELECT = 21,
        MENUPAGE_SAVE = 22,
        MENUPAGE_SAVE_FAILED = 23,
        MENUPAGE_SAVE_FAILED_2 = 24,
        MENUPAGE_LOAD_FAILED = 25,
        MENUPAGE_CONTROLLER_PC = 26,
        MENUPAGE_OPTIONS = 27,
        MENUPAGE_EXIT = 28,
        MENUPAGE_START_MENU = 29,
        MENUPAGE_KEYBOARD_CONTROLS = 30,
        MENUPAGE_MOUSE_SETTINGS = 31,
        MENUPAGE_PAUSE_MENU = 32,
        MENUPAGE_34 = 33,
        NUM_MENU_PAGES = 34
    }

    /// <summary>
    /// CMenuManager wrapper (Vice City 1.0 EN). Size: <b>0x684</b>. Instancia global
    /// <c>FrontEndMenuManager</c> @ <b>0x869630</b>.
    /// Direcciones verificadas contra plugin-sdk (CMenuManager.cpp) y contra el desensamblado
    /// (0x48FE76 LoadSettings, 0x490230 SaveSettings, 0x4965BA UserInput, 0x498943 MessageScreen,
    /// 0x49DF40 Draw): todas son entradas de función reales.
    /// </summary>
    public class CMenuManager
    {
        public const uint _Size = 0x684;
        public const int FrontEndMenuManagerAddress = 0x869630;
        /// <summary>CMenuScreen* aScreens @ 0x6D8B70 (NUM_MENU_PAGES).</summary>
        public const int ScreensAddress = 0x6D8B70;

        private static readonly CMenuManager _frontEnd = new CMenuManager(FrontEndMenuManagerAddress);

        public int BaseAddress;

        public CMenuManager(IntPtr address) => BaseAddress = address.ToInt32();
        public CMenuManager(int address) => BaseAddress = address;

        /// <summary>Instancia global <c>FrontEndMenuManager</c> @ 0x869630.</summary>
        public static CMenuManager FrontEndMenuManager => _frontEnd;

        #region Campos
        public bool PrefsShowHud
        {
            get => Memory.Read1bBool(BaseAddress + 0xA);
            set => Memory.Write1bBool(BaseAddress + 0xA, value);
        }

        public int PrefsRadarMode
        {
            get => Memory.ReadInt32(BaseAddress + 0xC);
            set => Memory.WriteInt32(BaseAddress + 0xC, value);
        }

        public int PrefsBrightness
        {
            get => Memory.ReadInt32(BaseAddress + 0x18);
            set => Memory.WriteInt32(BaseAddress + 0x18, value);
        }

        public float PrefsLOD
        {
            get => Memory.ReadFloat(BaseAddress + 0x1C);
            set => Memory.WriteFloat(BaseAddress + 0x1C, value);
        }

        public bool PrefsShowSubtitles
        {
            get => Memory.Read1bBool(BaseAddress + 0x20);
            set => Memory.Write1bBool(BaseAddress + 0x20, value);
        }

        public bool PrefsShowLegends
        {
            get => Memory.Read1bBool(BaseAddress + 0x21);
            set => Memory.Write1bBool(BaseAddress + 0x21, value);
        }

        public bool PrefsUseWideScreen
        {
            get => Memory.Read1bBool(BaseAddress + 0x22);
            set => Memory.Write1bBool(BaseAddress + 0x22, value);
        }

        public bool PrefsVsync
        {
            get => Memory.Read1bBool(BaseAddress + 0x23);
            set => Memory.Write1bBool(BaseAddress + 0x23, value);
        }

        public bool PrefsFrameLimiter
        {
            get => Memory.Read1bBool(BaseAddress + 0x25);
            set => Memory.Write1bBool(BaseAddress + 0x25, value);
        }

        public byte PrefsSfxVolume
        {
            get => Memory.ReadByte(BaseAddress + 0x29);
            set => Memory.WriteByte(BaseAddress + 0x29, value);
        }

        public byte PrefsMusicVolume
        {
            get => Memory.ReadByte(BaseAddress + 0x2A);
            set => Memory.WriteByte(BaseAddress + 0x2A, value);
        }

        public byte PrefsRadioStation
        {
            get => Memory.ReadByte(BaseAddress + 0x2B);
            set => Memory.WriteByte(BaseAddress + 0x2B, value);
        }

        public bool MenuActive
        {
            get => Memory.Read1bBool(BaseAddress + 0x38);
            set => Memory.Write1bBool(BaseAddress + 0x38, value);
        }

        /// <summary>
        /// bool <c>m_bDrawRadarOrMap</c> @ 0x35. Vale <b>1 solo mientras</b> el juego está
        /// dibujando el mapa grande del menú (lo pone <c>CMenuManager::PrintMap</c> al entrar y lo
        /// devuelve a 0 antes de volver), así que NO sirve para detectar "el mapa está abierto"
        /// fuera de ese instante: para eso usa <see cref="CurrentMenuPage"/> == MENUPAGE_MAP.
        /// </summary>
        public bool DrawRadarOrMap
        {
            get => Memory.Read1bBool(BaseAddress + 0x35);
            set => Memory.Write1bBool(BaseAddress + 0x35, value);
        }

        /// <summary>float <c>m_fMapZoom</c> @ 0x40 (mínimo/por defecto 162).</summary>
        public float MapZoom
        {
            get => Memory.ReadFloat(BaseAddress + 0x40);
            set => Memory.WriteFloat(BaseAddress + 0x40, value);
        }

        /// <summary>float <c>m_fMapBaseX</c> @ 0x44 (centro X del mapa, en unidades 640x448).</summary>
        public float MapBaseX
        {
            get => Memory.ReadFloat(BaseAddress + 0x44);
            set => Memory.WriteFloat(BaseAddress + 0x44, value);
        }

        /// <summary>float <c>m_fMapBaseY</c> @ 0x48 (centro Y del mapa, en unidades 640x448).</summary>
        public float MapBaseY
        {
            get => Memory.ReadFloat(BaseAddress + 0x48);
            set => Memory.WriteFloat(BaseAddress + 0x48, value);
        }

        public bool WantToRestart
        {
            get => Memory.Read1bBool(BaseAddress + 0x39);
            set => Memory.Write1bBool(BaseAddress + 0x39, value);
        }

        public bool SaveMenuActive
        {
            get => Memory.Read1bBool(BaseAddress + 0x3B);
            set => Memory.Write1bBool(BaseAddress + 0x3B, value);
        }

        public bool WantToLoad
        {
            get => Memory.Read1bBool(BaseAddress + 0x3C);
            set => Memory.Write1bBool(BaseAddress + 0x3C, value);
        }

        public int PrefsLanguage
        {
            get => Memory.ReadInt32(BaseAddress + 0x50);
            set => Memory.WriteInt32(BaseAddress + 0x50, value);
        }

        public int PrefsVideoMode
        {
            get => Memory.ReadInt32(BaseAddress + 0x5C);
            set => Memory.WriteInt32(BaseAddress + 0x5C, value);
        }

        public int DisplayVideoMode
        {
            get => Memory.ReadInt32(BaseAddress + 0x60);
            set => Memory.WriteInt32(BaseAddress + 0x60, value);
        }

        public bool GameNotLoaded
        {
            get => Memory.Read1bBool(BaseAddress + 0x6C);
            set => Memory.Write1bBool(BaseAddress + 0x6C, value);
        }

        public int CurrentMenuPage
        {
            get => Memory.ReadInt32(BaseAddress + 0xF8);
            set => Memory.WriteInt32(BaseAddress + 0xF8, value);
        }

        public int PreviousMenuPage
        {
            get => Memory.ReadInt32(BaseAddress + 0xFC);
            set => Memory.WriteInt32(BaseAddress + 0xFC, value);
        }

        public int CurrentSaveSlot
        {
            get => Memory.ReadInt32(BaseAddress + 0x100);
            set => Memory.WriteInt32(BaseAddress + 0x100, value);
        }

        public int MousePosX
        {
            get => Memory.ReadInt32(BaseAddress + 0x12C);
            set => Memory.WriteInt32(BaseAddress + 0x12C, value);
        }

        public int MousePosY
        {
            get => Memory.ReadInt32(BaseAddress + 0x130);
            set => Memory.WriteInt32(BaseAddress + 0x130, value);
        }

        public bool ShowMouse
        {
            get => Memory.Read1bBool(BaseAddress + 0x140);
            set => Memory.Write1bBool(BaseAddress + 0x140, value);
        }
        #endregion

        #region Métodos (thiscall)
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _MessageScreenFn(IntPtr _this, [MarshalAs(UnmanagedType.LPStr)] string text, bool fullscreen);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _StrVoidFn(IntPtr _this, [MarshalAs(UnmanagedType.LPStr)] string text);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _IntVoidFn(IntPtr _this, int value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CharVoidFn(IntPtr _this, byte value);

        public void Draw(int unk) => Memory.CallFunction<_IntVoidFn>(0x49DF40)((IntPtr)BaseAddress, unk);
        public void UserInput() => Memory.CallFunction<_ThisVoidFn>(0x4965BA)((IntPtr)BaseAddress);
        public void LoadSettings() => Memory.CallFunction<_ThisVoidFn>(0x48FE76)((IntPtr)BaseAddress);
        public void SaveSettings() => Memory.CallFunction<_ThisVoidFn>(0x490230)((IntPtr)BaseAddress);
        public void MessageScreen(string text, bool fullscreen) => Memory.CallFunction<_MessageScreenFn>(0x498943)((IntPtr)BaseAddress, text, fullscreen);
        public void DisplayHelperText(string text) => Memory.CallFunction<_StrVoidFn>(0x48F429)((IntPtr)BaseAddress, text);
        public void SwitchToNewScreen(int screen) => Memory.CallFunction<_IntVoidFn>(0x4983EF)((IntPtr)BaseAddress, screen);
        public void SwitchMenuOnAndOff() => Memory.CallFunction<_ThisVoidFn>(0x498E5F)((IntPtr)BaseAddress);
        public void CheckSliderMovement(byte value) => Memory.CallFunction<_CharVoidFn>(0x498A1B)((IntPtr)BaseAddress, value);
        public void ChangeRadioStation(byte value) => Memory.CallFunction<_CharVoidFn>(0x4982D3)((IntPtr)BaseAddress, value);
        public void PrintMap() => Memory.CallFunction<_ThisVoidFn>(0x49A5B7)((IntPtr)BaseAddress);

        public void RequestFrontEndStartUp() => Memory.Write1bBool(BaseAddress + 0x12, true);
        public void RequestFrontEndShutDown() => Memory.Write1bBool(BaseAddress + 0x11, true);
        #endregion
    }
}
