using System;
using static GTABridge.Gameplay.SpecialVehicleCheck;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Remote-controlled vehicles (Sanny's <c>Rc</c> class). Give the player control of a car
    /// or a custom model, then detonate or end RC mode.
    /// </summary>
    public static partial class Rc
    {
        /// <summary>Gives the player control of an RC car at a position and heading.</summary>
        /// <remarks>
        /// The game moves the camera and the controls to an <c>rcbandit</c>. That model must be
        /// loaded first (<c>yield return Streaming.LoadModel(Model.Rcbandit)</c>): opcode
        /// <c>010C</c> does not request it and the game may crash if it is not in memory. The
        /// command is meant to be used while the player is inside a vehicle; on foot the player
        /// stays controllable while the RC car also responds.
        /// </remarks>
        public static void GiveCar(CVector position, float headingDegrees)
        {
            GameplayRuntime.EnsureGameThread();

            Model bandit = Model.Find("rcbandit");
            if (!Streaming.HasModelLoaded(bandit))
                throw GameplayException.ModelNotLoaded("Rc.GiveCar", bandit);

            ScriptCall.Call(ScriptCommands.GIVE_REMOTE_CONTROLLED_CAR_TO_PLAYER,
                Player.Local.Index, position.X, position.Y, position.Z, headingDegrees);
        }

        /// <summary>
        /// Gives the player control of a specific vehicle model in RC mode. The model must be
        /// loaded first: <c>yield return Streaming.LoadModel(Model.Rcbandit)</c>.
        /// </summary>
        public static void GiveModel(Model model, CVector position, float headingDegrees)
        {
            GameplayRuntime.EnsureGameThread();
            if (!model.IsValid || !model.IsVehicle)
                throw new GameplayException(
                    "Rc.GiveModel: " + model + " no es un modelo de vehículo.");
            if (!Streaming.HasModelLoaded(model))
                throw GameplayException.ModelNotLoaded("Rc.GiveModel", model);

            ScriptCall.Call(ScriptCommands.GIVE_REMOTE_CONTROLLED_MODEL_TO_PLAYER,
                Player.Local.Index, position.X, position.Y, position.Z, headingDegrees, model.Id);
        }

        /// <summary>The player's current RC vehicle, or an invalid <see cref="Car"/>.</summary>
        public static Car GetCar()
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.GET_REMOTE_CONTROLLED_CAR,
                Player.Local.Index, new LocalVar(0));
            return Car.FromHandle(ScriptCall.IntAt(locals, 0));
        }

        /// <summary>Detonates the RC buggy.</summary>
        public static void BlowUpBuggy()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.BLOW_UP_RC_BUGGY);
        }

        /// <summary>Leaves remote-control mode.</summary>
        public static void RemoveBuggy()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.REMOVE_RC_BUGGY);
        }

        /// <summary>Enables or disables manual RC detonation.</summary>
        public static void SetDetonate(bool state)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_ENABLE_RC_DETONATE, state);
        }

        /// <summary>Makes the RC vehicle detonate on contact.</summary>
        public static void SetDetonateOnContact(bool state)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_ENABLE_RC_DETONATE_ON_CONTACT, state);
        }
    }

    /// <summary>Helicopter commands (Sanny's <c>Heli</c> class) on a <see cref="Car"/>.</summary>
    public static partial class Heli
    {
        /// <summary>Makes the helicopter fly to a position at a speed.</summary>
        public static void GotoCoords(Car heli, CVector position, int speed)
        {
            Require(heli, "Heli.GotoCoords");
            ScriptCall.Call(ScriptCommands.HELI_GOTO_COORDS, heli.Handle,
                position.X, position.Y, position.Z, speed);
        }

        /// <summary>Forces the helicopter's heading in degrees, relative to north.</summary>
        public static void SetOrientation(Car heli, float headingDegrees)
        {
            Require(heli, "Heli.SetOrientation");
            ScriptCall.Call(ScriptCommands.SET_HELI_ORIENTATION, heli.Handle, headingDegrees);
        }

        /// <summary>Clears the forced heading.</summary>
        public static void ClearOrientation(Car heli)
        {
            Require(heli, "Heli.ClearOrientation");
            ScriptCall.Call(ScriptCommands.CLEAR_HELI_ORIENTATION, heli.Handle);
        }

        /// <summary>Limits how much the helicopter can tilt.</summary>
        public static void SetStabiliser(Car heli, bool state)
        {
            Require(heli, "Heli.SetStabiliser");
            ScriptCall.Call(ScriptCommands.SET_HELI_STABILISER, heli.Handle, state);
        }

        /// <summary>Fires the Hunter cannon.</summary>
        public static void FireHunterGun(Car heli)
        {
            Require(heli, "Heli.FireHunterGun");
            ScriptCall.Call(ScriptCommands.FIRE_HUNTER_GUN, heli.Handle);
        }

        /// <summary>Makes the helicopter crash and explode.</summary>
        public static void MakeComeCrashingDown(Car heli)
        {
            Require(heli, "Heli.MakeComeCrashingDown");
            ScriptCall.Call(ScriptCommands.MAKE_HELI_COME_CRASHING_DOWN, heli.Handle);
        }
    }

    /// <summary>Boat commands (Sanny's <c>Boat</c> class) on a <see cref="Car"/>.</summary>
    public static partial class Boat
    {
        /// <summary>Sails the boat to a position.</summary>
        public static void Goto(Car boat, CVector position)
        {
            Require(boat, "Boat.Goto");
            ScriptCall.Call(ScriptCommands.BOAT_GOTO_COORDS, boat.Handle,
                position.X, position.Y, position.Z);
        }

        /// <summary>Turns the engine off.</summary>
        public static void Stop(Car boat)
        {
            Require(boat, "Boat.Stop");
            ScriptCall.Call(ScriptCommands.BOAT_STOP, boat.Handle);
        }

        /// <summary>Sets the boat's maximum cruise speed.</summary>
        public static void SetCruiseSpeed(Car boat, float maxSpeed)
        {
            Require(boat, "Boat.SetCruiseSpeed");
            ScriptCall.Call(ScriptCommands.SET_BOAT_CRUISE_SPEED, boat.Handle, maxSpeed);
        }

        /// <summary>Anchors or releases the boat.</summary>
        public static void Anchor(Car boat, bool state)
        {
            Require(boat, "Boat.Anchor");
            ScriptCall.Call(ScriptCommands.ANCHOR_BOAT, boat.Handle, state);
        }
    }

    /// <summary>Plane commands (Sanny's <c>Plane</c> class) on a <see cref="Car"/>.</summary>
    public static partial class Plane
    {
        /// <summary>Makes the AI fly the plane to a position.</summary>
        /// <remarks>
        /// Opcode <c>04D2</c> only works on a real AI plane. In Vice City the stock
        /// <c>plane</c> models are <c>deaddodo</c>/<c>airtrain</c>, which are <c>CPlane</c> and follow
        /// <c>data/paths/flight*.dat</c>: the call is safe but the path wins. <c>skimmer</c> is a
        /// <c>CBoat</c> and <c>dodo</c> is not in the VC <c>.ide</c>, so there is no free AI plane to
        /// steer with this command.
        /// </remarks>
        public static void GotoCoords(Car plane, CVector position, int speed)
        {
            Require(plane, "Plane.GotoCoords");
            ScriptCall.Call(ScriptCommands.PLANE_GOTO_COORDS, plane.Handle,
                position.X, position.Y, position.Z, speed);
        }
    }

    /// <summary>Tank commands (Sanny's <c>Tank</c> class) on a <see cref="Car"/>.</summary>
    public static partial class Tank
    {
        /// <summary>Enables or disables detonating cars on contact.</summary>
        public static void SetDetonateCars(Car tank, bool state)
        {
            Require(tank, "Tank.SetDetonateCars");
            ScriptCall.Call(ScriptCommands.SET_TANK_DETONATE_CARS, tank.Handle, state);
        }
    }

    internal static class SpecialVehicleCheck
    {
        public static void Require(Car car, string action)
        {
            if (!car.Exists)
                throw GameplayException.Stale("coche", action);
        }
    }
}
