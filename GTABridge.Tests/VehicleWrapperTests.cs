using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>Reflection checks for the W2 vehicle wrapper surface.</summary>
    public class VehicleWrapperTests
    {
        [Fact]
        public void VehicleMethodsArePublic()
        {
            string[] names =
            {
                "BlowUpCar", "BurstTyre", "IsUpsideDown", "IsOnItsSide", "IsDoorClosed",
                "IsDoorFullyOpen", "IsDoorMissing", "IsOpenTopCar", "CanPedEnterCar",
                "CanPedExitCar", "GetHeightAboveRoad", "OpenDoor", "PlayCarHorn",
                "ExtinguishCarFire", "InflictDamage", "AddPassenger", "RemovePassenger",
                "SetDriver", "GetComponentWorldPosition", "IsComponentPresent",
                "SetComponentRotation"
            };

            foreach (string name in names)
            {
                Assert.True(typeof(CVehicle).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Any(m => m.Name == name), "CVehicle." + name + " is missing");
            }
        }

        [Fact]
        public void AutomobileAndSubtypeMethodsArePublic()
        {
            string[] automobile =
            {
                "Fix", "PopBoot", "CloseBoot", "SetDoorDamage", "SetBumperDamage",
                "SetPanelDamage", "SetTaxiLight", "KnockPedOutCar", "DoDriveByShootings",
                "VehicleDamage", "PlaceOnRoadProperly"
            };
            foreach (string name in automobile)
                Assert.True(typeof(CAutomobile).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Any(m => m.Name == name), "CAutomobile." + name + " is missing");

            Assert.Contains(typeof(CBike).GetMethods(BindingFlags.Public | BindingFlags.Instance),
                m => m.Name == "Fix");
            Assert.Contains(typeof(CBike).GetMethods(BindingFlags.Public | BindingFlags.Instance),
                m => m.Name == "KnockOffRider");
            Assert.Contains(typeof(CBoat).GetMethods(BindingFlags.Public | BindingFlags.Instance),
                m => m.Name == "AddWakePoint");
            Assert.Contains(typeof(CHeli).GetMethods(BindingFlags.Public | BindingFlags.Instance),
                m => m.Name == "SendDownSwat");
            Assert.Contains(typeof(CPlane).GetMethods(BindingFlags.Public | BindingFlags.Static),
                m => m.Name == "LoadPath");

            MethodInfo trainAdd = typeof(CTrain).GetMethod("AddPassenger",
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly,
                null, new[] { typeof(CPed) }, null);
            Assert.NotNull(trainAdd);
            Assert.Equal(typeof(void), trainAdd.ReturnType);
        }

        [Fact]
        public void VehicleDelegatesUseU1ForBoolReturnsAndParameters()
        {
            Type[] owners = { typeof(CVehicle), typeof(CAutomobile), typeof(CBike),
                typeof(CBoat), typeof(CHeli), typeof(CPlane), typeof(CTrain) };

            foreach (Type owner in owners)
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
