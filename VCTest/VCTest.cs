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

            // ===== Fase E Bloque 1 test keys =====
            if (IsKeyJustPressed(Keys.F9))
            {
                TestFaseEBloque1();
            }

            // ===== Fase E Bloque 2 test keys =====
            if (IsKeyJustPressed(Keys.F10))
            {
                TestFaseEBloque2();
            }

            // ===== Fase E Bloque 3 test keys =====
            if (IsKeyJustPressed(Keys.F11))
            {
                TestFaseEBloque3();
            }
        }

        void TestFaseEBloque2()
        {
            Console.WriteLine("===== FASE E BLOQUE 2 TESTS =====");

            // CPopulation (ya generado)
            try {
                Console.WriteLine($"CPopulation: totalPeds={CPopulation.TotalPeds} civ={CPopulation.TotalCivPeds} gang={CPopulation.TotalGangPeds} max={CPopulation.MaxNumberOfPedsInUse} density={CPopulation.PedDensityMultiplier:F2}");
                Console.WriteLine($"  NumCivMale={CPopulation.NumCivMale} NumCivFemale={CPopulation.NumCivFemale} NumCop={CPopulation.NumCop}");
                Console.WriteLine($"  IsMale(7)={CPopulation.IsMale(7)} IsFemale(7)={CPopulation.IsFemale(7)}");
            } catch (Exception ex) { Console.WriteLine($"CPopulation error: {ex.Message}"); }

            // CPedStats
            try {
                Console.WriteLine($"CPedStats raw[0]=0x{Memory.ReadInt32(0x938828):X} raw[1]=0x{Memory.ReadInt32(0x93882C):X}");
                var ps = CPedStats.GetByIndex(0);
                if (ps != null)
                    Console.WriteLine($"CPedStats[0]: personality={ps.Personality} name='{ps.Name}' flee={ps.FleeDistance} fear={ps.Fear} temper={ps.Temper} attack={ps.AttackStrength}");
                else Console.WriteLine("CPedStats[0]=null");
                var ps1 = CPedStats.GetByIndex(1);
                if (ps1 != null)
                    Console.WriteLine($"CPedStats[1]: personality={ps1.Personality} name='{ps1.Name}' flee={ps1.FleeDistance} fear={ps1.Fear}");
            } catch (Exception ex) { Console.WriteLine($"CPedStats error: {ex.Message}"); }

            // CPedType
            try {
                Console.WriteLine($"CPedType raw[0]=0x{Memory.ReadInt32(0xA0DA64):X} raw[1]=0x{Memory.ReadInt32(0xA0DA68):X}");
                var pt = CPedType.GetByIndex(0);
                if (pt != null)
                    Console.WriteLine($"CPedType[0]: type=0x{pt.Type:X} threat=0x{pt.Threat:X} avoid=0x{pt.Avoid:X}");
                else Console.WriteLine("CPedType[0]=null");
                var pt1 = CPedType.GetByIndex(1);
                if (pt1 != null)
                    Console.WriteLine($"CPedType[1]: type=0x{pt1.Type:X} threat=0x{pt1.Threat:X}");
            } catch (Exception ex) { Console.WriteLine($"CPedType error: {ex.Message}"); }

            // CCarCtrl
            try {
                Console.WriteLine($"CCarCtrl: ChoosePoliceCarModel={CCarCtrl.ChoosePoliceCarModel()} ChooseCarModel(0)={CCarCtrl.ChooseCarModel(0)}");
            } catch (Exception ex) { Console.WriteLine($"CCarCtrl error: {ex.Message}"); }

            // CPedPlacement
            try {
                var pos = CPed.FindPlayerPed().Placement.pos;
                bool ok = CPedPlacement.FindZCoorForPed(ref pos);
                Console.WriteLine($"CPedPlacement.FindZCoorForPed: {ok} Z={pos.Z:F2}");
            } catch (Exception ex) { Console.WriteLine($"CPedPlacement error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }

        void TestFaseEBloque3()
        {
            Console.WriteLine("===== FASE E BLOQUE 3 TESTS =====");

            // CModelInfo básico
            try {
                Console.WriteLine($"CModelInfo: count={CModelInfo.ModelInfoCount} ptrs@0x{CModelInfo.ModelInfoPtrsAddress:X}");
                var mi0 = CModelInfo.GetModelInfo(0);
                if (mi0 != null)
                    Console.WriteLine($"  model[0]: name='{mi0.Name}' type={mi0.ModelType} refCount={mi0.RefCount} txd={mi0.TxdIndex} colModel=0x{mi0.ColModel.ToInt32():X}");
                else Console.WriteLine("  model[0]=null");
                var mi7 = CModelInfo.GetModelInfo(7);
                if (mi7 != null)
                    Console.WriteLine($"  model[7]: name='{mi7.Name}' type={mi7.ModelType} refCount={mi7.RefCount}");
            } catch (Exception ex) { Console.WriteLine($"CModelInfo error: {ex.Message}"); }

            // Predicados de tipo
            try {
                Console.WriteLine($"  IsPedModel(0)={CModelInfo.IsPedModel(0)} IsVehicleModel(0)={CModelInfo.IsVehicleModel(0)}");
                Console.WriteLine($"  IsPedModel(7)={CModelInfo.IsPedModel(7)} IsVehicleModel(7)={CModelInfo.IsVehicleModel(7)}");
                Console.WriteLine($"  IsPedModel(232)={CModelInfo.IsPedModel(232)} IsVehicleModel(232)={CModelInfo.IsVehicleModel(232)}");
                Console.WriteLine($"  GetVehicleModelType(232)={CModelInfo.GetVehicleModelType(232)} IsCarModel={CModelInfo.IsCarModel(232)} IsBikeModel={CModelInfo.IsBikeModel(232)} IsBoatModel={CModelInfo.IsBoatModel(232)}");
            } catch (Exception ex) { Console.WriteLine($"CModelInfo predicates error: {ex.Message}"); }

            // CVehicleModelInfo de un coche conocido
            try {
                var vmi = CModelInfo.GetModelInfo(232) as CVehicleModelInfo;
                if (vmi != null)
                    Console.WriteLine($"  CVehicleModelInfo(232): gameName='{vmi.GameName}' type={vmi.VehicleType} wheelSize={vmi.WheelSize:F2} doors={vmi.NumDoors} class={vmi.VehicleClass} handling={vmi.HandlingId}");
                else Console.WriteLine("  CVehicleModelInfo(232)=null");
            } catch (Exception ex) { Console.WriteLine($"CVehicleModelInfo error: {ex.Message}"); }

            // Búsqueda por nombre
            try {
                int id;
                var byName = CModelInfo.GetModelInfo("landstal", out id);
                Console.WriteLine($"  GetModelInfo('landstal') -> {(byName != null ? $"id={id} type={byName.ModelType}" : "null")}");
            } catch (Exception ex) { Console.WriteLine($"GetModelInfo(name) error: {ex.Message}"); }

            // FindNextModel
            try {
                Console.WriteLine($"  FindNextModel(PED,0)={CModelInfo.FindNextModel(eModelInfoType.MODEL_INFO_PED, 0)} FindNextModel(VEHICLE,0)={CModelInfo.FindNextModel(eModelInfoType.MODEL_INFO_VEHICLE, 0)}");
            } catch (Exception ex) { Console.WriteLine($"FindNextModel error: {ex.Message}"); }

            // Stores (m_nCount de cada CStore)
            try {
                Console.WriteLine($"  stores: clump={Memory.ReadUInt32(CModelInfo.ClumpModelStoreAddress)} ped={Memory.ReadUInt32(CModelInfo.PedModelStoreAddress)} simple={Memory.ReadUInt32(CModelInfo.SimpleModelStoreAddress)} time={Memory.ReadUInt32(CModelInfo.TimeModelStoreAddress)} vehicle={Memory.ReadUInt32(CModelInfo.VehicleModelStoreAddress)} weapon={Memory.ReadUInt32(CModelInfo.WeaponModelStoreAddress)}");
            } catch (Exception ex) { Console.WriteLine($"stores error: {ex.Message}"); }

            // CTxdStore
            try {
                int slot = CTxdStore.FindTxdSlot("generic");
                Console.WriteLine($"  CTxdStore: pool@0x{CTxdStore.TxdPoolAddress:X} size={CTxdStore.TxdPoolSize} FindTxdSlot('generic')={slot}");
                var txd = CTxdStore.GetTxd(slot);
                if (txd != null)
                    Console.WriteLine($"  TxdDef[{slot}]: name='{txd.Name}' refCount={txd.RefCount} rwDict=0x{txd.RwDictionary.ToInt32():X}");
                Console.WriteLine($"  GetNumRefs(slot {slot})={CTxdStore.GetNumRefs(slot)}");
            } catch (Exception ex) { Console.WriteLine($"CTxdStore error: {ex.Message}"); }

            // CRenderer
            try {
                Console.WriteLine($"CRenderer: visibleEntities={CRenderer.NoOfVisibleEntities} ptrs@0x{CRenderer.VisibleEntityPtrsAddress:X}");
                var e = CRenderer.GetVisibleEntity(0);
                if (e != null) Console.WriteLine($"  visible[0] base=0x{e.BaseAddress:X} model={e.ModelIndex}");
            } catch (Exception ex) { Console.WriteLine($"CRenderer error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
        }

        void TestFaseEBloque1()
        {
            Console.WriteLine("===== FASE E BLOQUE 1 TESTS =====");

            // CTimer
            try {
                Console.WriteLine($"CTimer: ms={CTimer.TimeInMilliseconds} frame={CTimer.FrameCounter} dt={CTimer.TimeStep:F4} ts={CTimer.TimeScale:F2} paused={CTimer.IsPaused}");
            } catch (Exception ex) { Console.WriteLine($"CTimer error: {ex.Message}"); }

            // CCamera + CCam
            try {
                var cam = CCamera.TheCamera;
                var cpos = cam.GetGameCamPosition();
                Console.WriteLine($"CCamera: FOV_Wide={cam.FOV_Wide_Screen:F2} activeCam={cam.ActiveCamIndex} fading={cam.Fading} camPos=({cpos.X:F2},{cpos.Y:F2},{cpos.Z:F2})");
                var ac = cam.ActiveCam;
                Console.WriteLine($"  CCam: mode={ac.CamMode} fov={ac.FOV:F2} dist={ac.Distance:F2} src=({ac.Source.X:F2},{ac.Source.Y:F2},{ac.Source.Z:F2})");
            } catch (Exception ex) { Console.WriteLine($"CCamera error: {ex.Message}"); }

            // CPlayerPed + CPlayerInfo + CWanted
            try {
                var pp = new CPlayerPed(CPed.FindPlayerPed().BaseAddress);
                var info = pp.GetPlayerInfo();
                Console.WriteLine($"CPlayerPed: wanted={pp.GetWantedLevel()} moveSpeed={pp.MoveSpeed:F2} stamina={pp.CurrentStamina:F1} slot={pp.SelectedWepSlot}");
                if (info != null)
                    Console.WriteLine($"CPlayerInfo: money=${info.Money} state={info.PlayerState} skin='{info.SkinName}' maxHealth={info.MaxHealth} sprint={info.InfiniteSprint}");
                var w = pp.Wanted;
                if (w != null) Console.WriteLine($"CWanted: level={w.WantedLevel} chaos={w.ChaosLevel}");
            } catch (Exception ex) { Console.WriteLine($"CPlayerPed error: {ex.Message}"); }

            // CWeaponInfo
            try {
                var wi = CWeaponInfo.GetWeaponInfo(eWeaponType.WEAPONTYPE_PYTHON);
                if (wi != null)
                    Console.WriteLine($"CWeaponInfo(PYTHON): fire={wi.WeaponFire} range={wi.Range} damage={wi.Damage} slot={wi.WeaponSlot} model={wi.ModelId}");
            } catch (Exception ex) { Console.WriteLine($"CWeaponInfo error: {ex.Message}"); }

            // CObject
            try {
                Console.WriteLine($"CObject.NoTempObjects={CObject.NoTempObjects}");
            } catch (Exception ex) { Console.WriteLine($"CObject error: {ex.Message}"); }

            Console.WriteLine("===== FIN TESTS =====");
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