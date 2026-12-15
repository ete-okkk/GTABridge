using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Reflection checks for the practical CPed wrapper surface added by W1. They never touch
    /// game memory (the wrapper's native delegates cannot be created outside gta-vc.exe).
    /// </summary>
    public class PedWrapperTests
    {
        private static readonly string[] RequiredMethods =
        {
            "AimGun", "Attack", "Avoid", "Flee", "Idle", "Pause", "SetIdle",
            "ClearObjective", "ClearFollowPath", "ClearWaitState", "SetMoveState",
            "CanSeeEntity", "OurPedCanSeeThisOne", "CheckThreatValidity",
            "ReactToAttack", "ReactToPointGun", "SetAttack", "SetLook",
            "SetLookFlag", "ClearLookFlag", "SetAimFlag", "ClearAimFlag",
            "SetFlee", "SetCurrentWeapon", "SetAmmo", "GiveDelayedWeapon", "GrantAmmo",
            "GetWeaponSlot", "AddWeaponModel", "InflictDamage", "ClearWeapons",
            "Dress", "Undress", "AttachPedToEntity", "DettachPedFromEntity",
            "PositionPedOutOfCollision", "PlacePedOnDryLand", "IsPedShootable",
            "IsGangMember", "GetNearestDoor", "WarpPedIntoCar", "KillPedWithCar",
            "SetObjective", "SetPedStats"
        };

        [Fact]
        public void PracticalMethodsArePublicOnCPed()
        {
            Type ped = typeof(CPed);
            foreach (string name in RequiredMethods)
            {
                MethodInfo[] methods = ped.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => m.Name == name).ToArray();
                Assert.True(methods.Length > 0, "CPed." + name + " is missing");
            }
        }

        [Fact]
        public void TypedFlagAndPathNodePropertiesExist()
        {
            Type ped = typeof(CPed);
            string[] flags =
            {
                "IsStanding", "WasStanding", "IsPointingGunAt", "IsLooking", "IsAimingGun",
                "IsTalking", "IsInAir", "IsLanding", "IsRunning", "IsFiringWeapon",
                "IsBleeding", "StaysInSamePlace", "IsDucking", "IsFallenDown", "IsDrowning",
                "KnockedUpIntoAir", "CanBeShotInVehicle", "IsPlayerFriend"
            };

            foreach (string flag in flags)
            {
                PropertyInfo property = ped.GetProperty(flag, BindingFlags.Public | BindingFlags.Instance);
                Assert.True(property != null, "CPed." + flag + " is missing");
                Assert.Equal(typeof(bool), property.PropertyType);
                Assert.True(property.CanRead && property.CanWrite, "CPed." + flag + " must be read/write");
            }

            PropertyInfo next = ped.GetProperty("NextPathNode");
            PropertyInfo last = ped.GetProperty("LastPathNode");
            Assert.NotNull(next);
            Assert.NotNull(last);
            Assert.Equal(typeof(CPathNode?), next.PropertyType);
            Assert.Equal(typeof(CPathNode?), last.PropertyType);
        }

        [Fact]
        public void PedDelegatesUseU1ForBoolReturnsAndParameters()
        {
            Type[] delegates = typeof(CPed).GetNestedTypes(BindingFlags.NonPublic)
                .Where(t => typeof(Delegate).IsAssignableFrom(t)).ToArray();
            Assert.NotEmpty(delegates);

            foreach (Type type in delegates)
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

        [Fact]
        public void InflictDamageHasEntityAndPointerOverloads()
        {
            Type ped = typeof(CPed);
            MethodInfo[] methods = ped.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.Name == "InflictDamage").ToArray();
            Assert.Equal(2, methods.Length);
            Assert.Contains(methods, m => m.GetParameters()[0].ParameterType == typeof(IntPtr));
            Assert.Contains(methods, m => m.GetParameters()[0].ParameterType == typeof(CEntity));
        }
    }
}
