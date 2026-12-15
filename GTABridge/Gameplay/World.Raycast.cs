using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Flags for the detailed world queries (<see cref="World.Raycast"/>,
    /// <see cref="World.RaycastVertical"/> and <see cref="World.TestSphere"/>). The first four
    /// select what the line/sphere collides with; the rest toggle the engine options.
    /// </summary>
    [Flags]
    public enum RaycastFlags
    {
        None = 0,
        Buildings = 1 << 0,
        Vehicles = 1 << 1,
        Peds = 1 << 2,
        Objects = 1 << 3,
        Dummies = 1 << 4,
        SeeThrough = 1 << 5,
        CameraIgnore = 1 << 6,
        ShootThrough = 1 << 7,

        /// <summary>Buildings, vehicles, peds and objects.</summary>
        Solid = Buildings | Vehicles | Peds | Objects,

        /// <summary>Solid + dummies and the camera-ignore option (the usual gameplay query).</summary>
        Default = Solid | Dummies | CameraIgnore,

        /// <summary>Every defined bit.</summary>
        All = Buildings | Vehicles | Peds | Objects | Dummies | SeeThrough | CameraIgnore | ShootThrough
    }

    /// <summary>
    /// Result of <see cref="World.Raycast"/>, <see cref="World.RaycastVertical"/> and
    /// <see cref="World.TestSphere"/> (hit = false for a miss or a sphere that hit nothing).
    /// </summary>
    public readonly struct RaycastHit
    {
        /// <summary>True when the native query found a collision.</summary>
        public readonly bool Hit;

        /// <summary>World point where the line/sphere touched the collider.</summary>
        public readonly CVector Point;

        /// <summary>Surface normal at the collision point.</summary>
        public readonly CVector Normal;

        /// <summary>Primary surface/material id (<c>CColPoint::m_nSurfaceTypeA</c>).</summary>
        public readonly byte SurfaceType;

        /// <summary>Secondary surface/material id (<c>CColPoint::m_nSurfaceTypeB</c>).</summary>
        public readonly byte SurfaceTypeB;

        /// <summary>Primary piece/body-part id (<c>CColPoint::m_nPieceTypeA</c>).</summary>
        public readonly byte PieceType;

        /// <summary>Secondary piece/body-part id (<c>CColPoint::m_nPieceTypeB</c>).</summary>
        public readonly byte PieceTypeB;

        /// <summary>Resolved entity when the hit entity is in the ped/vehicle/object pool.</summary>
        public readonly Entity Entity;

        /// <summary>Raw <c>CEntity*</c> returned by the engine (may also be a building).</summary>
        public readonly IntPtr EntityPointer;

        /// <summary>Distance from the ray origin to <see cref="Point"/>.</summary>
        public readonly float Distance;

        internal RaycastHit(bool hit, CVector point, CVector normal,
            byte surfaceType, byte surfaceTypeB, byte pieceType, byte pieceTypeB,
            Entity entity, IntPtr entityPointer, float distance)
        {
            Hit = hit;
            Point = point;
            Normal = normal;
            SurfaceType = surfaceType;
            SurfaceTypeB = surfaceTypeB;
            PieceType = pieceType;
            PieceTypeB = pieceTypeB;
            Entity = entity;
            EntityPointer = entityPointer;
            Distance = distance;
        }

        /// <summary>Alias of <see cref="SurfaceType"/> for readability.</summary>
        public byte Material { get { return SurfaceType; } }

        public override string ToString()
        {
            return Hit
                ? "Hit(" + Point + ", surface " + SurfaceType + ", entity " + Entity +
                    ", distance " + Distance.ToString("0.###",
                        System.Globalization.CultureInfo.InvariantCulture) + ")"
                : "Miss";
        }
    }

    public static partial class World
    {
        internal static void ValidateFinite(CVector value, string operation, string parameter)
        {
            if (float.IsNaN(value.X) || float.IsInfinity(value.X) ||
                float.IsNaN(value.Y) || float.IsInfinity(value.Y) ||
                float.IsNaN(value.Z) || float.IsInfinity(value.Z))
            {
                throw new GameplayException(
                    operation + ": " + parameter + " contains NaN or infinity.\n" +
                    "        Pass finite world coordinates, such as Player.Local.Position.");
            }
        }

        internal static void ValidateRaycastFlags(RaycastFlags flags, string operation)
        {
            if ((flags & ~RaycastFlags.All) != 0)
            {
                throw new GameplayException(
                    operation + ": unknown RaycastFlags bits 0x" + ((int)flags).ToString("X") + ".\n" +
                    "        Use the RaycastFlags members (Buildings, Vehicles, Peds, Objects, " +
                    "Dummies, SeeThrough, CameraIgnore, ShootThrough).");
            }
        }

        internal static CEntity ResolveEntity(Entity entity, string operation)
        {
            if (!entity.IsValid)
                return null;
            if (!entity.Exists)
                throw GameplayException.Stale("entity", operation);
            switch (entity.Kind)
            {
                case EntityKind.Ped: return entity.AsPed().Raw;
                case EntityKind.Car: return entity.AsCar().Raw;
                case EntityKind.Object: return entity.AsObject().Raw;
                default: return null;
            }
        }

        /// <summary>
        /// Detailed line-of-sight query over <c>CWorld.ProcessLineOfSight</c> (0x4D92D0): returns
        /// the collision point, normal, surface/piece ids, hit entity and distance. Validates
        /// the game thread, finite endpoints and the <see cref="RaycastFlags"/> mask before
        /// touching the world. A zero-length ray returns a miss.
        /// </summary>
        public static RaycastHit Raycast(CVector origin, CVector target,
            RaycastFlags flags = RaycastFlags.Default)
        {
            const string Operation = "World.Raycast";
            ValidateRaycastFlags(flags, Operation);
            ValidateFinite(origin, Operation, "origin");
            ValidateFinite(target, Operation, "target");
            GameplayRuntime.EnsureGameThread();

            if (DistanceSquared(origin, target) <= 0f)
                return default(RaycastHit);

            CVector from = origin;
            CVector to = target;
            CColPoint col = default(CColPoint);
            IntPtr entityPointer = IntPtr.Zero;
            bool hit = CWorld.ProcessLineOfSight(ref from, ref to, ref col, ref entityPointer,
                (flags & RaycastFlags.Buildings) != 0,
                (flags & RaycastFlags.Vehicles) != 0,
                (flags & RaycastFlags.Peds) != 0,
                (flags & RaycastFlags.Objects) != 0,
                (flags & RaycastFlags.Dummies) != 0,
                (flags & RaycastFlags.SeeThrough) != 0,
                (flags & RaycastFlags.CameraIgnore) != 0,
                (flags & RaycastFlags.ShootThrough) != 0);
            if (!hit)
                return default(RaycastHit);

            CVector point = col.m_vecPoint;
            float distance = (float)Math.Sqrt(DistanceSquared(origin, point));
            return new RaycastHit(true, point, col.m_vNormal,
                col.m_nSurfaceTypeA, col.m_nSurfaceTypeB,
                col.m_nPieceTypeA, col.m_nPieceTypeB,
                GameplayRuntime.EntityFromPointer(entityPointer), entityPointer, distance);
        }

        /// <summary>Alias of <see cref="Raycast(CVector, CVector, RaycastFlags)"/>.</summary>
        public static RaycastHit Trace(CVector origin, CVector target,
            RaycastFlags flags = RaycastFlags.Default)
        {
            return Raycast(origin, target, flags);
        }

        /// <summary>
        /// Vertical world probe over <c>CWorld.ProcessVerticalLine</c> (0x4D8B00). Validates the
        /// game thread, finite origin, a finite positive distance and the flags mask.
        /// </summary>
        public static RaycastHit RaycastVertical(CVector origin, float distance,
            RaycastFlags flags = RaycastFlags.Default)
        {
            const string Operation = "World.RaycastVertical";
            ValidateRaycastFlags(flags, Operation);
            ValidateFinite(origin, Operation, "origin");
            if (float.IsNaN(distance) || float.IsInfinity(distance) || distance <= 0f)
            {
                throw new GameplayException(
                    Operation + ": distance " + distance + " must be a finite positive number.\n" +
                    "        Pass the vertical probe length in world units.");
            }
            GameplayRuntime.EnsureGameThread();

            CVector from = origin;
            // CWorld::ProcessVerticalLine takes the ending Z coordinate, not a distance.
            float targetZ = origin.Z - distance;
            CColPoint col = default(CColPoint);
            IntPtr entityPointer = IntPtr.Zero;
            bool hit = CWorld.ProcessVerticalLine(ref from, targetZ, ref col, ref entityPointer,
                (flags & RaycastFlags.Buildings) != 0,
                (flags & RaycastFlags.Vehicles) != 0,
                (flags & RaycastFlags.Peds) != 0,
                (flags & RaycastFlags.Objects) != 0,
                (flags & RaycastFlags.Dummies) != 0,
                (flags & RaycastFlags.SeeThrough) != 0,
                IntPtr.Zero);
            if (!hit)
                return default(RaycastHit);

            CVector point = col.m_vecPoint;
            float hitDistance = (float)Math.Sqrt(DistanceSquared(origin, point));
            return new RaycastHit(true, point, col.m_vNormal,
                col.m_nSurfaceTypeA, col.m_nSurfaceTypeB,
                col.m_nPieceTypeA, col.m_nPieceTypeB,
                GameplayRuntime.EntityFromPointer(entityPointer), entityPointer, hitDistance);
        }

        /// <summary>Alias of <see cref="RaycastVertical(CVector, float, RaycastFlags)"/>.</summary>
        public static RaycastHit TraceVertical(CVector origin, float distance,
            RaycastFlags flags = RaycastFlags.Default)
        {
            return RaycastVertical(origin, distance, flags);
        }

        /// <summary>
        /// Sphere overlap over <c>CWorld.TestSphereAgainstWorld</c> (0x4D3F40): returns the first
        /// collided entity resolved through the pools, or an invalid entity when nothing was
        /// hit (or the hit is a world building outside the three entity pools).
        /// </summary>
        public static Entity TestSphere(CVector center, float radius,
            RaycastFlags flags = RaycastFlags.Default, Entity ignoreEntity = default(Entity))
        {
            const string Operation = "World.TestSphere";
            ValidateRaycastFlags(flags, Operation);
            ValidateFinite(center, Operation, "center");
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius <= 0f)
            {
                throw new GameplayException(
                    Operation + ": radius " + radius + " must be a finite positive number.\n" +
                    "        Pass the sphere radius in world units.");
            }
            GameplayRuntime.EnsureGameThread();

            CEntity ignore = ResolveEntity(ignoreEntity, Operation);
            CEntity hit = CWorld.TestSphereAgainstWorld(center, radius, ignore,
                (flags & RaycastFlags.Buildings) != 0,
                (flags & RaycastFlags.Vehicles) != 0,
                (flags & RaycastFlags.Peds) != 0,
                (flags & RaycastFlags.Objects) != 0,
                (flags & RaycastFlags.Dummies) != 0,
                (flags & RaycastFlags.SeeThrough) != 0);
            return hit == null || hit.BaseAddress == 0
                ? default(Entity)
                : GameplayRuntime.EntityFromPointer((IntPtr)hit.BaseAddress);
        }
    }
}
