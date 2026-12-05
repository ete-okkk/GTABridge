using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Acciones del mando/teclado configurables (plugin-sdk VC CControllerConfigManager.h).</summary>
    public enum e_ControllerAction
    {
        PED_FIREWEAPON = 0,
        PED_CYCLE_WEAPON_RIGHT,
        PED_CYCLE_WEAPON_LEFT,
        GO_FORWARD,
        GO_BACK,
        GO_LEFT,
        GO_RIGHT,
        PED_SNIPER_ZOOM_IN,
        PED_SNIPER_ZOOM_OUT,
        VEHICLE_ENTER_EXIT,
        CAMERA_CHANGE_VIEW_ALL_SITUATIONS,
        PED_JUMPING,
        PED_SPRINT,
        PED_LOOKBEHIND,
        PED_DUCK,
        PED_ANSWER_PHONE,
        VEHICLE_ACCELERATE,
        VEHICLE_BRAKE,
        VEHICLE_CHANGE_RADIO_STATION,
        VEHICLE_HORN,
        TOGGLE_SUBMISSIONS,
        VEHICLE_HANDBRAKE,
        PED_1RST_PERSON_LOOK_LEFT,
        PED_1RST_PERSON_LOOK_RIGHT,
        VEHICLE_LOOKLEFT,
        VEHICLE_LOOKRIGHT,
        VEHICLE_LOOKBEHIND,
        VEHICLE_TURRETLEFT,
        VEHICLE_TURRETRIGHT,
        VEHICLE_TURRETUP,
        VEHICLE_TURRETDOWN,
        PED_CYCLE_TARGET_LEFT,
        PED_CYCLE_TARGET_RIGHT,
        PED_CENTER_CAMERA_BEHIND_PLAYER,
        PED_LOCK_TARGET,
        NETWORK_TALK,
        PED_1RST_PERSON_LOOK_UP,
        PED_1RST_PERSON_LOOK_DOWN,
        CONTROLLERACTION_36,
        TOGGLE_DPAD,
        SWITCH_DEBUG_CAM_ON,
        TAKE_SCREEN_SHOT,
        SHOW_MOUSE_POINTER_TOGGLE,
        UNKNOWN_ACTION,
        NUM_CONTROLLER_ACTIONS
    }

    /// <summary>Tipo de dispositivo de control (plugin-sdk VC CControllerConfigManager.h).</summary>
    public enum eControllerType
    {
        CONTROLLER_KEYBOARD1 = 0,
        CONTROLLER_KEYBOARD2 = 1,
        CONTROLLER_MOUSE = 2,
        CONTROLLER_PAD = 3
    }

    /// <summary>CControllerKey wrapper (Vice City 1.0 EN). Size: <b>0x8</b>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CControllerKey
    {
        public const int _Size = 0x8;
        public uint KeyCode;   // 0x0
        public uint Priority;  // 0x4
    }

    /// <summary>CControllerAction wrapper (Vice City 1.0 EN). Size: <b>0x20</b> (4 <see cref="CControllerKey"/>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CControllerAction
    {
        public const int _Size = 0x20;
        public CControllerKey Key0, Key1, Key2, Key3;
    }

    /// <summary>
    /// CControllerConfigManager wrapper (Vice City 1.0 EN). Size: <b>0x158C</b>.
    /// Singleton global <c>ControlsManager</c> @ <b>0x9B491C</b> (verificado: 46 referencias en el binario).
    /// Layout verificado contra plugin-sdk (CControllerConfigManager.h). Los <c>DIJOYSTATE2</c> se exponen como punteros crudos.
    /// </summary>
    public class CControllerConfigManager
    {
        public const int _Size = 0x158C;
        public const int InstanceAddress = 0x9B491C;
        public const int NumActions = (int)e_ControllerAction.NUM_CONTROLLER_ACTIONS;

        public static CControllerConfigManager Instance => new CControllerConfigManager(InstanceAddress);

        public int BaseAddress;
        public CControllerConfigManager(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CControllerConfigManager(int a) { BaseAddress = a; }

        public bool FirstCapture { get => Memory.Read1bBool(BaseAddress + 0x0); set => Memory.Write1bBool(BaseAddress + 0x0, value); }
        public IntPtr OldState => (IntPtr)(BaseAddress + 0x4);    // DIJOYSTATE2
        public IntPtr NewState => (IntPtr)(BaseAddress + 0x114);  // DIJOYSTATE2

        /// <summary>m_aButtonStates[i] (0xFE4, 17 bytes).</summary>
        public bool GetButtonState(int i) => Memory.Read1bBool(BaseAddress + 0xFE4 + i);
        public void SetButtonState(int i, bool v) => Memory.Write1bBool(BaseAddress + 0xFE4 + i, v);

        /// <summary>m_actions[i] (0xFF8, stride 0x20).</summary>
        public CControllerAction GetAction(int i) => Memory.ReadStruct<CControllerAction>(BaseAddress + 0xFF8 + i * CControllerAction._Size);
        public void SetAction(int i, CControllerAction a) => Memory.WriteStruct(BaseAddress + 0xFF8 + i * CControllerAction._Size, a);

        /// <summary>m_aActionNames[i] (0x224, 40 wchar_t cada uno).</summary>
        public string GetActionName(int i) => Memory.ReadUnicodeString((IntPtr)(BaseAddress + 0x224 + i * 40 * 2));

        public bool MouseAssociated { get => Memory.Read1bBool(BaseAddress + 0x1588); set => Memory.Write1bBool(BaseAddress + 0x1588, value); }
    }
}
