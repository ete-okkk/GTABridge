using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Read-only snapshot of one entry of the game's <c>aWeaponInfo</c> table
    /// (<see cref="CWeaponInfo"/>, 37 entries, weapons 0..36). It is a copy: editing the table
    /// requires the low-level <see cref="CWeaponInfo"/> wrapper.
    /// </summary>
    public readonly struct WeaponStats
    {
        /// <summary>Weapon type this snapshot was read for.</summary>
        public readonly WeaponType Type;

        /// <summary>Fire type (melee, instant hit, projectile, area effect, camera, use).</summary>
        public readonly eWeaponFire FireType;

        /// <summary>Range in metres.</summary>
        public readonly float Range;

        /// <summary>Firing rate (milliseconds between shots).</summary>
        public readonly uint FiringRate;

        /// <summary>Reload time (milliseconds).</summary>
        public readonly uint ReloadTime;

        /// <summary>Ammunition per clip.</summary>
        public readonly uint Ammunition;

        /// <summary>Damage per shot.</summary>
        public readonly uint Damage;

        /// <summary>Projectile speed.</summary>
        public readonly float Speed;

        /// <summary>Explosion radius (explosives).</summary>
        public readonly float Radius;

        /// <summary>Projectile lifetime.</summary>
        public readonly float Lifespan;

        /// <summary>Spread/accuracy value.</summary>
        public readonly float Spread;

        /// <summary>Fire offset relative to the ped/vehicle.</summary>
        public readonly CVector FireOffset;

        /// <summary>Animation id played while firing.</summary>
        public readonly int AnimToPlay;

        /// <summary>Weapon model id.</summary>
        public readonly int ModelId;

        /// <summary>Second model id (dual wield, etc.).</summary>
        public readonly int Model2Id;

        /// <summary>Raw weapon flags bitfield.</summary>
        public readonly uint WeaponFlags;

        /// <summary>Weapon slot (0..9).</summary>
        public readonly uint WeaponSlot;

        internal WeaponStats(WeaponType type, CWeaponInfo info)
        {
            Type = type;
            FireType = info.WeaponFire;
            Range = info.Range;
            FiringRate = info.FiringRate;
            ReloadTime = info.ReloadTime;
            Ammunition = info.Ammunition;
            Damage = info.Damage;
            Speed = info.Speed;
            Radius = info.Radius;
            Lifespan = info.Lifespan;
            Spread = info.Spread;
            FireOffset = info.FireOffset;
            AnimToPlay = info.AnimToPlay;
            ModelId = info.ModelId;
            Model2Id = info.Model2Id;
            WeaponFlags = info.WeaponFlags;
            WeaponSlot = info.WeaponSlot;
        }

        public bool IsMelee { get { return FireType == eWeaponFire.WEAPON_FIRE_MELEE; } }
        public bool IsInstantHit { get { return FireType == eWeaponFire.WEAPON_FIRE_INSTANT_HIT; } }
        public bool IsProjectile { get { return FireType == eWeaponFire.WEAPON_FIRE_PROJECTILE; } }

        public override string ToString()
        {
            return Type + " (" + FireType + ", damage " + Damage + ", range " +
                Range.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) +
                ", slot " + WeaponSlot + ")";
        }
    }

    public static partial class Weapon
    {
        /// <summary>Highest real <c>aWeaponInfo</c> index (Camera = 36).</summary>
        private const int LastWeaponType = 36;

        internal static void ValidateWeaponType(WeaponType weaponType, string operation)
        {
            if ((int)weaponType < 0 || (int)weaponType > LastWeaponType)
            {
                throw new GameplayException(
                    operation + ": weapon type " + weaponType + " is not in the aWeaponInfo table " +
                    "(0..36).\n" +
                    "        Health, Armour and the damage-only types (37..47) have no " +
                    "aWeaponInfo entry. Use WeaponType.Unarmed..Camera or Weapon.TryGetInfo.");
            }
        }

        /// <summary>
        /// Read-only metadata of a weapon from <c>aWeaponInfo</c>. Throws
        /// <see cref="GameplayException"/> for non-weapon enum values (37..47).
        /// </summary>
        public static WeaponStats Info(WeaponType weaponType)
        {
            GameplayRuntime.EnsureGameThread();
            ValidateWeaponType(weaponType, "Weapon.Info");
            CWeaponInfo info = CWeaponInfo.GetWeaponInfo((eWeaponType)(int)weaponType);
            if (info == null)
                throw new GameplayException(
                    "Weapon.Info: aWeaponInfo returned no entry for " + weaponType + ".");
            return new WeaponStats(weaponType, info);
        }

        /// <summary>Non-throwing form of <see cref="Info(WeaponType)"/> (also rejects bad enum values).</summary>
        public static bool TryGetInfo(WeaponType weaponType, out WeaponStats stats)
        {
            stats = default(WeaponStats);
            GameplayRuntime.EnsureGameThread();
            if ((int)weaponType < 0 || (int)weaponType > LastWeaponType)
                return false;
            CWeaponInfo info = CWeaponInfo.GetWeaponInfo((eWeaponType)(int)weaponType);
            if (info == null)
                return false;
            stats = new WeaponStats(weaponType, info);
            return true;
        }

        /// <summary>Typed fire type of a weapon (<see cref="WeaponStats.FireType"/>).</summary>
        public static eWeaponFire GetFireType(WeaponType weaponType)
        {
            return Info(weaponType).FireType;
        }

        /// <summary>
        /// Maps a weapon.dat fire-type name (for example <c>"INSTANT_HIT"</c>) through
        /// <c>CWeaponInfo::FindWeaponFireType</c> (0x5D5170). Empty/null names throw.
        /// </summary>
        public static eWeaponFire GetFireType(string name)
        {
            const string Operation = "Weapon.GetFireType";
            if (string.IsNullOrEmpty(name))
                throw new GameplayException(
                    Operation + ": the fire-type name is null or empty.\n" +
                    "        Pass a weapon.dat fire type such as \"MELEE\", \"INSTANT_HIT\" " +
                    "or \"PROJECTILE\".");
            GameplayRuntime.EnsureGameThread();
            return CWeaponInfo.FindWeaponFireType(name);
        }
    }
}
