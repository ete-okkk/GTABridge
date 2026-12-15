using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Pure guards of the P1 easy-layer tasks E1-E6. Native calls stay for in-game verification;
    /// these checks cover the argument validation, inert defaults, file inspection and type
    /// surface before any game memory is touched.
    /// </summary>
    public class EasyLayerP1Tests
    {
        [Fact]
        public void RaycastFlagsAndGuardsRejectBadInputs()
        {
            Assert.Equal(0, (int)RaycastFlags.None);
            Assert.Equal((int)(RaycastFlags.Buildings | RaycastFlags.Vehicles |
                RaycastFlags.Peds | RaycastFlags.Objects), (int)RaycastFlags.Solid);
            Assert.True((RaycastFlags.Default & RaycastFlags.CameraIgnore) != 0);

            GameplayException flags = Assert.Throws<GameplayException>(
                () => World.Raycast(default(CVector), new CVector(1, 0, 0), (RaycastFlags)0x100));
            Assert.Contains("RaycastFlags", flags.Message);

            GameplayException nan = Assert.Throws<GameplayException>(
                () => World.Raycast(new CVector(float.NaN, 0, 0), new CVector(1, 0, 0)));
            Assert.Contains("finite", nan.Message);

            GameplayException inf = Assert.Throws<GameplayException>(
                () => World.Raycast(default(CVector), new CVector(1, float.PositiveInfinity, 0)));
            Assert.Contains("finite", inf.Message);

            GameplayException vertical = Assert.Throws<GameplayException>(
                () => World.RaycastVertical(default(CVector), 0f));
            Assert.Contains("distance", vertical.Message);
            Assert.Throws<GameplayException>(
                () => World.RaycastVertical(default(CVector), float.NaN));

            GameplayException sphere = Assert.Throws<GameplayException>(
                () => World.TestSphere(default(CVector), -1f));
            Assert.Contains("radius", sphere.Message);
            Assert.Throws<GameplayException>(
                () => World.TestSphere(default(CVector), 1f, (RaycastFlags)0x400));

            // A zero-length ray is a miss without touching the engine.
            RaycastHit miss = World.Raycast(default(CVector), default(CVector));
            Assert.False(miss.Hit);
            Assert.Equal(default(CVector), miss.Point);
            Assert.Equal("Miss", miss.ToString());
        }

        [Fact]
        public void WeaponMetadataGuardsNonWeaponTypes()
        {
            Assert.Throws<GameplayException>(() => Weapon.Info(WeaponType.Health));
            Assert.Throws<GameplayException>(() => Weapon.Info(WeaponType.Armour));
            Assert.Throws<GameplayException>(() => Weapon.Info((WeaponType)48));
            Assert.Throws<GameplayException>(() => Weapon.Info((WeaponType)(-1)));
            Assert.Throws<GameplayException>(() => Weapon.GetFireType((WeaponType)40));
            Assert.Throws<GameplayException>(() => Weapon.GetFireType((string)null));
            Assert.Throws<GameplayException>(() => Weapon.GetFireType(""));

            WeaponStats stats;
            Assert.False(Weapon.TryGetInfo(WeaponType.Health, out stats));
            Assert.False(Weapon.TryGetInfo((WeaponType)(-1), out stats));

            // Validation helpers accept every real aWeaponInfo index without reading memory.
            for (int i = 0; i <= 36; i++)
                Weapon.ValidateWeaponType((WeaponType)i, "test");
            Assert.Throws<GameplayException>(
                () => Weapon.ValidateWeaponType((WeaponType)37, "test"));
        }

        [Fact]
        public void MarkerGuardsAndDefaults()
        {
            Marker marker = default(Marker);
            Assert.False(marker.Exists);
            Assert.Equal(0u, marker.Id);
            Assert.Equal(0f, marker.Size);
            Assert.Equal("Marker(invalid)", marker.ToString());

            Assert.Throws<GameplayException>(() => Marker.At(-1));
            Assert.Throws<GameplayException>(() => Marker.At(C3dMarkers.MaxMarkers));
            Assert.Throws<GameplayException>(
                () => Marker.Create(default(CVector), MarkerType.Arrow, 0f));
            Assert.Throws<GameplayException>(
                () => Marker.Create(default(CVector), MarkerType.Arrow, float.NaN));
            Assert.Throws<GameplayException>(
                () => Marker.Create(default(CVector), MarkerType.Type2));
            Assert.Throws<GameplayException>(
                () => Marker.Create(new CVector(float.NaN, 0, 0)));
            Assert.Throws<GameplayException>(
                () => Marker.Create(default(CVector), MarkerType.Arrow, 1f, null, 0, 0, -1f));
        }

        [Fact]
        public void WorldEffectHelpersValidateBeforeTheGame()
        {
            Assert.Throws<GameplayException>(
                () => World.SetPedsOnFire(default(CVector), 0f));
            Assert.Throws<GameplayException>(
                () => World.SetCarsOnFire(default(CVector), -2f));
            Assert.Throws<GameplayException>(
                () => World.SetPedsChoking(new CVector(float.NaN, 0, 0), 2f));
            Assert.Throws<GameplayException>(
                () => World.TriggerExplosion(default(CVector), 5f, -1f));
            Assert.Throws<GameplayException>(
                () => World.TriggerExplosion(default(CVector), 0f, 5f));
            Assert.Throws<GameplayException>(
                () => World.ExtinguishCarFires(default(CVector), float.PositiveInfinity));
        }

        private static byte[] BuildValidSave()
        {
            byte[] block0 = new byte[0x40];
            byte[] block1 = new byte[0x20];
            var file = new byte[4 + block0.Length + 4 + block1.Length + 4];
            int p = 0;
            WriteUInt(file, ref p, (uint)block0.Length);
            p += block0.Length;
            WriteUInt(file, ref p, (uint)block1.Length);
            p += block1.Length;
            uint sum = 0;
            for (int i = 0; i < p; i++) sum += file[i];
            WriteUInt(file, ref p, sum);
            return file;
        }

        private static void WriteUInt(byte[] data, ref int position, uint value)
        {
            data[position++] = (byte)(value & 0xFF);
            data[position++] = (byte)((value >> 8) & 0xFF);
            data[position++] = (byte)((value >> 16) & 0xFF);
            data[position++] = (byte)((value >> 24) & 0xFF);
        }

        [Fact]
        public void SaveSlotOperationsValidateSlotsAndInspectFiles()
        {
            Assert.Throws<GameplayException>(() => SaveGame.SaveSlot(-1));
            Assert.Throws<GameplayException>(() => SaveGame.SaveSlot(SaveGame.SlotCount));
            Assert.Throws<GameplayException>(() => SaveGame.DeleteSlot(8));
            Assert.Throws<GameplayException>(() => SaveGame.CheckSlotDataValid(-1));
            Assert.Throws<GameplayException>(() => SaveGame.InspectSlot(-1));
            Assert.Equal(eSaveSlot.SLOT_EMPTY, SaveGame.InspectSlotFile(""));
            Assert.Throws<GameplayException>(() => SaveGame.SaveSlot(0));
            Assert.Throws<GameplayException>(() => SaveGame.DeleteSlot(0));
            Assert.Throws<GameplayException>(() => SaveGame.PopulateSlotInfo());
            Assert.Throws<GameplayException>(() => SaveGame.CheckSlotDataValid(0));

            Assert.Equal(eSaveSlot.SLOT_EMPTY, SaveGame.InspectSlotFile(null));
            Assert.Equal(eSaveSlot.SLOT_EMPTY,
                SaveGame.InspectSlotFile(Path.Combine(Path.GetTempPath(), "missing-save.b")));

            string dir = TestSupport.NewTempDirectory("slot-inspect");
            try
            {
                string corrupt = Path.Combine(dir, "corrupt.b");
                File.WriteAllText(corrupt, "not a vice city save");
                Assert.Equal(eSaveSlot.SLOT_CORRUPTED, SaveGame.InspectSlotFile(corrupt));

                string good = Path.Combine(dir, "GTAVCsf1.b");
                File.WriteAllBytes(good, BuildValidSave());
                Assert.Equal(eSaveSlot.SLOT_OK, SaveGame.InspectSlotFile(good));
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void ModelMetadataDefaultsAreInert()
        {
            Model model = default(Model);
            Assert.Null(model.InfoName);
            Assert.Null(model.GameName);
            Assert.Equal((byte)0, model.Num2dEffects);
            Assert.False(model.OwnsCollisionModel);
            Assert.Null(model.ColModel);
            Assert.False(model.HasColModel);
            Assert.Equal(0f, model.BoundRadius);
            Assert.Equal(default(CSphere), model.BoundSphere);
            Assert.Equal(default(CBox), model.BoundBox);
            Assert.Equal(default(CVector), model.Dimensions);
            CVector min, max;
            Assert.False(model.TryGetBounds(out min, out max));
            Assert.Equal(eVehicleType.VEHICLE_INVALID, model.VehicleType);
            Assert.Equal(-1, model.VehicleClass);
            Assert.Equal(-1, model.NumDoors);
            Assert.Equal(-1, model.WheelModelIndex);
            Assert.Equal(-1, model.HandlingId);
            Assert.Equal(0, model.NumExtras);
            Assert.Equal(0, model.NumColorVariations);
            Assert.Equal(0u, model.PedType);
        }

        [Fact]
        public void HudTextAndCameraHelpersAreExposed()
        {
            Assert.NotNull(typeof(Hud).GetProperty("IsHelpMessageDisplayed",
                BindingFlags.Public | BindingFlags.Static));
            Assert.NotNull(typeof(Hud).GetMethod("GetRidOfAllHudMessages",
                BindingFlags.Public | BindingFlags.Static));
            Assert.NotNull(typeof(Hud).GetMethod("SetZoneName",
                BindingFlags.Public | BindingFlags.Static));
            Assert.NotNull(typeof(Hud).GetMethod("SetVehicleName",
                BindingFlags.Public | BindingFlags.Static));
            Assert.NotNull(typeof(Hud).GetProperty("HelpMessageTimer",
                BindingFlags.Public | BindingFlags.Static));

            Assert.Equal(0f, Text.MeasureWidth(null));
            Assert.Equal(0f, Text.MeasureWidth(""));
            Assert.Equal(0f, Text.Measure(null));

            Assert.NotNull(typeof(Camera).GetMethod("GetScreenRect",
                BindingFlags.Public | BindingFlags.Static));
            Assert.NotNull(typeof(Camera).GetProperty("ScreenRect",
                BindingFlags.Public | BindingFlags.Static));
        }
    }
}
