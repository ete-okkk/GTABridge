using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    public enum eDamageState
    {
        DAMSTATE_OK = 0,
        DAMSTATE_DAMAGED = 1,
        DAMSTATE_OPENED_DAMAGED = 2,
        DAMSTATE_NOTPRESENT = 3
    }

    public enum tComponent
    {
        COMPONENT_WHEEL_LF = 1,
        COMPONENT_WHEEL_RF = 2,
        COMPONENT_WHEEL_LR = 3,
        COMPONENT_WHEEL_RR = 4,
        COMPONENT_BONNET = 5,
        COMPONENT_BOOT = 6,
        COMPONENT_DOOR_LF = 7,
        COMPONENT_DOOR_RF = 8,
        COMPONENT_DOOR_LR = 9,
        COMPONENT_DOOR_RR = 10,
        COMPONENT_WING_LF = 11,
        COMPONENT_WING_RF = 12,
        COMPONENT_WING_LR = 13,
        COMPONENT_WING_RR = 14,
        COMPONENT_WINDSCREEN = 15,
        COMPONENT_BUMP_FRONT = 16,
        COMPONENT_BUMP_REAR = 17
    }

    public enum tComponentGroup
    {
        COMPGROUP_PANEL = 0,
        COMPGROUP_WHEEL = 1,
        COMPGROUP_DOOR = 2,
        COMPGROUP_BONNET = 3,
        COMPGROUP_BOOT = 4,
        COMPGROUP_LIGHT = 5,
        COMPGROUP_NA = 6
    }

    public enum eWheels
    {
        WHEEL_FRONT_LEFT = 0,
        WHEEL_REAR_LEFT = 1,
        WHEEL_FRONT_RIGHT = 2,
        WHEEL_REAR_RIGHT = 3
    }

    public enum ePanels
    {
        WING_FRONT_LEFT = 0,
        WING_FRONT_RIGHT = 1,
        WING_REAR_LEFT = 2,
        WING_REAR_RIGHT = 3,
        WINDSCREEN = 4,
        BUMP_FRONT = 5,
        BUMP_REAR = 6
    }

    public enum eDoors
    {
        BONNET = 0,
        BOOT = 1,
        DOOR_FRONT_LEFT = 2,
        DOOR_FRONT_RIGHT = 3,
        DOOR_REAR_LEFT = 4,
        DOOR_REAR_RIGHT = 5
    }

    public enum eLights
    {
        LIGHT_FRONT_LEFT = 0,
        LIGHT_FRONT_RIGHT = 1,
        LIGHT_REAR_RIGHT = 2,
        LIGHT_REAR_LEFT = 3
    }

    /// <summary>
    /// CDamageManager wrapper (Vice City 1.0 EN). Size: <b>0x18</b>.
    /// Layout y direcciones verificados contra plugin-sdk (CDamageManager.h/.cpp).
    /// </summary>
    public class CDamageManager
    {
        public const uint _Size = 0x18;

        public int BaseAddress;

        public CDamageManager(IntPtr address) => BaseAddress = address.ToInt32();
        public CDamageManager(int address) => BaseAddress = address;

        // --- Offsets ---
        private const int uDamIdOffset = 0x0;
        private const int bStatesOffset = 0x4;     // char[12]
        private const int uLightBitsOffset = 0x10;
        private const int uPanelBitsOffset = 0x14;

        public int DamId
        {
            get => Memory.ReadInt32(BaseAddress + uDamIdOffset);
            set => Memory.WriteInt32(BaseAddress + uDamIdOffset, value);
        }

        public byte GetState(int i) => Memory.ReadByte(BaseAddress + bStatesOffset + i);
        public void SetState(int i, byte v) => Memory.WriteByte(BaseAddress + bStatesOffset + i, v);

        public int LightBits
        {
            get => Memory.ReadInt32(BaseAddress + uLightBitsOffset);
            set => Memory.WriteInt32(BaseAddress + uLightBitsOffset, value);
        }

        public int PanelBits
        {
            get => Memory.ReadInt32(BaseAddress + uPanelBitsOffset);
            set => Memory.WriteInt32(BaseAddress + uPanelBitsOffset, value);
        }

        // --- Métodos (thiscall) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ApplyDamageFn(IntPtr _this, tComponent component, float intensity, float arg2);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _GetComponentGroupFn(IntPtr _this, tComponent component, ref tComponentGroup group, ref byte damageCompId);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate uint _ThisIntUIntFn(IntPtr _this, int arg);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate uint _ThisUIntFn(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisByteBoolFn(IntPtr _this, byte panel);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisUIntVoidFn(IntPtr _this, uint status);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntUIntVoidFn(IntPtr _this, int arg, uint status);

        public bool ApplyDamage(tComponent component, float intensity, float arg2) => Memory.CallFunction<_ApplyDamageFn>(0x5A9650)((IntPtr)BaseAddress, component, intensity, arg2);
        public void FuckCarCompletely() => Memory.CallFunction<_ThisVoidFn>(0x5A9600)((IntPtr)BaseAddress);

        public bool GetComponentGroup(tComponent component, ref tComponentGroup group, ref byte damageCompId)
            => Memory.CallFunction<_GetComponentGroupFn>(0x5A98D0)((IntPtr)BaseAddress, component, ref group, ref damageCompId);

        public uint GetDoorStatus(eDoors door) => Memory.CallFunction<_ThisIntUIntFn>(0x5A9810)((IntPtr)BaseAddress, (int)door);
        public uint GetEngineStatus() => Memory.CallFunction<_ThisUIntFn>(0x5A97E0)((IntPtr)BaseAddress);
        public uint GetLightStatus(eLights light) => Memory.CallFunction<_ThisIntUIntFn>(0x5A9870)((IntPtr)BaseAddress, (int)light);
        public uint GetPanelStatus(ePanels panel) => Memory.CallFunction<_ThisIntUIntFn>(0x5A9850)((IntPtr)BaseAddress, (int)panel);
        public uint GetWheelStatus(int wheel) => Memory.CallFunction<_ThisIntUIntFn>(0x5A9830)((IntPtr)BaseAddress, wheel);
        public bool ProgressPanelDamage(byte panel) => Memory.CallFunction<_ThisByteBoolFn>(0x5A9790)((IntPtr)BaseAddress, panel);
        public void ResetDamageStatus() => Memory.CallFunction<_ThisVoidFn>(0x5A9890)((IntPtr)BaseAddress);
        public void SetDoorStatus(eDoors door, uint status) => Memory.CallFunction<_ThisIntUIntVoidFn>(0x5A9820)((IntPtr)BaseAddress, (int)door, status);
        public void SetEngineStatus(uint status) => Memory.CallFunction<_ThisUIntVoidFn>(0x5A97F0)((IntPtr)BaseAddress, status);
        public void SetWheelStatus(int wheel, uint status) => Memory.CallFunction<_ThisIntUIntVoidFn>(0x5A9840)((IntPtr)BaseAddress, wheel, status);

        /// <summary>CDamageManager::SetLightStatus — implementado managed (plugin-sdk no le da dirección).</summary>
        public void SetLightStatus(eLights light, uint status)
        {
            int mask = 3 << (2 * (int)light);
            int bits = LightBits;
            bits &= ~mask;
            bits |= (int)(status << (2 * (int)light)) & mask;
            LightBits = bits;
        }
    }
}
