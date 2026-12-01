using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

namespace VCTest
{
    /// <summary>
    /// Harness de validacion en partida del SDK.
    /// <para>
    /// <b>Teclas</b>: <c>F8</c> = ejecutar los tests del bloque actual (Bloque 9, gameplay).
    /// <c>Insert</c> = alternar el dibujado del overlay D3D8; <c>Delete</c> = estado del overlay.
    /// </para>
    /// <para>
    /// Los tests de bloques anteriores ya fueron validados en partida y se han retirado para no
    /// consumir teclas: al cerrar un bloque nuevo, sustituir <see cref="RunCurrentTests"/> por el
    /// del bloque siguiente.
    /// </para>
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0")]
    public class VCTest : VCPlugin
    {
        // D3D8 overlay test state.
        private bool _overlayDraw;
        private int _endSceneCount;
        private int _presentCount;
        private bool _overlayReported;

        public VCTest(string[] cmdLine)
        {
            AllocConsole();
            GameTicking += GameTick;

            // D3D8 overlay: dibuja un cuadro sobre la escena terminada mientras _overlayDraw este ON.
            D3D8Overlay.EndScene += OnEndScene;
            D3D8Overlay.Present += OnPresent;
            D3D8Overlay.PreReset += OnPreReset;
            D3D8Overlay.PostReset += OnPostReset;
        }

        void GameTick()
        {
            // ===== Bloque actual: F8 lo ejecuta todo =====
            if (IsKeyJustPressed(Keys.F8))
            {
                RunCurrentTests();
            }

            // ===== D3D8 overlay: Insert = toggle dibujo, Delete = estado =====
            if (IsKeyJustPressed(Keys.Insert))
            {
                _overlayDraw = !_overlayDraw;
                Console.WriteLine($"[D3D8] dibujo de overlay = {_overlayDraw}  (installed={D3D8Overlay.Installed}, device=0x{D3D8Overlay.Device.ToInt32():X})");
            }
            if (IsKeyJustPressed(Keys.Delete))
            {
                TestD3DOverlay();
            }
        }

        // =====================================================================
        //  Bloque 9 - Gameplay (CPickups, CGangs, CDamageManager, CBulletInfo,
        //  CShotInfo, CCoronas, CPointLights)
        // =====================================================================
        void RunCurrentTests()
        {
            Console.WriteLine("===== BLOQUE 9 (gameplay) TESTS =====");

            // ---- Tamanos / layout ----
            try
            {
                Console.WriteLine($"sizes: CPickup=0x{CPickup._Size:X} tPickupMessage=0x{tPickupMessage._Size:X} CGangs=0x{CGangs._Size:X} CDamageManager=0x{CDamageManager._Size:X} CBulletInfo=0x{CBulletInfo._Size:X} CShotInfo=0x{CShotInfo._Size:X} CPointLight=0x{CPointLight._Size:X}  (esperado: 0x34/0x1C/0x18/0x18/0x2C/0x2C/0x2C)");
            }
            catch (Exception ex) { Console.WriteLine($"sizeof error: {ex.Message}"); }

            // ---- Layout real: escribir el struct y comprobar los offsets NATIVOS crudos ----
            // (no se usa Marshal.SizeOf: los structs con bool se marshalling a 4 bytes; el acceso
            //  real del SDK es blittable, asi que comprobamos campo a campo en su offset nativo).
            try
            {
                int m = Memory.AllocateZeroed(0x40).ToInt32();

                Memory.WriteStruct(m, new CBulletInfo { WeaponType = eWeaponType.WEAPONTYPE_PYTHON, DestroyTime = 0x11223344, Exists = true, Position = new CVector(1f, 2f, 3f), Velocity = new CVector(4f, 5f, 6f), Damage = 42 });
                Console.WriteLine($"CBulletInfo layout: w@0x0={Memory.ReadInt32(m + 0x0)} dt@0x8=0x{Memory.ReadInt32(m + 0x8):X} exists@0xC={Memory.ReadByte(m + 0xC)} posX@0x10={Memory.ReadFloat(m + 0x10)} velZ@0x24={Memory.ReadFloat(m + 0x24)} dmg@0x28={Memory.ReadInt16(m + 0x28)}");

                Memory.WriteStruct(m, new CShotInfo { WeaponType = eWeaponType.WEAPONTYPE_M4, Origin = new CVector(7f, 8f, 9f), Range = 55.5f, FlameVar = 1.25f, InUse = true });
                Console.WriteLine($"CShotInfo   layout: w@0x0={Memory.ReadInt32(m + 0x0)} origX@0x4={Memory.ReadFloat(m + 0x4)} tgtOffZ@0x18={Memory.ReadFloat(m + 0x18)} range@0x1C={Memory.ReadFloat(m + 0x1C)} flame@0x24={Memory.ReadFloat(m + 0x24)} inUse@0x28={Memory.ReadByte(m + 0x28)}");

                Memory.WriteStruct(m, new CPointLight { Posn = new CVector(10f, 11f, 12f), Direction = new CVector(0f, 0f, -1f), Range = 20f, ColorRed = 1f, ColorGreen = 0.5f, ColorBlue = 0.25f, Type = 3, FogType = 1, GenerateShadows = false });
                Console.WriteLine($"CPointLight layout: posX@0x0={Memory.ReadFloat(m + 0x0)} dirZ@0x14={Memory.ReadFloat(m + 0x14)} range@0x18={Memory.ReadFloat(m + 0x18)} red@0x1C={Memory.ReadFloat(m + 0x1C)} blue@0x24={Memory.ReadFloat(m + 0x24)} type@0x28={Memory.ReadByte(m + 0x28)} fog@0x29={Memory.ReadByte(m + 0x29)} shadows@0x2A={Memory.ReadByte(m + 0x2A)}");

                Memory.WriteStruct(m, new CGangs { nVehicleModel = 130, nPedModel0 = 1, nPedModel1 = 2, uUnknown = 9, nWeapon0 = 17, nWeapon1 = 19 });
                Console.WriteLine($"CGangs      layout: veh@0x0={Memory.ReadInt32(m + 0x0)} ped1@0x8={Memory.ReadInt32(m + 0x8)} unk@0xC={Memory.ReadByte(m + 0xC)} wep0@0x10={Memory.ReadInt32(m + 0x10)} wep1@0x14={Memory.ReadInt32(m + 0x14)}");
            }
            catch (Exception ex) { Console.WriteLine($"layout error: {ex.Message}"); }

            // ---- CPickups: globales + array real + ModelForWeapon (pura) ----
            try
            {
                Console.WriteLine($"CPickups: aPickUps@0x{CPickups.PickUpsAddress:X} (max {CPickups.MaxPickUps}) aMessages@0x{CPickups.MessagesAddress:X} NumMessages={CPickups.NumMessages} CollectedIndex={CPickups.CollectedPickUpIndex}");
                var pk0 = CPickups.GetPickUp(0);
                var pk1 = CPickups.GetPickUp(1);
                Console.WriteLine($"  pickup[0]: model={pk0.ModelId} type={pk0.PickupType} removed={pk0.Removed} effects={pk0.Effects} pos=({pk0.Pos.X:F1},{pk0.Pos.Y:F1},{pk0.Pos.Z:F1}) key='{pk0.TextKey}'");
                Console.WriteLine($"  pickup[1]: model={pk1.ModelId} type={pk1.PickupType} removed={pk1.Removed}");
                Console.WriteLine($"  ModelForWeapon(PISTOL={eWeaponType.WEAPONTYPE_PISTOL}) -> {CPickups.ModelForWeapon(eWeaponType.WEAPONTYPE_PISTOL)}");
                Console.WriteLine($"  ModelForWeapon(SHOTGUN={eWeaponType.WEAPONTYPE_SHOTGUN}) -> {CPickups.ModelForWeapon(eWeaponType.WEAPONTYPE_SHOTGUN)}");
                Console.WriteLine($"  ModelForWeapon(ARMOUR={eWeaponType.WEAPONTYPE_ARMOUR}) -> {CPickups.ModelForWeapon(eWeaponType.WEAPONTYPE_ARMOUR)}");
            }
            catch (Exception ex) { Console.WriteLine($"CPickups error: {ex.Message}"); }

            // ---- CGangs: array global + ChooseGangPedModel ----
            try
            {
                Console.WriteLine($"CGangs: Gang@0x{CGangs.GangAddress:X} AttackWithCops@0x{CGangs.GangAttackWithCopsAddress:X}");
                for (int i = 0; i < 3; i++)
                {
                    var g = CGangs.GetGang(i);
                    Console.WriteLine($"  gang[{i}]: vehicle={g.nVehicleModel} peds=({g.nPedModel0},{g.nPedModel1}) weapons=({g.nWeapon0},{g.nWeapon1}) attackCops={CGangs.GetGangAttackWithCops(i)} choosePed={CGangs.ChooseGangPedModel((short)i)}");
                }
            }
            catch (Exception ex) { Console.WriteLine($"CGangs error: {ex.Message}"); }

            // ---- CDamageManager: ciclo de vida nativo completo sobre memoria propia ----
            try
            {
                IntPtr dmem = Memory.AllocateZeroed(CDamageManager._Size);
                var dm = new CDamageManager(dmem);
                dm.ResetDamageStatus();
                dm.SetDoorStatus(eDoors.DOOR_FRONT_LEFT, 2);
                dm.SetEngineStatus(1);
                dm.SetWheelStatus((int)eWheels.WHEEL_FRONT_LEFT, 1);
                dm.SetLightStatus(eLights.LIGHT_FRONT_LEFT, 2);
                Console.WriteLine($"CDamageManager @0x{dmem.ToInt32():X}: doorLF={dm.GetDoorStatus(eDoors.DOOR_FRONT_LEFT)} engine={dm.GetEngineStatus()} wheelFL={dm.GetWheelStatus((int)eWheels.WHEEL_FRONT_LEFT)} lightFL={dm.GetLightStatus(eLights.LIGHT_FRONT_LEFT)} lightBits=0x{dm.LightBits:X}");
                bool applied = dm.ApplyDamage(tComponent.COMPONENT_DOOR_LF, 300f, 0f);
                Console.WriteLine($"  ApplyDamage(DOOR_LF,300) -> {applied}, doorLF={dm.GetDoorStatus(eDoors.DOOR_FRONT_LEFT)}");
                dm.FuckCarCompletely();
                Console.WriteLine($"  FuckCarCompletely -> engine={dm.GetEngineStatus()} wheelFL={dm.GetWheelStatus((int)eWheels.WHEEL_FRONT_LEFT)}");
                bool panelDamaged = dm.ProgressPanelDamage((byte)ePanels.WING_FRONT_LEFT);
                Console.WriteLine($"  ProgressPanelDamage(WING_FL) -> {panelDamaged} panelBits=0x{dm.PanelBits:X}");
                dm.ResetDamageStatus();
                Console.WriteLine($"  ResetDamageStatus -> engine={dm.GetEngineStatus()} lightBits=0x{dm.LightBits:X} panelBits=0x{dm.PanelBits:X}");
            }
            catch (Exception ex) { Console.WriteLine($"CDamageManager error: {ex.Message}"); }

            // ---- CBulletInfo / CShotInfo: array global ----
            try
            {
                Console.WriteLine($"CBulletInfo: aBulletInfos@0x{CBulletInfo.BulletInfosAddress:X} (max {CBulletInfo.MaxBulletInfos})");
                var bi = CBulletInfo.GetBulletInfo(0);
                Console.WriteLine($"  bullet[0]: weapon={bi.WeaponType} exists={bi.Exists} dmg={bi.Damage} pos=({bi.Position.X:F1},{bi.Position.Y:F1},{bi.Position.Z:F1})");
                Console.WriteLine($"CShotInfo: aShotInfos@0x{CShotInfo.ShotInfosAddress:X} (max {CShotInfo.MaxShotInfos})");
                var si = CShotInfo.GetShotInfo(0);
                Console.WriteLine($"  shot[0]: weapon={si.WeaponType} inUse={si.InUse} range={si.Range:F1} origin=({si.Origin.X:F1},{si.Origin.Y:F1},{si.Origin.Z:F1})");
            }
            catch (Exception ex) { Console.WriteLine($"CBulletInfo/CShotInfo error: {ex.Message}"); }

            // ---- CCoronas: globales ----
            try
            {
                Console.WriteLine($"CCoronas: aCoronas@0x{CCoronas.CoronasAddress:X}->0x{CCoronas.Coronas.ToInt32():X} gpCoronaTexture@0x{CCoronas.CoronaTextureAddress:X}->0x{CCoronas.CoronaTexture.ToInt32():X}");
                Console.WriteLine($"  SunBlockedByClouds={CCoronas.SunBlockedByClouds} LightsMult={CCoronas.LightsMult:F3} ChangeBrightnessImmediately={CCoronas.ChangeBrightnessImmediately} LastCamLook={CCoronas.LastCamLook}");
            }
            catch (Exception ex) { Console.WriteLine($"CCoronas error: {ex.Message}"); }

            // ---- CPointLights: globales + array + GenerateLightsAffectingObject ----
            try
            {
                Console.WriteLine($"CPointLights: NumLights={CPointLights.NumLights} NextCachedValue={CPointLights.NextCachedValue} aLights@0x{CPointLights.LightsAddress:X}");
                var pl = CPointLights.GetLight(0);
                Console.WriteLine($"  light[0]: type={pl.Type} fog={pl.FogType} shadows={pl.GenerateShadows} range={pl.Range:F2} pos=({pl.Posn.X:F1},{pl.Posn.Y:F1},{pl.Posn.Z:F1}) red={pl.ColorRed:F2}");
                var probe = new CVector(0f, 0f, 0f);
                float illum = CPointLights.GenerateLightsAffectingObject(ref probe);
                Console.WriteLine($"  GenerateLightsAffectingObject((0,0,0)) -> {illum:F4}");
            }
            catch (Exception ex) { Console.WriteLine($"CPointLights error: {ex.Message}"); }

            Console.WriteLine("CPickups/CBulletInfo/CShotInfo/CCoronas/CPointLights: el resto de funciones tienen side effects sobre el mundo y NO se invocan");
            Console.WriteLine("===== FIN TESTS =====");
        }

        // ===== D3D8 overlay =====
        void OnEndScene(IntPtr device)
        {
            _endSceneCount++;
            if (!_overlayDraw)
                return;

            try { DrawOverlayQuad(); }
            catch (Exception ex) { Console.WriteLine($"[D3D8] draw error: {ex.Message}"); }

            if (!_overlayReported)
            {
                _overlayReported = true;
                Console.WriteLine($"[D3D8] EndScene OK (device=0x{device.ToInt32():X}): quad magenta dibujado arriba-izquierda");
            }
        }

        void OnPresent(IntPtr device) { _presentCount++; }
        void OnPreReset(IntPtr device) { Console.WriteLine($"[D3D8] PreReset  device=0x{device.ToInt32():X}"); }
        void OnPostReset(IntPtr device) { Console.WriteLine($"[D3D8] PostReset device=0x{device.ToInt32():X}"); }

        void DrawOverlayQuad()
        {
            // El overlay guarda/restaura el estado del device alrededor, asi que es seguro
            // llamarlo desde dentro de la escena del juego.
            D3D8Overlay.FillRect(20f, 20f, 200f, 70f, unchecked((int)0xA0FF00FF));
        }

        void TestD3DOverlay()
        {
            Console.WriteLine("===== D3D8 OVERLAY TESTS =====");
            IntPtr dev = D3D8Overlay.GetDevice();
            Console.WriteLine($"installed={D3D8Overlay.Installed} device=0x{dev.ToInt32():X}");
            if (dev != IntPtr.Zero)
            {
                int vt = Memory.ReadInt32(dev.ToInt32());
                Console.WriteLine($"  vtable=0x{vt:X}");
                Console.WriteLine($"  vtbl[14 Reset]=0x{Memory.ReadInt32(vt + 14 * 4):X}  vtbl[15 Present]=0x{Memory.ReadInt32(vt + 15 * 4):X}  vtbl[35 EndScene]=0x{Memory.ReadInt32(vt + 35 * 4):X}");
            }
            Console.WriteLine($"  EndScene calls={_endSceneCount}  Present calls={_presentCount}  (dibujo={_overlayDraw})");
            Console.WriteLine(D3D8Overlay.Describe());
            Console.WriteLine("===== FIN TESTS =====");
        }
    }
}
