using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GTABridge.Studio.Core
{
    /// <summary>Un ejemplo de la galeria: id estable, claves de texto y fuente C#.</summary>
    public sealed class SampleInfo
    {
        public SampleInfo(string id, string nameKey, string descriptionKey)
        {
            Id = id;
            NameKey = nameKey;
            DescriptionKey = descriptionKey;
        }

        /// <summary>Identificador que viaja en <see cref="CreatePluginRequest.SampleId"/>.</summary>
        public string Id { get; }

        public string NameKey { get; }

        public string DescriptionKey { get; }
    }

    /// <summary>
    /// Galeria de ejemplos de Studio (docs/studio.md §13, P2). Cada ejemplo sustituye el
    /// <c>Plugin.cs</c> de la plantilla por un script que compila y se juega tal cual.
    /// </summary>
    public static class Samples
    {
        public const string Empty = "empty";
        public const string Mission = "mission";
        public const string Vehicle = "vehicle";
        public const string Hud = "hud";

        /// <summary>Nombre del fichero que genera la plantilla y que el ejemplo reescribe.</summary>
        public const string FileName = "Plugin.cs";

        public static readonly IReadOnlyList<SampleInfo> All = new[]
        {
            new SampleInfo(Empty, "SampleEmpty", string.Empty),
            new SampleInfo(Mission, "SampleMission", "SampleHint"),
            new SampleInfo(Vehicle, "SampleVehicle", "SampleHint"),
            new SampleInfo(Hud, "SampleHud", "SampleHint")
        };

        public static bool IsKnown(string id)
        {
            if (string.IsNullOrEmpty(id))
                return false;

            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Id, id, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        /// <summary>Codigo del ejemplo con el namespace y el id ya puestos, o null si es "vacio".</summary>
        public static string Source(string id, string projectName, string author)
        {
            string template;
            switch (id)
            {
                case Mission:
                    template = MissionSource;
                    break;
                case Vehicle:
                    template = VehicleSource;
                    break;
                case Hud:
                    template = HudSource;
                    break;
                default:
                    return null;
            }

            return template
                .Replace("__NAMESPACE__", projectName ?? "MiMod")
                .Replace("__ID__", projectName ?? "MiMod")
                .Replace("__AUTHOR__", string.IsNullOrWhiteSpace(author) ? "Tu nombre" : author);
        }

        /// <summary>
        /// Escribe el ejemplo en <c>&lt;proyecto&gt;\Plugin.cs</c>. Devuelve la ruta escrita o
        /// null si el ejemplo es "vacio" (se deja la plantilla).
        /// </summary>
        public static string Write(string projectDirectory, string id, string projectName, string author)
        {
            if (string.IsNullOrEmpty(projectDirectory))
                throw new ArgumentNullException(nameof(projectDirectory));
            if (!IsKnown(id) || id == Empty)
                return null;

            string source = Source(id, projectName, author);
            if (source == null)
                return null;

            string path = Path.Combine(projectDirectory, FileName);
            File.WriteAllText(path, source, new UTF8Encoding(false));
            return path;
        }

        private const string MissionSource =
@"using System.Collections;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;

namespace __NAMESPACE__
{
    /// <summary>
    /// Ejemplo de mision: F9 crea un actor armado con M4 y un blip amarillo; MissionScope
    /// lo limpia a los 15 segundos aunque el script falle.
    /// </summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Hotkeys = ""F9"",
        Description = ""Mision de ejemplo generada por GTABridge Studio."")]
    public sealed class MisionDemo : Script
    {
        protected override IEnumerator Main()
        {
            while (true)
            {
                yield return Wait.Frames(1);

                if (!Game.IsPlaying) continue;               // menu, carga, muerte...
                if (!IsKeyJustPressed(Keys.F9)) continue;    // una vez por pulsacion

                Ped yo = Player.Local.Ped;
                if (!yo.Exists) continue;

                // Nada se crea sin su modelo cargado.
                yield return Streaming.LoadModel(Model.Male01);
                yield return Streaming.LoadModel(WeaponModel.M4);

                using (MissionScope.Begin(""MisionDemo""))
                {
                    CVector pos = yo.Position;
                    Ped actor = Ped.Create(
                        Model.Male01, new CVector(pos.X + 2f, pos.Y + 2f, pos.Z), 180f);
                    actor.GiveWeapon(WeaponType.M4, 500);
                    actor.SetCurrentWeapon(WeaponType.M4);
                    Blip.AddForPed(actor, BlipColor.Yellow);
                    Text.PrintHelp(""Actor creado. Se limpia en 15 segundos."");

                    yield return Wait.Ms(15000);
                }
            }
        }
    }
}
";

        private const string VehicleSource =
@"using System.Collections;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;

namespace __NAMESPACE__
{
    /// <summary>
    /// Ejemplo de vehiculo: F9 crea un Infernus junto al jugador, con blip amarillo;
    /// MissionScope lo limpia a los 15 segundos.
    /// </summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Hotkeys = ""F9"",
        Description = ""Vehiculo de ejemplo generado por GTABridge Studio."")]
    public sealed class VehiculoDemo : Script
    {
        protected override IEnumerator Main()
        {
            while (true)
            {
                yield return Wait.Frames(1);

                if (!Game.IsPlaying) continue;
                if (!IsKeyJustPressed(Keys.F9)) continue;

                Ped yo = Player.Local.Ped;
                if (!yo.Exists) continue;

                yield return Streaming.LoadModel(Model.Infernus);

                using (MissionScope.Begin(""VehiculoDemo""))
                {
                    Car coche = Car.Create(Model.Infernus, yo.Position, yo.Heading);
                    coche.SetColors(1, 1);
                    Blip.AddForCar(coche, BlipColor.Yellow);
                    Text.PrintHelp(""Infernus creado. Se limpia en 15 segundos."");

                    yield return Wait.Ms(15000);
                }
            }
        }
    }
}
";

        private const string HudSource =
@"using System.Collections;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;

namespace __NAMESPACE__
{
    /// <summary>
    /// Ejemplo de HUD: F9 suma uno al contador, lo pinta en pantalla y deja un mensaje.
    /// El radar se enciende al arrancar el script.
    /// </summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Hotkeys = ""F9"",
        Description = ""HUD de ejemplo generado por GTABridge Studio."")]
    public sealed class HudDemo : Script
    {
        private int _contador;

        protected override IEnumerator Main()
        {
            Hud.DisplayRadar(true);

            while (true)
            {
                yield return Wait.Frames(1);

                if (!Game.IsPlaying) continue;
                if (!IsKeyJustPressed(Keys.F9)) continue;

                _contador++;
                Hud.ShowCounter(0, _contador);
                Text.Print(""Contador: "" + _contador, 2000);
            }
        }
    }
}
";
    }
}
