using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace GTABridge.CommandGen
{
    internal static partial class Emit
    {
        /// <summary>
        /// Sanny classes with a typed wrapper. The value is the C# type they are emitted on
        /// (Char -&gt; Ped because the SDK calls the curated wrapper Ped).
        /// </summary>
        private static readonly Dictionary<string, string> TypedCommandTypes =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Audio", "Audio" },
                { "Blip", "Blip" },
                { "Boat", "Boat" },
                { "Camera", "Camera" },
                { "Car", "Car" },
                { "CardDecks", "CardDecks" },
                { "CarGenerator", "CarGenerator" },
                { "Char", "Ped" },
                { "Clock", "Clock" },
                { "Cutscene", "Cutscene" },
                { "CutsceneObject", "CutsceneObject" },
                { "Debugger", "Debugger" },
                { "Fx", "Fx" },
                { "Game", "GameRules" },
                { "Gang", "Gang" },
                { "Garage", "Garage" },
                { "Heli", "Heli" },
                { "Hud", "Hud" },
                { "KillFrenzy", "KillFrenzy" },
                { "Mission", "Mission" },
                { "Object", "MapObject" },
                { "ObjectPath", "ObjectPath" },
                { "Pad", "Pad" },
                { "Path", "Roads" },
                { "Phone", "Phone" },
                { "Pickup", "Pickup" },
                { "Plane", "Plane" },
                { "Player", "Player" },
                { "Rc", "Rc" },
                { "Restart", "Restart" },
                { "ScriptFire", "ScriptFire" },
                { "Shortcut", "TaxiShortcut" },
                { "Sound", "Audio" },
                { "Sphere", "Sphere" },
                { "Stat", "Stats" },
                { "Streaming", "Streaming" },
                { "StuckCarCheck", "StuckCarCheck" },
                { "Tank", "Tank" },
                { "Text", "Text" },
                { "Txd", "Txd" },
                { "Weather", "World" },
                { "World", "World" },
                { "Zone", "Zone" },
            };

        /// <summary>
        /// Sanny classes that are left out on purpose. Without this the gap would be a
        /// silent omission: <c>coverage.json</c> publishes them with their reason.
        /// </summary>
        private static readonly Dictionary<string, string> ExcludedClasses =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Credits", "reproduce los creditos y deja el script bloqueado" },
                { "Math", "son macros sobre variables de script (ABS_VAR_INT, ...): un out de C# no reproduce su semantica" },
            };

        /// <summary>Classes whose C# type is static: all their wrappers are static.</summary>
        /// <summary>A Sanny class left out on purpose, with its reason.</summary>
        internal sealed class ExcludedClass
        {
            public string Class { get; set; }
            public int Commands { get; set; }
            public string Reason { get; set; }
        }

        private static readonly HashSet<string> StaticCommandHosts =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Audio", "Boat", "Camera", "CardDecks", "Clock", "Cutscene", "Debugger", "Fx",
                "Game", "Gang", "Heli", "Hud", "KillFrenzy", "Mission", "Pad", "Path", "Plane",
                "Rc", "Restart", "Shortcut", "Sound", "Stat", "Streaming", "StuckCarCheck",
                "Tank", "Text", "Txd", "World", "Zone",
            };

        /// <summary>
        /// Member that represents the command receiver. Almost all wrappers are an SCM
        /// handle, but <c>Player</c> is identified by index.
        /// </summary>
        private static readonly Dictionary<string, string> SelfAccessors =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Player", "Index" },
            };

        /// <summary>Handles that <see cref="MissionScope"/> knows how to delete when the scope closes.</summary>
        private static readonly HashSet<string> TrackedHandles =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "Blip", "Car", "MapObject", "Ped", "Pickup", "ScriptFire", "Sphere",
            };

        /// <summary>
        /// Commands already covered by a curated member with the same signature. They are marked
        /// as CoveredBy instead of duplicating the method (C# does not allow two identical members).
        /// </summary>
        private static readonly Dictionary<string, string> CuratedCommandCoverage =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Blip.Remove", "Blip.Remove" },
                { "Boat.Anchor", "Boat.Anchor(Car, bool)" },
                { "Boat.Goto", "Boat.Goto(Car, CVector)" },
                { "Boat.SetCruiseSpeed", "Boat.SetCruiseSpeed(Car, float)" },
                { "Boat.Stop", "Boat.Stop(Car)" },
                { "Camera.Restore", "Camera.Restore" },
                { "CutsceneObject.AttachToComponent",
                    "CutsceneObject.AttachToComponent(CutsceneObject, ScriptString)" },
                { "Camera.SetNearClip", "Camera.SetNearClip" },
                { "Camera.SetZoom", "Camera.SetZoom" },
                { "Camera.Shake", "Camera.Shake" },
                { "Car.Delete", "Car.Delete" },
                { "Car.Explode", "Car.Explode" },
                { "Car.IsDead", "Car.IsDead" },
                { "Car.IsInWater", "Car.IsInWater" },
                { "Car.IsOnFire", "Car.IsOnFire" },
                { "Car.IsOnScreen", "Car.IsOnScreen" },
                { "Car.IsStopped", "Car.IsStopped" },
                { "Car.IsUpright", "Car.IsUpright" },
                { "Car.LockDoors", "Car.LockDoors" },
                { "Car.MarkAsNoLongerNeeded", "Car.MarkAsNoLongerNeeded" },
                { "Car.PopBoot", "Car.PopBoot" },
                { "Car.SetCanBeDamaged", "Car.SetCanBeDamaged" },
                { "Car.SetCruiseSpeed", "Car.SetCruiseSpeed" },
                { "Car.SetDrivingStyle", "Car.SetDrivingStyle" },
                { "Car.SetForwardSpeed", "Car.SetForwardSpeed" },
                { "Car.SetHeading", "Car.SetHeading" },
                { "Car.SetHeavy", "Car.SetHeavy" },
                { "Car.SetIdle", "Car.SetIdle" },
                { "Car.SetMission", "Car.SetMission" },
                { "Car.SetOnlyDamagedByPlayer", "Car.SetOnlyDamagedByPlayer" },
                { "Car.SetProofs", "Car.SetProofs" },
                { "Car.SetRandomRouteSeed", "Car.SetRandomRouteSeed" },
                { "Car.SetStrong", "Car.SetStrong" },
                { "Car.SetTaxiLights", "Car.SetTaxiLights" },
                { "Car.SetTraction", "Car.SetTraction" },
                { "Car.SetWatertight", "Car.SetWatertight" },
                { "Car.WanderRandomly", "Car.WanderRandomly" },
                { "Char.AddAmmo", "Ped.AddAmmo(WeaponType, int)" },
                { "Char.ClearThreatSearch", "Ped.ClearThreatSearch" },
                { "Char.ClearWaitState", "Ped.ClearWaitState" },
                { "Char.Delete", "Ped.Delete" },
                { "Char.GetWeaponInSlot", "Ped.GetWeapon(int)" },
                { "Char.GiveWeapon", "Ped.GiveWeapon(WeaponType, int)" },
                { "Char.IsDead", "Ped.IsDead" },
                { "Char.IsDucking", "Ped.IsDucking" },
                { "Char.IsInAnyCar", "Ped.IsInCar" },
                { "Char.IsInCar", "Ped.IsInCarWith(Car)" },
                { "Char.IsInWater", "Ped.IsInWater" },
                { "Char.IsMale", "Ped.IsMale" },
                { "Char.IsOnFoot", "Ped.IsOnFoot" },
                { "Char.IsOnScreen", "Ped.IsOnScreen" },
                { "Char.IsShooting", "Ped.IsShooting" },
                { "Char.IsSittingInAnyCar", "Ped.IsSittingInAnyCar" },
                { "Char.MarkAsNoLongerNeeded", "Ped.MarkAsNoLongerNeeded" },
                { "Char.RemoveAllWeapons", "Ped.RemoveAllWeapons" },
                { "Char.SetAccuracy", "Ped.SetAccuracy(int)" },
                { "Char.SetAnimGroup", "Ped.SetAnimGroup(AnimGroup)" },
                { "Char.SetAsPlayerFriend", "Ped.SetAsPlayerFriend(bool)" },
                { "Char.SetBleeding", "Ped.SetBleeding(bool)" },
                { "Char.SetCanBeShotInVehicle", "Ped.SetCanBeShotInVehicle(bool)" },
                { "Char.SetCantBeDraggedOut", "Ped.SetCantBeDraggedOut(bool)" },
                { "Char.SetCrouch", "Ped.SetCrouch(bool, int)" },
                { "Char.SetCurrentWeapon", "Ped.SetCurrentWeapon(WeaponType)" },
                { "Char.SetDrownsInWater", "Ped.SetDrownsInWater(bool)" },
                { "Char.SetHeading", "Ped.SetHeading(float)" },
                { "Char.SetMoney", "Ped.SetMoney(int)" },
                { "Char.SetNeverTargeted", "Ped.SetNeverTargeted(bool)" },
                { "Char.SetOnlyDamagedByPlayer", "Ped.SetOnlyDamagedByPlayer(bool)" },
                { "Char.SetPersonality", "Ped.SetPersonality(PedStat)" },
                { "Char.SetProofs", "Ped.SetProofs(bool, bool, bool, bool, bool)" },
                { "Char.SetRunning", "Ped.SetRunning(bool)" },
                { "Char.SetStayInCarWhenJacked", "Ped.SetStayInCarWhenJacked(bool)" },
                { "Char.SetStayInSamePlace", "Ped.SetStayInSamePlace(bool)" },
                { "Char.SetThreatSearch", "Ped.SetThreatSearch(int)" },
                { "Char.SetVisible", "Ped.SetVisible(bool)" },
                { "Char.StopLooking", "Ped.StopLooking" },
                { "Char.WarpIntoCar", "Ped.WarpIntoCar(Car)" },
                { "Clock.Restore", "Clock.Restore" },
                { "Clock.SetTimeScale", "Clock.SetTimeScale" },
                { "Clock.Store", "Clock.Store" },
                { "Gang.SetAttackPlayerWithCops", "Gang.SetAttackPlayerWithCops" },
                { "Gang.SetCarModel", "Gang.SetCarModel" },
                { "Gang.SetPedModels", "Gang.SetPedModels" },
                { "Gang.SetWeapons", "Gang.SetWeapons" },
                { "Garage.ChangeType", "Garage.ChangeType" },
                { "Garage.Close", "Garage.Close" },
                { "Garage.HasResprayHappened", "Garage.HasResprayHappened" },
                { "Garage.HasSlotBeenFilled", "Garage.HasSlotBeenFilled" },
                { "Garage.IsCarInMission", "Garage.IsCarInMission" },
                { "Garage.IsClosed", "Garage.IsClosed" },
                { "Garage.IsOpen", "Garage.IsOpen" },
                { "Garage.Open", "Garage.Open" },
                { "Garage.SetMaximumNumberOfCars", "Garage.SetMaximumNumberOfCars" },
                { "Garage.SetRotatingDoor", "Garage.SetRotatingDoor" },
                { "Garage.SetTargetCarForMission", "Garage.SetTargetCarForMission" },
                { "Heli.ClearOrientation", "Heli.ClearOrientation(Car)" },
                { "Heli.FireHunterGun", "Heli.FireHunterGun(Car)" },
                { "Heli.GotoCoords", "Heli.GotoCoords(Car, CVector, int)" },
                { "Heli.MakeComeCrashingDown", "Heli.MakeComeCrashingDown(Car)" },
                { "Heli.SetOrientation", "Heli.SetOrientation(Car, float)" },
                { "Heli.SetStabiliser", "Heli.SetStabiliser(Car, bool)" },
                { "Hud.FreezeTimer", "Hud.FreezeTimer" },
                { "Mission.Fail", "Mission.Fail" },
                { "Mission.Finish", "Mission.Finish" },
                { "Object.Delete", "MapObject.Delete" },
                { "Object.HasBeenDamaged", "MapObject.HasBeenDamaged" },
                { "Object.IsInWater", "MapObject.IsInWater" },
                { "Object.IsOnScreen", "MapObject.IsOnScreen" },
                { "Object.MarkAsNoLongerNeeded", "MapObject.MarkAsNoLongerNeeded" },
                { "Object.SetCollision", "MapObject.SetCollision" },
                { "Object.SetDrawLast", "MapObject.SetDrawLast" },
                { "Object.SetDynamic", "MapObject.SetDynamic" },
                { "Pad.IsButtonPressed", "Pad.IsButtonPressed" },
                { "Path.GetClosestCarNode", "Roads.GetClosestCarNode(CVector)" },
                { "Path.GetClosestCarNodeWithHeading", "Roads.GetClosestCarNodeWithHeading(CVector)" },
                { "Path.GetClosestCharNode", "Roads.GetClosestPedNode(CVector)" },
                { "Path.GetClosestStraightRoad", "Roads.GetClosestStraightRoad(CVector, float, float)" },
                { "Path.GetNthClosestCarNode", "Roads.GetNthClosestCarNode(CVector, int)" },
                { "Path.SwitchPedRoadsOff", "Roads.SwitchPedOff(CVector, CVector)" },
                { "Path.SwitchPedRoadsOn", "Roads.SwitchPedOn(CVector, CVector)" },
                { "Path.SwitchRoadsOff", "Roads.SwitchOff(CVector, CVector)" },
                { "Path.SwitchRoadsOn", "Roads.SwitchOn(CVector, CVector)" },
                { "Phone.Grab", "Phone.Grab" },
                { "Phone.TurnOff", "Phone.TurnOff" },
                { "Phone.TurnOn", "Phone.TurnOn" },
                { "Pickup.HasBeenCollected", "Pickup.HasBeenCollected" },
                { "Pickup.Remove", "Pickup.Remove" },
                { "Plane.GotoCoords", "Plane.GotoCoords(Car, CVector, int)" },
                { "Player.AddArmour", "Player.AddArmour" },
                { "Player.ClearWantedLevel", "Player.ClearWantedLevel" },
                { "Player.GiveWeapon", "Player.GiveWeapon" },
                { "Player.IsDead", "Player.IsDead" },
                { "Player.IsOnFoot", "Player.IsOnFoot" },
                { "Player.IsPlaying", "Player.IsPlaying" },
                { "Player.RemoveAllWeapons", "Player.RemoveAllWeapons" },
                { "Player.SetAmmo", "Player.SetAmmo" },
                { "Player.SetAutoAim", "Player.SetAutoAim" },
                { "Player.SetCanDoDriveBy", "Player.SetCanDoDriveBy" },
                { "Player.SetControl", "Player.SetControl" },
                { "Player.SetCurrentWeapon", "Player.SetCurrentWeapon" },
                { "Player.SetFastReload", "Player.SetFastReload" },
                { "Player.SetHeading", "Player.SetHeading" },
                { "Player.SetNeverGetsTired", "Player.SetNeverGetsTired" },
                { "Player.SetVisible", "Player.SetVisible" },
                { "Player.WarpIntoCar", "Player.WarpIntoCar" },
                { "Rc.BlowUpBuggy", "Rc.BlowUpBuggy" },
                { "Rc.GetCar", "Rc.GetCar" },
                { "Rc.GiveCarToPlayer", "Rc.GiveCar(CVector, float)" },
                { "Rc.GiveModelToPlayer", "Rc.GiveModel(Model, CVector, float)" },
                { "Rc.RemoveBuggy", "Rc.RemoveBuggy" },
                { "Rc.SetEnableDetonate", "Rc.SetDetonate(bool)" },
                { "Rc.SetEnableDetonateOnContact", "Rc.SetDetonateOnContact(bool)" },
                { "Restart.CancelOverride", "Restart.CancelOverride" },
                { "ScriptFire.IsExtinguished", "ScriptFire.IsExtinguished" },
                { "ScriptFire.Remove", "ScriptFire.Remove" },
                { "Sound.AddContinuous", "Audio.PlayLoop" },
                { "Sound.AddOneOffSound", "Audio.PlaySfx" },
                { "Sound.Remove", "Sound.Stop" },
                { "Sphere.Remove", "Sphere.Remove" },
                { "Stat.SetProgressTotal", "Stats.SetProgressTotal" },
                { "Stat.SetUniqueJumpsTotal", "Stats.SetUniqueJumpsTotal" },
                { "Streaming.HasModelLoaded", "Streaming.HasModelLoaded" },
                { "Tank.SetDetonateCars", "Tank.SetDetonateCars(Car, bool)" },
                { "Text.ClearHelp", "Text.ClearHelp" },
                { "Text.PrintHelp", "Text.PrintHelp(GxtKey)" },
                { "Txd.Remove", "Txd.Remove" },
                { "Weather.Force", "World.SetWeather(Weather)" },
                { "Weather.ForceNow", "World.SetWeatherNow(Weather)" },
                { "Weather.Release", "World.ReleaseWeather" },
                { "Zone.GetRandomChar", "Zone.GetRandomChar" },
                { "Zone.SetCarInfo", "Zone.SetCarInfo" },
                { "Zone.SetGroup", "Zone.SetGroup" },
                { "Zone.SetPedInfo", "Zone.SetPedInfo" },
            };

        private static readonly Dictionary<string, string> EnumAliases =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "GangType", "GangId" },
                // WeatherType is not generated: the SDK already exposes CWeather.Weather (short).
                { "WeatherType", "Weather" },
            };

        private static readonly HashSet<string> ExternalEnums =
            new HashSet<string>(StringComparer.Ordinal) { "PedType", "MoveState", "GangType" };

        /// <summary>
        /// Types that Sanny uses in <c>vc.json</c> but that are not in its enum table (there are
        /// no values to generate). They are emitted as <c>int</c>, which is how Sanny treats them;
        /// this is documented in the wrapper's comment.
        /// </summary>
        private static readonly HashSet<string> IntFallbackTypes =
            new HashSet<string>(StringComparer.Ordinal) { "ControllerMode" };

        /// <summary>Handle types with public <c>FromHandle</c> and <c>Handle</c>.</summary>
        private static readonly Dictionary<string, string> HandleStructs =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Blip", "Blip" },
                { "CarGenerator", "CarGenerator" },
                { "CutsceneObject", "CutsceneObject" },
                { "Garage", "Garage" },
                { "ObjectPath", "ObjectPath" },
                { "Phone", "Phone" },
                { "Pickup", "Pickup" },
                { "ScriptFire", "ScriptFire" },
                { "Sphere", "Sphere" },
            };

        /// <summary>A command with the Sanny class it comes from (several can share a C# type).</summary>
        internal sealed class ClassCommand
        {
            public string SannyClass { get; set; }
            public NativeCommand Command { get; set; }
        }

        /// <summary>
        /// Status of a catalog command. <c>Generated</c> only has the generator's wrapper;
        /// <c>Ported</c> is covered by a hand-reviewed curated member; <c>Verified</c> has been
        /// exercised in game and there is a log (see <see cref="Verified"/>).
        /// </summary>
        internal sealed class CommandStatus
        {
            public string Sanny { get; set; }
            public string Opcode { get; set; }
            public string SannyClass { get; set; }
            public string Type { get; set; }
            public string Member { get; set; }
            public string Status { get; set; }
        }

        internal static HashSet<string> ExcludedSannyClasses
        {
            get { return new HashSet<string>(ExcludedClasses.Keys, StringComparer.Ordinal); }
        }

        internal static IEnumerable<KeyValuePair<string, string>> EmitTypedCommandFiles(
            NativeSnapshot snapshot, EnumSnapshot enums,
            Dictionary<string, CommandDescription> descriptions = null)
        {
            var enumNames = new HashSet<string>(enums.Enums.Select(e => e.Name), StringComparer.Ordinal);

            // One file per C# TYPE, not per Sanny class: Audio+Sound and World+Weather share
            // a type. Previously two files with the same name were emitted and the second
            // overwrote the first (World.g.cs ate Weather's generated command).
            foreach (var group in TypedCommandTypes
                .OrderBy(m => m.Value, StringComparer.Ordinal)
                .GroupBy(m => m.Value, StringComparer.Ordinal))
            {
                var commands = group
                    .SelectMany(m => snapshot.Commands
                        .Where(c => string.Equals(c.Class, m.Key, StringComparison.Ordinal))
                        .Where(c => !IsCuratedCovered(c))
                        .Select(c => new ClassCommand { SannyClass = m.Key, Command = c }))
                    .OrderBy(e => e.Command.Member, StringComparer.Ordinal)
                    .ToList();

                // A class with no commands of its own does not generate a file: it would declare
                // an empty partial that the curated (static) type would have to accept.
                if (commands.Count == 0)
                    continue;

                string code = EmitTypedCommandFile(group.Key, commands, enumNames, descriptions);
                if (code == null)
                    continue;

                yield return new KeyValuePair<string, string>(
                    Rel("GTABridge/Gameplay/Generated/Commands/" + group.Key + ".g.cs"), code);
            }
        }

        /// <summary>
        /// Status of the 810 wrapped commands (637 generated + 173 <c>CoveredBy</c>) and of
        /// the excluded ones with their reason. It fails if an included command with a class
        /// has no wrapper: it would be a gap counted as covered.
        /// </summary>
        internal static List<CommandStatus> BuildCommandStatuses(NativeSnapshot snapshot,
            EnumSnapshot enums, Dictionary<string, VerifiedEntry> verified)
        {
            var enumNames = new HashSet<string>(enums.Enums.Select(e => e.Name), StringComparer.Ordinal);
            var statuses = new List<CommandStatus>();
            var missing = new List<string>();

            foreach (NativeCommand command in snapshot.Commands)
            {
                if (string.IsNullOrEmpty(command.Class))
                    continue;
                if (ExcludedClasses.ContainsKey(command.Class))
                    continue;
                if (!TypedCommandTypes.ContainsKey(command.Class))
                {
                    missing.Add(command.Name + " (clase sin tipo C#: " + command.Class + ")");
                    continue;
                }

                string typeName = TypedCommandTypes[command.Class];
                bool curated = IsCuratedCovered(command);
                string member;

                if (curated)
                {
                    member = CuratedMember(CuratedCommandCoverage[command.Class + "." + command.Member]);
                }
                else
                {
                    // Only counts what AppendCommand really emits; this way the status does not
                    // publish wrappers the generator discards due to unsupported types.
                    var probe = new StringBuilder();
                    AppendCommand(probe, command, command.Class, typeName, enumNames,
                        StaticCommandHosts.Contains(command.Class));
                    if (probe.Length == 0)
                        continue;
                    member = Naming.Identifier(command.Member);
                }

                statuses.Add(new CommandStatus
                {
                    Sanny = command.Name,
                    Opcode = command.Id,
                    SannyClass = command.Class,
                    Type = typeName,
                    Member = member,
                    Status = verified.ContainsKey(command.Name)
                        ? "Verified"
                        : curated ? "Ported" : "Generated",
                });
            }

            if (missing.Count > 0)
                throw new InvalidOperationException(
                    "comandos con clase que no tienen wrapper ni estan excluidos: " +
                    string.Join(", ", missing) + ".");

            return statuses;
        }

        /// <summary>C# member of the curated signature: <c>"Car.SetHealth"</c> or <c>"X.Y(Tipo)"</c>.</summary>
        private static string CuratedMember(string signature)
        {
            int paren = signature.IndexOf('(');
            if (paren >= 0)
                signature = signature.Substring(0, paren);
            int dot = signature.LastIndexOf('.');
            return dot >= 0 ? signature.Substring(dot + 1) : signature;
        }

        private static bool IsCuratedCovered(NativeCommand command)
        {
            return CuratedCommandCoverage.ContainsKey(command.Class + "." + command.Member);
        }

        internal static int CountTypedCommands(NativeSnapshot snapshot)
        {
            return snapshot.Commands.Count(c => !string.IsNullOrEmpty(c.Class) &&
                TypedCommandTypes.ContainsKey(c.Class) && !IsCuratedCovered(c));
        }

        internal static int CountEmittedCommands(NativeSnapshot snapshot, string sannyClass,
            EnumSnapshot enums)
        {
            var enumNames = new HashSet<string>(enums.Enums.Select(e => e.Name), StringComparer.Ordinal);
            string typeName = TypedCommandTypes[sannyClass];
            bool staticHost = StaticCommandHosts.Contains(sannyClass);
            int count = 0;
            var sb = new StringBuilder();
            foreach (NativeCommand command in snapshot.Commands.Where(c =>
                string.Equals(c.Class, sannyClass, StringComparison.Ordinal) && !IsCuratedCovered(c)))
            {
                int before = sb.Length;
                AppendCommand(sb, command, sannyClass, typeName, enumNames, staticHost);
                if (sb.Length > before)
                    count++;
            }

            return count;
        }

        /// <summary>Out-of-scope classes with their reason, for coverage.json and the docs.</summary>
        internal static List<ExcludedClass> ExcludedClassReport(NativeSnapshot snapshot)
        {
            return ExcludedClasses.OrderBy(e => e.Key, StringComparer.Ordinal)
                .Select(e => new ExcludedClass
                {
                    Class = e.Key,
                    Commands = snapshot.Commands.Count(c => string.Equals(c.Class, e.Key,
                        StringComparison.Ordinal)),
                    Reason = e.Value,
                })
                .ToList();
        }

        internal static int CountExcludedCommands(NativeSnapshot snapshot)
        {
            return snapshot.Commands.Count(c => c.Class != null && ExcludedClasses.ContainsKey(c.Class));
        }

        internal static int CountCuratedCoveredCommands(NativeSnapshot snapshot, string sannyClass)
        {
            return snapshot.Commands.Count(c => string.Equals(c.Class, sannyClass,
                StringComparison.Ordinal) && IsCuratedCovered(c));
        }

        private static string EmitTypedCommandFile(string typeName, List<ClassCommand> commands,
            HashSet<string> enumNames, Dictionary<string, CommandDescription> descriptions)
        {
            bool staticHost = commands.Any(c => StaticCommandHosts.Contains(c.SannyClass));
            string declaration = staticHost
                ? "    public static partial class " + typeName
                : "    public readonly partial struct " + typeName;

            var sb = new StringBuilder();
            sb.Append("// <auto-generated />\n");
            sb.Append("// Generated by tools/CommandGen from vc.json. Do not edit by hand.\n");
            sb.Append("// Typed wrappers for the Sanny class ");
            sb.Append(string.Join(", ", commands.Select(c => "'" + c.SannyClass + "'")
                .Distinct(StringComparer.Ordinal).OrderBy(c => c, StringComparer.Ordinal)))
                .Append(".\n\n");
            sb.Append("using System;\n");
            sb.Append("using GTABridge.ViceCity;\n\n");
            sb.Append("namespace GTABridge.Gameplay\n{\n");
            sb.Append(declaration).Append("\n    {\n");

            int before = sb.Length;
            foreach (ClassCommand entry in commands.OrderBy(c => c.Command.Member, StringComparer.Ordinal))
            {
                AppendCommand(sb, entry.Command, entry.SannyClass, typeName, enumNames,
                    StaticCommandHosts.Contains(entry.SannyClass), descriptions);
            }

            // If no signature fits (unsupported types), an empty partial is not emitted.
            if (sb.Length == before)
                return null;

            sb.Append("    }\n}\n");
            return sb.ToString();
        }

        /// <summary>
        /// XML documentation of the wrapper. With an entry in <c>data/descriptions.json</c> the
        /// real summary and the <c>&lt;param&gt;</c>/<c>&lt;returns&gt;</c> are emitted; without it
        /// the "Sanny X." marker is kept so the gap stays visible.
        /// </summary>
        private static void AppendDocumentation(StringBuilder sb, NativeCommand command,
            CommandDescription description, IList<string> parameterNames, bool property)
        {
            bool documented = description != null && !string.IsNullOrWhiteSpace(description.Summary);
            if (documented)
            {
                sb.Append("        /// <summary>").Append(Descriptions.Xml(description.Summary.Trim()))
                    .Append("</summary>\n");
            }
            else
            {
                sb.Append("        /// <summary>Sanny <c>").Append(command.Name)
                    .Append("</c>.</summary>\n");
            }

            if (description != null && description.Params != null)
            {
                foreach (string parameter in parameterNames)
                {
                    string text;
                    if (description.Params.TryGetValue(parameter, out text) &&
                        !string.IsNullOrWhiteSpace(text))
                    {
                        sb.Append("        /// <param name=\"").Append(parameter).Append("\">")
                            .Append(Descriptions.Xml(text.Trim())).Append("</param>\n");
                    }
                }
            }

            if (description != null && !string.IsNullOrWhiteSpace(description.Returns))
            {
                sb.Append(property ? "        /// <value>" : "        /// <returns>")
                    .Append(Descriptions.Xml(description.Returns.Trim()))
                    .Append(property ? "</value>\n" : "</returns>\n");
            }
        }

        private static void AppendCommand(StringBuilder sb, NativeCommand command, string sannyClass,
            string typeName, HashSet<string> enumNames, bool staticHost,
            Dictionary<string, CommandDescription> descriptions = null)
        {
            bool constructor = command.Constructor;
            bool isStatic = command.Static || constructor || staticHost;
            var inputs = command.Args.Where(a => a.Direction == "in").ToList();
            var outputs = command.Args.Where(a => a.Direction == "out").ToList();

            bool implicitSelf = !isStatic && inputs.Count > 0 &&
                string.Equals(inputs[0].Type, sannyClass, StringComparison.Ordinal);
            if (!isStatic && !implicitSelf)
                return;
            if (implicitSelf)
                inputs.RemoveAt(0);

            var parameterTypes = new List<string>();
            var parameterNames = new List<string>();
            foreach (NativeArg input in inputs)
            {
                string type = InputType(input.Type, enumNames);
                if (type == null)
                    return;
                parameterTypes.Add(type);
                parameterNames.Add(Naming.Identifier(input.Name));
            }

            if (command.Condition && outputs.Count > 0)
                return;

            // A single return: the return value. Several: out parameters (Sanny calls them
            // outputs; C# has no tuples in 7.3 without ValueTuple, and out is explicit).
            string returnType = null;
            bool outParameters = false;
            if (outputs.Count == 1)
            {
                returnType = OutputType(outputs[0].Type, enumNames);
                if (returnType == null)
                    return;
            }
            else if (outputs.Count == 3 && outputs.All(o => o.Type == "float"))
            {
                returnType = "CVector";
            }
            else if (outputs.Count > 1)
            {
                outParameters = true;
                foreach (NativeArg output in outputs)
                {
                    string outType = OutputType(output.Type, enumNames);
                    if (outType == null)
                        return;
                    parameterTypes.Add("out " + outType);
                    parameterNames.Add(Naming.Identifier(output.Name));
                }
            }

            string member = Naming.Identifier(command.Member);
            string sanny = "        [Sanny(\"" + command.Name + "\", 0x" +
                command.Id.PadLeft(4, '0') + ", ClassName = \"" + sannyClass + "\")]\n";

            CommandDescription description = null;
            if (descriptions != null)
                descriptions.TryGetValue(command.Name, out description);

            bool property = command.Condition && !isStatic && parameterNames.Count == 0;
            if (property)
            {
                AppendDocumentation(sb, command, description, parameterNames, true);
                sb.Append(sanny);
                sb.Append("        public bool ").Append(member).Append("\n        {\n");
                sb.Append("            get\n            {\n");
                AppendGuardAndCondition(sb, command, sannyClass, typeName, inputs);
                sb.Append("            }\n        }\n\n");
                return;
            }

            string modifier = isStatic ? "        public static " : "        public ";
            string resultType = command.Condition ? "bool" : (returnType ?? "void");
            AppendDocumentation(sb, command, description, parameterNames, false);
            sb.Append(sanny);
            sb.Append(modifier).Append(resultType).Append(' ').Append(member).Append('(');
            for (int i = 0; i < parameterTypes.Count; i++)
            {
                if (i > 0)
                    sb.Append(", ");
                sb.Append(parameterTypes[i]).Append(' ').Append(parameterNames[i]);
            }
            sb.Append(")\n        {\n");

            if (!isStatic)
                sb.Append("            Ensure(\"").Append(typeName).Append('.').Append(member)
                    .Append("\");\n");

            // A Create with an unloaded model leaves the entity invisible (or crashes in the pool):
            // the wrapper says so before touching the engine, without loading anything on its own.
            if (command.Constructor)
            {
                for (int i = 0; i < inputs.Count; i++)
                {
                    if (!inputs[i].Type.StartsWith("model_", StringComparison.Ordinal))
                        continue;
                    sb.Append("            if (!").Append(parameterNames[i]).Append(".IsLoaded)\n");
                    sb.Append("                throw GameplayException.ModelNotLoaded(\"")
                        .Append(typeName).Append('.').Append(member).Append("\", ")
                        .Append(parameterNames[i]).Append(");\n");
                }
            }

            var callArgs = new List<string>();
            if (!isStatic)
                callArgs.Add(SelfExpression(sannyClass));
            for (int i = 0; i < inputs.Count; i++)
                callArgs.Add(PassArgument(inputs[i].Type, parameterNames[i], enumNames));
            for (int i = 0; i < outputs.Count; i++)
                callArgs.Add("new LocalVar(" + i + ")");

            string call = "ScriptCall." + (command.Condition ? "Condition" :
                (outputs.Count == 0 ? "Call" : "Run"));
            string args = string.Join(", ", callArgs);

            if (command.Condition)
            {
                sb.Append("            return ").Append(call).Append('(')
                    .Append(InvokeArguments(command.Id, args)).Append(");\n");
            }
            else if (outParameters)
            {
                sb.Append("            int[] locals = ").Append(call).Append('(')
                    .Append(InvokeArguments(command.Id, args)).Append(");\n");
                for (int i = 0; i < outputs.Count; i++)
                {
                    sb.Append("            ").Append(parameterNames[parameterTypes.Count - outputs.Count + i])
                        .Append(" = ").Append(OutputExpression(outputs[i], enumNames, i)).Append(";\n");
                }
            }
            else if (outputs.Count > 0)
            {
                sb.Append("            int[] locals = ").Append(call).Append('(')
                    .Append(InvokeArguments(command.Id, args)).Append(");\n");
                if (command.Constructor && TrackedHandles.Contains(returnType))
                {
                    // A handle created from a scope is deleted automatically when it closes, just
                    // like the curated Create() calls. With no active scope the registration does nothing.
                    sb.Append("            ").Append(returnType).Append(" handle = ")
                        .Append(OutputExpression(outputs, returnType, enumNames)).Append(";\n");
                    sb.Append("            MissionScope.Track(handle);\n");
                    sb.Append("            return handle;\n");
                }
                else
                {
                    sb.Append("            return ").Append(OutputExpression(outputs, returnType, enumNames))
                        .Append(";\n");
                }
            }
            else
            {
                sb.Append("            ").Append(call).Append('(')
                    .Append(InvokeArguments(command.Id, args)).Append(");\n");
            }

            sb.Append("        }\n\n");
        }

        private static void AppendGuardAndCondition(StringBuilder sb, NativeCommand command,
            string sannyClass, string typeName, List<NativeArg> inputs)
        {
            sb.Append("                Ensure(\"").Append(typeName).Append('.')
                .Append(Naming.Identifier(command.Member)).Append("\");\n");
            var args = new List<string> { SelfExpression(sannyClass) };
            foreach (NativeArg input in inputs)
                args.Add(PassArgument(input.Type, Naming.Identifier(input.Name), null));

            sb.Append("                return ScriptCall.Condition(")
                .Append(InvokeArguments(command.Id, string.Join(", ", args))).Append(");\n");
        }

        /// <summary>Expression of the command receiver (handle or player index).</summary>
        private static string SelfExpression(string sannyClass)
        {
            string accessor;
            return SelfAccessors.TryGetValue(sannyClass, out accessor) ? accessor : "Handle";
        }

        private static string InvokeArguments(string opcode, string args)
        {
            string command = "(ScriptCommands)0x" + opcode;
            return string.IsNullOrEmpty(args) ? command : command + ", " + args;
        }

        private static string InputType(string type, HashSet<string> enumNames)
        {
            switch (type)
            {
                case "int":
                case "unsigned int":
                case "short":
                case "unsigned short":
                case "char":
                case "unsigned char":
                case "any":
                    return "int";
                case "float":
                    return "float";
                case "bool":
                    return "bool";
                case "string":
                    return "ScriptString";
                case "gxt_key":
                    return "GxtKey";
                case "zone_key":
                    return "NavZoneKey";
                case "SfxMission":
                    // Sanny declares it as string (there is no value enum); the bridge wants
                    // ScriptString, not a raw string.
                    return "ScriptString";
                case "model_any":
                case "model_char":
                case "model_vehicle":
                case "model_object":
                    return "Model";
                case "Char":
                    return "Ped";
                case "Car":
                    return "Car";
                case "Object":
                    return "MapObject";
                case "Player":
                    return "Player";
                case "Blip":
                    return "Blip";
            }

            string handleInput;
            if (HandleStructs.TryGetValue(type, out handleInput))
                return handleInput;
            if (IntFallbackTypes.Contains(type))
                return "int";

            return EnumType(type, enumNames);
        }

        private static string OutputType(string type, HashSet<string> enumNames)
        {
            switch (type)
            {
                case "int":
                case "unsigned int":
                case "short":
                case "unsigned short":
                case "char":
                case "unsigned char":
                case "any":
                    return "int";
                case "float":
                    return "float";
                case "bool":
                    return "bool";
                case "model_any":
                case "model_char":
                case "model_vehicle":
                case "model_object":
                    return "Model";
                case "Char":
                    return "Ped";
                case "Car":
                    return "Car";
                case "Object":
                    return "MapObject";
                case "Player":
                    return "Player";
                case "Blip":
                    return "Blip";
            }

            string handleOutput;
            if (HandleStructs.TryGetValue(type, out handleOutput))
                return handleOutput;
            if (IntFallbackTypes.Contains(type))
                return "int";

            return EnumType(type, enumNames);
        }

        private static string EnumType(string type, HashSet<string> enumNames)
        {
            if (string.IsNullOrEmpty(type))
                return null;

            string alias;
            if (EnumAliases.TryGetValue(type, out alias))
                return alias;
            if (enumNames.Contains(type) || ExternalEnums.Contains(type))
                return type;
            return null;
        }

        private static string PassArgument(string type, string expression, HashSet<string> enumNames)
        {
            switch (type)
            {
                case "gxt_key":
                case "zone_key":
                    return expression + ".ToScriptString()";
                case "model_any":
                case "model_char":
                case "model_vehicle":
                case "model_object":
                    return expression + ".Id";
                case "Char":
                case "Car":
                case "Object":
                    return expression + ".Handle";
                case "Player":
                    return expression + ".Index";
            }

            if (HandleStructs.ContainsKey(type))
                return expression + ".Handle";

            return expression;
        }

        private static string OutputExpression(List<NativeArg> outputs, string returnType,
            HashSet<string> enumNames)
        {
            if (returnType == "CVector")
            {
                return "new CVector(ScriptCall.FloatAt(locals, 0), " +
                    "ScriptCall.FloatAt(locals, 1), ScriptCall.FloatAt(locals, 2))";
            }

            return OutputExpression(outputs[0], enumNames, 0);
        }

        /// <summary>Expression that reads an output from the locals array.</summary>
        private static string OutputExpression(NativeArg output, HashSet<string> enumNames, int index)
        {
            string read = "ScriptCall.IntAt(locals, " + index + ")";
            string type = output.Type;
            switch (type)
            {
                case "float":
                    return "ScriptCall.FloatAt(locals, " + index + ")";
                case "bool":
                    return read + " != 0";
                case "model_any":
                case "model_char":
                case "model_vehicle":
                case "model_object":
                    return "Model.FromId(" + read + ")";
                case "Char":
                    return "Ped.FromHandle(" + read + ")";
                case "Car":
                    return "Car.FromHandle(" + read + ")";
                case "Object":
                    return "MapObject.FromHandle(" + read + ")";
                case "Blip":
                    return "Blip.FromHandle(" + read + ")";
                case "Garage":
                    return "Garage.FromHandle(" + read + ")";
                case "Phone":
                    return "Phone.FromHandle(" + read + ")";
                case "Pickup":
                    return "Pickup.FromHandle(" + read + ")";
                case "ScriptFire":
                    return "ScriptFire.FromHandle(" + read + ")";
                case "Sphere":
                    return "Sphere.FromHandle(" + read + ")";
                case "CarGenerator":
                    return "CarGenerator.FromHandle(" + read + ")";
                case "CutsceneObject":
                    return "CutsceneObject.FromHandle(" + read + ")";
                case "ObjectPath":
                    return "ObjectPath.FromHandle(" + read + ")";
                case "Player":
                    return "Player.From(" + read + ")";
            }

            if (IntFallbackTypes.Contains(type))
                return read;
            string enumType = EnumType(type, enumNames);
            if (enumNames != null && enumType != null)
                return "(" + enumType + ")" + read;
            return read;
        }
    }
}
