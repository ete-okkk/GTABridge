using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// tPickupMessage wrapper (Vice City 1.0 EN). Size: <b>0x1C</b>.
    /// Layout verificado contra plugin-sdk (CPickups.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tPickupMessage
    {
        public const uint _Size = 0x1C;

        public CVector2D Pos;       // 0x0
        public eWeaponType WeaponType; // 0x8
        public float fW;            // 0xC
        public float fH;            // 0x10
        public CRGBA Color;         // 0x14
        public byte Flags;          // 0x18
        public byte nTextID;        // 0x19
        private byte _pad0;         // 0x1A
        private byte _pad1;         // 0x1B
    }

    /// <summary>
    /// CPickup wrapper (Vice City 1.0 EN). Size: <b>0x34</b>.
    /// Layout y direcciones verificados contra plugin-sdk (CPickups.h/.cpp).
    /// </summary>
    public class CPickup
    {
        public const uint _Size = 0x34;

        public int BaseAddress;

        public CPickup(IntPtr address) => BaseAddress = address.ToInt32();
        public CPickup(int address) => BaseAddress = address;

        // --- Offsets ---
        private const int vecPosOffset = 0x0;
        private const int fStandProximityOffset = 0xC;
        private const int pObjectOffset = 0x10;
        private const int pExtraObjectOffset = 0x14;
        private const int dwPickupQuantityOffset = 0x18;
        private const int nTimerOffset = 0x1C;
        private const int wMoneySpeedOffset = 0x20;
        private const int nModelIdOffset = 0x22;
        private const int wUniqueIdOffset = 0x24;
        private const int szPickupTextKeyOffset = 0x26;
        private const int bPickupTypeOffset = 0x2E;
        private const int bRemovedOffset = 0x2F;
        private const int bEffectsOffset = 0x30;

        public CVector Pos
        {
            get => Memory.ReadVector(BaseAddress + vecPosOffset);
            set => Memory.WriteVector(BaseAddress + vecPosOffset, value);
        }

        public float StandProximity
        {
            get => Memory.ReadFloat(BaseAddress + fStandProximityOffset);
            set => Memory.WriteFloat(BaseAddress + fStandProximityOffset, value);
        }

        public IntPtr Object
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + pObjectOffset);
            set => Memory.WriteInt32(BaseAddress + pObjectOffset, value.ToInt32());
        }

        public IntPtr ExtraObject
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + pExtraObjectOffset);
            set => Memory.WriteInt32(BaseAddress + pExtraObjectOffset, value.ToInt32());
        }

        public uint PickupQuantity
        {
            get => Memory.ReadUInt32(BaseAddress + dwPickupQuantityOffset);
            set => Memory.WriteUInt32(BaseAddress + dwPickupQuantityOffset, value);
        }

        public int Timer
        {
            get => Memory.ReadInt32(BaseAddress + nTimerOffset);
            set => Memory.WriteInt32(BaseAddress + nTimerOffset, value);
        }

        public ushort MoneySpeed
        {
            get => Memory.ReadUInt16(BaseAddress + wMoneySpeedOffset);
            set => Memory.WriteUInt16(BaseAddress + wMoneySpeedOffset, value);
        }

        public short ModelId
        {
            get => Memory.ReadInt16(BaseAddress + nModelIdOffset);
            set => Memory.WriteInt16(BaseAddress + nModelIdOffset, value);
        }

        public ushort UniqueId
        {
            get => Memory.ReadUInt16(BaseAddress + wUniqueIdOffset);
            set => Memory.WriteUInt16(BaseAddress + wUniqueIdOffset, value);
        }

        public string TextKey => Memory.ReadString(BaseAddress + szPickupTextKeyOffset, 8);

        public byte PickupType
        {
            get => Memory.ReadByte(BaseAddress + bPickupTypeOffset);
            set => Memory.WriteByte(BaseAddress + bPickupTypeOffset, value);
        }

        public bool Removed
        {
            get => Memory.Read1bBool(BaseAddress + bRemovedOffset);
            set => Memory.Write1bBool(BaseAddress + bRemovedOffset, value);
        }

        public bool Effects
        {
            get => Memory.Read1bBool(BaseAddress + bEffectsOffset);
            set => Memory.Write1bBool(BaseAddress + bEffectsOffset, value);
        }

        // --- Métodos (thiscall) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _GiveObjectFn(IntPtr _this, ref IntPtr arg0, ref IntPtr arg1, int arg2, int arg3);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _UpdateFn(IntPtr _this, IntPtr player, IntPtr vehicle, int arg2);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        private static readonly _GiveObjectFn _GiveUsAPickUpObject = Memory.CallFunction<_GiveObjectFn>(0x43D3B0);
        private static readonly _UpdateFn _Update = Memory.CallFunction<_UpdateFn>(0x440030);
        private static readonly _ThisVoidFn _Constructor = Memory.CallFunction<_ThisVoidFn>(0x441F30);

        /// <summary>CPickup::GiveUsAPickUpObject — 0x43D3B0.</summary>
        public int GiveUsAPickUpObject(ref IntPtr arg0, ref IntPtr arg1, int arg2, int arg3)
            => _GiveUsAPickUpObject((IntPtr)BaseAddress, ref arg0, ref arg1, arg2, arg3);

        /// <summary>CPickup::Update — 0x440030.</summary>
        public void Update(CPlayerPed player, CVehicle vehicle, int arg2)
            => _Update((IntPtr)BaseAddress, (IntPtr)player.BaseAddress, (IntPtr)vehicle.BaseAddress, arg2);

        /// <summary>CPickup::CPickup — 0x441F30.</summary>
        public void Construct() => _Constructor((IntPtr)BaseAddress);
    }

    /// <summary>
    /// CPickups wrapper (Vice City 1.0 EN). Todo estático (cdecl) + globales.
    /// Direcciones verificadas contra plugin-sdk (CPickups.h/.cpp).
    /// </summary>
    public static class CPickups
    {
        // --- Globales ---
        public const int PlayerOnWeaponPickupAddress = 0x978744;
        public const int StaticCamStartTimeAddress = 0x974C24;
        public const int StaticCamCoorsAddress = 0xA0CFA0;
        public const int PlayerVehicleAddress = 0x978D90;
        public const int PickUpCamActivatedAddress = 0xA10B20;
        public const int CollectedPickUpIndexAddress = 0xA10A4A;
        public const int PickUpsCollectedAddress = 0x94AF48; // int[20]
        public const int NumMessagesAddress = 0xA10A5A;
        public const int MessagesAddress = 0x7E9B08;          // tPickupMessage[16]
        public const int PickUpsAddress = 0x945D30;           // CPickup[336]
        public const int MaxPickUps = 336;
        public const int MaxMessages = 16;
        public const int MaxPickUpsCollected = 20;

        public static int PlayerOnWeaponPickup
        {
            get => Memory.ReadInt32(PlayerOnWeaponPickupAddress);
            set => Memory.WriteInt32(PlayerOnWeaponPickupAddress, value);
        }

        public static int StaticCamStartTime
        {
            get => Memory.ReadInt32(StaticCamStartTimeAddress);
            set => Memory.WriteInt32(StaticCamStartTimeAddress, value);
        }

        public static CVector StaticCamCoors
        {
            get => Memory.ReadVector(StaticCamCoorsAddress);
            set => Memory.WriteVector(StaticCamCoorsAddress, value);
        }

        public static IntPtr PlayerVehicle
        {
            get => (IntPtr)Memory.ReadInt32(PlayerVehicleAddress);
            set => Memory.WriteInt32(PlayerVehicleAddress, value.ToInt32());
        }

        public static bool PickUpCamActivated
        {
            get => Memory.Read1bBool(PickUpCamActivatedAddress);
            set => Memory.Write1bBool(PickUpCamActivatedAddress, value);
        }

        public static short CollectedPickUpIndex
        {
            get => Memory.ReadInt16(CollectedPickUpIndexAddress);
            set => Memory.WriteInt16(CollectedPickUpIndexAddress, value);
        }

        public static int GetPickUpCollected(int i) => Memory.ReadInt32(PickUpsCollectedAddress + i * 4);
        public static void SetPickUpCollected(int i, int v) => Memory.WriteInt32(PickUpsCollectedAddress + i * 4, v);

        public static short NumMessages
        {
            get => Memory.ReadInt16(NumMessagesAddress);
            set => Memory.WriteInt16(NumMessagesAddress, value);
        }

        public static tPickupMessage GetMessage(int i)
            => Memory.ReadStruct<tPickupMessage>(MessagesAddress + i * (int)tPickupMessage._Size);

        public static CPickup GetPickUp(int i) => new CPickup(PickUpsAddress + i * (int)CPickup._Size);

        // --- Funciones (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecIntVoidFn(CVector posn, int arg1);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrVoidFn(IntPtr entity);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _GenerateFn(CVector posn, uint arg1, byte arg2, uint arg3, uint arg4,
                                         [MarshalAs(UnmanagedType.U1)] bool arg5, IntPtr msg);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IntIntFn(int handle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _GoodiesFn(ushort model, int plrIndex);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _NoArgVoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IntBoolFn(int handle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrUIntVoidFn(IntPtr arg0, uint arg1);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _WeaponIntFn(eWeaponType weaponType);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _UIntVoidFn(uint time);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _RefVecFloatVoidFn(ref CVector posn, float radius);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrPtrVoidFn(IntPtr arg0, IntPtr arg1);

        public static void CreateSomeMoney(CVector posn, int arg1) => Memory.CallFunction<_VecIntVoidFn>(0x43E180)(posn, arg1);
        public static void DoCollectableEffects(CEntity entity) => Memory.CallFunction<_PtrVoidFn>(0x43ED40)((IntPtr)entity.BaseAddress);
        public static void DoMineEffects(CEntity entity) => Memory.CallFunction<_PtrVoidFn>(0x43E840)((IntPtr)entity.BaseAddress);
        public static void DoMoneyEffects(CEntity entity) => Memory.CallFunction<_PtrVoidFn>(0x43EAC0)((IntPtr)entity.BaseAddress);
        public static void DoPickUpEffects(CEntity entity) => Memory.CallFunction<_PtrVoidFn>(0x43F050)((IntPtr)entity.BaseAddress);

        public static int GenerateNewOne(CVector posn, uint arg1, byte arg2, uint arg3, uint arg4, bool arg5, IntPtr msg)
            => Memory.CallFunction<_GenerateFn>(0x4418C0)(posn, arg1, arg2, arg3, arg4, arg5, msg);

        public static int GetActualPickupIndex(int handle) => Memory.CallFunction<_IntIntFn>(0x43D360)(handle);
        public static bool GivePlayerGoodiesWithPickUpMI(ushort model, int plrIndex) => Memory.CallFunction<_GoodiesFn>(0x43D910)(model, plrIndex);
        public static void Init() => Memory.CallFunction<_NoArgVoidFn>(0x441D30)();
        public static bool IsPickUpPickedUp(int handle) => Memory.CallFunction<_IntBoolFn>(0x441880)(handle);
        public static void Load(IntPtr arg0, uint arg1) => Memory.CallFunction<_PtrUIntVoidFn>(0x43CF40)(arg0, arg1);
        public static int ModelForWeapon(eWeaponType weaponType) => Memory.CallFunction<_WeaponIntFn>(0x4418B0)(weaponType);
        public static void PassTime(uint time) => Memory.CallFunction<_UIntVoidFn>(0x43D8C0)(time);
        public static void RemoveAllPickupsOfACertainWeaponGroupWithNoAmmo(eWeaponType weaponType) => Memory.CallFunction<_WeaponIntFn>(0x43D240)(weaponType);
        public static void RemovePickUp(int handle) => Memory.CallFunction<_IntIntFn>(0x4417D0)(handle);
        public static void RemoveUnnecessaryPickups(ref CVector posn, float radius) => Memory.CallFunction<_RefVecFloatVoidFn>(0x43E4C0)(ref posn, radius);
        public static void RenderPickUpText() => Memory.CallFunction<_NoArgVoidFn>(0x43E5E0)();
        public static void Save(IntPtr arg0, IntPtr arg1) => Memory.CallFunction<_PtrPtrVoidFn>(0x43D0D0)(arg0, arg1);
        public static void Update() => Memory.CallFunction<_NoArgVoidFn>(0x441BB0)();
    }
}
