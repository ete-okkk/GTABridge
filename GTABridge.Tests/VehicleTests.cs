using System;
using GTABridge.Gameplay;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The pure part of the vehicle state added by 10.3: an unbound wrapper never reaches game
    /// memory, the enums keep the values the engine and the Sanny catalog use, and the typed
    /// appearance mirrors <c>eVehicleAppearance</c>. The readers themselves are exercised in game.
    /// </summary>
    public class VehicleTests
    {
        [Fact]
        public void VehicleOriginKeepsTheEngineValues()
        {
            Assert.Equal(0, (int)VehicleOrigin.Unknown);
            Assert.Equal(1, (int)VehicleOrigin.Random);
            Assert.Equal(2, (int)VehicleOrigin.Mission);
            Assert.Equal(3, (int)VehicleOrigin.Parked);
            Assert.Equal(4, (int)VehicleOrigin.Permanent);
        }

        [Fact]
        public void VehicleAppearanceMirrorsTheNativeEnum()
        {
            Assert.Equal(0, (int)VehicleAppearance.None);
            Assert.Equal((int)eVehicleAppearance.VEHICLE_APPEARANCE_AUTOMOBILE,
                (int)VehicleAppearance.Automobile);
            Assert.Equal((int)eVehicleAppearance.VEHICLE_APPEARANCE_BIKE,
                (int)VehicleAppearance.Bike);
            Assert.Equal((int)eVehicleAppearance.VEHICLE_APPEARANCE_HELI,
                (int)VehicleAppearance.Heli);
            Assert.Equal((int)eVehicleAppearance.VEHICLE_APPEARANCE_BOAT,
                (int)VehicleAppearance.Boat);
            Assert.Equal((int)eVehicleAppearance.VEHICLE_APPEARANCE_PLANE,
                (int)VehicleAppearance.Plane);
        }

        [Fact]
        public void CarDoorKeepsTheEngineOrder()
        {
            Assert.Equal((int)eDoors.BONNET, (int)CarDoor.Hood);
            Assert.Equal((int)eDoors.BOOT, (int)CarDoor.Trunk);
            Assert.Equal((int)eDoors.DOOR_FRONT_LEFT, (int)CarDoor.LeftFrontDoor);
            Assert.Equal((int)eDoors.DOOR_FRONT_RIGHT, (int)CarDoor.RightFrontDoor);
            Assert.Equal((int)eDoors.DOOR_REAR_LEFT, (int)CarDoor.LeftRearDoor);
            Assert.Equal((int)eDoors.DOOR_REAR_RIGHT, (int)CarDoor.RightRearDoor);
        }

        [Fact]
        public void CarDoorStateKeepsTheEngineValues()
        {
            Assert.Equal(0, (int)CarDoorState.Swinging);
            Assert.Equal(1, (int)CarDoorState.Open);
            Assert.Equal(2, (int)CarDoorState.Closed);
        }

        [Fact]
        public void DefaultCarReportsNoStateAndNoOccupants()
        {
            Car car = default(Car);

            Assert.Equal(VehicleAppearance.None, car.Appearance);
            Assert.False(car.IsAutomobile);
            Assert.False(car.IsBike);
            Assert.False(car.IsHeli);
            Assert.False(car.IsPlane);
            Assert.False(car.IsBoat);
            Assert.False(car.IsLawEnforcement);
            Assert.False(car.IsWrecked);
            Assert.Equal(0, car.OccupantCount);
            Assert.False(car.IsOccupied);
            Assert.Empty(car.Occupants);
            Assert.False(car.IsDoorOpen(CarDoor.Hood));
        }

        [Fact]
        public void ForEachOccupantRejectsANullVisitor()
        {
            Assert.Throws<ArgumentNullException>(() => default(Car).ForEachOccupant(null));
        }

        [Fact]
        public void ForEachOccupantDoesNotVisitAnEmptyCar()
        {
            int visited = 0;
            Assert.Equal(0, default(Car).ForEachOccupant(delegate(Ped ped)
            {
                visited++;
                return true;
            }));
            Assert.Equal(0, visited);
        }

        [Fact]
        public void StaleCarThrowsOnTheWritersAndTheReadersThatNeedHandles()
        {
            Car car = default(Car);

            Assert.Throws<GameplayException>(() => car.Damage(10f));
            Assert.Throws<GameplayException>(() => car.Repair());
            Assert.Throws<GameplayException>(() => car.PlaceOnGround());
            Assert.Throws<GameplayException>(() => car.DoorState(CarDoor.Hood));
            Assert.Throws<GameplayException>(() => Burn(car));
            Assert.Throws<GameplayException>(() => Origin(car));
        }

        private static ScriptFire Burn(Car car)
        {
            return car.Burn();
        }

        private static VehicleOrigin Origin(Car car)
        {
            return car.CreatedBy;
        }
    }
}
