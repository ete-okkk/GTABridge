using System;
using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The pure part of 10.4/10.5: an unbound wrapper never reaches game memory, the argument
    /// guards fail before the first native read, and the snapshots start invalid. The readers
    /// themselves are exercised in game (`10.4-objects-world`).
    /// </summary>
    public class ObjectAndWorldTests
    {
        [Fact]
        public void DefaultMapObjectReportsNoState()
        {
            MapObject mapObject = default(MapObject);

            Assert.False(mapObject.Exists);
            Assert.False(mapObject.IsStatic);
            Assert.False(mapObject.HasCollision);
            Assert.False(mapObject.Model.IsValid);
        }

        [Fact]
        public void StaleMapObjectRejectsDamageAndBreak()
        {
            MapObject mapObject = default(MapObject);

            Assert.Throws<GameplayException>(() => mapObject.Damage(10f));
            Assert.Throws<GameplayException>(() => mapObject.Damage(0f));
            Assert.Throws<GameplayException>(() => mapObject.Break());
        }

        [Fact]
        public void DefaultPickupHasNoSlotAndIsNotActive()
        {
            Pickup pickup = default(Pickup);

            Assert.Equal(-1, pickup.Slot);
            Assert.False(pickup.Exists);
            Assert.False(pickup.IsActive);
            Assert.False(pickup.Model.IsValid);
            Assert.Equal(default(CVector), pickup.Position);
        }

        [Fact]
        public void PickupForEachRejectsANullVisitor()
        {
            Assert.Throws<ArgumentNullException>(() => Pickup.ForEach(null));
        }

        [Fact]
        public void PickupTryGetAtRejectsOutOfRangeSlots()
        {
            Pickup pickup;
            Assert.False(Pickup.TryGetAt(-1, out pickup));
            Assert.False(Pickup.TryGetAt(Pickup.MaxSlots, out pickup));
        }

        [Fact]
        public void DefaultCarGeneratorHasNoHandle()
        {
            CarGenerator generator = default(CarGenerator);

            Assert.False(generator.Exists);
            Assert.False(generator.IsEnabled);
            Assert.False(generator.Model.IsValid);
            Assert.Equal(default(CVector), generator.Position);
        }

        [Fact]
        public void CarGeneratorForEachRejectsANullVisitor()
        {
            Assert.Throws<ArgumentNullException>(() => CarGenerator.ForEach(null));
        }

        [Fact]
        public void CarGeneratorAtRejectsNegativeIndexes()
        {
            Assert.False(CarGenerator.At(-1).Exists);

            CarGenerator generator;
            Assert.False(CarGenerator.TryGet(-1, out generator));
        }

        [Fact]
        public void DefaultZoneInfoIsInvalidAndHasNoGroup()
        {
            ZoneInfo zone = default(ZoneInfo);

            Assert.False(zone.IsValid);
            Assert.Equal("ZoneInfo(invalid)", zone.ToString());
            Assert.Equal(0, zone.PedGroup);
            Assert.Equal(0, zone.CarDensity);
            Assert.Equal(0, zone.PedDensity);
        }

        [Fact]
        public void WeatherNoneIsTheEngineValueForNoForcedWeather()
        {
            Assert.Equal(-1, (int)Weather.None);
            Assert.Equal(0, (int)Weather.Sunny);
        }

        [Fact]
        public void VectorToStringIsStableForLogs()
        {
            Assert.Equal("(1.5, 2, -3)", new CVector(1.5f, 2f, -3f).ToString());
        }
    }
}
