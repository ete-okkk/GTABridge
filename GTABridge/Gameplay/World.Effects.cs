using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    public static partial class World
    {
        private static void ValidateRadius(float radius, string operation)
        {
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius <= 0f)
            {
                throw new GameplayException(
                    operation + ": radius " + radius + " must be a finite positive number.\n" +
                    "        Pass the effect radius in world units.");
            }
        }

        private static CVector ValidateEffectPoint(CVector point, string operation)
        {
            ValidateFinite(point, operation, "position");
            return point;
        }

        private static void ValidateCreator(Entity creator, string operation)
        {
            if (creator.IsValid && !creator.Exists)
                throw GameplayException.Stale("entity", operation + " creator");
        }

        /// <summary>
        /// Sets peds inside a sphere on fire through <c>CWorld.SetPedsOnFire</c> (0x4D4F30).
        /// <paramref name="creator"/> may be default (no creator); a stale bound entity throws.
        /// </summary>
        public static void SetPedsOnFire(CVector position, float radius, Entity creator = default(Entity))
        {
            const string Operation = "World.SetPedsOnFire";
            CVector point = ValidateEffectPoint(position, Operation);
            ValidateRadius(radius, Operation);
            ValidateCreator(creator, Operation);
            GameplayRuntime.EnsureGameThread();
            CEntity raw = ResolveEntity(creator, Operation);
            CWorld.SetPedsOnFire(point.X, point.Y, point.Z, radius, raw);
        }

        /// <summary>Sets cars inside a sphere on fire through <c>CWorld.SetCarsOnFire</c> (0x4D4C30).</summary>
        public static void SetCarsOnFire(CVector position, float radius, Entity creator = default(Entity))
        {
            const string Operation = "World.SetCarsOnFire";
            CVector point = ValidateEffectPoint(position, Operation);
            ValidateRadius(radius, Operation);
            ValidateCreator(creator, Operation);
            GameplayRuntime.EnsureGameThread();
            CEntity raw = ResolveEntity(creator, Operation);
            CWorld.SetCarsOnFire(point.X, point.Y, point.Z, radius, raw);
        }

        /// <summary>Makes peds inside a sphere choke through <c>CWorld.SetPedsChoking</c> (0x4D4D90).</summary>
        public static void SetPedsChoking(CVector position, float radius, Entity creator = default(Entity))
        {
            const string Operation = "World.SetPedsChoking";
            CVector point = ValidateEffectPoint(position, Operation);
            ValidateRadius(radius, Operation);
            ValidateCreator(creator, Operation);
            GameplayRuntime.EnsureGameThread();
            CEntity raw = ResolveEntity(creator, Operation);
            CWorld.SetPedsChoking(point.X, point.Y, point.Z, radius, raw);
        }

        /// <summary>
        /// Triggers a native world explosion through <c>CWorld.TriggerExplosion</c> (0x4D82D0),
        /// with an optional creator entity and the vehicle bomb timer flag. This is the
        /// entity-aware variant; <see cref="Explosion(CVector, ExplosionType)"/> remains the
        /// simple SCM opcode wrapper.
        /// </summary>
        public static void TriggerExplosion(CVector position, float radius, float visibleDistance,
            Entity creator = default(Entity), bool processVehicleBombTimer = false)
        {
            const string Operation = "World.TriggerExplosion";
            CVector point = ValidateEffectPoint(position, Operation);
            ValidateRadius(radius, Operation);
            if (float.IsNaN(visibleDistance) || float.IsInfinity(visibleDistance) || visibleDistance < 0f)
            {
                throw new GameplayException(
                    Operation + ": visibleDistance " + visibleDistance +
                    " must be a finite non-negative number.");
            }
            ValidateCreator(creator, Operation);
            GameplayRuntime.EnsureGameThread();
            CEntity raw = ResolveEntity(creator, Operation);
            CWorld.TriggerExplosion(ref point, radius, visibleDistance, raw, processVehicleBombTimer);
        }

        /// <summary>Uses the detonator through <c>CWorld.UseDetonator</c> (0x4D42F0).</summary>
        public static void UseDetonator(Entity creator = default(Entity))
        {
            const string Operation = "World.UseDetonator";
            ValidateCreator(creator, Operation);
            GameplayRuntime.EnsureGameThread();
            CEntity raw = ResolveEntity(creator, Operation);
            CWorld.UseDetonator(raw);
        }

        /// <summary>Extinguishes car fires in a sphere (<c>CWorld.ExtinguishAllCarFiresInArea</c>, 0x4D3480).</summary>
        public static void ExtinguishCarFires(CVector position, float radius)
        {
            const string Operation = "World.ExtinguishCarFires";
            CVector point = ValidateEffectPoint(position, Operation);
            ValidateRadius(radius, Operation);
            GameplayRuntime.EnsureGameThread();
            CWorld.ExtinguishAllCarFiresInArea(ref point, radius);
        }
    }
}
