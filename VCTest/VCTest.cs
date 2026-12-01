using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;
using System.Runtime.InteropServices;
using System.Diagnostics;


namespace VCTest
{

    [PluginInfo(Author = "EightyVice", Version = "1.0")]
    public class VCTest : VCPlugin
    {
        private readonly Scripting _scripting = new Scripting();

        public VCTest(string[] cmdLine)
        {
            AllocConsole();
            GameTicking += GameTick;
        }

        void GameTick()
        {
            if (IsKeyJustPressed(Keys.F5)) // Spawn Ped (edge: fires once per press, not every frame)
            {
                CStreaming.RequestModel(7, StreamingFlags.PriorityRequest);
                CStreaming.LoadAllRequestedModels(false);
                if (CStreaming.GetInfoForModel(7).LoadState == StreamingLoadState.Loaded)
                {
                    CCivilianPed p = new CCivilianPed(PedType.CIVFEMALE, 7);
                    CVector playerpos = CPed.FindPlayerPed().Placement.pos;
                    p.Placement.pos = playerpos;
                    CWorld.Add(p);
                    Console.WriteLine($"Spawned with address 0x{p.BaseAddress:X} model id {p.ModelIndex} at {p.Placement.pos.X} {p.Placement.pos.Y} {p.Placement.pos.Z}");
                    
                }
            }

            if (IsKeyJustPressed(Keys.F6)) // Spawn Vehicle
            {
                CStreaming.RequestModel(232, StreamingFlags.PriorityRequest);
                CStreaming.LoadAllRequestedModels(false);
                CAutomobile car = new CAutomobile(232, 1);
                car.State = 4;
                var pos = CPed.FindPlayerPed().Placement.pos;
                car.Placement.pos = pos;
                Console.WriteLine($"232 is loaded at address {car.BaseAddress:X}");
                CWorld.Add(car);
            }

            if (IsKeyJustPressed(Keys.F7))
            {
                // set_weather 5 (HURRICANE)
                Command[ScriptCommands.FORCE_WEATHER_NOW].Call((byte)5);
                
            }

            // ===== Fase D test keys =====
            if (IsKeyJustPressed(Keys.F8))
            {
                TestFaseDScripting();
            }
        }

        void TestFaseDScripting()
        {
            Console.WriteLine("===== FASE D TESTS =====");

            // 1. GlobalVar read/write
            try {
                int g = CTheScripts.Globals(0x10);
                CTheScripts.Globals(0x10, g + 1);
                Console.WriteLine($"GlobalVar[0x10]: {g} -> {CTheScripts.Globals(0x10)}");
            } catch (Exception ex) { Console.WriteLine($"GlobalVar error: {ex.Message}"); }

            // 2. LocalVar via CTheScripts (using our private script)
            try {
                var result = Scripting.Invoke((short)ScriptCommands.SET_LVAR_INT, new LocalVar(0), 42);
                Console.WriteLine($"SET_LVAR_INT LocalVar[0]=42: cond={result.ConditionResult}");
            } catch (Exception ex) { Console.WriteLine($"LocalVar SET error: {ex.Message}"); }

            // 3. ScriptString with PRINT_NOW (shows on screen)
            try {
                var res = Scripting.Invoke((short)ScriptCommands.PRINT_NOW, new ScriptString("FASE D OK"), 2000);
                Console.WriteLine($"PRINT_NOW with ScriptString: cond={res.ConditionResult}");
            } catch (Exception ex) { Console.WriteLine($"ScriptString error: {ex.Message}"); }

            // 4. Command.CallResult (typed) with output param
            try {
                var res = _scripting[ScriptCommands.GET_PLAYER_CHAR].CallResult(new LocalVar(1));
                Console.WriteLine($"GET_PLAYER_CHAR -> LocalVar[1]: cond={res.ConditionResult}, outputs={res.OutputParams.Count}");
                if (res.OutputParams.Count > 0)
                    Console.WriteLine($"  Output[0] = {res.OutputParams[0].IntValue}");
            } catch (Exception ex) { Console.WriteLine($"CallResult error: {ex.Message}"); }

            // 5. CTheScripts.ActiveScripts enumeration
            try {
                int count = 0;
                foreach (var s in CTheScripts.ActiveScripts()) {
                    count++;
                    if (count <= 3)
                        Console.WriteLine($"  Active script: name='{s.Name}' IP=0x{s.IP:X}");
                }
                Console.WriteLine($"ActiveScripts count: {count} (ActiveScriptCount={CTheScripts.ActiveScriptCount})");
            } catch (Exception ex) { Console.WriteLine($"ActiveScripts error: {ex.Message}"); }

            // 6. StartNewScript test (start at a known safe offset - just verify it doesn't crash)
            try {
                var ns = CTheScripts.StartNewScript(0x1000);
                Console.WriteLine($"StartNewScript(0x1000) returned: {(ns != null ? "script" : "null")}");
            } catch (Exception ex) { Console.WriteLine($"StartNewScript error: {ex.Message}"); }

            // 7. CTheScripts.GlobalsFloat test
            try {
                CTheScripts.GlobalsFloat(0x20, 3.14159f);
                float f = CTheScripts.GlobalsFloat(0x20);
                Console.WriteLine($"GlobalsFloat[0x20]: {f}");
            } catch (Exception ex) { Console.WriteLine($"GlobalsFloat error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }
    }

}