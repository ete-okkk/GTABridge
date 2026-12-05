using System.Collections.Generic;
using GTABridge;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The address table embedded in the assembly (Base/offsets.json). It has to load
    /// outside the game too, because tools and the tests use it.
    /// </summary>
    public class AddrTests
    {
        [Fact]
        public void KnownSymbolsResolve()
        {
            // Outside the game the only shipped table is the fallback one.
            Assert.Equal("ViceCity10en", Addr.ActiveTable);

            Assert.Equal(0x821280, Addr.Get("CTheScripts::ScriptSpace"));
            Assert.Equal(0x44FBE0, Addr.Get("CRunningScript::ProcessOneCommand"));
            Assert.Equal(0x44FBE0, Addr.GetOrDefault("CRunningScript::ProcessOneCommand", -1));
            Assert.Equal(-1, Addr.GetOrDefault("NoSuch::Symbol", -1));
        }

        [Fact]
        public void TryGetReportsSuccessAndFailure()
        {
            int address;
            Assert.True(Addr.TryGet("CGame::Process", out address));
            Assert.Equal(0x4A4410, address);

            Assert.False(Addr.TryGet("NoSuch::Symbol", out address));
            Assert.False(Addr.TryGet(null, out address));
            Assert.False(Addr.TryGet("", out address));
        }

        [Fact]
        public void UnknownSymbolThrows()
        {
            Assert.Throws<KeyNotFoundException>(() => Addr.Get("NoSuch::Symbol"));
        }

        [Fact]
        public void EverySymbolRoundTripsInUserSpace()
        {
            int checkedSymbols = 0;

            foreach (KeyValuePair<string, int> pair in Addr.Current)
            {
                // Addresses are read with a signed int: kernel space means a bad harvest.
                Assert.True(pair.Value > 0 && pair.Value <= 0x7FFFFFFF,
                    pair.Key + " is not a user-space address (0x" + pair.Value.ToString("X") + ")");

                int roundTrip;
                Assert.True(Addr.TryGet(pair.Key, out roundTrip), "missing " + pair.Key);
                Assert.Equal(pair.Value, roundTrip);

                checkedSymbols++;
            }

            Assert.True(checkedSymbols >= 70, "only " + checkedSymbols + " symbols were loaded");
        }
    }
}
