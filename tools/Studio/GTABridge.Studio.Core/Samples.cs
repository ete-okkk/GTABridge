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
    /// Galeria de ejemplos de Studio (docs/studio.md §13, P2). Cada ejemplo escribe un
    /// <c>Plugin.cs</c> distinto, minimo y compilable; no toca ningun otro fichero del proyecto.
    /// "Vacio" tambien escribe su propio <c>Plugin.cs</c>, para no heredar la demo que trae la
    /// plantilla publicada, y puede ser la base <c>Plugin</c> (<c>VCPlugin, IPlugin</c>) o
    /// <c>Script</c> (corrutina). Los ejemplos de mision/vehiculo/HUD son siempre <c>Script</c>.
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

        /// <summary>Codigo del ejemplo con el namespace y el id ya puestos.</summary>
        /// <param name="id">Id de <see cref="All"/>.</param>
        /// <param name="projectName">Nombre del proyecto (namespace e Id).</param>
        /// <param name="author">Autor del <c>[PluginInfo]</c>.</param>
        /// <param name="baseKind">
        /// Base del esqueleto cuando el ejemplo es <see cref="Empty"/>: <c>Plugin</c> o
        /// <c>Script</c>. Los ejemplos de mision/vehiculo/HUD son siempre <c>Script</c>.
        /// </param>
        public static string Source(string id, string projectName, string author,
            PluginBaseKind baseKind = PluginBaseKind.Plugin)
        {
            bool en = Localization.Current == StudioLanguage.English;
            string template;
            switch (id)
            {
                case Mission:
                    template = en ? MissionSourceEn : MissionSource;
                    break;
                case Vehicle:
                    template = en ? VehicleSourceEn : VehicleSource;
                    break;
                case Hud:
                    template = en ? HudSourceEn : HudSource;
                    break;
                case Empty:
                case null:
                case "":
                    template = baseKind == PluginBaseKind.Script
                        ? (en ? EmptyScriptSourceEn : EmptyScriptSource)
                        : (en ? EmptySourceEn : EmptySource);
                    break;
                default:
                    return null;
            }

            string fallbackAuthor = en ? "Your name" : "Tu nombre";
            return template
                .Replace("__NAMESPACE__", projectName ?? "MiMod")
                .Replace("__ID__", projectName ?? "MiMod")
                .Replace("__AUTHOR__", string.IsNullOrWhiteSpace(author) ? fallbackAuthor : author);
        }

        /// <summary>
        /// Escribe el ejemplo en <c>&lt;proyecto&gt;\Plugin.cs</c> y devuelve la ruta. Siempre
        /// reescribe el fichero, tambien para "vacio": la plantilla publicada puede traer una demo
        /// y el proyecto tiene que quedarse con lo que el usuario eligio.
        /// </summary>
        /// <param name="baseKind">Base del esqueleto cuando <paramref name="id"/> es <see cref="Empty"/>.</param>
        public static string Write(string projectDirectory, string id, string projectName, string author,
            PluginBaseKind baseKind = PluginBaseKind.Plugin)
        {
            if (string.IsNullOrEmpty(projectDirectory))
                throw new ArgumentNullException(nameof(projectDirectory));
            if (!IsKnown(id))
                return null;

            string source = Source(id, projectName, author, baseKind);
            if (source == null)
                return null;

            string path = Path.Combine(projectDirectory, FileName);
            File.WriteAllText(path, source, new UTF8Encoding(false));
            return path;
        }

        private const string EmptySource =
@"using GTABridge;
using GTABridge.ViceCity;

namespace __NAMESPACE__
{
    /// <summary>Plugin vacio: compila y se carga. Escribe tu logica en OnTick.</summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Description = ""Plugin generado por GTABridge Studio."")]
    public class Plugin : VCPlugin, IPlugin
    {
        public void OnTick() { }        // cada frame, en el hilo del juego
        public void OnDraw() { }        // cada frame, para dibujar encima
        public void Shutdown() { }      // al volver al menú o cerrar
    }
}
";

        private const string EmptyScriptSource =
@"using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

namespace __NAMESPACE__
{
    /// <summary>Plugin con corrutina: Main es un guion que puede esperar.</summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Description = ""Plugin generado por GTABridge Studio."")]
    public sealed class Plugin : Script
    {
        protected override IEnumerator Main()
        {
            // En el menu no hay mundo: espera a que empiece la partida.
            yield return Wait.Until(() => Game.IsPlaying);

            while (true)
            {
                // Tu logica por frame aqui.
                yield return Wait.Frames(1);
            }
        }
    }
}
";

        private const string MissionSource =
@"using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

namespace __NAMESPACE__
{
    /// <summary>Mision: el cuerpo de Main es tuyo; aqui solo espera a que haya partida.</summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Description = ""Mision de ejemplo generada por GTABridge Studio."")]
    public sealed class Mision : Script
    {
        protected override IEnumerator Main()
        {
            // En el menu no hay mundo: espera a que empiece la partida.
            yield return Wait.Until(() => Game.IsPlaying);

            Text.Print(""Mision lista."", 2000);

            // Encadena aqui tus Wait y comandos; MissionScope limpia lo que crees.
            yield return Wait.Ms(5000);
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
    /// <summary>Vehiculo: F9 crea un Infernus y MissionScope lo limpia a los 5 segundos.</summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Hotkeys = ""F9"",
        Description = ""Vehiculo de ejemplo generado por GTABridge Studio."")]
    public sealed class Vehiculo : Script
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

                // Nada se crea sin su modelo cargado.
                yield return Streaming.LoadModel(Model.Infernus);

                using (MissionScope.Begin(""Vehiculo""))
                {
                    Car.Create(Model.Infernus, yo.Position, yo.Heading);
                    yield return Wait.Ms(5000);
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
    /// <summary>HUD: F9 suma uno al contador y lo pinta en pantalla.</summary>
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
            while (true)
            {
                yield return Wait.Frames(1);

                if (!Game.IsPlaying) continue;
                if (!IsKeyJustPressed(Keys.F9)) continue;

                _contador++;
                Text.Print(""Contador: "" + _contador, 2000);
            }
        }
    }
}
";

        /* Versiones inglesas: la UI de Studio es bilingüe y el código generado
           debe seguir el idioma activo. Los identificadores de la API no cambian. */
        private const string EmptySourceEn =
@"using GTABridge;
using GTABridge.ViceCity;

namespace __NAMESPACE__
{
    /// <summary>Empty plugin: it compiles and loads. Put your logic in OnTick.</summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Description = ""Plugin generated by GTABridge Studio."")]
    public class Plugin : VCPlugin, IPlugin
    {
        public void OnTick() { }        // every frame, on the game thread
        public void OnDraw() { }        // every frame, for drawing on top
        public void Shutdown() { }      // when returning to the menu or closing
    }
}
";

        private const string EmptyScriptSourceEn =
@"using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

namespace __NAMESPACE__
{
    /// <summary>Coroutine plugin: Main is a script that can wait.</summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Description = ""Plugin generated by GTABridge Studio."")]
    public sealed class Plugin : Script
    {
        protected override IEnumerator Main()
        {
            // There is no world in the menu: wait until a game starts.
            yield return Wait.Until(() => Game.IsPlaying);

            while (true)
            {
                // Your per-frame logic here.
                yield return Wait.Frames(1);
            }
        }
    }
}
";

        private const string MissionSourceEn =
@"using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

namespace __NAMESPACE__
{
    /// <summary>Mission: the body of Main is yours; this only waits for a game.</summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Description = ""Example mission generated by GTABridge Studio."")]
    public sealed class Mission : Script
    {
        protected override IEnumerator Main()
        {
            // There is no world in the menu: wait until a game starts.
            yield return Wait.Until(() => Game.IsPlaying);

            Text.Print(""Mission ready."", 2000);

            // Chain your Wait calls and commands here; MissionScope cleans up what you create.
            yield return Wait.Ms(5000);
        }
    }
}
";

        private const string VehicleSourceEn =
@"using System.Collections;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;

namespace __NAMESPACE__
{
    /// <summary>Vehicle: F9 creates an Infernus and MissionScope removes it after 5 seconds.</summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Hotkeys = ""F9"",
        Description = ""Example vehicle generated by GTABridge Studio."")]
    public sealed class Vehicle : Script
    {
        protected override IEnumerator Main()
        {
            while (true)
            {
                yield return Wait.Frames(1);

                if (!Game.IsPlaying) continue;
                if (!IsKeyJustPressed(Keys.F9)) continue;

                Ped me = Player.Local.Ped;
                if (!me.Exists) continue;

                // Nothing is created without its model loaded.
                yield return Streaming.LoadModel(Model.Infernus);

                using (MissionScope.Begin(""Vehicle""))
                {
                    Car.Create(Model.Infernus, me.Position, me.Heading);
                    yield return Wait.Ms(5000);
                }
            }
        }
    }
}
";

        private const string HudSourceEn =
@"using System.Collections;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;

namespace __NAMESPACE__
{
    /// <summary>HUD: F9 adds one to the counter and draws it on screen.</summary>
    [PluginInfo(
        Id = ""__ID__"",
        Name = ""__ID__"",
        Author = ""__AUTHOR__"",
        Version = ""1.0.0"",
        Game = ""VC"",
        Hotkeys = ""F9"",
        Description = ""Example HUD generated by GTABridge Studio."")]
    public sealed class HudDemo : Script
    {
        private int _counter;

        protected override IEnumerator Main()
        {
            while (true)
            {
                yield return Wait.Frames(1);

                if (!Game.IsPlaying) continue;
                if (!IsKeyJustPressed(Keys.F9)) continue;

                _counter++;
                Text.Print(""Counter: "" + _counter, 2000);
            }
        }
    }
}
";
    }
}
