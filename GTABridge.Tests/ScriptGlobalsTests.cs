using System;
using System.Collections.Generic;
using GTABridge.Gameplay;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// <see cref="ScriptGlobals"/> fuera del juego: el rango de <c>$n</c> contra el tamano del
    /// <c>main.scm</c>, la zona segura por encima del espacio original y el registro de slots
    /// reclamados. Las lecturas y escrituras reales necesitan gta-vc.exe y no se tocan aqui.
    /// </summary>
    public class ScriptGlobalsTests
    {
        [Theory]
        // main.scm original de VC 1.0 EN: 34.336 bytes -> $2..$8583.
        [InlineData(2, 34336, true)]
        [InlineData(8583, 34336, true)]
        [InlineData(8584, 34336, false)]
        // main.scm de pruebas de 51.204 bytes -> $2..$12800.
        [InlineData(300, 51204, true)]
        [InlineData(12800, 51204, true)]
        [InlineData(12801, 51204, false)]
        // $0 y $1 no se usan; un espacio menor de 8 bytes no tiene ningun slot.
        [InlineData(0, 51204, false)]
        [InlineData(1, 51204, false)]
        [InlineData(2, 4, false)]
        // El argumento del SCM es de 16 bits: nunca por encima de $16383, aunque sobre espacio.
        [InlineData(16383, 260512, true)]
        [InlineData(16384, 260512, false)]
        public void IsValidSlotUsesTheVariableSpace(int slot, int variableSpace, bool expected)
        {
            Assert.Equal(expected, ScriptGlobals.IsValidSlot(slot, variableSpace));
        }

        [Theory]
        // $300-$303 estan dentro del espacio original (posibles variables del juego): no son "safe".
        [InlineData(300, 51204, false)]
        [InlineData(8583, 51204, false)]
        // $8584 es el primero por encima del espacio original: la arena recomendada para mods.
        [InlineData(8584, 51204, true)]
        [InlineData(12800, 51204, true)]
        // Sin hueco (main.scm original) o fuera del espacio, no hay slot seguro.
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

                // El mismo duenyo puede volver a reclamarlo (por ejemplo, al recargar el mod).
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

                // Un duenyo no puede liberar el slot de otro.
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
