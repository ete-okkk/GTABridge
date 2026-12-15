using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// tPickupMessage wrapper (Vice City 1.0 EN). Size: 0x1C. Layout verified against
    /// plugin-sdk (CPickups.h) and the VC 1.0 reverse-engineered source (reVC, Pickups.h).
    ///
    /// <para>
    /// It is the floating label the game draws over a pickup whose object asks for one
    /// (shops, property signs, bonus/cost values), not the aura colour of every pickup. The
    /// aura is chosen by <c>CPickups::DoPickUpEffects</c> from the pickup model, and
    /// <c>RenderPickUpText</c> only consumes this message; see <see cref="CPickups.RenderPickUpText"/>.
    /// </para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tPickupMessage
    {
        public const uint _Size = 0x1C;

        /// <summary>Screen-space position (pixels) computed by <c>CSprite::CalcScreenCoors</c>.</summary>
        public CVector2D Pos;       // 0x0
        public eWeaponType WeaponType; // 0x8
        /// <summary>Screen-space scale factor; <c>RenderPickUpText</c> divides it by 30.</summary>
        public CVector2D Scale;     // 0xC
        public CRGBA Color;         // 0x14
        /// <summary>Non-zero for an out-of-stock shop pickup.</summary>
        public byte OutOfStock;     // 0x18
        /// <summary>Clothing/quantity selector used by <c>RenderPickUpText</c>.</summary>
        public byte Quantity;       // 0x19
        /// <summary>Cost value shown as <c>$n</c>; zero when the message uses another field.</summary>
        public ushort Money;        // 0x1A
    }

    /// <summary>CPickup wrapper (Vice City 1.0 EN). Size: 0x34 . Layout and addresses verified against plugin-sdk (CPickups.h/.cpp).</summary>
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
        private const int bFlagsOffset = 0x30;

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

        /// <summary>
        /// Byte at 0x30. VC keeps two bit flags here: <c>m_bWasAmmoCollected</c> (bit 0) and
        /// <c>m_bWasControlMessageShown</c> (bit 1). The old <c>Effects</c> property read the
        /// whole byte as a <c>bool</c>, which silently cleared both flags when written.
        /// </summary>
        public byte Flags
        {
            get => Memory.ReadByte(BaseAddress + bFlagsOffset);
            set => Memory.WriteByte(BaseAddress + bFlagsOffset, value);
        }

        /// <summary>The weapon ammo of this pickup was already collected once.</summary>
        public bool WasAmmoCollected
        {
            get => (Flags & 1) != 0;
            set => Flags = value ? (byte)(Flags | 1) : (byte)(Flags & ~1);
        }

        /// <summary>The "press to collect" control message was already shown.</summary>
        public bool WasControlMessageShown
        {
            get => (Flags & 2) != 0;
            set => Flags = value ? (byte)(Flags | 2) : (byte)(Flags & ~2);
        }

        /// <summary>True while the slot holds a pickup the game will process.</summary>
        public bool IsActive => PickupType != 0;

        /// <summary>The pickup object, or <c>null</c> when the slot has none.</summary>
        public CObject ObjectWrapper
        {
            get
            {
                IntPtr pointer = Object;
                return pointer == IntPtr.Zero ? null : new CObject(pointer);
            }
        }

        /// <summary>The extra object used by weapon pickups, or <c>null</c>.</summary>
        public CObject ExtraObjectWrapper
        {
            get
            {
                IntPtr pointer = ExtraObject;
                return pointer == IntPtr.Zero ? null : new CObject(pointer);
            }
        }

        /// <summary>
        /// Returns the two object pointers and clears them from the slot. It is the safe way
        /// to take ownership of the objects a pickup generated: the game can reuse the slot
        /// without touching them later. The caller must delete them.
        /// </summary>
        public void DetachObjects(out IntPtr objectPointer, out IntPtr extraObjectPointer)
        {
            objectPointer = Object;
            extraObjectPointer = ExtraObject;
            Object = IntPtr.Zero;
            ExtraObject = IntPtr.Zero;
        }

        // --- Methods (thiscall) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _GiveObjectFn(IntPtr _this, ref IntPtr arg0, ref IntPtr arg1, int arg2, int arg3);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _UpdateFn(IntPtr _this, IntPtr player, IntPtr vehicle, int arg2);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        private static _GiveObjectFn _GiveUsAPickUpObjectStorage;
        private static _GiveObjectFn _GiveUsAPickUpObject =>
            _GiveUsAPickUpObjectStorage ?? (_GiveUsAPickUpObjectStorage = Memory.CallFunction<_GiveObjectFn>(0x43D3B0));
        private static _UpdateFn _UpdateStorage;
        private static _UpdateFn _Update =>
            _UpdateStorage ?? (_UpdateStorage = Memory.CallFunction<_UpdateFn>(0x440030));
        private static _ThisVoidFn _ConstructorStorage;
        private static _ThisVoidFn _Constructor =>
            _ConstructorStorage ?? (_ConstructorStorage = Memory.CallFunction<_ThisVoidFn>(0x441F30));

        /// <summary>CPickup::GiveUsAPickUpObject — 0x43D3B0.</summary>
        public int GiveUsAPickUpObject(ref IntPtr arg0, ref IntPtr arg1, int arg2, int arg3)
            => _GiveUsAPickUpObject((IntPtr)BaseAddress, ref arg0, ref arg1, arg2, arg3);

        /// <summary>CPickup::Update — 0x440030.</summary>
        public void Update(CPlayerPed player, CVehicle vehicle, int arg2)
            => _Update((IntPtr)BaseAddress, (IntPtr)player.BaseAddress, (IntPtr)vehicle.BaseAddress, arg2);

        /// <summary>CPickup::CPickup — 0x441F30.</summary>
        public void Construct() => _Constructor((IntPtr)BaseAddress);
    }

    /// <summary>CPickups wrapper (Vice City 1.0 EN). All static (cdecl) + globals. Addresses verified against plugin-sdk (CPickups.h/.cpp).</summary>
    public static class CPickups
    {
        // --- Globals ---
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

        /// <summary>
        /// Bounds-checked <see cref="GetPickUp"/>. It only validates the index; use
        /// <see cref="TryGetActive"/> when the caller needs a slot the game is processing.
        /// </summary>
        public static bool TryGet(int index, out CPickup pickup)
        {
            if (index < 0 || index >= MaxPickUps)
            {
                pickup = null;
                return false;
            }

            pickup = GetPickUp(index);
            return true;
        }

        /// <summary>Bounds-checked lookup of a slot whose <c>PickupType</c> is not NONE.</summary>
        public static bool TryGetActive(int index, out CPickup pickup)
        {
            return TryGet(index, out pickup) && pickup.IsActive;
        }

        // --- Functions (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecIntVoidFn(CVector posn, int arg1);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrVoidFn(IntPtr entity);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        private delegate int _GenerateFn(CVector posn, int modelId, byte pickupType, uint quantity,
                                         uint moneySpeed, [MarshalAs(UnmanagedType.U1)] bool highPriority,
                                         [MarshalAs(UnmanagedType.LPStr)] string textKey);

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

        /// <summary>
        /// <c>CPickups::GenerateNewOne</c> — 0x4418C0. Creates a pickup, owns its object and
        /// returns the handle used by the SCM (<c>[slot] | ([index] &lt;&lt; 16)</c>), or -1 when
        /// the table is full.
        ///
        /// <para>
        /// <paramref name="pickupType"/> is a <c>PickupType</c> value (see
        /// <c>GTABridge.Gameplay.PickupType</c>). <paramref name="textKey"/> is copied into the
        /// pickup (at most 7 characters + terminator); pass <c>null</c> for no text. The native
        /// function is cdecl and copies the string, so a managed string is safe here.
        /// </para>
        /// </summary>
        public static int GenerateNewOne(CVector position, int modelId, byte pickupType,
            uint quantity = 0, uint moneySpeed = 0, bool highPriority = false, string textKey = null)
            => Memory.CallFunction<_GenerateFn>(0x4418C0)(position, modelId, pickupType, quantity,
                moneySpeed, highPriority, textKey);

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
