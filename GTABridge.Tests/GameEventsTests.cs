using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using GTABridge;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The event catalog. Outside the game nothing may be hooked (the addresses only exist
    /// in gta-vc.exe), and the keyboard sampling must turn key states into real
    /// press/release transitions, one event per transition.
    /// </summary>
    public class GameEventsTests
    {
        private static readonly MethodInfo PollKeyboard = typeof(GameEvents).GetMethod(
            "PollKeyboard", BindingFlags.NonPublic | BindingFlags.Static);

        private static void Poll()
        {
            Assert.NotNull(PollKeyboard);
            PollKeyboard.Invoke(null, null);
        }

        [Fact]
        public void InstallOutsideTheGameHooksNothing()
        {
            // Make sure the previous test did not leave a recognised game behind: hooking
            // in the test process would jump into unmapped addresses.
            GameInfo.DetectFrom(null);

            GameEvents.Install();
            Assert.True(GameEvents.Installed);
            Assert.Equal(0, GameEvents.HookCount);

            GameEvents.Install();
            Assert.Equal(0, GameEvents.HookCount);

            GameEvents.Uninstall();
            Assert.False(GameEvents.Installed);
            Assert.Equal(0, GameEvents.HookCount);
        }

        [Fact]
        public void RaiseEventRespectsTheSwitches()
        {
            int raised = 0;
            GameEventHandler countOnce = delegate { raised++; };

            GameEvents.RaiseEvent(countOnce);
            Assert.Equal(1, raised);

            try
            {
                GameEvents.Enabled = false;
                GameEvents.RaiseEvent(countOnce);
                Assert.Equal(1, raised);
            }
            finally
            {
                GameEvents.Enabled = true;
            }

            string thisType = typeof(GameEventsTests).FullName;
            try
            {
                GameEvents.SetPluginEnabled(thisType, false);
                Assert.False(GameEvents.IsPluginEnabled(thisType));

                GameEvents.RaiseEvent(countOnce);
                Assert.Equal(1, raised);
            }
            finally
            {
                GameEvents.SetPluginEnabled(thisType, true);
            }

            GameEvents.RaiseEvent(countOnce);
            Assert.Equal(2, raised);
        }

        [Fact]
        public void BrokenSubscriberDoesNotHideTheOthers()
        {
            int raised = 0;
            GameEventHandler broken = delegate { throw new InvalidOperationException("boom"); };
            GameEventHandler healthy = delegate { raised++; };

            GameEvents.RaiseEvent(broken + healthy);

            Assert.Equal(1, raised);
        }

        [Fact]
        public void TypedRaiseEventCoversTickingAndDeviceEvents()
        {
            int ticks = 0;
            GTABridge.ViceCity.VCPlugin.GameTickingHanlder ticking = delegate { ticks++; };

            GameEvents.RaiseEvent(ticking);
            Assert.Equal(1, ticks);

            IntPtr seenDevice = IntPtr.Zero;
            GTABridge.ViceCity.D3DDeviceEventHandler device =
                delegate (IntPtr d) { seenDevice = d; };

            GameEvents.RaiseEvent(device, (IntPtr)0x1234);
            Assert.Equal((IntPtr)0x1234, seenDevice);
        }

        [Fact]
        public void KeyboardRaisesOneEventPerTransition()
        {
            var down = new HashSet<int>();
            int presses = 0, releases = 0;
            int lastKey = -1;
            bool lastWasUp = false;

            KeyboardEventHandler handler = delegate (int key, bool up)
            {
                lastKey = key;
                if (up) releases++; else presses++;
                lastWasUp = up;
            };

            try
            {
                GameEvents.SetKeySampler(key => down.Contains(key));

                // Seed the state so keys already down do not count as a press.
                Poll();

                GameEvents.Keyboard += handler;

                Assert.False(GameEvents.IsKeyDown(Keys.F24));

                down.Add((int)Keys.F24);
                Poll();
                Assert.True(GameEvents.IsKeyJustPressed(Keys.F24));
                Assert.True(GameEvents.IsKeyDown(Keys.F24));
                Assert.Equal(1, presses);
                Assert.Equal((int)Keys.F24, lastKey);
                Assert.False(lastWasUp);

                Poll();
                Assert.False(GameEvents.IsKeyJustPressed(Keys.F24));
                Assert.Equal(1, presses);

                down.Remove((int)Keys.F24);
                Poll();
                Assert.True(GameEvents.IsKeyJustReleased(Keys.F24));
                Assert.Equal(1, releases);
                Assert.True(lastWasUp);

                GameEvents.Keyboard -= handler;

                down.Add((int)Keys.F24);
                Poll();
                down.Remove((int)Keys.F24);
                Poll();

                Assert.Equal(1, releases);
                Assert.False(GameEvents.IsKeyDown(Keys.F24));
            }
            finally
            {
                GameEvents.Keyboard -= handler;
                GameEvents.SetKeySampler(null);
            }
        }

        [Fact]
        public void VerifyAddressesAcceptsTheReferenceBuild()
        {
            string exe = TestSupport.FindGameExecutable();
            if (exe == null)
                return; // no game on this machine (CI)

            try
            {
                GameInfo.DetectFrom(exe);
                Assert.Null(GameEvents.VerifyAddresses());
            }
            finally
            {
                GameInfo.DetectFrom(null);
            }
        }

        [PluginInfo(Id = "AliasFromAttribute")]
        private class AliasPlugin
        {
            public static string Seen;

            public static void Handler()
            {
                Seen = Diagnostics.PluginContext;
            }
        }

        [Fact]
        public void SetPluginEnabledAcceptsTheDeclaredId()
        {
            Diagnostics.RegisterPlugin(typeof(AliasPlugin));
            GameEvents.RegisterPluginAliases(typeof(AliasPlugin));

            try
            {
                Assert.True(GameEvents.IsPluginEnabled(typeof(AliasPlugin)));

                GameEvents.SetPluginEnabled("AliasFromAttribute", false);
                Assert.False(GameEvents.IsPluginEnabled(typeof(AliasPlugin)));
                Assert.False(GameEvents.IsPluginEnabled("AliasPlugin"));
                Assert.False(GameEvents.IsPluginEnabled(typeof(AliasPlugin).FullName));

                GameEvents.SetPluginEnabled("AliasFromAttribute", true);
                Assert.True(GameEvents.IsPluginEnabled(typeof(AliasPlugin)));
            }
            finally
            {
                GameEvents.SetPluginEnabled("AliasFromAttribute", true);
                GameEvents.SetPluginEnabled("AliasPlugin", true);
                GameEvents.SetPluginEnabled(typeof(AliasPlugin).FullName, true);
            }
        }

        [Fact]
        public void EventSubscribersRunUnderTheirPluginContext()
        {
            Diagnostics.RegisterPlugin(typeof(AliasPlugin));

            GameEventHandler handler = AliasPlugin.Handler;
            try
            {
                AliasPlugin.Seen = null;
                GameEvents.RaiseEvent(handler);

                Assert.Equal("AliasFromAttribute", AliasPlugin.Seen);
                Assert.Null(Diagnostics.PluginContext);
            }
            finally
            {
                AliasPlugin.Seen = null;
            }
        }
    }
}
