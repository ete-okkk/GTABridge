using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Pure classification helpers behind <c>Ped.IsPlayer</c>, <c>Ped.IsGang</c>,
    /// <c>Ped.Origin</c> and <c>Ped.IsPlayerFriend</c>. They do not touch game memory, so CI
    /// can check the engine values without gta-vc.exe.
    /// </summary>
    public class PedClassificationTests
    {
        [Fact]
        public void PlayerTypesAreTheFourPlayerSlots()
        {
            for (int type = 0; type <= 3; type++)
                Assert.True(Ped.IsPlayerType(type), "PEDTYPE_PLAYER" + (type + 1));

            for (int type = 4; type < (int)PedType.NUM_PEDTYPES; type++)
                Assert.False(Ped.IsPlayerType(type), "type " + type);
        }

        [Fact]
        public void GangTypesAreGang1ToGang9()
        {
            Assert.False(Ped.IsGangType((int)PedType.Cop));
            for (int type = (int)PedType.Gang1; type <= (int)PedType.Gang9; type++)
                Assert.True(Ped.IsGangType(type), "type " + type);

            Assert.False(Ped.IsGangType((int)PedType.Emergency));
        }

        [Theory]
        [InlineData(1, PedOrigin.Random)]
        [InlineData(2, PedOrigin.Mission)]
        [InlineData(3, PedOrigin.Unknown)]
        [InlineData(0, PedOrigin.Unknown)]
        [InlineData(255, PedOrigin.Unknown)]
        public void OriginUsesTheEngineCharCreatedByValues(int createdBy, PedOrigin expected)
        {
            Assert.Equal(expected, Ped.OriginFrom(createdBy));
        }

        [Fact]
        public void OriginValuesMatchTheEngine()
        {
            Assert.Equal(1, (int)PedOrigin.Random);
            Assert.Equal(2, (int)PedOrigin.Mission);
            Assert.Equal(3, (int)PedOrigin.Unknown);
        }

        [Fact]
        public void PlayerFriendIsBit4OfFlagsK()
        {
            Assert.True(Ped.IsPlayerFriendFlag(0x10));
            Assert.True(Ped.IsPlayerFriendFlag(0xF0));
            Assert.False(Ped.IsPlayerFriendFlag(0xEF));
            Assert.False(Ped.IsPlayerFriendFlag(0x00));
        }
    }
}
