using System;
using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Pure helpers behind <c>Population</c>: the ranges it accepts and the ped types the ambient
    /// spawner can really create. They do not touch game memory, so CI can check them without
    /// gta-vc.exe.
    /// </summary>
    public class PopulationTests
    {
        [Fact]
        public void DefaultsMatchTheEngine()
        {
            Assert.Equal(1f, Population.DefaultDensity);
            Assert.Equal(25, Population.DefaultMaxPeds);
            Assert.Equal(40, Population.DefaultMaxPedsInterior);
            Assert.Equal(140, Population.PedPoolSize);
            Assert.Equal(3f, Population.MaxDensity);
        }

        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(0.5f, 0.5f)]
        [InlineData(1f, 1f)]
        [InlineData(2.5f, 2.5f)]
        [InlineData(3f, 3f)]
        [InlineData(4f, 3f)]
        [InlineData(-1f, 0f)]
        public void DensityIsClampedToTheSupportedRange(float value, float expected)
        {
            Assert.Equal(expected, Population.ClampDensity(value));
        }

        [Fact]
        public void DensityRejectsNaN()
        {
            Assert.Equal(0f, Population.ClampDensity(float.NaN));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(25, 25)]
        [InlineData(140, 140)]
        [InlineData(141, 140)]
        [InlineData(1000, 140)]
        [InlineData(-1, 0)]
        public void MaxPedsIsClampedToThePool(int value, int expected)
        {
            Assert.Equal(expected, Population.ClampMaxPeds(value));
        }

        [Fact]
        public void OnlyTheTypesTheSpawnerKnowsAreForced()
        {
            Assert.True(Population.IsForceablePedType(PedType.CivMale));
            Assert.True(Population.IsForceablePedType(PedType.CivFemale));
            for (int type = (int)PedType.Gang1; type <= (int)PedType.Gang9; type++)
                Assert.True(Population.IsForceablePedType((PedType)type), "gang " + type);
            Assert.True(Population.IsForceablePedType(PedType.Criminal));
            Assert.True(Population.IsForceablePedType(PedType.Prostitute));

            // 0x53B600 hands the model to CCopPed, whose constructor expects a subtype 0..5.
            // Forcing Cop left the ped with model -1 and crashed CWorld::Add (0x4BB5C0).
            Assert.False(Population.IsForceablePedType(PedType.Cop));

            // The Emergency/Fireman constructor switches the ped to model 5/6, which the
            // population did not stream; CPed::SetModelIndex crashed on the null clump
            // (0x640D0B).
            Assert.False(Population.IsForceablePedType(PedType.Emergency));
            Assert.False(Population.IsForceablePedType(PedType.Fireman));

            Assert.False(Population.IsForceablePedType(PedType.Player1));
            Assert.False(Population.IsForceablePedType(PedType.Player2));
            Assert.False(Population.IsForceablePedType(PedType.Player3));
            Assert.False(Population.IsForceablePedType(PedType.Player4));
            Assert.False(Population.IsForceablePedType(PedType.Bum));
            Assert.False(Population.IsForceablePedType(PedType.Special));
            Assert.False(Population.IsForceablePedType(PedType.NUM_PEDTYPES));
        }

        [Fact]
        public void ForcedTypesMatchTheEngineValues()
        {
            Assert.Equal(4, (int)PedType.CivMale);
            Assert.Equal(5, (int)PedType.CivFemale);
            Assert.Equal(6, (int)PedType.Cop);
            Assert.Equal(7, (int)PedType.Gang1);
            Assert.Equal(15, (int)PedType.Gang9);
            Assert.Equal(16, (int)PedType.Emergency);
            Assert.Equal(17, (int)PedType.Fireman);
            Assert.Equal(18, (int)PedType.Criminal);
            Assert.Equal(20, (int)PedType.Prostitute);
        }

        [Fact]
        public void StatsSplitsOriginsAndTypes()
        {
            var stats = new PopulationStats(10, 6, 2, 0, 2, 3, 2, 1, 1, 1, 0, 1);

            Assert.Equal(10, stats.Total);
            Assert.Equal(6, stats.Ambient);
            Assert.Equal(2, stats.Mission);
            Assert.Equal(0, stats.Other);
            Assert.Equal(2, stats.Players);
            Assert.Equal(3, stats.CivMale);
            Assert.Equal(2, stats.CivFemale);
            Assert.Equal(1, stats.Cops);
            Assert.Equal(1, stats.Gangs);
            Assert.Equal(1, stats.Emergency);
            Assert.Equal(0, stats.Special);
            Assert.Equal(1, stats.OtherType);
            Assert.Contains("ambient=6", stats.ToString());
        }

        [Fact]
        public void GangsGetTheModelsDefaultIdeDeclaresForThem()
        {
            Assert.Equal(new[] { "CBa", "CBb" }, Population.TypeModelNames(PedType.Gang1));
            Assert.Equal(new[] { "HNa", "HNb" }, Population.TypeModelNames(PedType.Gang2));
            Assert.Equal(new[] { "SGa", "SGb" }, Population.TypeModelNames(PedType.Gang3));
            Assert.Equal(new[] { "CLa", "CLb" }, Population.TypeModelNames(PedType.Gang4));
            Assert.Equal(new[] { "GDa", "GDb" }, Population.TypeModelNames(PedType.Gang5));
            Assert.Equal(new[] { "BKa", "BKb" }, Population.TypeModelNames(PedType.Gang6));
            Assert.Equal(new[] { "PGa", "PGb" }, Population.TypeModelNames(PedType.Gang7));
        }

        [Fact]
        public void CriminalAndProstituteGetTheirModels()
        {
            // default.ide only declares CRIMINAL and PROSTITUTE for the models below.
            Assert.Equal(new[] { "BMYCR", "WMYCR", "WMYPI" },
                Population.TypeModelNames(PedType.Criminal));
            Assert.Equal(new[] { "HFYPR", "BFYPR", "WFYPR" },
                Population.TypeModelNames(PedType.Prostitute));
        }

        [Fact]
        public void TypesWithoutAModelKeepTheZoneSkin()
        {
            // default.ide declares no GANG8/GANG9 model, and the civilians are dozens of
            // models: the type changes but the skin stays whatever the zone picked.
            Assert.Null(Population.TypeModelNames(PedType.Gang8));
            Assert.Null(Population.TypeModelNames(PedType.Gang9));
            Assert.Null(Population.TypeModelNames(PedType.CivMale));
            Assert.Null(Population.TypeModelNames(PedType.CivFemale));
            Assert.Null(Population.TypeModelNames(PedType.Cop));
            Assert.Null(Population.TypeModelNames(PedType.Emergency));
            Assert.Null(Population.TypeModelNames(PedType.Fireman));
        }
    }
}
