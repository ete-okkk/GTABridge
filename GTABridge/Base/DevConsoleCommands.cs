using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

namespace GTABridge
{
    /// <summary>
    /// SDK built-in commands exposed by the DevConsole: read-only inspection by default,
    /// with the two mutating helpers (<c>tp</c>, <c>spawn</c>) marked as mutations so the
    /// host and viewer require explicit confirmation. Every handler runs on the game thread
    /// and every native touch goes through the validated Gameplay wrappers.
    /// </summary>
    internal static class DevConsoleBuiltins
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void RegisterAll()
        {
            Register("help", "Muestra la ayuda de los comandos registrados", false, Help);
            Register("plugins", "Lista los plugins cargados o muestra el detalle de uno", false, Plugins);
            Register("player", "Muestra el estado del jugador", false, PlayerCommand);
            Register("inspect", "Inspecciona el jugador o una entidad", false, Inspect);
            Register("tp", "Teleporta al jugador a x y z", true, Teleport);
            Register("spawn", "Crea un vehiculo por modelo (opcionalmente en x y z)", true, Spawn);
            Register("hooks", "Lista los hooks instalados y verifica sus direcciones", false, Hooks);
            Register("env", "Muestra version, rutas, switches y entorno", false, Env);
            Register("log", "Lee las ultimas lineas del log de archivo (log tail [n])", false, LogTail);
            Register("metrics", "Lista las metricas publicadas por el SDK y los plugins", false, Metrics);
            Register("snapshot", "Exporta un snapshot de texto de la sesion", false, Snapshot);
            Register("eval", "Evalua una expresion C# (opt-in GTABRIDGE_DEVCONSOLE_EVAL=1; codigo arbitrario; requiere confirmed=true)", true, Eval);
        }

        private static void Register(string name, string summary, bool mutation,
            Func<string[], string> handler)
        {
            string error;
            DevConsoleCommandRegistry.Register(new DevConsoleCommandDefinition
            {
                Scope = string.Empty,
                Name = name,
                Summary = summary,
                Handler = handler,
                Mutation = mutation
            }, out error);
        }

        private static string Help(string[] args)
        {
            DevConsoleCommandDefinition[] commands = DevConsoleCommandRegistry.List();
            var sb = new StringBuilder();
            if (args.Length > 0)
            {
                DevConsoleCommandDefinition found;
                if (!DevConsoleCommandRegistry.TryResolve(args[0], out found))
                    throw new InvalidOperationException("unknown command: " + args[0]);
                sb.AppendLine(found.Name + (found.Scope.Length > 0 ? " (scope " + found.Scope + ")" : string.Empty));
                sb.AppendLine("  " + found.Summary);
                if (found.Mutation)
                    sb.Append("  changes game state: requires confirmed=true");
                return sb.ToString().TrimEnd();
            }

            sb.AppendLine("Commands (" + commands.Length + "):");
            foreach (DevConsoleCommandDefinition command in commands)
            {
                sb.Append("  ").Append(command.Name.PadRight(20));
                sb.Append(command.Summary);
                if (command.Mutation)
                    sb.Append(" [mutation]");
                sb.AppendLine();
            }
            return sb.ToString().TrimEnd();
        }

        private static string Plugins(string[] args)
        {
            IReadOnlyList<Type> types = PluginsLoader.LoadedPluginTypes;
            if (args.Length >= 2 && string.Equals(args[0], "info", StringComparison.OrdinalIgnoreCase))
            {
                Type match = FindPlugin(types, args[1]);
                if (match == null)
                    throw new InvalidOperationException("plugin not found: " + args[1]);
                var sb = new StringBuilder();
                PluginInfoAttribute info = null;
                object[] attributes = match.GetCustomAttributes(typeof(PluginInfoAttribute), true);
                if (attributes.Length > 0)
                    info = attributes[0] as PluginInfoAttribute;
                string label = Diagnostics.LabelFor(match) ?? match.Name;
                sb.AppendLine("plugin: " + label);
                sb.AppendLine("  class: " + match.FullName);
                if (info != null)
                {
                    if (!string.IsNullOrEmpty(info.Name)) sb.AppendLine("  name: " + info.Name);
                    if (!string.IsNullOrEmpty(info.Version)) sb.AppendLine("  version: " + info.Version);
                    if (!string.IsNullOrEmpty(info.Author)) sb.AppendLine("  author: " + info.Author);
                    if (!string.IsNullOrEmpty(info.Description)) sb.AppendLine("  description: " + info.Description);
                    if (!string.IsNullOrEmpty(info.Hotkeys)) sb.AppendLine("  hotkeys: " + info.Hotkeys);
                }
                foreach (DevConsoleCommandDefinition command in DevConsoleCommandRegistry.List())
                {
                    if (!string.IsNullOrEmpty(command.Scope) &&
                        string.Equals(command.Scope, label, StringComparison.OrdinalIgnoreCase))
                        sb.AppendLine("  command: " + command.FullName + " - " + command.Summary);
                }
                foreach (string metric in DevConsoleRuntime.GetMetricsLines())
                {
                    if (metric.StartsWith(label + "/", StringComparison.OrdinalIgnoreCase))
                        sb.AppendLine("  metric: " + metric);
                }
                return sb.ToString().TrimEnd();
            }

            if (args.Length > 0)
                throw new InvalidOperationException("usage: plugins [info <id>]");

            if (types == null || types.Count == 0)
                return "(no plugins loaded)";
            var list = new StringBuilder();
            for (int i = 0; i < types.Count; i++)
            {
                Type type = types[i];
                string label = Diagnostics.LabelFor(type) ?? type.Name;
                string description = PluginsLoader.DescribePlugin(type);
                list.Append(label).Append("  ").Append(description).AppendLine();
            }
            return list.ToString().TrimEnd();
        }

        private static Type FindPlugin(IReadOnlyList<Type> types, string id)
        {
            if (types == null)
                return null;
            for (int i = 0; i < types.Count; i++)
            {
                Type type = types[i];
                string label = Diagnostics.LabelFor(type) ?? type.Name;
                if (string.Equals(label, id, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(type.Name, id, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(type.FullName, id, StringComparison.OrdinalIgnoreCase))
                    return type;
            }
            return null;
        }

        private static void EnsurePlaying()
        {
            if (!Game.IsPlaying)
                throw new InvalidOperationException("no game in progress (start or load a game first)");
        }

        private static string PlayerCommand(string[] args)
        {
            EnsurePlaying();
            Player player = Player.Local;
            var sb = new StringBuilder();
            sb.AppendLine(string.Format(Inv, "health: {0:0.#}/{1}  armour: {2:0.#}/{3}",
                player.Health, player.MaxHealth, player.Armour, player.MaxArmour));
            sb.AppendLine("money: " + player.Money + "  wanted: " + player.WantedLevel +
                "  weapon: " + player.CurrentWeapon + "  dead: " + player.IsDead +
                "  protected: " + player.IsProtected);
            CVector pos = player.Position;
            sb.AppendLine("position: " + Vec(pos) + "  heading: " +
                player.Heading.ToString("0.#", Inv));
            ZoneInfo zone = player.Zone;
            sb.AppendLine("zone: " + (zone.IsValid ? zone.Name : "(unknown)") +
                "  skin: " + (player.SkinName ?? string.Empty));
            if (player.InCar)
            {
                Car car = player.CurrentCar;
                sb.AppendLine(car.Exists
                    ? "vehicle: " + CarLine(car)
                    : "vehicle: (in car, handle unavailable)");
            }
            else
            {
                sb.AppendLine("vehicle: on foot");
            }
            bool mission = false;
            string missionName = string.Empty;
            try { mission = Mission.IsActive; missionName = Mission.Name ?? string.Empty; } catch { }
            sb.AppendLine("mission: active=" + mission +
                (string.IsNullOrEmpty(missionName) ? string.Empty : " name=" + missionName));
            return sb.ToString().TrimEnd();
        }

        private static string Inspect(string[] args)
        {
            if (args.Length == 0)
                throw new InvalidOperationException(
                    "usage: inspect player | nearest <ped|car|object> | <ped|car|object> <handle>");
            EnsurePlaying();
            string target = args[0].ToLowerInvariant();
            if (target == "player")
                return PlayerCommand(new string[0]);

            Player player = Player.Local;
            CVector origin = player.Position;

            if (target == "nearest" && args.Length == 2)
            {
                string kind = args[1].ToLowerInvariant();
                if (kind == "ped")
                {
                    Ped ped = World.NearestPed(origin, 200f);
                    return ped.Exists ? PedLines(ped) : "no ped within 200 units";
                }
                if (kind == "car")
                {
                    Car car = World.NearestCar(origin, 200f);
                    return car.Exists ? CarLines(car) : "no car within 200 units";
                }
                if (kind == "object")
                {
                    MapObject obj = World.NearestObject(origin, 200f);
                    return obj.Exists ? ObjectLines(obj) : "no object within 200 units";
                }
                throw new InvalidOperationException("usage: inspect nearest <ped|car|object>");
            }

            if (args.Length == 2)
            {
                int handle;
                if (!int.TryParse(args[1], NumberStyles.Integer, Inv, out handle))
                    throw new InvalidOperationException("handle must be an integer: " + args[1]);
                if (target == "ped")
                {
                    Ped ped;
                    if (!Ped.TryFromHandle(handle, out ped))
                        return "ped #" + handle + ": not found";
                    return PedLines(ped);
                }
                if (target == "car")
                {
                    Car car;
                    if (!Car.TryFromHandle(handle, out car))
                        return "car #" + handle + ": not found";
                    return CarLines(car);
                }
                if (target == "object")
                {
                    MapObject obj;
                    if (!MapObject.TryFromHandle(handle, out obj))
                        return "object #" + handle + ": not found";
                    return ObjectLines(obj);
                }
            }

            throw new InvalidOperationException(
                "usage: inspect player | nearest <ped|car|object> | <ped|car|object> <handle>");
        }

        private static string PedLines(Ped ped)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Ped#" + ped.Handle + "  model=" + ModelLabel(ped.Model) +
                "  type=" + ped.Type);
            sb.AppendLine("position: " + Vec(ped.Position) +
                "  heading: " + ped.Heading.ToString("0.#", Inv));
            sb.AppendLine(string.Format(Inv, "health: {0:0.#}  armour: {1:0.#}", ped.Health, ped.Armour) +
                "  alive: " + ped.IsAlive + "  player: " + ped.IsPlayer +
                "  frozen: " + ped.IsFrozen + "  visible: " + ped.IsVisible);
            sb.AppendLine("inCar: " + ped.IsInCar + "  onFoot: " + ped.IsOnFoot +
                "  onScreen: " + ped.IsOnScreen + "  ambient: " + ped.IsAmbient +
                "  mission: " + ped.IsMission);
            return sb.ToString().TrimEnd();
        }

        private static string CarLines(Car car)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Car#" + car.Handle + "  model=" + ModelLabel(car.Model) +
                "  health: " + car.Health.ToString("0.#", Inv));
            sb.AppendLine("position: " + Vec(car.Position) +
                "  heading: " + car.Heading.ToString("0.#", Inv));
            sb.AppendLine("wrecked: " + car.IsWrecked + "  empty: " + car.IsEmpty +
                "  onFire: " + car.IsOnFire + "  lawEnforcement: " + car.IsLawEnforcement +
                "  onScreen: " + car.IsOnScreen);
            return sb.ToString().TrimEnd();
        }

        private static string ObjectLines(MapObject obj)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Object#" + obj.Handle + "  model=" + ModelLabel(obj.Model) +
                "  static: " + obj.IsStatic + "  collision: " + obj.HasCollision);
            sb.AppendLine("position: " + Vec(obj.Position) +
                "  heading: " + obj.Heading.ToString("0.#", Inv));
            sb.AppendLine("onScreen: " + obj.IsOnScreen + "  damaged: " + obj.HasBeenDamaged +
                "  inWater: " + obj.IsInWater);
            return sb.ToString().TrimEnd();
        }

        private static string CarLine(Car car)
        {
            return "Car#" + car.Handle + " model=" + ModelLabel(car.Model) +
                " health=" + car.Health.ToString("0.#", Inv) +
                " pos=" + Vec(car.Position);
        }

        private static string ModelLabel(Model model)
        {
            if (!model.IsValid)
                return "(invalid)";
            string name = string.IsNullOrEmpty(model.Name) ? "?" : model.Name;
            return name + "#" + model.Id.ToString(Inv);
        }

        private static string Vec(CVector v)
        {
            return string.Format(Inv, "({0:0.##}, {1:0.##}, {2:0.##})", v.X, v.Y, v.Z);
        }

        private static string Teleport(string[] args)
        {
            if (args.Length != 3)
                throw new InvalidOperationException("usage: tp <x> <y> <z>");
            EnsurePlaying();
            float x = ParseFloat(args[0], "x");
            float y = ParseFloat(args[1], "y");
            float z = ParseFloat(args[2], "z");
            Player.Local.SetPosition(new CVector(x, y, z));
            return "teleported player to " + Vec(new CVector(x, y, z));
        }

        private static string Spawn(string[] args)
        {
            if (args.Length != 1 && args.Length != 4)
                throw new InvalidOperationException("usage: spawn <modelo> [x y z]");
            EnsurePlaying();
            Model model = ResolveModel(args[0]);
            if (!model.IsVehicle)
                throw new InvalidOperationException(model + " is not a vehicle model");

            if (!model.IsLoaded)
            {
                Streaming.RequestModel(model);
                return "model " + ModelLabel(model) +
                    " is not loaded yet; requested it, run spawn again when loaded";
            }

            if (args.Length == 4)
            {
                float x = ParseFloat(args[1], "x");
                float y = ParseFloat(args[2], "y");
                float z = ParseFloat(args[3], "z");
                Car car = Car.Create(model, new CVector(x, y, z), 0f);
                return "spawned " + CarLine(car);
            }

            CVehicle vehicle = Game.SpawnVehicle(model, true);
            if (vehicle == null)
                throw new InvalidOperationException("could not spawn " + ModelLabel(model) +
                    " (model loading or vehicle pool full)");
            Car spawned = Car.From(vehicle);
            return "spawned " + CarLine(spawned);
        }

        private static Model ResolveModel(string text)
        {
            int id;
            if (int.TryParse(text, NumberStyles.Integer, Inv, out id))
            {
                try { return Model.FromId(id); }
                catch (GameplayException ex) { throw new InvalidOperationException(ex.Message, ex); }
            }
            Model model;
            if (!Model.TryFind(text, out model))
                throw new InvalidOperationException("unknown model: " + text);
            return model;
        }

        private static float ParseFloat(string text, string name)
        {
            float value;
            if (!float.TryParse(text, NumberStyles.Float, Inv, out value) ||
                float.IsNaN(value) || float.IsInfinity(value))
                throw new InvalidOperationException(name + " must be a finite number: " + text);
            return value;
        }

        private static string Hooks(string[] args)
        {
            string[] hooks = GameEvents.DescribeHooks();
            var sb = new StringBuilder();
            sb.AppendLine("GameEvents hooks installed: " + GameEvents.HookCount +
                " / expected " + hooks.Length);
            foreach (string line in hooks)
                sb.AppendLine("  " + line);
            string verify = GameEvents.VerifyAddresses();
            sb.AppendLine("address check: " + (verify == null ? "OK" : "MISMATCH " + verify));
            return sb.ToString().TrimEnd();
        }

        private static string Env(string[] args)
        {
            var sb = new StringBuilder();
            sb.AppendLine("sdk: " + Diagnostics.Version);
            sb.AppendLine("game: " + (GameInfo.Game.HasValue ? GameInfo.Game.Value.ToString() : "unknown") +
                " " + GameInfo.Version + "  exact=" + GameInfo.IsFingerprintExact);
            sb.AppendLine("executable: " + (GameInfo.ExecutablePath ?? "?"));
            sb.AppendLine("fileSize: " + GameInfo.FileSize + "  checksum: 0x" +
                GameInfo.PeChecksum.ToString("X8", Inv));
            sb.AppendLine("logFile: " + (Diagnostics.LogFile ?? "(disabled)"));
            sb.AppendLine("logLevel: " + Diagnostics.Level + "  console: " + Diagnostics.ConsoleEnabled +
                "  safeMode: " + Diagnostics.SafeMode);
            string[] names =
            {
                "GTABRIDGE_CONSOLE_HOST", "GTABRIDGE_CONSOLE", "GTABRIDGE_CONSOLE_STYLE",
                "GTABRIDGE_DEVCONSOLE_STATE", "GTABRIDGE_DEVCONSOLE_AUTOTEST",
                "GTABRIDGE_DEVCONSOLE_EVAL", "GTABRIDGE_DEVCONSOLE_PATH", "GTABRIDGE_LOG",
                "GTABRIDGE_LOGLEVEL", "GTABRIDGE_LOGDIR", "GTABRIDGE_SAFEMODE",
                "GTABRIDGE_DISABLE", "NO_COLOR"
            };
            foreach (string name in names)
            {
                string value = null;
                try { value = Environment.GetEnvironmentVariable(name); } catch { }
                if (!string.IsNullOrEmpty(value))
                    sb.AppendLine("env " + name + "=" + value);
            }
            AppendRemoteEnvironment(sb);
            sb.AppendLine("pipe: " + DevConsole.PipeName);
            sb.AppendLine("coreClr: " + Environment.Version);
            sb.AppendLine("process: pid=" + System.Diagnostics.Process.GetCurrentProcess().Id);
            return sb.ToString().TrimEnd();
        }

        internal static void AppendRemoteEnvironment(StringBuilder sb)
        {
            string listen = null;
            string policy = null;
            string token = null;
            string tokenFile = null;
            try
            {
                listen = Environment.GetEnvironmentVariable(DevConsoleRemote.ListenVariable);
                policy = Environment.GetEnvironmentVariable(DevConsoleRemote.PolicyVariable);
                token = Environment.GetEnvironmentVariable(DevConsoleRemote.TokenVariable);
                tokenFile = Environment.GetEnvironmentVariable(DevConsoleRemote.TokenFileVariable);
            }
            catch { }
            if (!string.IsNullOrEmpty(listen))
                sb.AppendLine("env " + DevConsoleRemote.ListenVariable + "=" + listen);
            if (!string.IsNullOrEmpty(policy))
                sb.AppendLine("env " + DevConsoleRemote.PolicyVariable + "=" + policy);
            if (!string.IsNullOrEmpty(token))
                sb.AppendLine("env " + DevConsoleRemote.TokenVariable + "=<redacted>");
            if (!string.IsNullOrEmpty(tokenFile))
                sb.AppendLine("env " + DevConsoleRemote.TokenFileVariable + "=<redacted path>");
        }

        private static string LogTail(string[] args)
        {
            if (args.Length < 1 || args.Length > 2 ||
                !string.Equals(args[0], "tail", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("usage: log tail [n]");
            int count = 20;
            if (args.Length == 2)
            {
                if (!int.TryParse(args[1], NumberStyles.Integer, Inv, out count))
                    throw new InvalidOperationException("n must be an integer");
                if (count < 1) count = 1;
                if (count > 200) count = 200;
            }

            string path = Diagnostics.LogFile;
            if (string.IsNullOrEmpty(path))
                return "(file logging disabled)";
            if (!File.Exists(path))
                return "(no log file at " + path + ")";

            var lines = new List<string>();
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete))
            {
                long start = Math.Max(0, stream.Length - 128 * 1024);
                stream.Seek(start, SeekOrigin.Begin);
                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                        lines.Add(line);
                }
            }
            int skip = Math.Max(0, lines.Count - count);
            var sb = new StringBuilder();
            for (int i = skip; i < lines.Count; i++)
            {
                if (sb.Length > 0) sb.AppendLine();
                sb.Append(lines[i]);
            }
            return sb.ToString();
        }

        private static string Metrics(string[] args)
        {
            return string.Join(Environment.NewLine, DevConsoleRuntime.GetMetricsLines());
        }

        private static string Eval(string[] args)
        {
            // The host intercepts 'eval' before the synchronous registry (compilation is
            // asynchronous and out of process); reaching this handler means no host ran it.
            throw new InvalidOperationException(
                "eval is handled asynchronously by the DevConsole host; use the viewer command " +
                "'eval <expresion>' with GTABRIDGE_DEVCONSOLE_EVAL=1 and confirmed=true");
        }

        private static string Snapshot(string[] args)
        {
            if (args.Length > 1)
                throw new InvalidOperationException("usage: snapshot [ruta]");
            string error;
            string path = DevConsoleRuntime.WriteSnapshot(args.Length == 1 ? args[0] : null, out error);
            if (path == null)
                throw new InvalidOperationException(error ?? "snapshot failed");
            return "snapshot written: " + path;
        }
    }
}
