using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>Reflection checks for the W3 player wrapper surface.</summary>
    public class PlayerWrapperTests
    {
        [Fact]
        public void PlayerInfoMethodsAndFieldsArePublic()
        {
            string[] methods =
            {
                "KillPlayer", "ArrestPlayer", "MakePlayerSafe", "CancelPlayerEnteringCars",
                "BlowUpRCBuggy", "IsPlayerInRemoteMode", "IsRestartingAfterDeath",
                "IsRestartingAfterArrest", "SavePlayerInfo", "LoadPlayerInfo", "Process",
                "Clear", "FindClosestCarSectorList"
            };
            foreach (string name in methods)
                Assert.True(typeof(CPlayerInfo).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Any(m => m.Name == name), "CPlayerInfo." + name + " is missing");

            string[] properties =
            {
                "VehicleEx", "HookerMoneyTimer", "HookerTime",
                "FadeAfterRemoteVehicleExplosion", "BustedAudioStatus",
                "LastBustMessageNumber", "SkinTexture"
            };
            foreach (string name in properties)
                Assert.NotNull(typeof(CPlayerInfo).GetProperty(name,
                    BindingFlags.Public | BindingFlags.Instance));
        }

        [Fact]
        public void PlayerPedMethodsArePublic()
        {
            string[] instance =
            {
                "GetPlayerInfoForThisPlayerPed", "ProcessPlayerWeapon", "MakeObjectTargettable",
                "KeepAreaAroundPlayerClear", "DoStuffToGoOnFire", "FindWeaponLockOnTarget",
                "EvaluateTarget"
            };
            foreach (string name in instance)
                Assert.True(typeof(CPlayerPed).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Any(m => m.Name == name), "CPlayerPed." + name + " is missing");

            string[] statics = { "ReactivatePlayerPed", "DeactivatePlayerPed" };
            foreach (string name in statics)
                Assert.True(typeof(CPlayerPed).GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Any(m => m.Name == name), "CPlayerPed." + name + " is missing");
        }

        [Fact]
        public void PlayerDelegatesUseU1ForBoolReturnsAndParameters()
        {
            foreach (Type owner in new[] { typeof(CPlayerInfo), typeof(CPlayerPed) })
            {
                foreach (Type type in owner.GetNestedTypes(BindingFlags.NonPublic)
                    .Where(t => typeof(Delegate).IsAssignableFrom(t)))
                {
                    MethodInfo invoke = type.GetMethod("Invoke");
                    if (invoke.ReturnType == typeof(bool))
                    {
                        MarshalAsAttribute attribute = invoke.ReturnParameter
                            .GetCustomAttributes(typeof(MarshalAsAttribute), false)
                            .Cast<MarshalAsAttribute>().FirstOrDefault();
                        Assert.True(attribute != null && attribute.Value == UnmanagedType.U1,
                            type.Name + ": bool return must be MarshalAs(U1)");
                    }

                    foreach (ParameterInfo parameter in invoke.GetParameters())
                    {
                        if (parameter.ParameterType != typeof(bool))
                            continue;
                        MarshalAsAttribute attribute = parameter
                            .GetCustomAttributes(typeof(MarshalAsAttribute), false)
                            .Cast<MarshalAsAttribute>().FirstOrDefault();
                        Assert.True(attribute != null && attribute.Value == UnmanagedType.U1,
                            type.Name + ": bool parameter " + parameter.Name + " must be MarshalAs(U1)");
                    }
                }
            }
        }
    }
}
