using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Visits a live bullet. Return <c>false</c> to stop the scan early.</summary>
    public delegate bool BulletVisitor(Bullet bullet);

    /// <summary>
    /// A bullet in flight (<c>CBulletInfo::aBulletInfos</c>, 100 slots). The engine uses this
    /// table for the simulated rounds of weapons such as the M4 and the sniper rifle; each
    /// entry stores the weapon, creator, position, velocity, damage and the engine time at
    /// which it disappears.
    ///
    /// <para>
    /// Like <see cref="Projectile"/>, the value is a live view of a slot:
    /// <see cref="Exists"/> reads <c>CBulletInfo::m_bExists</c>. Use <see cref="Count"/>,
    /// <see cref="All"/>, <see cref="ForEach"/> or <see cref="TryGetAt"/> from the game thread,
    /// and <see cref="Spawn"/> to add a round without going through a ped's weapon.
    /// </para>
    /// </summary>
    public readonly struct Bullet : IEquatable<Bullet>
    {
        /// <summary>Number of slots in <c>CBulletInfo::aBulletInfos</c> (100).</summary>
        public const int MaxCount = CBulletInfo.MaxBulletInfos;

        private readonly bool _bound;
        private readonly int _generation;

        /// <summary>Slot in the global bullet table (0..99).</summary>
        public readonly int Index;

        private Bullet(int index)
        {
            Index = index;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        private CBulletInfo Raw()
        {
            return CBulletInfo.GetBulletInfo(Index);
        }

        /// <summary>True while this slot holds a bullet in the current world.</summary>
        public bool Exists
        {
            get
            {
                return _bound && Index >= 0 && Index < MaxCount &&
                    GameplayRuntime.IsCurrentWorld(_generation) && Raw().Exists;
            }
        }

        /// <summary>Weapon type that fired the bullet.</summary>
        public WeaponType Weapon
        {
            get { return Exists ? (WeaponType)(int)Raw().WeaponType : WeaponType.Unarmed; }
        }

        /// <summary>Current world position of the bullet.</summary>
        public CVector Position
        {
            get { return Exists ? Raw().Position : default(CVector); }
        }

        /// <summary>Velocity of the bullet in world units per game tick.</summary>
        public CVector Velocity
        {
            get { return Exists ? Raw().Velocity : default(CVector); }
        }

        /// <summary>Damage applied on impact (read from the weapon info when the bullet was created).</summary>
        public int Damage
        {
            get { return Exists ? Raw().Damage : 0; }
        }

        /// <summary>Engine time at which the bullet is removed (<c>m_nDestroyTime</c>).</summary>
        public uint DestroyTime
        {
            get { return Exists ? Raw().DestroyTime : 0u; }
        }

        /// <summary>
        /// Entity that fired the bullet, resolved from <c>m_pCreator</c>, or an invalid entity
        /// when there is none.
        /// </summary>
        public Entity Creator
        {
            get
            {
                if (!Exists)
                    return default(Entity);

                return GameplayRuntime.EntityFromPointer(Raw().Creator);
            }
        }

        /// <summary>Number of bullets in flight right now.</summary>
        public static int Count
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                int count = 0;
                for (int i = 0; i < MaxCount; i++)
                {
                    if (CBulletInfo.GetBulletInfo(i).Exists)
                        count++;
                }

                return count;
            }
        }

        /// <summary>
        /// A snapshot of every bullet in flight. It allocates one array per call: use it for a
        /// one-off query, not every frame.
        /// </summary>
        public static Bullet[] All()
        {
            GameplayRuntime.EnsureGameThread();
            var result = new List<Bullet>();
            for (int i = 0; i < MaxCount; i++)
            {
                Bullet bullet;
                if (TryGetAt(i, out bullet))
                    result.Add(bullet);
            }

            return result.ToArray();
        }

        /// <summary>
        /// Scans the table and calls <paramref name="visitor"/> for each live bullet until it
        /// returns <c>false</c>. It does not allocate per bullet; the visitor is the only
        /// delegate. Returns how many bullets were visited.
        /// </summary>
        public static int ForEach(BulletVisitor visitor)
        {
            if (visitor == null)
                throw new ArgumentNullException(nameof(visitor));

            GameplayRuntime.EnsureGameThread();
            int visited = 0;
            for (int i = 0; i < MaxCount; i++)
            {
                Bullet bullet;
                if (!TryGetAt(i, out bullet))
                    continue;

                visited++;
                if (!visitor(bullet))
                    break;
            }

            return visited;
        }

        /// <summary>Wraps a slot index (0..99); out of range returns an invalid value.</summary>
        public static Bullet At(int index)
        {
            GameplayRuntime.EnsureGameThread();
            return index >= 0 && index < MaxCount ? new Bullet(index) : default(Bullet);
        }

        /// <summary>Wraps a slot index and reports whether it currently holds a live bullet.</summary>
        public static bool TryGetAt(int index, out Bullet bullet)
        {
            bullet = default(Bullet);
            if (index < 0 || index >= MaxCount)
                return false;

            GameplayRuntime.EnsureGameThread();
            if (!CBulletInfo.GetBulletInfo(index).Exists)
                return false;

            bullet = new Bullet(index);
            return true;
        }

        /// <summary>
        /// Adds a bullet to <c>CBulletInfo::aBulletInfos</c> through
        /// <c>CBulletInfo::AddBullet</c> (0x5C47C0). Returns false when the 100-slot table is
        /// full. <paramref name="creator"/> must be a live entity; the weapon must be a real
        /// weapon type (1..36).
        /// </summary>
        public static bool Spawn(Entity creator, WeaponType weapon, CVector position, CVector velocity)
        {
            if (!creator.IsValid || !creator.Exists)
            {
                throw new GameplayException(
                    "Bullet.Spawn: the creator entity is not valid.\n" +
                    "        Pass a live entity (for example Entity.FromPed(Player.Local.Ped)).");
            }

            int weaponId = (int)weapon;
            if (weaponId < 1 || weaponId > 36)
            {
                throw new GameplayException(
                    "Bullet.Spawn: weapon " + weapon + " (" + weaponId + ") is not a weapon in the " +
                    "aWeaponInfo table.\n" +
                    "        Use a real weapon such as Pistol(17), M4(26) or Sniper(28).");
            }

            if (!IsFinite(position) || !IsFinite(velocity))
            {
                throw new GameplayException(
                    "Bullet.Spawn: the position or velocity contains NaN or infinity.\n" +
                    "        Pass finite world coordinates and a velocity in units per tick.");
            }

            GameplayRuntime.EnsureGameThread();
            IntPtr pointer = GameplayRuntime.PointerFor(creator);
            if (pointer == IntPtr.Zero)
                throw GameplayException.Stale("entity", "Bullet.Spawn");

            return CBulletInfo.TryAddBullet(new CEntity(pointer), (eWeaponType)weaponId, position, velocity);
        }

        private static bool IsFinite(CVector value)
        {
            return !float.IsNaN(value.X) && !float.IsInfinity(value.X) &&
                !float.IsNaN(value.Y) && !float.IsInfinity(value.Y) &&
                !float.IsNaN(value.Z) && !float.IsInfinity(value.Z);
        }

        public bool Equals(Bullet other)
        {
            return _bound == other._bound && _generation == other._generation && Index == other.Index;
        }

        public override bool Equals(object obj)
        {
            return obj is Bullet other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Index;
        }

        public static bool operator ==(Bullet a, Bullet b) => a.Equals(b);
        public static bool operator !=(Bullet a, Bullet b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "Bullet(" + Index + ")" : "Bullet(invalid)";
        }
    }
}
