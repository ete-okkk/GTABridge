using System;
using GTABridge.Gameplay;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The pure part of the common entity model: an unbound wrapper never reaches game memory,
    /// and <c>World.Count&lt;T&gt;</c> rejects the types it does not know. The rest of the entity
    /// API is exercised in game (it reads the pools).
    /// </summary>
    public class EntityTests
    {
        [Fact]
        public void EntityKindValuesAreStable()
        {
            Assert.Equal(0, (int)EntityKind.None);
            Assert.Equal(1, (int)EntityKind.Ped);
            Assert.Equal(2, (int)EntityKind.Car);
            Assert.Equal(3, (int)EntityKind.Object);
        }

        [Fact]
        public void DefaultEntityIsNotValid()
        {
            Entity entity = default(Entity);

            Assert.False(entity.IsValid);
            Assert.False(entity.Exists);
            Assert.Equal(EntityKind.None, entity.Kind);
            Assert.Equal(0, entity.Handle);
        }

        [Fact]
        public void DefaultEntityNeverTouchesThePools()
        {
            Entity entity = default(Entity);

            Assert.Equal(0f, entity.Position.X);
            Assert.False(entity.Model.IsValid);
            Assert.Equal(0f, entity.Heading);
            Assert.False(entity.IsOnScreen);
            entity.Delete();
        }

        [Fact]
        public void FromDefaultWrappersProducesDefaultEntities()
        {
            Assert.False(Entity.FromPed(default(Ped)).IsValid);
            Assert.False(Entity.FromCar(default(Car)).IsValid);
            Assert.False(Entity.FromObject(default(MapObject)).IsValid);
        }

        [Fact]
        public void AsPedRejectsAnUnboundEntity()
        {
            Entity entity = default(Entity);

            Assert.Throws<GameplayException>(() => entity.AsPed());
            Assert.Throws<GameplayException>(() => entity.AsCar());
            Assert.Throws<GameplayException>(() => entity.AsObject());
        }

        [Fact]
        public void DefaultEntitiesAreEqual()
        {
            Assert.Equal(default(Entity), default(Entity));
            Assert.True(default(Entity) == default(Entity));
            Assert.False(default(Entity) != default(Entity));
        }

        [Fact]
        public void CountOfAnUnknownTypeExplainsTheFix()
        {
            Assert.Throws<GameplayException>(() => World.Count<Entity>());
            GameplayException error = Assert.Throws<GameplayException>(
                () => World.Count<Guid>());
            Assert.Contains("World.Count<T>", error.Message);
        }
    }
}
