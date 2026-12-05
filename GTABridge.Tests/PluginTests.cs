using System;
using System.Collections.Generic;
using System.Reflection;
using GTABridge;
using GTABridge.III;
using GTABridge.SanAndreas;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>Event subscription, plugin discovery and the manifest rules.</summary>
    public class PluginTests
    {
        [Fact]
        public void SafeInvokeIsolatesThrowingSubscribers()
        {
            bool secondRan = false;
            Action<string> broken = s => { throw new InvalidOperationException("boom"); };
            Action<string> healthy = s => { secondRan = (s == "hello"); };

            // Must not propagate: this runs inside a native hook, where an exception would
            // travel through the game's stack.
            PluginEventsManager.SafeInvoke(broken + healthy, "hello");

            Assert.True(secondRan);
        }

        [Fact]
        public void TypedSafeInvokeIsolatesThrowingSubscribers()
        {
            bool secondRan = false;
            GameEventHandler broken = delegate { throw new InvalidOperationException("boom"); };
            GameEventHandler healthy = delegate { secondRan = true; };

            PluginEventsManager.SafeInvoke(broken + healthy);
            Assert.True(secondRan);

            int seenKey = 0;
            bool seenUp = false;
            KeyboardEventHandler brokenKey = delegate (int key, bool up) { throw new InvalidOperationException("boom"); };
            KeyboardEventHandler healthyKey = delegate (int key, bool up) { seenKey = key; seenUp = up; };

            PluginEventsManager.SafeInvoke(brokenKey + healthyKey, 65, true);
            Assert.Equal(65, seenKey);
            Assert.True(seenUp);
        }

        private class DerivedPlugin : VCPlugin { }
        private class DeeperPlugin : DerivedPlugin { }

        [Fact]
        public void PluginBaseIsFoundThroughIntermediateClasses()
        {
            Type loader = typeof(Memory).Assembly.GetType("GTABridge.PluginsLoader");
            MethodInfo find = loader.GetMethod("FindPluginBase", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(find);

            Type[] bases = { typeof(IIIPlugin), typeof(VCPlugin), typeof(SAPlugin) };

            Assert.Equal(typeof(VCPlugin), (Type)find.Invoke(null, new object[] { typeof(DeeperPlugin), bases }));
            Assert.Null(find.Invoke(null, new object[] { typeof(string), bases }));
        }

        // Stand-ins for real plugins: the manifest decides whether a plugin runs at all.
        [PluginInfo(Author = "test", Version = "1.0", Game = "SA")]
        public class SaOnly { }

        [PluginInfo(Author = "test", Version = "1.0", Game = "Vice City")]
        public class SpelledOutGame { }

        [PluginInfo(Author = "test", Version = "1.0", Game = "VC", MinSdk = "9.9.9")]
        public class FutureSdk { }

        [PluginInfo(Author = "test", Version = "1.0", Game = "VC", MinSdk = "0.9")]
        public class Compatible { }

        [PluginInfo(Author = "test", Version = "1.0", Id = "VCTrainer", Game = "VC")]
        public class DisabledById { }

        [PluginInfo(Author = "test", Version = "1.0", Game = "VC")]
        public class DisabledByTypeName { }

        public class NoManifest { }

        [Fact]
        public void ManifestRejectsPluginsForAnotherGame()
        {
            string reason;
            Assert.NotNull(PluginManifest.GetSkipReason(typeof(SaOnly), GTAGame.ViceCity, out reason));
            Assert.Contains("SanAndreas", reason);
            Assert.Contains("ViceCity", reason);

            // Unknown game (an executable that is not recognised): load everything.
            Assert.Null(PluginManifest.GetSkipReason(typeof(SaOnly), null, out reason));

            // "Vice City" with a space must parse to the same game.
            Assert.Null(PluginManifest.GetSkipReason(typeof(SpelledOutGame), GTAGame.ViceCity, out reason));

            Assert.Null(PluginManifest.GetSkipReason(typeof(NoManifest), GTAGame.ViceCity, out reason));
        }

        [Fact]
        public void ManifestEnforcesMinSdk()
        {
            string reason;

            Assert.NotNull(PluginManifest.GetSkipReason(typeof(FutureSdk), GTAGame.ViceCity, out reason));
            Assert.Contains("9.9.9", reason);

            Assert.Null(PluginManifest.GetSkipReason(typeof(Compatible), GTAGame.ViceCity, out reason));
        }

        [Fact]
        public void ManifestHonoursGtasdkDisable()
        {
            try
            {
                // One by Id (VCTrainer) and one by class name (DisabledByTypeName).
                using (new TestSupport.EnvScope("GTABRIDGE_DISABLE", "VCTrainer, DisabledByTypeName"))
                {
                    TestSupport.ResetDiagnostics();

                    string reason;
                    Assert.NotNull(PluginManifest.GetSkipReason(typeof(DisabledById), GTAGame.ViceCity, out reason));
                    Assert.Contains("GTABRIDGE_DISABLE", reason);

                    Assert.NotNull(PluginManifest.GetSkipReason(typeof(DisabledByTypeName), GTAGame.ViceCity, out reason));
                    Assert.Contains("GTABRIDGE_DISABLE", reason);

                    // A plugin that is not listed still loads.
                    Assert.Null(PluginManifest.GetSkipReason(typeof(Compatible), GTAGame.ViceCity, out reason));
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }
    }
}
