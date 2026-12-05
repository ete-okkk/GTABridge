using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace GTABridge.CommandGen
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            try
            {
                var options = new Options();
                for (int i = 0; i < args.Length; i++)
                {
                    switch (args[i])
                    {
                        case "--generate":
                            options.Generate = true;
                            break;
                        case "--check":
                            options.Check = true;
                            break;
                        case "--refresh-data":
                            options.RefreshSanny = true;
                            options.RefreshGame = true;
                            break;
                        case "--refresh-sanny":
                            options.RefreshSanny = true;
                            break;
                        case "--refresh-game":
                            options.RefreshGame = true;
                            break;
                        case "--self-test":
                            options.SelfTest = true;
                            break;
                        case "--game-root":
                            options.GameRoot = args[++i];
                            break;
                        case "--objects=all":
                            options.ObjectsAll = true;
                            break;
                        case "-h":
                        case "--help":
                            PrintHelp();
                            return 0;
                        default:
                            Console.Error.WriteLine("argumento desconocido: " + args[i]);
                            PrintHelp();
                            return 2;
                    }
                }

                if (!options.Generate && !options.Check && !options.RefreshSanny &&
                    !options.RefreshGame && !options.SelfTest)
                    options.Generate = true;

                if (options.RefreshSanny)
                    RefreshSanny();
                if (options.RefreshGame)
                    RefreshGame(options.GameRoot);
                if (options.SelfTest)
                    SelfTests.Run();

                // Un refresh o un self-test suelto no regenera: son pasos independientes.
                if (!options.Generate && !options.Check)
                    return 0;

                NativeSnapshot natives;
                EnumSnapshot enums;
                ModelSnapshot models;
                ZoneSnapshot zones;
                GxtSnapshot gxt;
                LoadSnapshots(out natives, out enums, out models, out zones, out gxt);

                Dictionary<string, string> outputs = Emit.BuildOutputs(natives, enums, models, zones, gxt,
                    options.ObjectsAll);

                if (options.Check)
                    return CheckOutputs(outputs);
                if (options.Generate)
                {
                    WriteOutputs(outputs);
                    return 0;
                }

                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("error: " + ex.Message);
                Console.Error.WriteLine(ex);
                return 1;
            }
        }

        private static void PrintHelp()
        {
            Console.WriteLine("uso: GTABridge.CommandGen [--generate | --check | --refresh-data | --self-test]");
            Console.WriteLine("      [--refresh-sanny] [--refresh-game] [--game-root DIR] [--objects=all]");
            Console.WriteLine();
            Console.WriteLine("  --generate       regenera GTABridge/Gameplay/Generated y docs/");
            Console.WriteLine("  --check          falla si el arbol no esta regenerado (CI)");
            Console.WriteLine("  --refresh-data   descarga vc.json/enums.json y lee el juego instalado");
            Console.WriteLine("  --refresh-sanny  solo descarga vc.json/enums.json (commit fijado)");
            Console.WriteLine("  --refresh-game   solo lee default.ide, info.zon y american.gxt");
            Console.WriteLine("  --game-root DIR  raiz de GTA Vice City 1.0 EN (no la carpeta de plugins)");
            Console.WriteLine("  --self-test      pruebas del parser y de los nombres");
            Console.WriteLine("  --objects=all    emite los 4.142 objetos de los .ide (por defecto, los 317 comunes)");
        }

        private static void RefreshSanny()
        {
            Console.WriteLine("descargando vc.json y enums.json de sannybuilder/library...");
            string vc = Sources.DownloadSannyJson("vc.json");
            string en = Sources.DownloadSannyJson("enums.json");

            NativeSnapshot natives = Sources.BuildNatives(vc);
            EnumSnapshot enums = Sources.BuildEnums(en);
            WriteJson(Path.Combine(Paths.DataDir, "natives.json"), natives);
            WriteJson(Path.Combine(Paths.DataDir, "enums.json"), enums);
            Console.WriteLine("  " + natives.Commands.Count + " nativos, " + enums.Enums.Count + " enums");
        }

        private static void RefreshGame(string gameRoot)
        {
            string root = Sources.FindGameRoot(gameRoot);
            Console.WriteLine("leyendo datos del juego en " + root);
            ModelSnapshot models = Sources.BuildModels(root);
            ZoneSnapshot zones = Sources.BuildZones(root);
            GxtSnapshot gxt = Sources.BuildGxt(root);
            WriteJson(Path.Combine(Paths.DataDir, "models.json"), models);
            WriteJson(Path.Combine(Paths.DataDir, "zones.json"), zones);
            WriteJson(Path.Combine(Paths.DataDir, "gxt-keys.json"), gxt);
            Console.WriteLine("  " + models.Models.Count + " modelos, " + zones.Zones.Count +
                " zonas, " + gxt.Keys.Count + " claves GXT");
        }

        private static void LoadSnapshots(out NativeSnapshot natives, out EnumSnapshot enums,
            out ModelSnapshot models, out ZoneSnapshot zones, out GxtSnapshot gxt)
        {
            natives = ReadJson<NativeSnapshot>("natives.json");
            enums = ReadJson<EnumSnapshot>("enums.json");
            models = ReadJson<ModelSnapshot>("models.json");
            zones = ReadJson<ZoneSnapshot>("zones.json");
            gxt = ReadJson<GxtSnapshot>("gxt-keys.json");
        }

        private static T ReadJson<T>(string file)
        {
            string path = Path.Combine(Paths.DataDir, file);
            if (!File.Exists(path))
                throw new FileNotFoundException(
                    "falta el snapshot " + path + ".\n        Ejecuta --refresh-data una vez y commitea el resultado.");
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json.Options);
        }

        private static void WriteJson<T>(string path, T value)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string text = JsonSerializer.Serialize(value, Json.Options).Replace("\r\n", "\n") + "\n";
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        private static void WriteOutputs(Dictionary<string, string> outputs)
        {
            foreach (var output in outputs)
            {
                string path = Path.Combine(Paths.RepoRoot, output.Key.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, output.Value, new UTF8Encoding(false));
            }

            // Un fichero .g.cs que ya no se emite (clase retirada) se queda huerfano y --check
            // lo detectaria como SOBRA. Se borra para que el arbol sea siempre reproducible.
            foreach (string path in Directory.GetFiles(Paths.GeneratedDir, "*.g.cs",
                SearchOption.AllDirectories))
            {
                string name = RelativeGeneratedPath(path);
                if (!outputs.ContainsKey(name))
                    File.Delete(path);
            }

            Console.WriteLine("generados " + outputs.Count + " ficheros.");
        }

        private static string RelativeGeneratedPath(string path)
        {
            string relative = Path.GetRelativePath(Paths.RepoRoot, path).Replace('\\', '/');
            return relative;
        }

        private static int CheckOutputs(Dictionary<string, string> outputs)
        {
            int failures = 0;
            foreach (var output in outputs)
            {
                string path = Path.Combine(Paths.RepoRoot, output.Key.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(path))
                {
                    Console.Error.WriteLine("FALTA: " + output.Key);
                    failures++;
                    continue;
                }

                string actual = File.ReadAllText(path).Replace("\r\n", "\n");
                string expected = output.Value.Replace("\r\n", "\n");
                if (actual != expected)
                {
                    Console.Error.WriteLine("DIFIERE: " + output.Key + " (" +
                        FirstDifference(actual, expected) + ")");
                    failures++;
                }
            }

            foreach (string path in Directory.GetFiles(Paths.GeneratedDir, "*.cs",
                SearchOption.AllDirectories))
            {
                string name = RelativeGeneratedPath(path);
                if (!outputs.ContainsKey(name))
                {
                    Console.Error.WriteLine("SOBRA: " + name);
                    failures++;
                }
            }

            if (failures == 0)
            {
                Console.WriteLine("catalogo al dia (" + outputs.Count + " ficheros).");
                return 0;
            }

            Console.Error.WriteLine(failures + " problema(s): regenera con  dotnet run --project tools/CommandGen");
            return 1;
        }

        private static string FirstDifference(string actual, string expected)
        {
            string[] a = actual.Split('\n');
            string[] e = expected.Split('\n');
            int max = Math.Min(a.Length, e.Length);
            for (int i = 0; i < max; i++)
            {
                if (a[i] != e[i])
                    return "primera diferencia en la linea " + (i + 1);
            }

            return "distinto numero de lineas: " + a.Length + " vs " + e.Length;
        }

        private sealed class Options
        {
            public bool Generate;
            public bool Check;
            public bool RefreshSanny;
            public bool RefreshGame;
            public bool SelfTest;
            public bool ObjectsAll;
            public string GameRoot;
        }
    }
}
