using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GTABridge.CommandGen
{
    internal static class Sources
    {
        // Commit fijado de sannybuilder/library (2026-11-01). No se usa master: un cambio de
        // nombres u opcodes no debe alterar el catalogo sin revisar el diff.
        public const string SannyCommit = "4ea6da3c50e25a4607df826dd1114b290549cfde";
        public const string SannyVersion = "0.408";
        private const string SannyBase =
            "https://raw.githubusercontent.com/sannybuilder/library/" + SannyCommit + "/vc/";

        public static string DownloadSannyJson(string file)
        {
            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(60);
                return client.GetStringAsync(SannyBase + file).GetAwaiter().GetResult();
            }
        }

        public static NativeSnapshot BuildNatives(string vcJson)
        {
            SannyRoot root = JsonSerializer.Deserialize<SannyRoot>(vcJson, Json.Options);
            SannyExtension def = (root.Extensions ?? new List<SannyExtension>())
                .FirstOrDefault(e => string.Equals(e.Name, "default", StringComparison.Ordinal));
            if (def == null)
                throw new InvalidOperationException("vc.json no tiene la extension 'default'.");

            var snapshot = new NativeSnapshot
            {
                SannyVersion = root.Meta != null ? root.Meta.Version : SannyVersion,
                SannyCommit = SannyCommit,
                Source = "sannybuilder/library vc/vc.json",
            };

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SannyCommand cmd in def.Commands)
            {
                if (string.IsNullOrEmpty(cmd.Name) || string.IsNullOrEmpty(cmd.Id))
                    continue;
                if (!names.Add(cmd.Name))
                    throw new InvalidOperationException("comando duplicado en vc.json: " + cmd.Name);

                var native = new NativeCommand
                {
                    Id = cmd.Id.ToUpperInvariant(),
                    Name = cmd.Name,
                    Class = cmd.Class,
                    Member = cmd.Member,
                    Params = cmd.NumParams,
                    Condition = cmd.Attrs != null && cmd.Attrs.IsCondition,
                    Static = cmd.Attrs != null && cmd.Attrs.IsStatic,
                    Constructor = cmd.Attrs != null && cmd.Attrs.IsConstructor,
                    Unsupported = cmd.Attrs != null && cmd.Attrs.IsUnsupported,
                    Branch = cmd.Attrs != null && cmd.Attrs.IsBranch,
                    Segment = cmd.Attrs != null && cmd.Attrs.IsSegment,
                    Nop = cmd.Attrs != null && cmd.Attrs.IsNop,
                };

                foreach (SannyParam p in cmd.Input ?? new List<SannyParam>())
                    native.Args.Add(new NativeArg { Name = p.Name, Type = p.Type, Direction = "in" });
                foreach (SannyParam p in cmd.Output ?? new List<SannyParam>())
                    native.Args.Add(new NativeArg { Name = p.Name, Type = p.Type, Direction = "out" });

                snapshot.Commands.Add(native);
            }

            snapshot.Commands.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return snapshot;
        }

        public static EnumSnapshot BuildEnums(string enumsJson)
        {
            using (JsonDocument doc = JsonDocument.Parse(enumsJson))
            {
                var snapshot = new EnumSnapshot
                {
                    Source = "sannybuilder/library vc/enums.json",
                };

                foreach (JsonProperty prop in doc.RootElement.EnumerateObject())
                {
                    var def = new EnumDef { Name = prop.Name };
                    int next = 0;
                    bool stringValued = false;

                    foreach (JsonProperty member in prop.Value.EnumerateObject())
                    {
                        int value;
                        if (member.Value.ValueKind == JsonValueKind.Null)
                        {
                            value = next;
                        }
                        else if (member.Value.ValueKind == JsonValueKind.Number &&
                                 member.Value.TryGetInt32(out value))
                        {
                        }
                        else
                        {
                            // SfxMission y FileMode son strings: no son enums de C#.
                            stringValued = true;
                            break;
                        }

                        def.Members.Add(new EnumMember { Name = member.Name, Value = value });
                        next = value + 1;
                    }

                    if (!stringValued)
                        snapshot.Enums.Add(def);
                }

                return snapshot;
            }
        }

        // -----------------------------------------------------------------------------------
        // Juego
        // -----------------------------------------------------------------------------------

        public static string FindGameRoot(string explicitRoot)
        {
            if (!string.IsNullOrEmpty(explicitRoot))
                return RequireGameRoot(explicitRoot);

            string env = Environment.GetEnvironmentVariable("GTABRIDGE_VC_ROOT");
            if (!string.IsNullOrEmpty(env))
                return RequireGameRoot(env);

            env = Environment.GetEnvironmentVariable("GTABRIDGE_GAME_FOLDER");
            if (!string.IsNullOrEmpty(env))
            {
                string parent = Path.GetDirectoryName(env.TrimEnd('\\', '/'));
                if (!string.IsNullOrEmpty(parent))
                    return RequireGameRoot(parent);
            }

            // local.props: <GTABRIDGE_GAME_FOLDER>...\GTABridge</GTABRIDGE_GAME_FOLDER>
            string props = Path.Combine(Paths.RepoRoot, "local.props");
            if (File.Exists(props))
            {
                Match m = Regex.Match(File.ReadAllText(props),
                    "<GTABRIDGE_GAME_FOLDER>([^<]+)</GTABRIDGE_GAME_FOLDER>", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    string parent = Path.GetDirectoryName(m.Groups[1].Value.Trim());
                    if (!string.IsNullOrEmpty(parent))
                        return RequireGameRoot(parent);
                }
            }

            return RequireGameRoot(@"C:\Program Files (x86)\Grand Theft Auto Vice City");
        }

        private static string RequireGameRoot(string root)
        {
            root = Path.GetFullPath(root);
            string[] required =
            {
                Path.Combine(root, "data", "default.ide"),
                Path.Combine(root, "data", "info.zon"),
                Path.Combine(root, "TEXT", "american.gxt"),
            };

            foreach (string file in required)
            {
                if (!File.Exists(file))
                    throw new FileNotFoundException(
                        "no encuentro la instalacion de GTA VC 1.0 EN: falta " + file +
                        "\n        Pasa --game-root <carpeta del juego> o define GTABRIDGE_VC_ROOT.");
            }

            return root;
        }

        public static ModelSnapshot BuildModels(string gameRoot)
        {
            var snapshot = new ModelSnapshot { Source = "data/default.ide + data/maps/**/*.ide" };
            var byKey = new Dictionary<string, ModelEntry>(StringComparer.OrdinalIgnoreCase);
            var files = new List<string> { Path.Combine(gameRoot, "data", "default.ide") };
            files.AddRange(Directory.GetFiles(Path.Combine(gameRoot, "data", "maps"), "*.ide",
                SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal));

            foreach (string file in files)
            {
                string relative = Path.GetRelativePath(gameRoot, file).Replace('\\', '/');
                string section = null;
                foreach (string raw in File.ReadLines(file))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith('#'))
                        continue;

                    string lower = line.ToLowerInvariant();
                    if (lower == "end")
                    {
                        section = null;
                        continue;
                    }

                    if (lower == "peds" || lower == "cars" || lower == "weap" || lower == "objs" ||
                        lower == "tobj" || lower == "hier" || lower == "anim" || lower == "2dfx" ||
                        lower == "txdp")
                    {
                        section = lower;
                        continue;
                    }

                    if (section == null || (section != "peds" && section != "cars" &&
                        section != "weap" && section != "objs" && section != "tobj"))
                        continue;

                    string[] parts = line.Split(',');
                    if (parts.Length < 2)
                        continue;

                    string name = parts[1].Trim();
                    if (name.Length == 0 || string.Equals(name, "null", StringComparison.OrdinalIgnoreCase))
                        continue;

                    int id;
                    if (!int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture,
                        out id))
                        continue;

                    string kind = section == "peds" ? "ped"
                        : section == "cars" ? "vehicle"
                        : section == "weap" ? "weapon"
                        : "object";

                    string key = kind + "/" + name;
                    ModelEntry existing;
                    if (byKey.TryGetValue(key, out existing))
                    {
                        if (existing.Id != id)
                            throw new InvalidOperationException(
                                "modelo duplicado con ids distintos: " + name + " (" + existing.Id +
                                " en " + existing.Source + ", " + id + " en " + relative + ").");
                        continue;
                    }

                    var entry = new ModelEntry { Id = id, Name = name, Kind = kind, Source = relative };
                    byKey.Add(key, entry);
                    snapshot.Models.Add(entry);
                }
            }

            snapshot.Models.Sort((a, b) =>
            {
                int k = string.CompareOrdinal(a.Kind, b.Kind);
                return k != 0 ? k : string.CompareOrdinal(a.Name, b.Name);
            });
            return snapshot;
        }

        public static ZoneSnapshot BuildZones(string gameRoot)
        {
            return new ZoneSnapshot
            {
                Source = "data/info.zon",
                Zones = ReadZoneLabels(Path.Combine(gameRoot, "data", "info.zon"),
                    StringComparer.OrdinalIgnoreCase),
                // navig.zon labels are compared byte by byte by the game, so the case is part of
                // the key: never fold it.
                Navigation = ReadZoneLabels(Path.Combine(gameRoot, "data", "navig.zon"),
                    StringComparer.Ordinal),
            };
        }

        private static List<string> ReadZoneLabels(string path, StringComparer comparer)
        {
            var set = new SortedSet<string>(comparer);
            foreach (string raw in File.ReadLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;
                if (string.Equals(line, "zone", StringComparison.OrdinalIgnoreCase))
                    continue;

                string key = line.Split(',')[0].Trim();
                if (key.Length == 0 || string.Equals(key, "end", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (key.Length > 7)
                    throw new InvalidOperationException("zona con mas de 7 caracteres: " + key);

                set.Add(key);
            }

            return set.ToList();
        }

        public static GxtSnapshot BuildGxt(string gameRoot)
        {
            string path = Path.Combine(gameRoot, "TEXT", "american.gxt");
            byte[] bytes = File.ReadAllBytes(path);
            var set = new SortedSet<string>(StringComparer.Ordinal);

            int p = 0;
            while (p + 8 <= bytes.Length)
            {
                string tag = Encoding.ASCII.GetString(bytes, p, 4);
                if (tag != "TABL" && tag != "TKEY" && tag != "TDAT")
                    break;

                uint size = BitConverter.ToUInt32(bytes, p + 4);
                if (tag == "TKEY")
                {
                    int count = (int)(size / 12);
                    for (int i = 0; i < count; i++)
                    {
                        int entry = p + 8 + i * 12;
                        if (entry + 12 > bytes.Length)
                            throw new InvalidOperationException("TKEY truncado en " + path);

                        // Cada entrada TKEY son 4 bytes de offset + 8 bytes de clave.
                        string key = Encoding.ASCII.GetString(bytes, entry + 4, 8).TrimEnd('\0');
                        if (key.Length == 0 || key.Length > 7)
                            throw new InvalidOperationException("clave GXT invalida: '" + key + "'");
                        set.Add(key);
                    }
                }

                p += 8 + (int)size;
            }

            return new GxtSnapshot
            {
                Source = "TEXT/american.gxt (solo claves)",
                Keys = set.ToList(),
            };
        }
    }
}
