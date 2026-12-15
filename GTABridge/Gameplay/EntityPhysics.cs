using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Easy-layer forces, impulses and attachment for <see cref="Ped"/>.</summary>
    public readonly partial struct Ped
    {
        /// <summary>Applies a physical force through <c>CPhysical::ApplyMoveForce</c> (the engine divides by Mass).</summary>
        public void ApplyForce(CVector force)
        {
            const string Operation = "Ped.ApplyForce";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            World.ValidateFinite(force, Operation, "force");
            Raw.ApplyMoveForce(force);
        }

        /// <summary>Applies a physical force (x, y, z).</summary>
        public void ApplyForce(float x, float y, float z) => ApplyForce(new CVector(x, y, z));

        /// <summary>Adds an instantaneous velocity change to <see cref="Velocity"/> (engine units per frame).</summary>
        public void ApplyImpulse(CVector impulse)
        {
            const string Operation = "Ped.ApplyImpulse";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            World.ValidateFinite(impulse, Operation, "impulse");
            Raw.MoveSpeed = Raw.MoveSpeed + impulse;
        }

        /// <summary>Adds an instantaneous velocity change (x, y, z).</summary>
        public void ApplyImpulse(float x, float y, float z) => ApplyImpulse(new CVector(x, y, z));

        /// <summary>Applies a rotational force through <c>CPhysical::ApplyTurnForce</c> (six floats, same order as the native).</summary>
        public void ApplyTurnForce(float forceX, float forceY, float forceZ, float posX, float posY, float posZ)
        {
            const string Operation = "Ped.ApplyTurnForce";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            if (float.IsNaN(forceX) || float.IsInfinity(forceX) || float.IsNaN(forceY) || float.IsInfinity(forceY) ||
                float.IsNaN(forceZ) || float.IsInfinity(forceZ) || float.IsNaN(posX) || float.IsInfinity(posX) ||
                float.IsNaN(posY) || float.IsInfinity(posY) || float.IsNaN(posZ) || float.IsInfinity(posZ))
                throw new GameplayException(Operation + ": the force/position arguments must be finite.");
            Raw.ApplyTurnForce(forceX, forceY, forceZ, posX, posY, posZ);
        }

        /// <summary>Adds an instantaneous angular velocity change to <see cref="TurnSpeed"/>.</summary>
        public void ApplyTurnImpulse(CVector impulse)
        {
            const string Operation = "Ped.ApplyTurnImpulse";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            World.ValidateFinite(impulse, Operation, "impulse");
            Raw.TurnSpeed = Raw.TurnSpeed + impulse;
        }

        /// <summary>Angular velocity (engine units per frame).</summary>
        public CVector TurnSpeed
        {
            get { Ensure("Ped.TurnSpeed"); return Raw.TurnSpeed; }
            set
            {
                Ensure("Ped.TurnSpeed");
                World.ValidateFinite(value, "Ped.TurnSpeed", "turnSpeed");
                Raw.TurnSpeed = value;
            }
        }

        /// <summary>True while the ped is attached to another entity (native <c>m_pAttachedTo</c>).</summary>
        public bool IsAttached
        {
            get { Ensure("Ped.IsAttached"); return Raw.AttachedTo != null; }
        }

        /// <summary>
        /// Generic entity attachment through <c>CPed::AttachPedToEntity</c> (0x4EF490): attaches
        /// this ped to a ped, vehicle or object with local offsets, attach type/position, angle
        /// and weapon. Returns the attached entity wrapper (or null when the native refuses it).
        /// </summary>
        public CEntity AttachTo(Entity target, float offsetX, float offsetY, float offsetZ,
            ushort position = 0, float angle = 0f, WeaponType weapon = WeaponType.Unarmed)
        {
            const string Operation = "Ped.AttachTo";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            World.ValidateFinite(new CVector(offsetX, offsetY, offsetZ), Operation, "offset");
            if (float.IsNaN(angle) || float.IsInfinity(angle))
                throw new GameplayException(Operation + ": angle must be finite.");
            CEntity rawTarget = World.ResolveEntity(target, Operation);
            if (rawTarget == null)
                throw new GameplayException(Operation + ": the target entity is not bound or does not exist.\n" +
                    "        Build it with Entity.FromPed/FromCar/FromObject and check target.Exists.");
            return Raw.AttachPedToEntity(rawTarget, offsetX, offsetY, offsetZ, position, angle,
                (eWeaponType)(int)weapon);
        }

        /// <summary>Detaches this ped through <c>CPed::DettachPedFromEntity</c> (0x4EF370).</summary>
        public void Detach()
        {
            Ensure("Ped.Detach");
            GameplayRuntime.EnsureGameThread();
            Raw.DettachPedFromEntity();
        }
    }

    /// <summary>Easy-layer forces and impulses for <see cref="Car"/>.</summary>
    public readonly partial struct Car
    {
        /// <summary>Applies a physical force through <c>CPhysical::ApplyMoveForce</c>.</summary>
        public void ApplyForce(CVector force)
        {
            const string Operation = "Car.ApplyForce";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            World.ValidateFinite(force, Operation, "force");
            Raw.ApplyMoveForce(force);
        }

        /// <summary>Applies a physical force (x, y, z).</summary>
        public void ApplyForce(float x, float y, float z) => ApplyForce(new CVector(x, y, z));

        /// <summary>Adds an instantaneous velocity change to <see cref="Velocity"/> (engine units per frame).</summary>
        public void ApplyImpulse(CVector impulse)
        {
            const string Operation = "Car.ApplyImpulse";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            World.ValidateFinite(impulse, Operation, "impulse");
            Raw.MoveSpeed = Raw.MoveSpeed + impulse;
        }

        /// <summary>Adds an instantaneous velocity change (x, y, z).</summary>
        public void ApplyImpulse(float x, float y, float z) => ApplyImpulse(new CVector(x, y, z));

        /// <summary>Applies a rotational force through <c>CPhysical::ApplyTurnForce</c> (six floats).</summary>
        public void ApplyTurnForce(float forceX, float forceY, float forceZ, float posX, float posY, float posZ)
        {
            const string Operation = "Car.ApplyTurnForce";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            if (float.IsNaN(forceX) || float.IsInfinity(forceX) || float.IsNaN(forceY) || float.IsInfinity(forceY) ||
                float.IsNaN(forceZ) || float.IsInfinity(forceZ) || float.IsNaN(posX) || float.IsInfinity(posX) ||
                float.IsNaN(posY) || float.IsInfinity(posY) || float.IsNaN(posZ) || float.IsInfinity(posZ))
                throw new GameplayException(Operation + ": the force/position arguments must be finite.");
            Raw.ApplyTurnForce(forceX, forceY, forceZ, posX, posY, posZ);
        }

        /// <summary>Adds an instantaneous angular velocity change to <see cref="TurnSpeed"/>.</summary>
        public void ApplyTurnImpulse(CVector impulse)
        {
            const string Operation = "Car.ApplyTurnImpulse";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            World.ValidateFinite(impulse, Operation, "impulse");
            Raw.TurnSpeed = Raw.TurnSpeed + impulse;
        }

        /// <summary>Angular velocity (engine units per frame).</summary>
        public CVector TurnSpeed
        {
            get { Ensure("Car.TurnSpeed"); return Raw.TurnSpeed; }
            set
            {
                Ensure("Car.TurnSpeed");
                World.ValidateFinite(value, "Car.TurnSpeed", "turnSpeed");
                Raw.TurnSpeed = value;
            }
        }
    }

    /// <summary>Easy-layer forces and impulses for <see cref="MapObject"/>.</summary>
    public readonly partial struct MapObject
    {
        /// <summary>Movement vector in world units per frame (engine units, direct field access).</summary>
        public CVector Velocity
        {
            get { Ensure("MapObject.Velocity"); return Raw.MoveSpeed; }
            set
            {
                Ensure("MapObject.Velocity");
                World.ValidateFinite(value, "MapObject.Velocity", "velocity");
                Raw.MoveSpeed = value;
            }
        }

        /// <summary>Applies a physical force through <c>CPhysical::ApplyMoveForce</c>.</summary>
        public void ApplyForce(CVector force)
        {
            const string Operation = "MapObject.ApplyForce";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            World.ValidateFinite(force, Operation, "force");
            Raw.ApplyMoveForce(force);
        }

        /// <summary>Applies a physical force (x, y, z).</summary>
        public void ApplyForce(float x, float y, float z) => ApplyForce(new CVector(x, y, z));

        /// <summary>Adds an instantaneous velocity change to <see cref="Velocity"/> (engine units per frame).</summary>
        public void ApplyImpulse(CVector impulse)
        {
            const string Operation = "MapObject.ApplyImpulse";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            World.ValidateFinite(impulse, Operation, "impulse");
            Raw.MoveSpeed = Raw.MoveSpeed + impulse;
        }

        /// <summary>Adds an instantaneous velocity change (x, y, z).</summary>
        public void ApplyImpulse(float x, float y, float z) => ApplyImpulse(new CVector(x, y, z));

        /// <summary>Applies a rotational force through <c>CPhysical::ApplyTurnForce</c> (six floats).</summary>
        public void ApplyTurnForce(float forceX, float forceY, float forceZ, float posX, float posY, float posZ)
        {
            const string Operation = "MapObject.ApplyTurnForce";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            if (float.IsNaN(forceX) || float.IsInfinity(forceX) || float.IsNaN(forceY) || float.IsInfinity(forceY) ||
                float.IsNaN(forceZ) || float.IsInfinity(forceZ) || float.IsNaN(posX) || float.IsInfinity(posX) ||
                float.IsNaN(posY) || float.IsInfinity(posY) || float.IsNaN(posZ) || float.IsInfinity(posZ))
                throw new GameplayException(Operation + ": the force/position arguments must be finite.");
            Raw.ApplyTurnForce(forceX, forceY, forceZ, posX, posY, posZ);
        }

        /// <summary>Adds an instantaneous angular velocity change to <see cref="TurnSpeed"/>.</summary>
        public void ApplyTurnImpulse(CVector impulse)
        {
            const string Operation = "MapObject.ApplyTurnImpulse";
            Ensure(Operation);
            GameplayRuntime.EnsureGameThread();
            World.ValidateFinite(impulse, Operation, "impulse");
            Raw.TurnSpeed = Raw.TurnSpeed + impulse;
        }

        /// <summary>Angular velocity (engine units per frame).</summary>
        public CVector TurnSpeed
        {
            get { Ensure("MapObject.TurnSpeed"); return Raw.TurnSpeed; }
            set
            {
                Ensure("MapObject.TurnSpeed");
                World.ValidateFinite(value, "MapObject.TurnSpeed", "turnSpeed");
                Raw.TurnSpeed = value;
            }
        }
    }
}
