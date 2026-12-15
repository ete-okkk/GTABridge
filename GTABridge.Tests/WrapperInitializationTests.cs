using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using GTABridge;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Touching a Vice City wrapper type outside gta-vc.exe must be safe. Its static initializers
    /// used to call <c>Marshal.GetDelegateForFunctionPointer</c> with the game addresses, which
    /// faults the process when those addresses are not mapped (test host, Studio, preview); the
    /// optimized test build exposed it as a test host hang. The delegates are now bound on first
    /// use after the guards, so running every class constructor outside the game must succeed.
    /// </summary>
    public class WrapperInitializationTests
    {
        [Fact]
        public void EveryViceCityTypeInitializesWithoutTheGame()
        {
            int initialized = 0;
            foreach (Type type in typeof(Memory).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsGenericTypeDefinition &&
                    t.Namespace == "GTABridge.ViceCity"))
            {
                RuntimeHelpers.RunClassConstructor(type.TypeHandle);
                initialized++;
            }

            Assert.True(initialized > 100,
                "expected the Vice City wrapper types, initialized only " + initialized);
        }
    }
}
