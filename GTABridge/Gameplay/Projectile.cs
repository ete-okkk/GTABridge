using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Visits a live projectile. Return <c>false</c> to stop the scan early.</summary>
    public delegate bool ProjectileVisitor(Projectile projectile);

    /// <summary>
    /// A projectile in flight (<c>CProjectileInfo::ms_apProjectile</c>, 32 slots). It is a live
    /// view of one slot of the native table: <see cref="Exists"/> reads
    /// <c>CProjectileInfo::m_bInUse</c>, so it turns false as soon as the projectile explodes or
    /// is removed by the game or <see cref="RemoveAll"/>.
    ///
    /// <para>
    /// Use <see cref="Count"/>, <see cref="All"/>, <see cref="ForEach"/> or
    /// <see cref="TryGetAt"/> from the game thread. The slot index is stable only while the
    /// world lives; a save load invalidates the value.
    /// </para>
    /// </summary>
    public readonly struct Projectile : IEquatable<Projectile>
    {
        /// <summary>Number of slots in <c>CProjectileInfo::ms_apProjectile</c> (32).</summary>
        public const int MaxCount = CProjectileInfo.MaxProjectiles;

        private readonly bool _bound;
        private readonly int _generation;

        /// <summary>Slot in the global projectile table (0..31).</summary>
        public readonly int Index;

        private Projectile(int index)
        {
            Index = index;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        private CProjectileInfo Raw()
        {
            return CProjectileInfo.GetByIndex(Index);
        }

        /// <summary>True while this slot holds an active projectile in the current world.</summary>
        public bool Exists
        {
            get
            {
                return _bound && Index >= 0 && Index < MaxCount &&
                    GameplayRuntime.IsCurrentWorld(_generation) && Raw().InUse;
            }
        }

        /// <summary>Weapon type of the projectile (grenade, molotov, rocket...).</summary>
        public WeaponType Weapon
        {
            get { return Exists ? (WeaponType)Raw().WeaponId : WeaponType.Unarmed; }
        }

        /// <summary>Current world position of the projectile.</summary>
        public CVector Position
        {
            get { return Exists ? Raw().Position : default(CVector); }
        }

        /// <summary>Time left before the projectile detonates or expires (engine timer).</summary>
        public uint Timer
        {
            get { return Exists ? Raw().Timer : 0u; }
        }

        /// <summary>
        /// Entity that fired the projectile, resolved from <c>CProjectileInfo::m_pSource</c>,
        /// or an invalid entity when there is none.
        /// </summary>
        public Entity Source
        {
            get
            {
                if (!Exists)
                    return default(Entity);

                return GameplayRuntime.EntityFromPointer(Raw().Source);
            }
        }

        /// <summary>Number of projectiles in flight right now.</summary>
        public static int Count
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                int count = 0;
                for (int i = 0; i < MaxCount; i++)
                {
                    if (CProjectileInfo.GetByIndex(i).InUse)
                        count++;
                }

                return count;
            }
        }

        /// <summary>
        /// A snapshot of every projectile in flight. It allocates one array per call: use it
        /// for a one-off query, not every frame.
        /// </summary>
        public static Projectile[] All()
        {
            GameplayRuntime.EnsureGameThread();
            var result = new List<Projectile>();
            for (int i = 0; i < MaxCount; i++)
            {
                Projectile projectile;
                if (TryGetAt(i, out projectile))
                    result.Add(projectile);
            }

            return result.ToArray();
        }

        /// <summary>
        /// Scans the table and calls <paramref name="visitor"/> for each live projectile until it
        /// returns <c>false</c>. It does not allocate per projectile; the visitor is the only
        /// delegate. Returns how many projectiles were visited.
        /// </summary>
        public static int ForEach(ProjectileVisitor visitor)
        {
            if (visitor == null)
                throw new ArgumentNullException(nameof(visitor));

            GameplayRuntime.EnsureGameThread();
            int visited = 0;
            for (int i = 0; i < MaxCount; i++)
            {
                Projectile projectile;
                if (!TryGetAt(i, out projectile))
                    continue;

                visited++;
                if (!visitor(projectile))
                    break;
            }

            return visited;
        }

        /// <summary>Wraps a slot index (0..31); out of range returns an invalid value.</summary>
        public static Projectile At(int index)
        {
            GameplayRuntime.EnsureGameThread();
            return index >= 0 && index < MaxCount ? new Projectile(index) : default(Projectile);
        }

        /// <summary>Wraps a slot index and reports whether it currently holds a live projectile.</summary>
        public static bool TryGetAt(int index, out Projectile projectile)
        {
            projectile = default(Projectile);
            if (index < 0 || index >= MaxCount)
                return false;

            GameplayRuntime.EnsureGameThread();
            if (!CProjectileInfo.GetByIndex(index).InUse)
                return false;

            projectile = new Projectile(index);
            return true;
        }

        /// <summary>
        /// Launches a projectile from <paramref name="source"/> at <paramref name="position"/>
        /// with the given <paramref name="power"/> through
        /// <c>CProjectileInfo::AddProjectile</c> (0x5C7250). Only the projectile weapons are
        /// accepted: grenade, detonator grenade, tear gas, molotov and rocket. Returns false
        /// when the native table has no free slot.
        /// </summary>
        public static bool Spawn(Entity source, WeaponType weapon, CVector position, float power)
        {
            if (!source.IsValid || !source.Exists)
            {
                throw new GameplayException(
                    "Projectile.Spawn: the source entity is not valid.\n" +
                    "        Pass a live entity (for example Entity.FromPed(Player.Local.Ped)).");
            }

            if (!IsProjectileWeapon(weapon))
            {
                throw new GameplayException(
                    "Projectile.Spawn: weapon " + weapon + " is not a projectile weapon.\n" +
                    "        Use Grenade(12), DetonatorGrenade(13), Teargas(14), Molotov(15) or Rocket(16).");
            }

            if (float.IsNaN(power) || float.IsInfinity(power) || power < 0f)
            {
                throw new GameplayException(
                    "Projectile.Spawn: power " + power + " is not a valid force.\n" +
                    "        Pass a finite value >= 0 (1.0 is the normal launch force).");
            }

            GameplayRuntime.EnsureGameThread();
            IntPtr pointer = GameplayRuntime.PointerFor(source);
            if (pointer == IntPtr.Zero)
                throw GameplayException.Stale("entity", "Projectile.Spawn");

            return CProjectileInfo.AddProjectile(new CEntity(pointer), (eWeaponType)(int)weapon, position, power);
        }

        private static bool IsProjectileWeapon(WeaponType weapon)
        {
            return weapon == WeaponType.Grenade || weapon == WeaponType.DetonatorGrenade ||
                weapon == WeaponType.Teargas || weapon == WeaponType.Molotov ||
                weapon == WeaponType.Rocket;
        }

        /// <summary>Removes every projectile in flight (<c>CProjectileInfo::RemoveAllProjectiles</c>).</summary>
        public static void RemoveAll()
        {
            GameplayRuntime.EnsureGameThread();
            CProjectileInfo.RemoveAllProjectiles();
        }

        /// <summary>Removes the detonator projectiles (<c>CProjectileInfo::RemoveDetonatorProjectiles</c>).</summary>
        public static void RemoveDetonators()
        {
            GameplayRuntime.EnsureGameThread();
            CProjectileInfo.RemoveDetonatorProjectiles();
        }

        public bool Equals(Projectile other)
        {
            return _bound == other._bound && _generation == other._generation && Index == other.Index;
        }

        public override bool Equals(object obj)
        {
            return obj is Projectile other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Index;
        }

        public static bool operator ==(Projectile a, Projectile b) => a.Equals(b);
        public static bool operator !=(Projectile a, Projectile b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "Projectile(" + Index + ")" : "Projectile(invalid)";
        }
    }
}
