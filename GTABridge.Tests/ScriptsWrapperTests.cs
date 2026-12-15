using System;
using System.Linq;
using System.Reflection;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>Reflection and guard checks for the W5 scripting wrapper surface.</summary>
    public class ScriptsWrapperTests
    {
        [Fact]
        public void TheScriptsMethodsArePublic()
        {
            string[] names =
            {
                "IsPlayerOnAMission", "IsPlayerStopped", "IsVehicleStopped",
                "CleanUpThisPed", "CleanUpThisVehicle", "CleanUpThisObject", "RemoveThisPed",
                "ClearSpaceForMissionEntity", "Process", "DrawScriptSpheres",
                "UndoBuildingSwaps", "UndoEntityInvisibilitySettings", "UpdateObjectIndices",
                "RemoveScriptTextureDictionary", "StartNewScript", "StartTestScript",
                "Init", "ReadMultiScriptFileOffsetsFromScript", "ReadObjectNamesFromScript"
            };
            foreach (string name in names)
                Assert.True(typeof(CTheScripts).GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Any(m => m.Name == name), "CTheScripts." + name + " is missing");
        }

        [Fact]
        public void RunningScriptHelpersExist()
        {
            Type script = typeof(CRunningScript);
            foreach (string name in new[] { "Init", "ProcessOneCommand", "CollectParameters", "UpdateCompareFlag" })
                Assert.True(script.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Any(m => m.Name == name), "CRunningScript." + name + " is missing");
            Assert.NotNull(script.GetMethod("GetScriptSpaceBase",
                BindingFlags.Public | BindingFlags.Static));
            Assert.Equal(new IntPtr(CTheScripts.ScriptSpaceBase), CRunningScript.GetScriptSpaceBase());
        }

        [Fact]
        public void StartNewScriptStringExplainsTheViceCityLimitation()
        {
            NotSupportedException error = Assert.Throws<NotSupportedException>(
                () => CTheScripts.StartNewScript("MAIN"));
            Assert.Contains("StartNewScript(int", error.Message);
            Assert.Throws<ArgumentOutOfRangeException>(() => CTheScripts.StartNewScript(-1));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CTheScripts.StartNewScript(CTheScripts.ScriptSpaceLength));
        }

        [Fact]
        public void ZonesHelpersExistAndRejectInvalidArgumentsWithoutCallingTheGame()
        {
            string[] names =
            {
                "CreateZone", "FindNextZoneByLabelAndReturnIndex", "Init",
                "InitialiseAudioZoneArray", "InsertZoneIntoZoneHierRecursive",
                "ZoneIsEntirelyContainedWithinOtherZone", "LoadAllZones", "LoadOneZone",
                "SaveAllZones", "SaveOneZone", "PostZoneCreation", "SetPedGroup",
                "SetZoneCarInfo", "SetZoneCivilianCarInfo", "SetZonePedInfo"
            };
            foreach (string name in names)
                Assert.True(typeof(CTheZones).GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Any(m => m.Name == name), "CTheZones." + name + " is missing");

            CTheZones.CreateZone("", eZoneType.ZONE_INFO, 0, 0, 0, 1, 1, 1, eLevelName.LEVEL_BEACH);
            Assert.Equal(-1, CTheZones.FindNextZoneByLabelAndReturnIndex("", eZoneType.ZONE_INFO));
            Assert.False(CTheZones.InsertZoneIntoZoneHierRecursive(null, null));
            Assert.False(CTheZones.ZoneIsEntirelyContainedWithinOtherZone(null, null));
        }
    }
}
