using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace GTABridge.CommandGen
{
    internal static class SelfTests
    {
        public static void Run()
        {
            NamingTests();
            EnumTests();
            NativeTests();
            TypedEmitterTests();
            VerifiedRegistryTests();
            GameDataTests();
            SnapshotTests();
            Console.WriteLine("self-test: OK");
        }

        private static void NamingTests()
        {
            Check(Naming.Pascal("male01") == "Male01", "Pascal(male01)");
            Check(Naming.Pascal("infernus") == "Infernus", "Pascal(infernus)");
            Check(Naming.Pascal("wheel_rim") == "WheelRim", "Pascal(wheel_rim)");
            Check(Naming.Pascal("M60") == "M60", "Pascal(M60)");
            Check(Naming.Pascal("HFYST") == "HFYST", "Pascal(HFYST)");
            Check(Naming.Pascal("colt45") == "Colt45", "Pascal(colt45)");
            Check(Naming.Pascal("m4") == "M4", "Pascal(m4)");
            Check(Naming.Title("CONSTRU") == "Constru", "Title(CONSTRU)");
            Check(Naming.Title("street3") == "Street3", "Title(street3)");
            Check(Naming.Gxt("M_PASS") == "M_PASS", "Gxt(M_PASS)");
            Check(Naming.Gxt("class") == "class_", "Gxt(class)");

            bool threw = false;
            try
            {
                Naming.Unique(new[]
                {
                    ("male01", Naming.Pascal("male01")),
                    ("male_01", Naming.Pascal("male_01")),
                }, "test");
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }

            Check(threw, "Unique debe fallar con colisiones");
        }

        private static void EnumTests()
        {
            const string json = "{\"SeatId\":{\"FrontRight\":null,\"RearLeft\":null," +
                "\"Passenger4\":3,\"Passenger5\":null},\"FileMode\":{\"ReadText\":\"rt\"}}";
            EnumSnapshot snapshot = Sources.BuildEnums(json);
            Check(snapshot.Enums.Count == 1, "BuildEnums debe saltar enums de strings");
            EnumDef seat = snapshot.Enums[0];
            Check(seat.Name == "SeatId", "BuildEnums nombre");
            Check(seat.Members[0].Value == 0, "auto-incremento empieza en 0");
            Check(seat.Members[1].Value == 1, "auto-incremento consecutivo");
            Check(seat.Members[2].Value == 3, "valor explicito");
            Check(seat.Members[3].Value == 4, "auto-incremento tras explicito");
        }

        private static void NativeTests()
        {
            const string json = "{\"meta\":{\"version\":\"test\"},\"extensions\":[{\"name\":\"default\"," +
                "\"commands\":[" +
                "{\"id\":\"00BA\",\"name\":\"PRINT_BIG\",\"class\":\"Text\",\"member\":\"PrintBig\"," +
                "\"num_params\":3,\"input\":[{\"name\":\"key\",\"type\":\"gxt_key\"}," +
                "{\"name\":\"time\",\"type\":\"int\"},{\"name\":\"style\",\"type\":\"TextStyle\"}]," +
                "\"attrs\":{\"is_static\":true}}," +
                "{\"id\":\"0121\",\"name\":\"IS_PLAYER_IN_ZONE\",\"class\":\"Player\"," +
                "\"member\":\"IsInZone\",\"num_params\":2,\"input\":[{\"name\":\"self\",\"type\":\"Player\"}," +
                "{\"name\":\"zone\",\"type\":\"zone_key\"}],\"attrs\":{\"is_condition\":true}}]}]}";

            NativeSnapshot snapshot = Sources.BuildNatives(json);
            Check(snapshot.Commands.Count == 2, "BuildNatives cuenta");
            NativeCommand print = snapshot.Commands.First(c => c.Name == "PRINT_BIG");
            Check(print.Id == "00BA", "BuildNatives opcode");
            Check(print.Args.Count == 3, "BuildNatives argumentos");
            Check(print.Static, "BuildNatives static");
            NativeCommand zone = snapshot.Commands.First(c => c.Name == "IS_PLAYER_IN_ZONE");
            Check(zone.Condition, "BuildNatives condition");
        }

        private static void TypedEmitterTests()
        {
            const string json = "{\"meta\":{\"version\":\"test\"},\"extensions\":[{\"name\":\"default\"," +
                "\"commands\":[" +
                "{\"id\":\"00A0\",\"name\":\"GET_CHAR_COORDINATES\",\"class\":\"Char\"," +
                "\"member\":\"GetCoordinates\",\"num_params\":4,\"input\":[" +
                "{\"name\":\"self\",\"type\":\"Char\"}],\"output\":[" +
                "{\"name\":\"x\",\"type\":\"float\"},{\"name\":\"y\",\"type\":\"float\"}," +
                "{\"name\":\"z\",\"type\":\"float\"}]}," +
                "{\"id\":\"00DF\",\"name\":\"IS_CHAR_IN_ANY_CAR\",\"class\":\"Char\"," +
                "\"member\":\"IsInAnyCar\",\"num_params\":1,\"input\":[" +
                "{\"name\":\"self\",\"type\":\"Char\"}],\"attrs\":{\"is_condition\":true}}," +
                "{\"id\":\"00BA\",\"name\":\"PRINT_BIG\",\"class\":\"Text\"," +
                "\"member\":\"PrintBig\",\"num_params\":3,\"input\":[" +
                "{\"name\":\"key\",\"type\":\"gxt_key\"},{\"name\":\"time\",\"type\":\"int\"}," +
                "{\"name\":\"style\",\"type\":\"TextStyle\"}],\"attrs\":{\"is_static\":true}}," +
                "{\"id\":\"03F3\",\"name\":\"GET_CAR_COLOURS\",\"class\":\"Car\"," +
                "\"member\":\"GetColors\",\"num_params\":3,\"input\":[" +
                "{\"name\":\"self\",\"type\":\"Car\"}],\"output\":[" +
                "{\"name\":\"color1\",\"type\":\"int\"}," +
                "{\"name\":\"color2\",\"type\":\"int\"}]}," +
                "{\"id\":\"0054\",\"name\":\"GET_PLAYER_COORDINATES\",\"class\":\"Player\"," +
                "\"member\":\"GetCoordinates\",\"num_params\":4,\"input\":[" +
                "{\"name\":\"self\",\"type\":\"Player\"}],\"output\":[" +
                "{\"name\":\"x\",\"type\":\"float\"},{\"name\":\"y\",\"type\":\"float\"}," +
                "{\"name\":\"z\",\"type\":\"float\"}]}," +
                "{\"id\":\"0213\",\"name\":\"ADD_BLIP_FOR_PICKUP\",\"class\":\"Blip\"," +
                "\"member\":\"AddForPickup\",\"num_params\":2,\"input\":[" +
                "{\"name\":\"pickup\",\"type\":\"Pickup\"}],\"output\":[" +
                "{\"name\":\"handle\",\"type\":\"Blip\"}]," +
                "\"attrs\":{\"is_constructor\":true}}," +
                "{\"id\":\"0210\",\"name\":\"CREATE_PICKUP\",\"class\":\"Pickup\"," +
                "\"member\":\"Create\",\"num_params\":5,\"input\":[" +
                "{\"name\":\"modelId\",\"type\":\"model_object\"}," +
                "{\"name\":\"pickupType\",\"type\":\"PickupType\"}," +
                "{\"name\":\"x\",\"type\":\"float\"},{\"name\":\"y\",\"type\":\"float\"}," +
                "{\"name\":\"z\",\"type\":\"float\"}],\"output\":[" +
                "{\"name\":\"handle\",\"type\":\"Pickup\"}]," +
                "\"attrs\":{\"is_constructor\":true}}]}]}";

            NativeSnapshot natives = Sources.BuildNatives(json);
            EnumSnapshot enums = Sources.BuildEnums("{\"TextStyle\":{\"Middle\":1},\"PickupType\":{\"None\":0}}");
            var files = Emit.EmitTypedCommandFiles(natives, enums)
                .ToDictionary(f => f.Key, f => f.Value);

            string ped = files["GTABridge/Gameplay/Generated/Commands/Ped.g.cs"];
            Check(ped.Contains("public CVector GetCoordinates()"), "emisor: CVector de 3 floats");
            Check(ped.Contains("new LocalVar(0)") && ped.Contains("new LocalVar(2)"),
                "emisor: salidas como LocalVar");
            Check(!ped.Contains("IsInAnyCar"), "emisor: CoveredBy no duplica el miembro curado");
            Check(ped.Contains("Ensure(\"Ped.GetCoordinates\")"), "emisor: guard de instancia");

            string text = files["GTABridge/Gameplay/Generated/Commands/Text.g.cs"];
            Check(text.Contains("public static void PrintBig(GxtKey key, int time, TextStyle style)"),
                "emisor: firma tipada de Text");
            Check(text.Contains("key.ToScriptString()"), "emisor: GxtKey al puente");

            string car = files["GTABridge/Gameplay/Generated/Commands/Car.g.cs"];
            Check(car.Contains("public void GetColors(out int color1, out int color2)"),
                "emisor: varias salidas como parametros out");
            Check(car.Contains("color2 = ScriptCall.IntAt(locals, 1);"),
                "emisor: cada out lee su local");

            string player = files["GTABridge/Gameplay/Generated/Commands/Player.g.cs"];
            Check(player.Contains("ScriptCall.Run((ScriptCommands)0x0054, Index,"),
                "emisor: Player usa Index como receptor");

            string blip = files["GTABridge/Gameplay/Generated/Commands/Blip.g.cs"];
            Check(blip.Contains("AddForPickup(Pickup pickup)") && blip.Contains("pickup.Handle"),
                "emisor: handle de entrada como .Handle");
            Check(blip.Contains("Blip handle = Blip.FromHandle(ScriptCall.IntAt(locals, 0));"),
                "emisor: constructor devuelve el handle tipado");

            string pickup = files["GTABridge/Gameplay/Generated/Commands/Pickup.g.cs"];
            Check(pickup.Contains("if (!modelId.IsLoaded)") &&
                pickup.Contains("GameplayException.ModelNotLoaded(\"Pickup.Create\", modelId)") &&
                pickup.Contains("MissionScope.Track(handle);"),
                "emisor: constructor de handle se registra en el scope");
        }

        private static void VerifiedRegistryTests()
        {
            NativeSnapshot natives = System.Text.Json.JsonSerializer.Deserialize<NativeSnapshot>(
                File.ReadAllText(Path.Combine(Paths.DataDir, "natives.json")), Json.Options);
            EnumSnapshot enums = System.Text.Json.JsonSerializer.Deserialize<EnumSnapshot>(
                File.ReadAllText(Path.Combine(Paths.DataDir, "enums.json")), Json.Options);

            VerifiedSnapshot registry = Verified.Load();
            Dictionary<string, VerifiedEntry> index = Verified.Index(registry, natives);
            List<Emit.CommandStatus> statuses = Emit.BuildCommandStatuses(natives, enums, index);

            // 637 generados + 173 CoveredBy: si alguien deja un comando con clase sin wrapper,
            // BuildCommandStatuses ya habria lanzado; aqui se fija el total publicado.
            Check(statuses.Count == 810, "estado por comando: 810 wrappers");
            Check(statuses.Count(s => s.Status == "Verified") == index.Count,
                "Verified coincide con spec/verified.json");
            Check(statuses.All(s => !string.IsNullOrEmpty(s.Sanny) &&
                !string.IsNullOrEmpty(s.Type) && !string.IsNullOrEmpty(s.Member)),
                "estado por comando completo");
            Check(statuses.Count(s => s.Status == "Verified") +
                statuses.Count(s => s.Status == "Ported") +
                statuses.Count(s => s.Status == "Generated") == statuses.Count,
                "Verified + Ported + Generated = total");

            // World agrupa World+Weather: el comando de Weather ya no se pierde al pisar el
            // fichero (antes se contaba como generado pero no existia el wrapper).
            Check(statuses.Any(s => s.Sanny == "SET_ALLOW_HURRICANES" &&
                s.Type == "World" && s.Status == "Generated"),
                "Weather.SetAllowHurricanes emitido en World.g.cs");

            bool threw = false;
            try
            {
                var bad = new VerifiedSnapshot
                {
                    Commands = new List<VerifiedEntry>
                    {
                        new VerifiedEntry { Sanny = "NO_EXISTE", Date = "2026-12-05",
                            Evidence = "test" },
                    },
                };
                Verified.Index(bad, natives);
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }

            Check(threw, "verified.json rechaza un comando inexistente");
        }

        private static void GameDataTests()
        {
            string root = Path.Combine(Path.GetTempPath(), "gtabridge-commandgen-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "data", "maps"));
                Directory.CreateDirectory(Path.Combine(root, "TEXT"));

                File.WriteAllText(Path.Combine(root, "data", "default.ide"),
                    "peds\n7, male01, male01, CIVMALE, STAT_SENSIBLE_GUY, man, 0, man, 1,4\nend\n" +
                    "cars\n141, infernus, infernus, car, INFERNUS, INFERNS, null, executive, 7, 6, 0, 237, 0.74\nend\n" +
                    "weap\n274, colt45, colt45, colt45, 1, 30, 0\nend\n" +
                    "objs\n337, Money, generic, 1, 40, 128\nend\n");

                File.WriteAllText(Path.Combine(root, "data", "maps", "generic.ide"),
                    "objs\n335, briefcase, breifcase, 1, 40, 128\nend\n");

                File.WriteAllText(Path.Combine(root, "data", "info.zon"),
                    "zone\nstreet3, 2, 0, 0, 0, 1, 1, 1, 1\nend\n");

                File.WriteAllText(Path.Combine(root, "data", "navig.zon"),
                    "zone\nBEACH1, 0, 0, 0, 0, 1, 1, 1, 1\nend\n");

                byte[] key = Encoding.ASCII.GetBytes("M_PASS\0\0");
                var gxt = new List<byte>();
                gxt.AddRange(Encoding.ASCII.GetBytes("TKEY"));
                gxt.AddRange(BitConverter.GetBytes(12u));
                gxt.AddRange(new byte[4]);
                gxt.AddRange(key);
                File.WriteAllBytes(Path.Combine(root, "TEXT", "american.gxt"), gxt.ToArray());

                ModelSnapshot models = Sources.BuildModels(root);
                Check(models.Models.Count == 5, "BuildModels cuenta");
                Check(models.Models.Any(m => m.Kind == "ped" && m.Name == "male01"), "BuildModels ped");
                Check(models.Models.Any(m => m.Kind == "vehicle" && m.Name == "infernus"), "BuildModels vehicle");
                Check(models.Models.Any(m => m.Kind == "weapon" && m.Name == "colt45"), "BuildModels weapon");
                Check(models.Models.Any(m => m.Kind == "object" && m.Name == "Money"), "BuildModels object");

                ZoneSnapshot zones = Sources.BuildZones(root);
                Check(zones.Zones.Count == 1 && zones.Zones[0] == "street3", "BuildZones");
                Check(zones.Navigation.Count == 1 && zones.Navigation[0] == "BEACH1",
                    "BuildZones navegacion");

                GxtSnapshot gxtKeys = Sources.BuildGxt(root);
                Check(gxtKeys.Keys.Count == 1 && gxtKeys.Keys[0] == "M_PASS", "BuildGxt");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        private static void SnapshotTests()
        {
            string natives = Path.Combine(Paths.DataDir, "natives.json");
            if (!File.Exists(natives))
                return;

            var nativeSnapshot = Read<NativeSnapshot>("natives.json");
            Check(nativeSnapshot.Commands.Count >= 1400, "snapshot de nativos");
            Check(nativeSnapshot.Commands.Any(c => c.Name == "CREATE_CHAR"), "CREATE_CHAR en el snapshot");

            var enums = Read<EnumSnapshot>("enums.json");
            Check(enums.Enums.Count >= 50, "snapshot de enums");

            var models = Read<ModelSnapshot>("models.json");
            Check(models.Models.Count > 200, "snapshot de modelos");

            var zones = Read<ZoneSnapshot>("zones.json");
            Check(zones.Zones.Count == 44, "snapshot de zonas");

            var gxt = Read<GxtSnapshot>("gxt-keys.json");
            Check(gxt.Keys.Count == 2449, "snapshot de GXT");
        }

        private static T Read<T>(string file)
        {
            return System.Text.Json.JsonSerializer.Deserialize<T>(
                File.ReadAllText(Path.Combine(Paths.DataDir, file)), Json.Options);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException("self-test fallo: " + message);
        }
    }
}
