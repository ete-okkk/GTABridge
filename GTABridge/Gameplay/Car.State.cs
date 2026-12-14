using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Who created the vehicle, from <c>CVehicle::m_nCreatedBy</c> (0x1F8, plugin-sdk
    /// <c>eVehicleCreatedBy</c>). <see cref="Car.Create"/> uses <see cref="Permanent"/>, so the
    /// traffic code never steals the vehicle; a car the engine spawned for traffic reads
    /// <see cref="Random"/>.
    /// </summary>
    public enum VehicleOrigin
    {
        /// <summary>Not written by the engine (0).</summary>
        Unknown = 0,

        /// <summary>Random traffic created by the engine (1).</summary>
        Random = 1,

        /// <summary>Created by a mission/script (2).</summary>
        Mission = 2,

        /// <summary>Parked in the world by the map (3).</summary>
        Parked = 3,

        /// <summary>Permanent vehicle (4): traffic leaves it alone.</summary>
        Permanent = 4
    }

    /// <summary>
    /// How the vehicle behaves, from <c>CVehicle::GetVehicleAppearance</c> (0x5BAA80, bits 16-19
    /// of the handling flags). It is what decides whether a model flies, <b>not</b> the class or
    /// the <c>.ide</c> type: <c>maverick</c> is declared <c>car</c> and reads
    /// <see cref="Heli"/>.
    /// </summary>
    public enum VehicleAppearance
    {
        /// <summary>Not a live vehicle (0).</summary>
        None = 0,

        /// <summary>Car, van, truck and the RC cars (1).</summary>
        Automobile = 1,

        /// <summary>Motorcycle or scooter (2).</summary>
        Bike = 2,

        /// <summary>Helicopter (3).</summary>
        Heli = 3,

        /// <summary>Boat (4).</summary>
        Boat = 4,

        /// <summary>Plane (5).</summary>
        Plane = 5
    }

    /// <summary>
    /// State of a door (<c>CDoor::nState</c>, plugin-sdk VC <c>CDoor.h</c>). The door is
    /// <see cref="Swinging"/> while it moves; the engine writes <see cref="Open"/> or
    /// <see cref="Closed"/> when it reaches the end of its travel. A door created with the car
    /// starts at <see cref="Swinging"/> (0) until the car is processed once.
    /// </summary>
    public enum CarDoorState
    {
        /// <summary>The door is moving (0).</summary>
        Swinging = 0,

        /// <summary>The door reached the open position (1).</summary>
        Open = 1,

        /// <summary>The door reached the closed position (2).</summary>
        Closed = 2
    }

    /// <summary>
    /// Occupancy, origin, appearance, damage, doors and the action shortcuts a vehicle mission
    /// uses. The members read the engine fields (or call the native that owns the decision) and
    /// do not allocate arrays unless the member returns one.
    /// </summary>
    public readonly partial struct Car
    {
        /// <summary>
        /// Origin of the vehicle (<c>m_nCreatedBy</c>). <see cref="Car.Create"/> creates a
        /// <see cref="VehicleOrigin.Permanent"/> vehicle; the engine's traffic is
        /// <see cref="VehicleOrigin.Random"/>.
        /// </summary>
        public VehicleOrigin CreatedBy
        {
            get
            {
                Ensure("Car.CreatedBy");
                return (VehicleOrigin)Raw.CreatedBy;
            }
        }

        /// <summary>
        /// Appearance of the vehicle (<c>GetVehicleAppearance</c>). <see cref="VehicleAppearance.None"/>
        /// for an invalid handle, so this never calls the game with a stale pointer.
        /// </summary>
        public VehicleAppearance Appearance
        {
            get
            {
                if (!Exists)
                    return VehicleAppearance.None;
                return (VehicleAppearance)Raw.GetVehicleAppearance();
            }
        }

        /// <summary>True for a car, van, truck or RC car (<see cref="VehicleAppearance.Automobile"/>).</summary>
        public bool IsAutomobile
        {
            get { return Appearance == VehicleAppearance.Automobile; }
        }

        /// <summary>True for a motorcycle or scooter.</summary>
        public bool IsBike
        {
            get { return Appearance == VehicleAppearance.Bike; }
        }

        /// <summary>True for a helicopter, whatever the <c>.ide</c> declares (<c>maverick</c> included).</summary>
        public bool IsHeli
        {
            get { return Appearance == VehicleAppearance.Heli; }
        }

        /// <summary>True for a plane.</summary>
        public bool IsPlane
        {
            get { return Appearance == VehicleAppearance.Plane; }
        }

        /// <summary>True for a boat.</summary>
        public bool IsBoat
        {
            get { return Appearance == VehicleAppearance.Boat; }
        }

        /// <summary>
        /// True when the engine classifies the model as law enforcement
        /// (<c>CVehicle::IsLawEnforcementVehicle</c>, 0x5B7D60): the police cruiser, the police
        /// cheetah, the enforcer, the FBI Rancher, the army and the Predator. It is decided by
        /// the <b>model</b>, not by who is driving or by the <c>bIsLawEnforcer</c> flag (which
        /// only says the car is chasing the player right now); a script-created police car is
        /// law enforcement even with no driver.
        /// </summary>
        public bool IsLawEnforcement
        {
            get { return Exists && Raw.IsLawEnforcementVehicle(); }
        }

        /// <summary>
        /// True when the health reached 0 (<c>Health &lt;= 0</c>), which is what the engine treats
        /// as a wreck: the car burns, its occupants are thrown out and it can still exist in the
        /// pool until it is recycled. <see cref="IsDead"/> also reports a handle that is gone.
        /// </summary>
        public bool IsWrecked
        {
            get { return Exists && Raw.Health <= 0f; }
        }

        /// <summary>
        /// Driver plus passengers currently inside. It reads the pointers and
        /// <c>m_nNumPassengers</c> (0x1CC) and does not call an opcode; a ped that is getting in or
        /// out may not be counted until it is seated.
        /// </summary>
        public int OccupantCount
        {
            get
            {
                if (!Exists)
                    return 0;

                int count = Raw.Driver != null && Raw.Driver.IsValid ? 1 : 0;
                for (int i = 0; i < 8; i++)
                {
                    CPed passenger = Raw.GetPassenger(i);
                    if (passenger != null && passenger.IsValid)
                        count++;
                }

                return count;
            }
        }

        /// <summary>True when at least one ped is inside (<see cref="OccupantCount"/> &gt; 0).</summary>
        public bool IsOccupied
        {
            get { return OccupantCount > 0; }
        }

        /// <summary>
        /// Driver first, then the eight passenger seats, as invalid handles for the empty ones.
        /// It allocates one array per call: use <see cref="ForEachOccupant"/> in a per-frame loop.
        /// </summary>
        public Ped[] Occupants
        {
            get
            {
                if (!Exists)
                    return Array.Empty<Ped>();

                var list = new List<Ped>(9);
                Ped driver = Driver;
                if (driver.Exists)
                    list.Add(driver);
                for (int i = 0; i < 8; i++)
                {
                    Ped passenger = Passenger(i);
                    if (passenger.Exists)
                        list.Add(passenger);
                }

                return list.ToArray();
            }
        }

        /// <summary>
        /// Visits the driver first and then each seated passenger (0..7), calling
        /// <paramref name="visitor"/> until it returns <c>false</c>. It does not allocate an array
        /// and does not use LINQ; like <see cref="Driver"/> it wraps each occupant. Returns how
        /// many occupants were visited.
        /// </summary>
        public int ForEachOccupant(PedVisitor visitor)
        {
            if (visitor == null)
                throw new ArgumentNullException(nameof(visitor));
            if (!Exists)
                return 0;

            int visited = 0;
            Ped driver = Driver;
            if (driver.Exists)
            {
                visited++;
                if (!visitor(driver))
                    return visited;
            }

            for (int i = 0; i < 8; i++)
            {
                Ped passenger = Passenger(i);
                if (!passenger.Exists)
                    continue;

                visited++;
                if (!visitor(passenger))
                    break;
            }

            return visited;
        }

        /// <summary>
        /// Sets the vehicle on fire through <c>START_CAR_FIRE</c> (0x0325) and returns the
        /// <see cref="ScriptFire"/> so the mod can <see cref="ScriptFire.Remove"/> it. It returns
        /// an invalid fire when the vehicle has no SCM handle. The car keeps burning until it is
        /// repaired, extinguished or destroyed.
        /// </summary>
        public ScriptFire Burn()
        {
            Ensure("Car.Burn");
            if (Handle < 0)
                return default(ScriptFire);

            return ScriptFire.CreateCarFire(this);
        }

        /// <summary>
        /// Puts the health back to 1000 and, when the model is a car, heli or plane
        /// (<see cref="CAutomobile"/>), resets the damage manager (doors, panels, wheels, lights
        /// and engine) and closes every door. A bike, boat or train only gets the health: it has no
        /// damage manager in this engine. The paint keeps whatever colour it had.
        /// </summary>
        public void Repair()
        {
            Ensure("Car.Repair");
            Raw.Health = 1000f;

            if (!IsCarBody())
                return;

            Automobile().DamageManager.ResetDamageStatus();
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CLOSE_ALL_CAR_DOORS, Handle);
        }

        /// <summary>
        /// Subtracts <paramref name="amount"/> from the health (never below 0); a value of 0 or
        /// less is ignored. It does <b>not</b> create visual damage, smoke or an explosion: the
        /// engine only swaps the damaged components and burns the car at 0 through
        /// <see cref="Explode"/> (or the collision code).
        /// </summary>
        public void Damage(float amount)
        {
            Ensure("Car.Damage");
            if (amount <= 0f)
                return;

            float health = Raw.Health - amount;
            Raw.Health = health < 0f ? 0f : health;
        }

        /// <summary>
        /// Puts the vehicle on the ground below it with <c>GET_GROUND_Z_FOR_3D_COORD</c> (0x02CE)
        /// plus the height of its bounding box (<c>CVehicle::GetHeightAboveRoad</c>, the distance
        /// from the origin to the lowest point), which is what
        /// <c>CAutomobile::PlaceOnRoadProperly</c> adds. Without that offset the origin, which is
        /// at the middle of the chassis, would sit on the pavement and the car would appear half
        /// buried. It does not tilt the car to a slope.
        /// <para>
        /// Over water or beyond the map the opcode returns the Z it was given, so the vehicle is
        /// left at its height: <see cref="PlaceOnGround"/> does not land a boat or a plane.
        /// </para>
        /// </summary>
        public void PlaceOnGround()
        {
            Ensure("Car.PlaceOnGround");
            CVector position = Raw.Placement.pos;
            float ground = World.GetGroundZFor3DCoord(position.X, position.Y, position.Z);
            if (Math.Abs(ground - position.Z) < 0.01f)
                return;

            position.Z = ground + HeightAboveRoad();
            Raw.Placement.pos = position;
        }

        /// <summary>
        /// <c>-CColModel::m_boundBox.min.z</c> of the model: how far the origin is above the
        /// lowest point of the car (<c>CVehicle::GetHeightAboveRoad</c>). 0 when the model or its
        /// collision are not available.
        /// </summary>
        private float HeightAboveRoad()
        {
            Model model = Model;
            CBaseModelInfo info = model.IsValid ? model.Info : null;
            if (info == null)
                return 0f;

            IntPtr colModel = info.GetColModel();
            if (colModel == IntPtr.Zero)
                return 0f;

            CBox box = new CColModel(colModel).BoundBox;
            float height = -box.m_vecMin.Z;
            return height > 0f ? height : 0f;
        }

        /// <summary>
        /// State of one door of a car (<see cref="CAutomobile"/>). It throws for a bike, boat or
        /// train: the engine keeps the six doors only in <c>CAutomobile</c>. It is the swing
        /// state (<c>CDoor::nState</c>, <see cref="CarDoorState"/>), which only changes when
        /// <c>CDoor::Process</c> runs; <see cref="IsDoorOpen"/> is the question a mod normally
        /// asks.
        /// </summary>
        public CarDoorState DoorState(CarDoor door)
        {
            Ensure("Car.DoorState");
            if (!IsCarBody())
                throw new GameplayException(
                    "Car.DoorState: " + Model + " has no doors.\n" +
                    "        Only CAutomobile (cars, helis and planes) keeps the six doors; a " +
                    "bike, boat or train does not.");

            return (CarDoorState)Automobile().GetDoor((int)door).nState;
        }

        /// <summary>
        /// True when the door is not at its closed angle, i.e. open, half open or still swinging.
        /// It follows the engine's own <c>CDoor::IsClosed</c> (the angle against
        /// <c>m_fMinAngle</c>/<c>m_fMaxAngle</c>), not <c>nState</c>: <c>POP_CAR_BOOT</c> moves the
        /// angle without touching the swing state. For a bike, boat or train it returns
        /// <c>false</c> instead of throwing, so a caller can ask any vehicle.
        /// </summary>
        public bool IsDoorOpen(CarDoor door)
        {
            if (!Exists || !IsCarBody())
                return false;

            CDoor raw = Automobile().GetDoor((int)door);
            float closed = Math.Abs(raw.fAngleInPosOne) < Math.Abs(raw.fAngleInPosTwo)
                ? raw.fAngleInPosOne
                : raw.fAngleInPosTwo;
            return Math.Abs(raw.fAngle - closed) > 0.01f;
        }

        /// <summary>
        /// True when the engine keeps the car damage manager and the six doors: the model is
        /// declared <c>car</c>, <c>heli</c> or <c>plane</c> in the <c>.ide</c> (the classes
        /// <see cref="CAutomobile"/>, <see cref="CHeli"/> and <see cref="CPlane"/>). The declared
        /// type, not <see cref="Appearance"/>, is what decides the native class: <c>maverick</c>
        /// flies but is declared <c>car</c>.
        /// </summary>
        private bool IsCarBody()
        {
            Model model = Model;
            if (!model.IsValid)
                return false;

            eVehicleType type = CModelInfo.GetVehicleModelType(model.Id);
            return type == eVehicleType.VEHICLE_AUTOMOBILE ||
                type == eVehicleType.VEHICLE_HELI ||
                type == eVehicleType.VEHICLE_PLANE ||
                type == eVehicleType.VEHICLE_TRAIN;
        }

        /// <summary>
        /// The native object as the class that owns the damage manager and the doors. The wrapper
        /// may be a plain <see cref="CVehicle"/> (a handle is resolved that way), so it is built
        /// from the pointer instead of casting.
        /// </summary>
        private CAutomobile Automobile()
        {
            return new CAutomobile((IntPtr)Raw.BaseAddress);
        }
    }
}
