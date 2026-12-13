using System;
using System.Linq;
using System.Reflection;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Guards the generator. A delegate that returns a wrapper class is marshaled as a
    /// formatted class: the CLR copies the first four bytes of the native object (its vtable
    /// pointer) instead of wrapping the pointer. That is how <c>CPopulation.AddPed</c>,
    /// <c>AddPedInCar</c> and <c>AddDeadPedInFrontOfCar</c> were broken before 1.0.6; the spec
    /// now uses <c>wrapReturn</c>, which makes the delegate return <see cref="IntPtr"/> and the
    /// public method wrap it.
    /// </summary>
    public class GeneratedDelegatesTests
    {
        [Fact]
        public void NoDelegateReturnsAViceCityWrapperClass()
        {
            Assembly assembly = typeof(CPopulation).Assembly;

            string[] broken = assembly.GetTypes()
                .Where(t => t.Namespace == "GTABridge.ViceCity" && typeof(Delegate).IsAssignableFrom(t))
                .Select(t => new { Type = t, Return = t.GetMethod("Invoke").ReturnType })
                .Where(x => x.Return.IsClass && x.Return.Namespace == "GTABridge.ViceCity")
                .Select(x => x.Type.FullName + " -> " + x.Return.FullName)
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray();

            Assert.True(broken.Length == 0,
                "Delegates returning a wrapper class (add \"wrapReturn\" to the spec): " +
                string.Join(", ", broken));
        }
    }
}
