using System;

namespace GTABridge.Gameplay
{
    /// <summary>Garage types accepted by <c>SET_GARAGE</c> (VC SCM values).</summary>
    public enum GarageType
    {
        None = 0,
        Mission = 1,
        BombShop1 = 2,
        BombShop2 = 3,
        BombShop3 = 4,
        Respray = 5,
        CollectorsItems = 6,
        CollectSpecificCars = 7,
        CollectCars1 = 8,
        CollectCars2 = 9,
        CollectCars3 = 10,
        ForCarToComeOutOf = 11,
        SixtySeconds = 12,
        Crusher = 13,
        MissionKeepCar = 14,
        ForScriptToOpen = 15,
        HideoutOne = 16,
        HideoutTwo = 17,
        HideoutThree = 18,
        ForScriptToOpenAndClose = 19,
        KeepsOpeningForSpecificCar = 20,
        MissionKeepCarRemainClosed = 21,
        CollectCars4 = 22,
        ForScriptToOpenForCar = 23,
        HideoutFour = 24,
        HideoutFive = 25,
        HideoutSix = 26,
        HideoutSeven = 27,
        HideoutEight = 28,
        HideoutNine = 29,
        HideoutTen = 30,
        HideoutEleven = 31,
        HideoutTwelve = 32,

        // Alias Sanny (GarageType); el nombre original de Sanny empieza por digito.
        _60Seconds = SixtySeconds
    }

    /// <summary>
    /// A script-created garage (Sanny's <c>Garage</c> handle). The game has no command to
    /// destroy one in VC, so treat it as part of the mission's world: create it once, then
    /// open/close or change its type.
    ///
    /// <code>
    /// Garage garage = Garage.Create(bottomLeft, doorFront, topRight, GarageType.Mission);
    /// garage.SetTargetCarForMission(taxi);
    /// if (garage.IsCarInMission) { ... }
    /// </code>
    /// </summary>
    public readonly partial struct Garage : IEquatable<Garage>
    {
        private readonly bool _bound;

        /// <summary>Garage index returned by the game.</summary>
        public readonly int Handle;

        private Garage(int handle)
        {
            Handle = handle;
            _bound = true;
        }

        /// <summary>
        /// True while the handle was created by this API. VC does not expose a
        /// "does this garage exist" condition; the handle is stable for the session.
        /// </summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0; }
        }

        /// <summary>
        /// Creates a garage. <paramref name="bottomLeft"/> and <paramref name="topRight"/> are
        /// opposite corners; <paramref name="front"/> is the 2D door-facing point (its Z is
        /// ignored by the SCM command).
        /// </summary>
        public static Garage Create(CVector bottomLeft, CVector front, CVector topRight,
            GarageType type)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.SET_GARAGE,
                bottomLeft.X, bottomLeft.Y, bottomLeft.Z,
                front.X, front.Y,
                topRight.X, topRight.Y, topRight.Z,
                (int)type,
                new LocalVar(0));

            int handle = ScriptCall.IntAt(locals, 0);
            return handle < 0 ? default(Garage) : new Garage(handle);
        }

        /// <summary>Wraps a garage index obtained from an opcode.</summary>
        public static Garage FromHandle(int handle)
        {
            return handle < 0 ? default(Garage) : new Garage(handle);
        }

        /// <summary>The garage only accepts this vehicle.</summary>
        public void SetTargetCarForMission(Car car)
        {
            Ensure("Garage.SetTargetCarForMission");
            if (car.Exists)
                ScriptCall.Call(ScriptCommands.SET_TARGET_CAR_FOR_MISSION_GARAGE, Handle, car.Handle);
        }

        /// <summary>True when a vehicle is inside the mission garage.</summary>
        public bool IsCarInMission
        {
            get { return Check(ScriptCommands.IS_CAR_IN_MISSION_GARAGE); }
        }

        /// <summary>Changes the garage behaviour.</summary>
        public void ChangeType(GarageType type)
        {
            Ensure("Garage.ChangeType");
            ScriptCall.Call(ScriptCommands.CHANGE_GARAGE_TYPE, Handle, (int)type);
        }

        /// <summary>True when the garage has resprayed the player's car.</summary>
        public bool HasResprayHappened
        {
            get { return Check(ScriptCommands.HAS_RESPRAY_HAPPENED); }
        }

        /// <summary>Opens the garage door.</summary>
        public void Open()
        {
            Ensure("Garage.Open");
            ScriptCall.Call(ScriptCommands.OPEN_GARAGE, Handle);
        }

        /// <summary>Closes the garage door.</summary>
        public void Close()
        {
            Ensure("Garage.Close");
            ScriptCall.Call(ScriptCommands.CLOSE_GARAGE, Handle);
        }

        /// <summary>True while the door is open.</summary>
        public bool IsOpen
        {
            get { return Check(ScriptCommands.IS_GARAGE_OPEN); }
        }

        /// <summary>True while the door is closed.</summary>
        public bool IsClosed
        {
            get { return Check(ScriptCommands.IS_GARAGE_CLOSED); }
        }

        /// <summary>Makes the door swing open instead of sliding.</summary>
        public void SetRotatingDoor()
        {
            Ensure("Garage.SetRotatingDoor");
            ScriptCall.Call(ScriptCommands.SET_ROTATING_GARAGE_DOOR, Handle);
        }

        /// <summary>True when an import/export slot has been filled.</summary>
        public bool HasSlotBeenFilled(int importSlot)
        {
            if (!Exists)
                return false;
            return ScriptCall.Condition(ScriptCommands.HAS_IMPORT_GARAGE_SLOT_BEEN_FILLED,
                Handle, importSlot);
        }

        /// <summary>Disables the special camera inside this garage.</summary>
        public void NoSpecialCamera()
        {
            Ensure("Garage.NoSpecialCamera");
            ScriptCall.Call(ScriptCommands.NO_SPECIAL_CAMERA_FOR_THIS_GARAGE, Handle);
        }

        /// <summary>Maximum number of cars a save garage accepts before it opens.</summary>
        public void SetMaximumNumberOfCars(int max)
        {
            Ensure("Garage.SetMaximumNumberOfCars");
            ScriptCall.Call(ScriptCommands.SET_MAXIMUM_NUMBER_OF_CARS_IN_GARAGE, Handle, max);
        }

        private bool Check(ScriptCommands opcode)
        {
            return Exists && ScriptCall.Condition(opcode, Handle);
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("garage", action);
        }

        public bool Equals(Garage other) => _bound == other._bound && Handle == other.Handle;

        public override bool Equals(object obj) => obj is Garage other && Equals(other);

        public override int GetHashCode() => Handle;

        public static bool operator ==(Garage a, Garage b) => a.Equals(b);

        public static bool operator !=(Garage a, Garage b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "Garage(" + Handle + ")" : "Garage(invalid)";
        }
    }
}
