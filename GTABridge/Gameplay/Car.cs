using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Visits a live vehicle. Return <c>false</c> to stop the scan early.</summary>
    public delegate bool CarVisitor(Car car);

    /// <summary>
    /// A vehicle of the game. It keeps the <see cref="CVehicle"/> wrapper as <see cref="Raw"/>
    /// and adds the task-oriented surface a mission actually uses.
    ///
    /// <code>
    /// yield return Streaming.LoadModel(Model.Infernus);
    /// var car = Car.Create(Model.Infernus, new CVector(10f, 20f, 30f), 90f);
    /// </code>
    ///
    /// <para>
    /// The heading is in <b>degrees</b> (Sanny convention). Internally it is converted to the
    /// radians the engine expects. Like <see cref="Ped.Create(Model, CVector, float)"/>, it
    /// does not load the model: it verifies it and explains the fix if it is missing.
    /// </para>
    /// </summary>
    public readonly partial struct Car : IEquatable<Car>
    {
        private readonly bool _bound;
        private readonly int _generation;

        /// <summary>The raw <c>CVehicle</c> wrapper, or <c>null</c> when the handle is stale.</summary>
        public readonly CVehicle Raw;

        /// <summary>SCM handle used by every opcode. <c>-1</c> when it could not be resolved.</summary>
        public readonly int Handle;

        private Car(CVehicle raw, int handle)
        {
            Raw = raw;
            Handle = handle;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        /// <summary>True when the value came from a constructor or a factory (not <c>default</c>).</summary>
        internal bool IsBound
        {
            get { return _bound; }
        }

        /// <summary>
        /// True while the vehicle still exists in the pool and belongs to the current world: a
        /// save load rebuilds the pool, so an old handle that points at a reused slot reports
        /// <c>false</c> instead of controlling another car.
        /// </summary>
        public bool Exists
        {
            get
            {
                if (!_bound || !GameplayRuntime.IsCurrentWorld(_generation))
                    return false;

                CPool pool = CPools.VehiclePool;
                if (pool != null && Handle >= 0)
                {
                    IntPtr pointer = pool.GetAtRef(Handle);
                    if (pointer == IntPtr.Zero && Handle < pool.m_nSize)
                        pointer = pool.GetAt(Handle);

                    if (pointer == IntPtr.Zero)
                        return false;

                    return Raw == null || pointer.ToInt32() == Raw.BaseAddress;
                }

                return Raw != null && Raw.IsValid;
            }
        }

        /// <summary>World position.</summary>
        public CVector Position
        {
            get
            {
                Ensure("Car.Position");
                return Raw.Placement.pos;
            }
            set
            {
                Ensure("Car.Position");
                Raw.Placement.pos = value;
            }
        }

        /// <summary>Vehicle health.</summary>
        public float Health
        {
            get
            {
                Ensure("Car.Health");
                return Raw.Health;
            }
            set
            {
                Ensure("Car.Health");
                Raw.Health = value;
            }
        }

        /// <summary>True when the vehicle is destroyed or no longer exists.</summary>
        public bool IsDead
        {
            get { return !Exists || Raw.Health <= 0f; }
        }

        /// <summary>Speed in world units per frame (the engine's <c>MoveSpeed</c> magnitude).</summary>
        public float Speed
        {
            get
            {
                Ensure("Car.Speed");
                return Raw.MoveSpeed.Magnitude();
            }
        }

        /// <summary>Primary paint index.</summary>
        public byte PrimaryColor
        {
            get
            {
                Ensure("Car.PrimaryColor");
                return Raw.PrimaryColor;
            }
            set
            {
                Ensure("Car.PrimaryColor");
                Raw.PrimaryColor = value;
            }
        }

        /// <summary>Secondary paint index.</summary>
        public byte SecondaryColor
        {
            get
            {
                Ensure("Car.SecondaryColor");
                return Raw.SecondaryColor;
            }
            set
            {
                Ensure("Car.SecondaryColor");
                Raw.SecondaryColor = value;
            }
        }

        /// <summary>Driver, or an invalid <see cref="Ped"/> when the vehicle is empty.</summary>
        public Ped Driver
        {
            get
            {
                if (!Exists)
                    return default(Ped);
                return Ped.From(Raw.Driver);
            }
        }

        /// <summary>
        /// Creates a vehicle of the correct native subclass for the model and adds it to the
        /// world. The model must already be loaded.
        /// </summary>
        public static Car Create(Model model, CVector position, float headingDegrees = 0f)
        {
            return Create(model, position, headingDegrees, -1, -1);
        }

        /// <summary>
        /// Creates a vehicle with explicit paint indices. Pass <c>-1</c> to let the game choose
        /// a valid colour for the model.
        /// </summary>
        public static Car Create(Model model, CVector position, float headingDegrees,
            int primaryColor, int secondaryColor)
        {
            GameplayRuntime.EnsureGameThread();

            if (!model.IsValid || !model.IsVehicle)
                throw new GameplayException(
                    "Car.Create: " + model + " is not a vehicle model.\n" +
                    "        Use a model from the `cars`/`bikes`/`boats` block of the .ide.");

            if (!CStreaming.HasModelLoaded(model.Id))
                throw GameplayException.ModelNotLoaded("Car.Create", model);

            // 4 = eVehicleCreatedBy::PERMANENT_VEHICLE: traffic will not steal it.
            Diagnostics.Breadcrumb("GTABridge.Gameplay Car.Create: model #" + model.Id);
            CVehicle vehicle = CVehicle.Create(model.Id, 4);
            if (vehicle == null || vehicle.BaseAddress == 0)
                throw new GameplayException(
                    "Car.Create: the game could not create vehicle " + model + ".\n" +
                    "        Check that the vehicle pool is not full.");

            vehicle.State = 4; // abandoned: the player can use it, nobody drives it
            vehicle.Placement.pos = position;
            vehicle.Placement.SetHeading(headingDegrees * (float)Math.PI / 180f);

            if (primaryColor < 0 || secondaryColor < 0)
            {
                CVehicleModelInfo info = model.Info as CVehicleModelInfo;
                if (info != null && info.NumColorVariations > 0)
                {
                    byte primary = 0, secondary = 0;
                    info.ChooseVehicleColour(ref primary, ref secondary);
                    vehicle.PrimaryColor = primary;
                    vehicle.SecondaryColor = secondary;
                }
            }
            else
            {
                vehicle.PrimaryColor = (byte)primaryColor;
                vehicle.SecondaryColor = (byte)secondaryColor;
            }

            CWorld.Add(vehicle);

            int handle = GameplayRuntime.HandleFor(vehicle);
            Car car = new Car(vehicle, handle);
            MissionScope.Track(car);
            return car;
        }

        /// <summary>Wraps an SCM vehicle handle; returns an invalid handle when it is stale.</summary>
        public static Car FromHandle(int handle)
        {
            return new Car(GameplayRuntime.ResolveVehicle(handle), handle);
        }

        /// <summary>Wraps a <see cref="CVehicle"/> obtained from the SDK.</summary>
        public static Car From(CVehicle raw)
        {
            if (raw == null || !raw.IsValid)
                return default(Car);

            return new Car(raw, GameplayRuntime.HandleFor(raw));
        }

        /// <summary>Wraps a handle and reports whether it still points to a live vehicle.</summary>
        public static bool TryFromHandle(int handle, out Car car)
        {
            car = FromHandle(handle);
            return car.Exists;
        }

        /// <summary>
        /// Live vehicles in the pool. It scans every slot, so use it for a one-off query and not
        /// every frame; <see cref="ForEach"/> and <see cref="InSphere"/> are the per-frame forms.
        /// </summary>
        public static int Count
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                CPool pool = CPools.VehiclePool;
                return pool == null ? 0 : (int)pool.GetNoOfUsedSpaces();
            }
        }

        /// <summary>
        /// A snapshot of every live vehicle. It allocates one array per call: use it for a
        /// one-off query (a command, an event), not every frame.
        /// </summary>
        public static Car[] All()
        {
            GameplayRuntime.EnsureGameThread();
            CPool pool = CPools.VehiclePool;
            if (pool == null)
                return Array.Empty<Car>();

            var result = new List<Car>(pool.m_nSize);
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CVehicle raw = new CVehicle(pointer);
                if (!raw.IsValid)
                    continue;

                result.Add(From(raw));
            }

            return result.ToArray();
        }

        /// <summary>
        /// Scans the pool and calls <paramref name="visitor"/> for each live vehicle until it
        /// returns <c>false</c>. It does not allocate per vehicle; the visitor is the only delegate.
        /// Returns how many vehicles were visited.
        /// </summary>
        public static int ForEach(CarVisitor visitor)
        {
            if (visitor == null)
                throw new ArgumentNullException(nameof(visitor));

            GameplayRuntime.EnsureGameThread();
            CPool pool = CPools.VehiclePool;
            if (pool == null)
                return 0;

            int visited = 0;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CVehicle raw = new CVehicle(pointer);
                if (!raw.IsValid)
                    continue;

                visited++;
                if (!visitor(From(raw)))
                    break;
            }

            return visited;
        }

        /// <summary>
        /// Live vehicles within <paramref name="radius"/> of <paramref name="center"/>.
        /// <paramref name="skipWrecked"/> (default) leaves out the ones with health 0, which is
        /// the check the engine uses for a wreck. It allocates one array per call.
        /// </summary>
        public static Car[] InSphere(CVector center, float radius, bool skipWrecked = true)
        {
            GameplayRuntime.EnsureGameThread();
            if (radius <= 0f)
                return Array.Empty<Car>();

            CPool pool = CPools.VehiclePool;
            if (pool == null)
                return Array.Empty<Car>();

            var result = new List<Car>();
            float radiusSquared = radius * radius;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CVehicle raw = new CVehicle(pointer);
                if (!raw.IsValid)
                    continue;
                if (skipWrecked && raw.Health <= 0f)
                    continue;
                if (World.DistanceSquared(raw.Placement.pos, center) > radiusSquared)
                    continue;

                result.Add(From(raw));
            }

            return result.ToArray();
        }

        /// <summary>Sets the heading in degrees (Sanny convention).</summary>
        public void SetHeading(float headingDegrees)
        {
            Ensure("Car.SetHeading");
            Raw.Placement.SetHeading(headingDegrees * (float)Math.PI / 180f);
        }

        /// <summary>Deletes the vehicle through <c>DELETE_CAR</c>.</summary>
        public void Delete()
        {
            if (!Exists)
                return;

            if (Handle >= 0)
            {
                ScriptCall.Call(ScriptCommands.DELETE_CAR, Handle);
                return;
            }

            CWorld.Remove(Raw);
        }

        /// <summary>Lets the game recycle the vehicle when it is far away.</summary>
        public void MarkAsNoLongerNeeded()
        {
            if (!Exists || Handle < 0)
                return;

            ScriptCall.Call(ScriptCommands.MARK_CAR_AS_NO_LONGER_NEEDED, Handle);
        }

        /// <summary>Movement vector in world units per frame (engine units).</summary>
        public CVector Velocity
        {
            get
            {
                Ensure("Car.Velocity");
                return Raw.MoveSpeed;
            }
            set
            {
                Ensure("Car.Velocity");
                Raw.MoveSpeed = value;
            }
        }

        /// <summary>Heading in degrees (Sanny convention).</summary>
        public float Heading
        {
            get
            {
                if (!Exists || Handle < 0)
                    return 0f;

                int[] locals = ScriptCall.Run(ScriptCommands.GET_CAR_HEADING, Handle, new LocalVar(0));
                return ScriptCall.FloatAt(locals, 0);
            }
            set { SetHeading(value); }
        }

        /// <summary>Forward unit vector on the ground plane.</summary>
        public CVector Forward
        {
            get
            {
                if (!Exists || Handle < 0)
                    return default(CVector);

                int[] locals = ScriptCall.Run(ScriptCommands.GET_CAR_FORWARD_X, Handle, new LocalVar(0));
                float x = ScriptCall.FloatAt(locals, 0);
                locals = ScriptCall.Run(ScriptCommands.GET_CAR_FORWARD_Y, Handle, new LocalVar(0));
                float y = ScriptCall.FloatAt(locals, 0);
                return new CVector(x, y, 0f);
            }
        }

        /// <summary>Model id of the vehicle.</summary>
        public Model Model
        {
            get
            {
                if (!Exists || Handle < 0)
                    return default(Model);

                int[] locals = ScriptCall.Run(ScriptCommands.GET_CAR_MODEL, Handle, new LocalVar(0));
                int id = ScriptCall.IntAt(locals, 0);
                return id >= 0 && CModelInfo.GetModelInfo(id) != null ? Model.FromId(id) : default(Model);
            }
        }

        /// <summary>Number of passengers currently inside (driver included).</summary>
        public int PassengerCount
        {
            get
            {
                if (!Exists)
                    return 0;

                if (Handle < 0)
                    return Raw.NumPassengers;

                int[] locals = ScriptCall.Run(ScriptCommands.GET_NUMBER_OF_PASSENGERS, Handle,
                    new LocalVar(0));
                return ScriptCall.IntAt(locals, 0);
            }
        }

        /// <summary>Maximum passengers allowed by the model.</summary>
        public int MaxPassengers
        {
            get
            {
                if (!Exists)
                    return 0;

                if (Handle < 0)
                    return Raw.MaxPassengers;

                int[] locals = ScriptCall.Run(ScriptCommands.GET_MAXIMUM_NUMBER_OF_PASSENGERS, Handle,
                    new LocalVar(0));
                return ScriptCall.IntAt(locals, 0);
            }
        }

        /// <summary>Passenger in <paramref name="seat"/>, or an invalid handle.</summary>
        public Ped Passenger(int seat)
        {
            if (!Exists)
                return default(Ped);

            return Ped.From(Raw.GetPassenger(seat));
        }

        /// <summary>Passenger in a typed seat (Sanny's <see cref="SeatId"/>).</summary>
        public Ped Passenger(SeatId seat)
        {
            return Passenger((int)seat);
        }

        /// <summary>True when the vehicle has no driver.</summary>
        public bool IsEmpty
        {
            get { return !Exists || !Driver.Exists; }
        }

        /// <summary>True when the vehicle is on fire.</summary>
        public bool IsOnFire
        {
            get { return Check(ScriptCommands.IS_CAR_ON_FIRE); }
        }

        /// <summary>True when the vehicle is in water.</summary>
        public bool IsInWater
        {
            get { return Check(ScriptCommands.IS_CAR_IN_WATER); }
        }

        /// <summary>True when the vehicle is upside down.</summary>
        public bool IsUpsideDown
        {
            get { return Check(ScriptCommands.IS_CAR_UPSIDEDOWN); }
        }

        /// <summary>True when the vehicle is upright.</summary>
        public bool IsUpright
        {
            get { return Check(ScriptCommands.IS_CAR_UPRIGHT); }
        }

        /// <summary>True when the vehicle is stopped.</summary>
        public bool IsStopped
        {
            get { return Check(ScriptCommands.IS_CAR_STOPPED); }
        }

        /// <summary>True when the vehicle is in the air.</summary>
        public bool IsInAir
        {
            get { return Check(ScriptCommands.IS_CAR_IN_AIR_PROPER); }
        }

        /// <summary>True when the vehicle is visible on screen.</summary>
        public bool IsOnScreen
        {
            get { return Check(ScriptCommands.IS_CAR_ON_SCREEN); }
        }

        /// <summary>True when a passenger seat is free.</summary>
        public bool IsSeatFree(int seat)
        {
            return Exists && Handle >= 0 &&
                ScriptCall.Condition(ScriptCommands.IS_CAR_PASSENGER_SEAT_FREE, Handle, seat);
        }

        /// <summary>True when the typed seat is free (Sanny's <see cref="SeatId"/>).</summary>
        public bool IsSeatFree(SeatId seat)
        {
            return IsSeatFree((int)seat);
        }

        /// <summary>Sets exact health (the opcode takes an integer).</summary>
        public void SetHealth(float health)
        {
            Ensure("Car.SetHealth");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_HEALTH, Handle, (int)health);
            else
                Raw.Health = health;
        }

        /// <summary>Sets the five proof flags at once.</summary>
        public void SetProofs(bool bulletProof, bool fireProof, bool explosionProof,
            bool collisionProof, bool meleeProof)
        {
            Ensure("Car.SetProofs");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_PROOFS, Handle, bulletProof, fireProof,
                    explosionProof, collisionProof, meleeProof);
        }

        /// <summary>Locks or unlocks the doors.</summary>
        public void LockDoors(bool locked = true)
        {
            Ensure("Car.LockDoors");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.LOCK_CAR_DOORS, Handle, locked ? 2 : 1);
        }

        /// <summary>Locks the doors with the exact Sanny <see cref="CarLock"/> state.</summary>
        public void LockDoors(CarLock state)
        {
            Ensure("Car.LockDoors");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.LOCK_CAR_DOORS, Handle, (int)state);
        }

        /// <summary>Unlocks the doors (Sanny's <c>LOCK_CAR_DOORS car 2</c>).</summary>
        public void UnlockDoors()
        {
            LockDoors(false);
        }

        /// <summary>Sets whether the vehicle can be damaged.</summary>
        public void SetCanBeDamaged(bool state)
        {
            Ensure("Car.SetCanBeDamaged");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_CAN_BE_DAMAGED, Handle, state);
        }

        /// <summary>Shows or hides the vehicle.</summary>
        public void SetVisible(bool state)
        {
            Ensure("Car.SetVisible");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_VISIBLE, Handle, state);
        }

        /// <summary>Freezes the vehicle in place.</summary>
        public void Freeze(bool state = true)
        {
            Ensure("Car.Freeze");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.FREEZE_CAR_POSITION, Handle, state);
        }

        /// <summary>Makes the vehicle heavy.</summary>
        public void SetHeavy(bool state)
        {
            Ensure("Car.SetHeavy");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_HEAVY, Handle, state);
        }

        /// <summary>Makes the vehicle strong (hard to push).</summary>
        public void SetStrong(bool state)
        {
            Ensure("Car.SetStrong");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_STRONG, Handle, state);
        }

        /// <summary>Makes the vehicle watertight.</summary>
        public void SetWatertight(bool state)
        {
            Ensure("Car.SetWatertight");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_WATERTIGHT, Handle, state);
        }

        /// <summary>Only the player can damage this vehicle.</summary>
        public void SetOnlyDamagedByPlayer(bool state)
        {
            Ensure("Car.SetOnlyDamagedByPlayer");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_ONLY_DAMAGED_BY_PLAYER, Handle, state);
        }

        /// <summary>Allows or forbids bursting the tyres.</summary>
        public void SetCanBurstTyres(bool state)
        {
            Ensure("Car.SetCanBurstTyres");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAN_BURST_CAR_TYRES, Handle, state);
        }

        /// <summary>Turns the taxi lights on or off.</summary>
        public void SetTaxiLights(bool state)
        {
            Ensure("Car.SetTaxiLights");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_TAXI_LIGHTS, Handle, state);
        }

        /// <summary>Turns the siren on or off.</summary>
        public void SetSiren(bool state)
        {
            Ensure("Car.SetSiren");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SWITCH_CAR_SIREN, Handle, state);
        }

        /// <summary>Sets both paint colours at once.</summary>
        public void SetColors(int primary, int secondary)
        {
            Ensure("Car.SetColors");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CHANGE_CAR_COLOUR, Handle, primary, secondary);
            else
            {
                Raw.PrimaryColor = (byte)primary;
                Raw.SecondaryColor = (byte)secondary;
            }
        }

        /// <summary>Explodes the vehicle.</summary>
        public void Explode()
        {
            Ensure("Car.Explode");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.EXPLODE_CAR, Handle);
        }

        /// <summary>Pops the boot open.</summary>
        public void PopBoot()
        {
            Ensure("Car.PopBoot");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.POP_CAR_BOOT, Handle);
        }

        /// <summary>Closes every door.</summary>
        public void CloseDoors()
        {
            Ensure("Car.CloseDoors");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CLOSE_ALL_CAR_DOORS, Handle);
        }

        /// <summary>Bursts one wheel (0-3).</summary>
        public void BurstTyre(int tyre)
        {
            Ensure("Car.BurstTyre");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.BURST_CAR_TYRE, Handle, tyre);
        }

        /// <summary>Bursts a typed wheel (Sanny's <see cref="WheelId"/>).</summary>
        public void BurstTyre(WheelId wheel)
        {
            BurstTyre((int)wheel);
        }

        /// <summary>Sets the forward speed (negative reverses).</summary>
        public void SetForwardSpeed(float speed)
        {
            Ensure("Car.SetForwardSpeed");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_FORWARD_SPEED, Handle, speed);
        }

        /// <summary>AI cruise speed.</summary>
        public void SetCruiseSpeed(float speed)
        {
            Ensure("Car.SetCruiseSpeed");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_CRUISE_SPEED, Handle, speed);
        }

        /// <summary>AI driving style (Sanny's <c>DrivingMode</c>).</summary>
        public void SetDrivingStyle(int style)
        {
            Ensure("Car.SetDrivingStyle");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_DRIVING_STYLE, Handle, style);
        }

        /// <summary>AI driving style with the typed Sanny enum.</summary>
        public void SetDrivingStyle(DrivingMode style)
        {
            SetDrivingStyle((int)style);
        }

        /// <summary>AI mission (Sanny's <c>CarMission</c>).</summary>
        public void SetMission(int mission)
        {
            Ensure("Car.SetMission");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_MISSION, Handle, mission);
        }

        /// <summary>AI mission with the typed Sanny enum.</summary>
        public void SetMission(CarMission mission)
        {
            SetMission((int)mission);
        }

        /// <summary>Makes the AI drive to a coordinate.</summary>
        public void GotoCoordinates(CVector position)
        {
            Ensure("Car.GotoCoordinates");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CAR_GOTO_COORDINATES, Handle,
                    position.X, position.Y, position.Z);
        }

        /// <summary>Makes the AI drive accurately to a coordinate.</summary>
        public void GotoCoordinatesAccurate(CVector position)
        {
            Ensure("Car.GotoCoordinatesAccurate");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CAR_GOTO_COORDINATES_ACCURATE, Handle,
                    position.X, position.Y, position.Z);
        }

        /// <summary>Makes the AI wander randomly.</summary>
        public void WanderRandomly()
        {
            Ensure("Car.WanderRandomly");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CAR_WANDER_RANDOMLY, Handle);
        }

        /// <summary>Stops the AI and leaves the car idle.</summary>
        public void SetIdle()
        {
            Ensure("Car.SetIdle");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.CAR_SET_IDLE, Handle);
        }

        /// <summary>Turns the car to face a 2D coordinate.</summary>
        public void TurnToFace(CVector position)
        {
            Ensure("Car.TurnToFace");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.TURN_CAR_TO_FACE_COORD, Handle, position.X, position.Y);
        }

        /// <summary>Applies a temporary AI action for <paramref name="timeMs"/>.</summary>
        public void SetTempAction(int action, int timeMs)
        {
            Ensure("Car.SetTempAction");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_TEMP_ACTION, Handle, action, timeMs);
        }

        /// <summary>Sets the tyre traction (1 = default).</summary>
        public void SetTraction(float traction)
        {
            Ensure("Car.SetTraction");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_TRACTION, Handle, traction);
        }

        /// <summary>Seed for the random AI route.</summary>
        public void SetRandomRouteSeed(int seed)
        {
            Ensure("Car.SetRandomRouteSeed");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_CAR_RANDOM_ROUTE_SEED, Handle, seed);
        }

        /// <summary>Adds or replaces the radar blip of this vehicle.</summary>
        public Blip AddBlip(BlipColor color = BlipColor.Red, BlipDisplay display = BlipDisplay.Both)
        {
            return Blip.AddForCar(this, color, display);
        }

        /// <summary>Puts a ped in the driver seat immediately.</summary>
        public void WarpPedIn(Ped ped)
        {
            Ensure("Car.WarpPedIn");
            if (Handle >= 0 && ped.Exists)
                ScriptCall.Call(ScriptCommands.WARP_CHAR_INTO_CAR, ped.Handle, Handle);
        }

        /// <summary>Number of gears of the handling block (1..6).</summary>
        public int NumberOfGears
        {
            get
            {
                Ensure("Car.NumberOfGears");
                return Raw.NumberOfGears;
            }
        }

        /// <summary>Gear the transmission is in (only meaningful while the engine is on).</summary>
        public int CurrentGear
        {
            get
            {
                Ensure("Car.CurrentGear");
                return Raw.CurrentGear;
            }
        }

        /// <summary>Engine state (<c>CVehicle::bEngineOn</c>).</summary>
        public bool EngineOn
        {
            get
            {
                Ensure("Car.EngineOn");
                return Raw.EngineOn;
            }
            set
            {
                Ensure("Car.EngineOn");
                Raw.EngineOn = value;
            }
        }

        /// <summary>True when the vehicle lights are on (<c>CVehicle::bLightsOn</c>).</summary>
        public bool LightsOn
        {
            get
            {
                Ensure("Car.LightsOn");
                return Raw.LightsOn;
            }
            set
            {
                Ensure("Car.LightsOn");
                Raw.LightsOn = value;
            }
        }

        private bool Check(ScriptCommands opcode)
        {
            return Exists && Handle >= 0 && ScriptCall.Condition(opcode, Handle);
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("vehicle", action);
        }

        public static implicit operator CVehicle(Car car) => car.Raw;

        public static implicit operator Car(CVehicle raw) => From(raw);

        public bool Equals(Car other)
        {
            if (_bound != other._bound || _generation != other._generation)
                return false;
            if (Handle >= 0 && other.Handle >= 0)
                return Handle == other.Handle;

            int a = Raw == null ? 0 : Raw.BaseAddress;
            int b = other.Raw == null ? 0 : other.Raw.BaseAddress;
            return a == b;
        }

        public override bool Equals(object obj) => obj is Car other && Equals(other);

        public override int GetHashCode() => Handle >= 0 ? Handle : (Raw == null ? 0 : Raw.BaseAddress);

        public static bool operator ==(Car a, Car b) => a.Equals(b);

        public static bool operator !=(Car a, Car b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "Car(" + Handle + ")" : "Car(invalid)";
        }
    }
}
