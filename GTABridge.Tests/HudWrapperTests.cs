using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>Reflection checks for the W4 CHud wrapper surface.</summary>
    public class HudWrapperTests
    {
        [Fact]
        public void HudMethodsArePublic()
        {
            string[] names =
            {
                "Draw", "DrawAfterFade", "DrawFadeState", "GetRidOfAllHudMessages",
                "Initialise", "IsHelpMessageBeingDisplayed", "ReInitialise", "ResetWastedText",
                "SetBigMessage", "SetHelpMessage", "SetMessage", "SetPagerMessage",
                "SetVehicleName", "SetZoneName", "Shutdown"
            };
            foreach (string name in names)
                Assert.True(typeof(CHud).GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Any(m => m.Name == name), "CHud." + name + " is missing");
        }

        [Fact]
        public void HudStatePropertiesExist()
        {
            string[] names =
            {
                "WantedState", "HelpMessageState", "WantedTimer", "HelpMessageTimer",
                "HelpMessageDisplayTime", "HelpMessageFadeTimer", "HelpMessageQuick",
                "HelpMessageDisplayForever", "WantsToDrawHud", "WantsToDraw3dMarkers",
                "ScriptDontDisplayRadar", "ZoneNameTimer", "VehicleNameTimer", "ZoneState",
                "VehicleState", "ZoneFadeTimer", "VehicleFadeTimer", "WantedFadeTimer",
                "ClockState", "EnergyLostState", "WeaponState", "WeaponTimer",
                "ItemToFlash", "SpriteBrightness", "ZoneNamePointer", "VehicleNamePointer",
                "ZoneName", "VehicleName", "HelpMessageText", "MessageText"
            };
            foreach (string name in names)
                Assert.NotNull(typeof(CHud).GetProperty(name, BindingFlags.Public | BindingFlags.Static));
        }

        [Fact]
        public void HudDelegatesUseU1ForBoolReturnsAndParameters()
        {
            foreach (Type type in typeof(CHud).GetNestedTypes(BindingFlags.NonPublic)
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
