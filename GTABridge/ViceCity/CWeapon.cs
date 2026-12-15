using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CWeapon wrapper (Vice City 1.0 EN). Size: 0x18. Part of CPed's weapon slots. Offsets verified against plugin-sdk (CWeapon.h).</summary>
    public class CWeapon
    {
        /// <summary>Native sizeof(CWeapon).</summary>
        public const int Size = 0x18;

        public int BaseAddress;

        public CWeapon(IntPtr address) => BaseAddress = address.ToInt32();

        public CWeapon(int address) => BaseAddress = address;

        // --- Offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_eWeaponTypeOffset = 0x0;
        private const int m_eWeaponStateOffset = 0x4;
        private const int m_nAmmoInClipOffset = 0x8;
        private const int m_nAmmoTotalOffset = 0xC;
        private const int m_nNextShotTimeOffset = 0x10;
        private const int m_bAddRotOffsetOffset = 0x14;

        /// <summary>CWeapon::bPhotographHasBeenTaken @ 0xA10AF4.</summary>
        public const int PhotographHasBeenTakenAddress = 0xA10AF4;

        // --- Method addresses (VC 1.0 EN, thiscall) ---
        private const int FireAddr = 0x5D45E0;
        private const int FireFromCarAddr = 0x5D44E0;
        private const int FireMeleeAddr = 0x5D2CE0;
        private const int FireInstantHitAddr = 0x5D1140;
        private const int AddGunshellAddr = 0x5D0560;
        private const int DoBulletImpactAddr = 0x5CEE60;
        private const int FireShotgunAddr = 0x5CD340;
        private const int FireProjectileAddr = 0x5CCF90;
        private const int FireAreaEffectAddr = 0x5CCBB0;
        private const int LaserScopeDotAddr = 0x5CC9E0;
        private const int FireSniperAddr = 0x5CC730;
        private const int TakePhotographAddr = 0x5CC450;
        private const int FireM16_1stPersonAddr = 0x5CBFF0;
        private const int FireInstantHitFromCarAddr = 0x5CB0A0;
        private const int UpdateAddr = 0x5CA0B0;
        private const int InitialiseAddr = 0x5D4D00;
        private const int ShutdownAddr = 0x5D4C90;
        private const int HasWeaponAmmoToBeUsedAddr = 0x5C8AB0;
        private const int IsTypeMeleeAddr = 0x5C9B90;
        private const int IsType2HandedAddr = 0x5C9B50;
        private const int ReloadAddr = 0x5CA3C0;
        private const int InitialiseWeaponsAddr = 0x5D4DF0;
        private const int ShutdownWeaponsAddr = 0x5D4DD0;
        private const int UpdateWeaponsAddr = 0x5D4DB0;
        private const int AddGunFlashBigGunsAddr = 0x5D0740;
        private const int DoDoomAimingAddr = 0x5CAD20;
        private const int DoTankDoomAimingAddr = 0x5CA8B0;
        private const int DoDriveByAutoAimingAddr = 0x5CA400;
        private const int FireOneInstantHitRoundAddr = 0x5C9BB0;
        private const int MakePedsJumpAtShotAddr = 0x5C8C30;
        private const int BlowUpExplosiveThingsAddr = 0x5C8AE0;
        private const int CheckForShootingVehicleOccupantAddr = 0x5C8520;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisBoolFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisIntEntitySourceFn(IntPtr _this, IntPtr entity, IntPtr vecSourcePos);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisEntitySourceRefFn(IntPtr _this, IntPtr entity, ref CVector vecSourcePos);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisEntityRefSourceRefFn(IntPtr _this, IntPtr entity, ref CVector vecSourcePos);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisVehicleBoolBoolFn(IntPtr _this, IntPtr vehicle, bool lookLeft, bool lookRight);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisEntityFn(IntPtr _this, IntPtr entity);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisEntitySourceFloatFn(IntPtr _this, IntPtr entity, IntPtr vecSourcePos, float force);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisEntitySourceRefFloatFn(IntPtr _this, IntPtr entity, ref CVector vecSourcePos, float force);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisGunshellFn(IntPtr _this, IntPtr entity, ref CVector vecSourcePos, ref CVector2D vecDirection, float size);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisBulletImpactFn(IntPtr _this, IntPtr firingEntity, IntPtr collideEntity,
            ref CVector vecStart, ref CVector vecEnd, ref CColPoint colPoint, CVector2D vecAhead);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisLaserScopeDotFn(IntPtr _this, ref CVector vecPos, out float distance);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntPedFn(IntPtr _this, int audioEntityId, IntPtr ped);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisInitialiseFn(IntPtr _this, eWeaponType type, int ammoTotal);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _TwoVectorFn(CVector start, CVector end);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _EntityTwoRefVectorsFn(IntPtr entity, ref CVector start, ref CVector end);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _TwoEntitiesTwoRefVectorsFn(IntPtr first, IntPtr second, ref CVector start, ref CVector end);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _TwoRefVectorsIntFn(ref CVector start, ref CVector end, int damage);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PhysicalTwoRefVectorsFn(IntPtr firingEntity, ref CVector start, ref CVector end);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _EntityVoidFn(IntPtr thing);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CheckShootingOccupantFn(ref IntPtr collideEntity, ref CColPoint colPoint,
            eWeaponType type, ref CVector start, ref CVector end);


        /// <summary>Weapon type (eWeaponType).</summary>
        public eWeaponType WeaponType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eWeaponType)Memory.ReadUInt32(BaseAddress + m_eWeaponTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_eWeaponTypeOffset, (uint)value);
        }

        /// <summary>Weapon state.</summary>
        public eWeaponState WeaponState
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eWeaponState)Memory.ReadUInt32(BaseAddress + m_eWeaponStateOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_eWeaponStateOffset, (uint)value);
        }

        /// <summary>Ammo in the clip.</summary>
        public uint AmmoInClip
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nAmmoInClipOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nAmmoInClipOffset, value);
        }

        /// <summary>Total ammo (includes the magazine).</summary>
        public uint AmmoTotal
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nAmmoTotalOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nAmmoTotalOffset, value);
        }

        /// <summary>Time of the next shot (ms).</summary>
        public uint NextShotTime
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nNextShotTimeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nNextShotTimeOffset, value);
        }

        /// <summary>Add a rotation offset.</summary>
        public bool AddRotOffset
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bAddRotOffsetOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bAddRotOffsetOffset, value);
        }

        /// <summary>CWeapon::bPhotographHasBeenTaken (0xA10AF4).</summary>
        public static bool PhotographHasBeenTaken
        {
            get => Memory.Read1bBool(PhotographHasBeenTakenAddress);
            set => Memory.Write1bBool(PhotographHasBeenTakenAddress, value);
        }

        /// <summary>Does it have ammo to use?</summary>
        public bool HasWeaponAmmoToBeUsed() => Memory.CallFunction<_ThisBoolFn>(HasWeaponAmmoToBeUsedAddr)((IntPtr)BaseAddress);

        /// <summary>Is it a melee weapon?</summary>
        public bool IsTypeMelee() => Memory.CallFunction<_ThisBoolFn>(IsTypeMeleeAddr)((IntPtr)BaseAddress);

        /// <summary>Is it a two-handed weapon?</summary>
        public bool IsType2Handed() => Memory.CallFunction<_ThisBoolFn>(IsType2HandedAddr)((IntPtr)BaseAddress);

        /// <summary>Reloads the weapon.</summary>
        public void Reload() => Memory.CallFunction<_ThisVoidFn>(ReloadAddr)((IntPtr)BaseAddress);

        /// <summary>CWeapon::Initialise (0x5D4D00).</summary>
        public void Initialise(eWeaponType type, int ammoTotal)
            => Memory.CallFunction<_ThisInitialiseFn>(InitialiseAddr)((IntPtr)BaseAddress, type, ammoTotal);

        /// <summary>CWeapon::Shutdown (0x5D4C90).</summary>
        public void Shutdown() => Memory.CallFunction<_ThisVoidFn>(ShutdownAddr)((IntPtr)BaseAddress);

        /// <summary>CWeapon::Update (0x5CA0B0).</summary>
        public void Update(int audioEntityId, CPed ped)
            => Memory.CallFunction<_ThisIntPedFn>(UpdateAddr)((IntPtr)BaseAddress, audioEntityId,
                ped != null ? (IntPtr)ped.BaseAddress : IntPtr.Zero);

        /// <summary>CWeapon::Fire (0x5D45E0) with the source position computed from the entity.</summary>
        public bool Fire(CEntity firingEntity)
            => Memory.CallFunction<_ThisIntEntitySourceFn>(FireAddr)((IntPtr)BaseAddress, Ptr(firingEntity), IntPtr.Zero);

        /// <summary>CWeapon::Fire (0x5D45E0) from an explicit source position.</summary>
        public bool Fire(CEntity firingEntity, ref CVector sourcePos)
            => Memory.CallFunction<_ThisEntitySourceRefFn>(FireAddr)((IntPtr)BaseAddress, Ptr(firingEntity), ref sourcePos);

        /// <summary>CWeapon::FireFromCar (0x5D44E0): drive-by shot from a vehicle, looking left/right.</summary>
        public bool FireFromCar(CVehicle firingVehicle, bool lookLeft, bool lookRight)
            => Memory.CallFunction<_ThisVehicleBoolBoolFn>(FireFromCarAddr)((IntPtr)BaseAddress,
                Ptr(firingVehicle), lookLeft, lookRight);

        /// <summary>CWeapon::FireMelee (0x5D2CE0).</summary>
        public bool FireMelee(CEntity firingEntity, ref CVector sourcePos)
            => Memory.CallFunction<_ThisEntityRefSourceRefFn>(FireMeleeAddr)((IntPtr)BaseAddress,
                Ptr(firingEntity), ref sourcePos);

        /// <summary>CWeapon::FireInstantHit (0x5D1140) with the source position computed from the entity.</summary>
        public bool FireInstantHit(CEntity firingEntity)
            => Memory.CallFunction<_ThisIntEntitySourceFn>(FireInstantHitAddr)((IntPtr)BaseAddress,
                Ptr(firingEntity), IntPtr.Zero);

        /// <summary>CWeapon::FireInstantHit (0x5D1140) from an explicit source position.</summary>
        public bool FireInstantHit(CEntity firingEntity, ref CVector sourcePos)
            => Memory.CallFunction<_ThisEntitySourceRefFn>(FireInstantHitAddr)((IntPtr)BaseAddress,
                Ptr(firingEntity), ref sourcePos);

        /// <summary>CWeapon::FireShotgun (0x5CD340).</summary>
        public bool FireShotgun(CEntity firingEntity)
            => Memory.CallFunction<_ThisIntEntitySourceFn>(FireShotgunAddr)((IntPtr)BaseAddress,
                Ptr(firingEntity), IntPtr.Zero);

        /// <summary>CWeapon::FireShotgun (0x5CD340) from an explicit source position.</summary>
        public bool FireShotgun(CEntity firingEntity, ref CVector sourcePos)
            => Memory.CallFunction<_ThisEntitySourceRefFn>(FireShotgunAddr)((IntPtr)BaseAddress,
                Ptr(firingEntity), ref sourcePos);

        /// <summary>
        /// CWeapon::FireProjectile (0x5CCF90): launches a grenade, molotov or rocket. For the
        /// player, the native function only launches while the aiming camera is active
        /// (<c>Camera.Mode</c> set to <c>RocketLauncher</c>/<c>Sniper</c>/<c>M16</c> or their
        /// runabout variants); otherwise it returns false without spawning a projectile.
        /// </summary>
        public bool FireProjectile(CEntity firingEntity, float force)
            => Memory.CallFunction<_ThisEntitySourceFloatFn>(FireProjectileAddr)((IntPtr)BaseAddress,
                Ptr(firingEntity), IntPtr.Zero, force);

        /// <summary>
        /// CWeapon::FireProjectile (0x5CCF90) from an explicit source position. For the player,
        /// arm the aiming camera first (<c>Camera.Mode = CameraMode.RocketLauncher</c>) or the
        /// engine returns false without launching; non-player peds fire without that camera.
        /// </summary>
        public bool FireProjectile(CEntity firingEntity, ref CVector sourcePos, float force)
            => Memory.CallFunction<_ThisEntitySourceRefFloatFn>(FireProjectileAddr)((IntPtr)BaseAddress,
                Ptr(firingEntity), ref sourcePos, force);

        /// <summary>CWeapon::FireAreaEffect (0x5CCBB0): tear gas and similar area effects.</summary>
        public bool FireAreaEffect(CEntity firingEntity)
            => Memory.CallFunction<_ThisIntEntitySourceFn>(FireAreaEffectAddr)((IntPtr)BaseAddress,
                Ptr(firingEntity), IntPtr.Zero);

        /// <summary>CWeapon::FireAreaEffect (0x5CCBB0) from an explicit source position.</summary>
        public bool FireAreaEffect(CEntity firingEntity, ref CVector sourcePos)
            => Memory.CallFunction<_ThisEntitySourceRefFn>(FireAreaEffectAddr)((IntPtr)BaseAddress,
                Ptr(firingEntity), ref sourcePos);

        /// <summary>CWeapon::FireSniper (0x5CC730).</summary>
        public bool FireSniper(CEntity firingEntity)
            => Memory.CallFunction<_ThisEntityFn>(FireSniperAddr)((IntPtr)BaseAddress, Ptr(firingEntity));

        /// <summary>CWeapon::TakePhotograph (0x5CC450).</summary>
        public bool TakePhotograph(CEntity firingEntity)
            => Memory.CallFunction<_ThisEntityFn>(TakePhotographAddr)((IntPtr)BaseAddress, Ptr(firingEntity));

        /// <summary>CWeapon::FireM16_1stPerson (0x5CBFF0).</summary>
        public bool FireM16_1stPerson(CEntity firingEntity)
            => Memory.CallFunction<_ThisEntityFn>(FireM16_1stPersonAddr)((IntPtr)BaseAddress, Ptr(firingEntity));

        /// <summary>CWeapon::FireInstantHitFromCar (0x5CB0A0).</summary>
        public bool FireInstantHitFromCar(CVehicle firingVehicle, bool lookLeft, bool lookRight)
            => Memory.CallFunction<_ThisVehicleBoolBoolFn>(FireInstantHitFromCarAddr)((IntPtr)BaseAddress,
                Ptr(firingVehicle), lookLeft, lookRight);

        /// <summary>CWeapon::LaserScopeDot (0x5CC9E0).</summary>
        public bool LaserScopeDot(ref CVector position, out float distance)
            => Memory.CallFunction<_ThisLaserScopeDotFn>(LaserScopeDotAddr)((IntPtr)BaseAddress,
                ref position, out distance);

        /// <summary>CWeapon::AddGunshell (0x5D0560).</summary>
        public void AddGunshell(CEntity firingEntity, ref CVector sourcePos, ref CVector2D direction, float size)
            => Memory.CallFunction<_ThisGunshellFn>(AddGunshellAddr)((IntPtr)BaseAddress, Ptr(firingEntity),
                ref sourcePos, ref direction, size);

        /// <summary>CWeapon::DoBulletImpact (0x5CEE60).</summary>
        public void DoBulletImpact(CEntity firingEntity, CEntity collideEntity, ref CVector start, ref CVector end,
            ref CColPoint colPoint, CVector2D ahead)
            => Memory.CallFunction<_ThisBulletImpactFn>(DoBulletImpactAddr)((IntPtr)BaseAddress, Ptr(firingEntity),
                Ptr(collideEntity), ref start, ref end, ref colPoint, ahead);

        /// <summary>CWeapon::InitialiseWeapons (0x5D4DF0).</summary>
        public static void InitialiseWeapons() => Memory.CallFunction<_VoidFn>(InitialiseWeaponsAddr)();

        /// <summary>CWeapon::ShutdownWeapons (0x5D4DD0).</summary>
        public static void ShutdownWeapons() => Memory.CallFunction<_VoidFn>(ShutdownWeaponsAddr)();

        /// <summary>CWeapon::UpdateWeapons (0x5D4DB0).</summary>
        public static void UpdateWeapons() => Memory.CallFunction<_VoidFn>(UpdateWeaponsAddr)();

        /// <summary>CWeapon::AddGunFlashBigGuns (0x5D0740).</summary>
        public static void AddGunFlashBigGuns(CVector start, CVector end)
            => Memory.CallFunction<_TwoVectorFn>(AddGunFlashBigGunsAddr)(start, end);

        /// <summary>CWeapon::DoDoomAiming (0x5CAD20).</summary>
        public static void DoDoomAiming(CEntity firingEntity, ref CVector start, ref CVector end)
            => Memory.CallFunction<_EntityTwoRefVectorsFn>(DoDoomAimingAddr)(Ptr(firingEntity), ref start, ref end);

        /// <summary>CWeapon::DoTankDoomAiming (0x5CA8B0).</summary>
        public static void DoTankDoomAiming(CEntity firingEntity, CEntity targetEntity, ref CVector start, ref CVector end)
            => Memory.CallFunction<_TwoEntitiesTwoRefVectorsFn>(DoTankDoomAimingAddr)(Ptr(firingEntity),
                Ptr(targetEntity), ref start, ref end);

        /// <summary>CWeapon::DoDriveByAutoAiming (0x5CA400).</summary>
        public static void DoDriveByAutoAiming(CEntity firingEntity, CVehicle firingVehicle, ref CVector start, ref CVector end)
            => Memory.CallFunction<_TwoEntitiesTwoRefVectorsFn>(DoDriveByAutoAimingAddr)(Ptr(firingEntity),
                Ptr(firingVehicle), ref start, ref end);

        /// <summary>FireOneInstantHitRound (0x5C9BB0, cdecl): one instant-hit round between two points.</summary>
        public static void FireOneInstantHitRound(ref CVector start, ref CVector end, int damage)
            => Memory.CallFunction<_TwoRefVectorsIntFn>(FireOneInstantHitRoundAddr)(ref start, ref end, damage);

        /// <summary>
        /// <c>CWeapon::MakePedsJumpAtShot(CPhysical*, CVector*, CVector*)</c> (0x5C8C30):
        /// makes nearby peds react to a shot travelling from <paramref name="start"/> to
        /// <paramref name="end"/>.
        /// </summary>
        public static void MakePedsJumpAtShot(CPhysical firingEntity, ref CVector start, ref CVector end)
        {
            if (firingEntity == null || firingEntity.BaseAddress == 0 ||
                !Memory.IsViceCityImage())
                return;
            Memory.CallFunction<_PhysicalTwoRefVectorsFn>(MakePedsJumpAtShotAddr)(
                (IntPtr)firingEntity.BaseAddress, ref start, ref end);
        }

        /// <summary>
        /// <c>CWeapon::BlowUpExplosiveThings(CEntity*)</c> (0x5C8AE0): detonates the
        /// explosive entities affected by a blast centred on <paramref name="thing"/>.
        /// </summary>
        public static void BlowUpExplosiveThings(CEntity thing)
        {
            if (thing == null || thing.BaseAddress == 0 || !Memory.IsViceCityImage())
                return;
            Memory.CallFunction<_EntityVoidFn>(BlowUpExplosiveThingsAddr)((IntPtr)thing.BaseAddress);
        }

        /// <summary>
        /// <c>CWeapon::CheckForShootingVehicleOccupant(CEntity**, CColPoint*, eWeaponType, CVector const&amp;, CVector const&amp;)</c>
        /// (0x5C8520): if the bullet hit a vehicle, replaces the collided entity behind
        /// <paramref name="collideEntity"/> with the occupant when appropriate. The entity is
        /// passed as a pointer-to-pointer (<c>ref IntPtr</c>) exactly like the native signature.
        /// </summary>
        public static void CheckForShootingVehicleOccupant(ref IntPtr collideEntity, ref CColPoint colPoint,
            eWeaponType type, ref CVector start, ref CVector end)
        {
            if (!Memory.IsViceCityImage())
                return;
            Memory.CallFunction<_CheckShootingOccupantFn>(CheckForShootingVehicleOccupantAddr)(
                ref collideEntity, ref colPoint, type, ref start, ref end);
        }

        private static IntPtr Ptr(CEntity entity)
        {
            return entity != null ? (IntPtr)entity.BaseAddress : IntPtr.Zero;
        }

        private static IntPtr Ptr(CVehicle vehicle)
        {
            return vehicle != null ? (IntPtr)vehicle.BaseAddress : IntPtr.Zero;
        }
    }

    /// <summary>Weapon state (from plugin-sdk eWeaponState).</summary>
    public enum eWeaponState : uint
    {
        WEAPONSTATE_READY = 0,
        WEAPONSTATE_FIRING = 1,
        WEAPONSTATE_RELOADING = 2,
        WEAPONSTATE_OUT_OF_AMMO = 3
    }

    /// <summary>Weapon type (from plugin-sdk eWeaponType, VC).</summary>
    public enum eWeaponType : uint
    {
        WEAPONTYPE_UNARMED = 0,
        WEAPONTYPE_BRASSKNUCKLE = 1,
        WEAPONTYPE_SCREWDRIVER = 2,
        WEAPONTYPE_GOLFCLUB = 3,
        WEAPONTYPE_NIGHTSTICK = 4,
        WEAPONTYPE_KNIFE = 5,
        WEAPONTYPE_BASEBALLBAT = 6,
        WEAPONTYPE_HAMMER = 7,
        WEAPONTYPE_CLEAVER = 8,
        WEAPONTYPE_MACHETE = 9,
        WEAPONTYPE_KATANA = 10,
        WEAPONTYPE_CHAINSAW = 11,
        WEAPONTYPE_GRENADE = 12,
        WEAPONTYPE_DETONATOR_GRENADE = 13,
        WEAPONTYPE_TEARGAS = 14,
        WEAPONTYPE_MOLOTOV = 15,
        WEAPONTYPE_ROCKET = 16,
        WEAPONTYPE_PISTOL = 17,
        WEAPONTYPE_PYTHON = 18,
        WEAPONTYPE_SHOTGUN = 19,
        WEAPONTYPE_SPAS12_SHOTGUN = 20,
        WEAPONTYPE_STUBBY_SHOTGUN = 21,
        WEAPONTYPE_TEC9 = 22,
        WEAPONTYPE_UZI = 23,
        WEAPONTYPE_SILENCED_INGRAM = 24,
        WEAPONTYPE_MP5 = 25,
        WEAPONTYPE_M4 = 26,
        WEAPONTYPE_RUGER = 27,
        WEAPONTYPE_SNIPERRIFLE = 28,
        WEAPONTYPE_LASERSCOPE = 29,
        WEAPONTYPE_ROCKETLAUNCHER = 30,
        WEAPONTYPE_FLAMETHROWER = 31,
        WEAPONTYPE_M60 = 32,
        WEAPONTYPE_MINIGUN = 33,
        WEAPONTYPE_DETONATOR = 34,
        WEAPONTYPE_HELICANNON = 35,
        WEAPONTYPE_CAMERA = 36,
        WEAPONTYPE_PAD37 = 37,
        WEAPONTYPE_ARMOUR = 38,
        WEAPONTYPE_RAMMEDBYCAR = 39,
        WEAPONTYPE_RUNOVERBYCAR = 40,
        WEAPONTYPE_EXPLOSION = 41,
        WEAPONTYPE_UZI_DRIVEBY = 42,
        WEAPONTYPE_DROWNING = 43,
        WEAPONTYPE_FALL = 44,
        WEAPONTYPE_UNIDENTIFIED = 45,
        WEAPONTYPE_ANYMELEE = 46,
        WEAPONTYPE_ANYWEAPON = 47
    }
}
