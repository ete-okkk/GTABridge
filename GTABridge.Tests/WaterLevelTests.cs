using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// CWaterLevel must validate the point before calling into the game: the VC 1.0 binary
    /// indexes its 128×128 water table without a bounds check, so a point outside the table
    /// would be an out-of-bounds read (and an AV) inside the game process.
    /// </summary>
    public class WaterLevelTests
    {
        [Fact]
        public void TableBoundsCoverThePlayableMap()
        {
            Assert.True(CWaterLevel.IsInWaterTable(CWorld.WorldMinX, CWorld.WorldMinY));
            Assert.True(CWaterLevel.IsInWaterTable(CWorld.WorldMaxX - 1f, CWorld.WorldMaxY - 1f));
        }

        [Fact]
        public void TableBoundsAreExclusiveAtTheUpperEdge()
        {
            Assert.False(CWaterLevel.IsInWaterTable(CWaterLevel.QueryMaxX, 0f));
            Assert.False(CWaterLevel.IsInWaterTable(0f, CWaterLevel.QueryMaxY));
            Assert.True(CWaterLevel.IsInWaterTable(CWaterLevel.QueryMinX, CWaterLevel.QueryMinY));
        }

        [Fact]
        public void OutOfBoundsQueriesFailWithoutCallingTheGame()
        {
            float level;

            Assert.False(CWaterLevel.GetWaterLevelNoWaves(99999f, 0f, out level));
            Assert.Equal(0f, level);

            Assert.False(CWaterLevel.GetWaterLevel(0f, -99999f, 6f, out level));
            Assert.Equal(0f, level);

            Assert.False(CWaterLevel.GetWaterLevel(99999f, 0f, 6f, out level, true));
            Assert.Equal(0f, level);

            Assert.False(CWaterLevel.IsWaterAt(-99999f, 0f));
        }
    }
}
