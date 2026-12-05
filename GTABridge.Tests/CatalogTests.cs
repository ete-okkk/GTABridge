using System;
using System.Reflection;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The generated catalog values are facts of VC 1.0 EN. These tests pin the ones a mod
    /// writes by hand and the validation paths that must fail before touching the game.
    /// </summary>
    public class CatalogTests
    {
        [Fact]
        public void GeneratedEnumsUseSannyValues()
        {
            Assert.Equal(26, (int)WeaponType.M4);
            Assert.Equal(18, (int)WeaponType.Python);
            Assert.Equal(1, (int)TextStyle.Middle);
            Assert.Equal(1, (int)TextFont.Standard);
            Assert.Equal(1, (int)CarMission.Cruise);
            Assert.Equal(2, (int)CarLock.Locked);
            Assert.Equal(16, (int)Button.Cross);
            Assert.Equal(118, (int)KeyCode.F7);
            Assert.Equal(1, (int)PedStat.Cop);
            Assert.Equal(30, (int)PedStat.Psycho);
            Assert.Equal(0, (int)SeatId.FrontRight);
            Assert.Equal(7, (int)SeatId.Passenger8);
            Assert.Equal(0, (int)SeatId.BikeRear);
        }

        [Fact]
        public void ExistingEnumsKeepSannyAliases()
        {
            Assert.Equal((int)GTABridge.ViceCity.PedType.CIVMALE, (int)PedType.CivMale);
            Assert.Equal((int)GTABridge.ViceCity.PedType.UNUSED1, (int)PedType.Bum);
            Assert.Equal((int)GTABridge.ViceCity.Weather.Sunnier, (int)GTABridge.ViceCity.Weather.ExtraSunny);
            Assert.Equal(0, (int)PickupType.None);
            Assert.Equal((int)PickupType.PropertyForsale, (int)PickupType.PropertyForSale);
            Assert.Equal((int)GarageType.SixtySeconds, (int)GarageType._60Seconds);
        }

        [Fact]
        public void ZoneAndGxtKeysCarryTheirKey()
        {
            Assert.Equal("street3", ZoneKey.Street3.ToString());
            Assert.Equal("beach1", ZoneKey.Beach1.ToString());
            Assert.Equal("M_PASS", GxtKey.M_PASS.ToString());

            Assert.Equal("street3", ZoneKey.Find("STREET3").ToString());
            Assert.Equal("M_PASS", GxtKey.Find("M_PASS").ToString());
        }

        [Fact]
        public void BadKeysSuggestTheClosestOne()
        {
            GameplayException zone = Assert.Throws<GameplayException>(
                () => ZoneKey.Find("STREET9"));
            Assert.Contains("STREET", zone.Message.ToUpperInvariant());

            GameplayException gxt = Assert.Throws<GameplayException>(
                () => GxtKey.Find("M_PAS"));
            Assert.Contains("M_PASS", gxt.Message);
        }

        [Fact]
        public void NavigationZoneKeysOnlyAcceptNavigLabels()
        {
            Assert.Equal("BEACH2", NavZoneKey.Beach2.ToString());
            Assert.Equal("DTOWN", NavZoneKey.Dtown.ToString());
            Assert.Equal("BEACH1", NavZoneKey.Find("BEACH1").ToString());

            // navig.zon is compared byte by byte by the game: the case is part of the key.
            Assert.Throws<GameplayException>(() => NavZoneKey.Find("beach2"));

            // An info.zon key is exactly the mistake that crashed the game (0xC0000005).
            GameplayException info = Assert.Throws<GameplayException>(
                () => NavZoneKey.Find("street3"));
            Assert.Contains("navig.zon", info.Message);
        }

        [Fact]
        public void ZoneOpcodesTakeNavigationKeysOnly()
        {
            Assert.NotNull(typeof(Zone).GetMethod("IsPlayerIn", new[] { typeof(NavZoneKey) }));
            Assert.Null(typeof(Zone).GetMethod("IsPlayerIn", new[] { typeof(ZoneKey) }));
            Assert.NotNull(typeof(Zone).GetMethod("IsPedIn", new[] { typeof(Ped), typeof(NavZoneKey) }));

            MethodInfo generated = typeof(Ped).GetMethod("IsInZone", new[] { typeof(NavZoneKey) });
            Assert.NotNull(generated);
            Assert.Equal("IS_CHAR_IN_ZONE", generated.GetCustomAttribute<SannyAttribute>().Name);

            // The guard throws before the opcode runs (no game in the test process).
            GameplayException guard = Assert.Throws<GameplayException>(
                () => Zone.IsPlayerIn("street3"));
            Assert.Contains("BEACH1", guard.Message);
        }

        [Fact]
        public void NativeTableKnowsTheGameplayCommands()
        {
            Assert.True(Native.Exists("SET_PLAYER_HEALTH"));
            Assert.True(Native.Exists("set_player_health"));
            Assert.True(Native.Exists("GIVE_WEAPON_TO_CHAR"));
            Assert.True(Native.Exists("IS_PLAYER_IN_ZONE"));
            Assert.False(Native.Exists("THIS_COMMAND_DOES_NOT_EXIST"));
        }

        [Fact]
        public void NativeFailsBeforeTouchingTheGame()
        {
            Assert.Throws<GameplayException>(() => Native.Call("SET_PLAYER_HEALTH", 0));
            Assert.Throws<GameplayException>(() => Native.Check("SET_PLAYER_HEALTH", 0, 100));

            GameplayException typo = Assert.Throws<GameplayException>(
                () => Native.Call("SET_PLAYER_HEALT", 0, 100));
            Assert.Contains("SET_PLAYER_HEALTH", typo.Message);
        }

        [Fact]
        public void GeneratedPedWrappersAreTypedAndCarrySannyMetadata()
        {
            MethodInfo coordinates = typeof(Ped).GetMethod("GetCoordinates", Type.EmptyTypes);
            Assert.NotNull(coordinates);
            Assert.Equal(typeof(CVector), coordinates.ReturnType);
            SannyAttribute sanny = coordinates.GetCustomAttribute<SannyAttribute>();
            Assert.NotNull(sanny);
            Assert.Equal("GET_CHAR_COORDINATES", sanny.Name);
            Assert.Equal(0x00A0, sanny.Opcode);
            Assert.Equal("Char", sanny.ClassName);

            MethodInfo create = typeof(Ped).GetMethod("Create", new[]
            {
                typeof(PedType), typeof(Model), typeof(float), typeof(float), typeof(float),
            });
            Assert.NotNull(create);
            Assert.True(create.IsStatic);
            Assert.Equal(typeof(Ped), create.ReturnType);

            PropertyInfo policeVehicle = typeof(Ped).GetProperty("IsInAnyPoliceVehicle");
            Assert.NotNull(policeVehicle);
            Assert.Equal(typeof(bool), policeVehicle.PropertyType);
            Assert.Equal("IS_CHAR_IN_ANY_POLICE_VEHICLE",
                policeVehicle.GetCustomAttribute<SannyAttribute>().Name);

            MethodInfo exists = typeof(Ped).GetMethod("DoesExist", new[] { typeof(int) });
            Assert.NotNull(exists);
            Assert.True(exists.IsStatic);
            Assert.Equal(typeof(bool), exists.ReturnType);
        }

        [Fact]
        public void GeneratedTextWrappersAreStaticAndUseGxtKeys()
        {
            MethodInfo display = typeof(Text).GetMethod("Display", new[]
            {
                typeof(float), typeof(float), typeof(GxtKey),
            });
            Assert.NotNull(display);
            Assert.True(display.IsStatic);
            Assert.Equal(typeof(void), display.ReturnType);
            SannyAttribute sanny = display.GetCustomAttribute<SannyAttribute>();
            Assert.Equal("DISPLAY_TEXT", sanny.Name);
            Assert.Equal(0x033E, sanny.Opcode);

            MethodInfo print = typeof(Text).GetMethod("Print", new[]
            {
                typeof(GxtKey), typeof(int), typeof(int),
            });
            Assert.NotNull(print);
            Assert.True(print.IsStatic);
        }
    }
}
