using System;
using System.Collections.Generic;
using GTABridge.Gameplay;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// <see cref="ScriptGlobals"/> outside the game: the range of <c>$n</c> against the size of
    /// the <c>main.scm</c>, the safe zone above the original space and the registry of claimed
    /// slots. Real reads and writes need gta-vc.exe and are not touched here.
    /// </summary>
    public class ScriptGlobalsTests
    {
        [Theory]
        // original VC 1.0 EN main.scm: 34,336 bytes -> $2..$8583.
        [InlineData(2, 34336, true)]
        [InlineData(8583, 34336, true)]
        [InlineData(8584, 34336, false)]
        // test main.scm of 51,204 bytes -> $2..$12800.
        [InlineData(300, 51204, true)]
        [InlineData(12800, 51204, true)]
        [InlineData(12801, 51204, false)]
        // $0 and $1 are not used; a space smaller than 8 bytes has no slot at all.
        [InlineData(0, 51204, false)]
        [InlineData(1, 51204, false)]
        [InlineData(2, 4, false)]
        // The SCM argument is 16 bits wide: never above $16383, even if there is room left.
        [InlineData(16383, 260512, true)]
        [InlineData(16384, 260512, false)]
        public void IsValidSlotUsesTheVariableSpace(int slot, int variableSpace, bool expected)
        {
            Assert.Equal(expected, ScriptGlobals.IsValidSlot(slot, variableSpace));
        }

        [Theory]
        // $300-$303 are inside the original space (possible game variables): not "safe".
        [InlineData(300, 51204, false)]
        [InlineData(8583, 51204, false)]
        // $8584 is the first one above the original space: the arena recommended for mods.
        [InlineData(8584, 51204, true)]
        [InlineData(12800, 51204, true)]
        // No room left (original main.scm) or outside the space: there is no safe slot.
        [InlineData(8584, 34336, false)]
        [InlineData(12801, 51204, false)]
        public void IsSafeSlotIsAboveTheOriginalSpace(int slot, int variableSpace, bool expected)
        {
            Assert.Equal(expected, ScriptGlobals.IsSafeSlot(slot, variableSpace));
        }

        [Fact]
        public void OffGameAccessIsSafeAndReportsNoGame()
        {
            TestSupport.ResetGameplayRuntime();

            Assert.Equal(0, ScriptGlobals.VariableSpace);
            Assert.Equal(0, ScriptGlobals.LastSlot);
            Assert.False(ScriptGlobals.IsValidSlot(300));
            Assert.False(ScriptGlobals.IsSafeSlot(8584));
            Assert.False(ScriptGlobals.TryGetInt(300, out _));
            Assert.False(ScriptGlobals.TryGetFloat(300, out _));
            Assert.False(ScriptGlobals.TrySetInt(300, 1));
            Assert.False(ScriptGlobals.TrySetFloat(300, 1f));
        }

        [Fact]
        public void ClaimRejectsSlotsOutsideTheStaticRange()
        {
            const string owner = "Tests.Range";
            try
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => ScriptGlobals.Claim(owner, "cero", 0));
                Assert.Throws<ArgumentOutOfRangeException>(() => ScriptGlobals.Claim(owner, "uno", 1));
                Assert.Throws<ArgumentOutOfRangeException>(() => ScriptGlobals.Claim(owner, "alto", 16384));
            }
            finally
            {
                ScriptGlobals.ReleaseAll(owner);
            }
        }

        [Fact]
        public void ClaimKeepsTheSlotForTheOwner()
        {
            const string owner = "Tests.Claim";
            try
            {
                ScriptVariable stage = ScriptGlobals.Claim(owner, "stage", 400);

                Assert.Equal(400, stage.Slot);
                Assert.Equal(1600, stage.Offset);
                Assert.Equal("stage", stage.Name);
                Assert.Equal(owner, stage.Owner);
                Assert.Equal("$400 (stage, Tests.Claim)", stage.ToString());

                Assert.True(ScriptGlobals.IsClaimed(400));
                Assert.Equal(owner, ScriptGlobals.ClaimOwner(400));

                // The same owner can claim it again (for example, when the mod is reloaded).
                ScriptGlobals.Claim(owner, "stage", 400);
            }
            finally
            {
                ScriptGlobals.ReleaseAll(owner);
            }
        }

        [Fact]
        public void TwoOwnersCannotClaimTheSameSlot()
        {
            const string first = "Tests.First";
            const string second = "Tests.Second";
            try
            {
                ScriptGlobals.Claim(first, "stage", 401);

                GameplayException error = Assert.Throws<GameplayException>(
                    () => ScriptGlobals.Claim(second, "stage", 401));

                Assert.Contains("$401", error.Message);
                Assert.Contains(first, error.Message);
                Assert.Equal(first, ScriptGlobals.ClaimOwner(401));
            }
            finally
            {
                ScriptGlobals.ReleaseAll(first);
                ScriptGlobals.ReleaseAll(second);
            }
        }

        [Fact]
        public void ReleaseFreesTheSlotForAnotherOwner()
        {
            const string first = "Tests.ReleaseFirst";
            const string second = "Tests.ReleaseSecond";
            try
            {
                ScriptGlobals.Claim(first, "stage", 402);

                Assert.True(ScriptGlobals.Release(first, 402));
                Assert.False(ScriptGlobals.IsClaimed(402));

                // An owner cannot release another owner's slot.
                ScriptGlobals.Claim(first, "stage", 403);
                Assert.False(ScriptGlobals.Release(second, 403));
                Assert.True(ScriptGlobals.Release(first, 403));

                ScriptVariable reused = ScriptGlobals.Claim(second, "stage", 403);
                Assert.Equal(second, reused.Owner);
            }
            finally
            {
                ScriptGlobals.ReleaseAll(first);
                ScriptGlobals.ReleaseAll(second);
            }
        }

        [Fact]
        public void BindAddsNamedVariablesAndRejectsDuplicates()
        {
            const string owner = "Tests.Bind";
            try
            {
                ScriptBindings vars = ScriptGlobals.Bind(owner)
                    .Add("stage", 404)
                    .Add("flag_a", 405)
                    .Add("flag_b", 406);

                Assert.Equal(3, vars.Count);
                Assert.Equal(404, vars["stage"].Slot);
                Assert.Equal(owner, vars["stage"].Owner);
                Assert.True(ScriptGlobals.IsClaimed(405));

                Assert.Throws<KeyNotFoundException>(() => GC.KeepAlive(vars["nope"]));
                Assert.Throws<ArgumentException>(() => vars.Add("stage", 407));

                ScriptVariable found;
                Assert.True(vars.TryGet("flag_a", out found));
                Assert.Equal(405, found.Slot);

                vars.Release();
                Assert.False(ScriptGlobals.IsClaimed(404));
                Assert.False(ScriptGlobals.IsClaimed(405));
                Assert.False(ScriptGlobals.IsClaimed(406));
            }
            finally
            {
                ScriptGlobals.ReleaseAll(owner);
            }
        }

        [Fact]
        public void BindRejectsAnEmptyOwner()
        {
            Assert.Throws<ArgumentException>(() => ScriptGlobals.Bind(null));
            Assert.Throws<ArgumentException>(() => ScriptGlobals.Bind(""));
        }

        [Fact]
        public void VariableRangeChecksAreSafeOutsideTheGame()
        {
            TestSupport.ResetGameplayRuntime();

            const string owner = "Tests.Variable";
            try
            {
                ScriptVariable variable = ScriptGlobals.Claim(owner, "stage", 300);

                Assert.False(variable.IsValid);
                Assert.False(variable.IsSafe);
                Assert.Throws<GameplayException>(() => GC.KeepAlive(variable.Value));
            }
            finally
            {
                ScriptGlobals.ReleaseAll(owner);
            }
        }
    }
}
