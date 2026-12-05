using System;
using System.Reflection;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// <see cref="D3D8Overlay.RuntimeEnabled"/> is the safety switch: the overlay is disabled by
    /// default and only installs when the user opts in. The hooks themselves need
    /// <c>gta-vc.exe</c> and are covered by the in-game smoke; here we only pin the contract.
    /// </summary>
    public class D3D8OverlayRuntimeTests : IDisposable
    {
        private const string Variable = "GTABRIDGE_D3D8_OVERLAY";
        private readonly string _original;

        public D3D8OverlayRuntimeTests()
        {
            _original = Environment.GetEnvironmentVariable(Variable);
            Environment.SetEnvironmentVariable(Variable, null);
            ResetCache();
        }

        public void Dispose()
        {
            Environment.SetEnvironmentVariable(Variable, _original);
            ResetCache();
        }

        [Fact]
        public void DisabledByDefault()
        {
            Assert.False(D3D8Overlay.RuntimeEnabled);
        }

        [Theory]
        [InlineData("1")]
        [InlineData("on")]
        [InlineData("ON")]
        [InlineData("true")]
        [InlineData(" True ")]
        public void OptInValuesEnableIt(string value)
        {
            Environment.SetEnvironmentVariable(Variable, value);
            ResetCache();

            Assert.True(D3D8Overlay.RuntimeEnabled);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("off")]
        [InlineData("false")]
        public void ExplicitOffValuesKeepItOff(string value)
        {
            Environment.SetEnvironmentVariable(Variable, value);
            ResetCache();

            Assert.False(D3D8Overlay.RuntimeEnabled);
        }

        [Fact]
        public void UnknownValueKeepsTheDefault()
        {
            Environment.SetEnvironmentVariable(Variable, "maybe");
            ResetCache();

            Assert.False(D3D8Overlay.RuntimeEnabled);
        }

        /// <summary>
        /// The value is cached for the whole process (the real startup reads it once), so the
        /// tests have to drop the cache to exercise different environments.
        /// </summary>
        private static void ResetCache()
        {
            typeof(D3D8Overlay)
                .GetField("_runtimeEnabledCache", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, null);
        }
    }
}
