using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Pickup kinds accepted by <c>CREATE_PICKUP</c>. The numeric values are the ones used by
    /// Vice City scripts; <see cref="Weapon"/>, <see cref="Health"/> and <see cref="Armour"/> are
    /// the common ones.
    /// </summary>
    public enum PickupType
    {
        None = 0,
        InShop = 1,
        OnStreet = 2,
        Once = 3,
        OnceTimeout = 4,
        OnceTimeoutSlow = 5,
        Collectable1 = 6,
        InShopOutOfStock = 7,
        Money = 8,
        MineInactive = 9,
        MineArmed = 10,
        NauticalMineInactive = 11,
        NauticalMineArmed = 12,
        FloatingPackage = 13,
        FloatingPackageFloating = 14,
        /// <summary>Weapon/item pickup that respawns (~30 s), the usual weapon pickup type.</summary>
        OnStreetSlow = 15,
        /// <summary>Alias of <see cref="OnStreetSlow"/>; models decide weapon/health/armour.</summary>
        WeaponPickup = OnStreetSlow,
        AssetRevenue = 16,
        PropertyLocked = 17,
        PropertyForsale = 18,
        PropertyForSale = PropertyForsale
    }

    /// <summary>
    /// A pickup on the map. Create it with <see cref="Create(Model, PickupType, CVector)"/>,
    /// <see cref="CreateWeapon(Model, int, CVector)"/> or <see cref="CreateMoney(int, CVector)"/>.
    /// The model must already be loaded, like every other entity in this layer.
    /// </summary>
    public readonly partial struct Pickup : IEquatable<Pickup>
    {
        private readonly bool _bound;

        /// <summary>Pickup handle returned by the opcode.</summary>
        public readonly int Handle;

        private Pickup(int handle)
        {
            Handle = handle;
            _bound = true;
        }

        /// <summary>
        /// <c>true</c> while the handle was created by this API. Use
        /// <see cref="HasBeenCollected"/> for the game's own answer.
        /// </summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0; }
        }

        /// <summary>True after the player collected the pickup.</summary>
        public bool HasBeenCollected
        {
            get
            {
                return Exists && ScriptCall.Condition(ScriptCommands.HAS_PICKUP_BEEN_COLLECTED, Handle);
            }
        }

        /// <summary>Creates a pickup with an explicit model and type.</summary>
        public static Pickup Create(Model model, PickupType type, CVector position)
        {
            GameplayRuntime.EnsureGameThread();

            if (!model.IsValid)
                throw GameplayException.BadModel(model.ToString());
            if (!CStreaming.HasModelLoaded(model.Id))
                throw GameplayException.ModelNotLoaded("Pickup.Create", model);

            int[] locals = ScriptCall.Run(ScriptCommands.CREATE_PICKUP, model.Id, (int)type,
                position.X, position.Y, position.Z, new LocalVar(0));
            int handle = ScriptCall.IntAt(locals, 0);
            Pickup pickup = handle < 0 ? default(Pickup) : new Pickup(handle);
            MissionScope.Track(pickup);
            return pickup;
        }

        /// <summary>Creates a weapon pickup with ammo.</summary>
        public static Pickup CreateWeapon(Model model, int ammo, CVector position)
        {
            GameplayRuntime.EnsureGameThread();

            if (!model.IsValid)
                throw GameplayException.BadModel(model.ToString());
            if (!CStreaming.HasModelLoaded(model.Id))
                throw GameplayException.ModelNotLoaded("Pickup.CreateWeapon", model);

            int[] locals = ScriptCall.Run(ScriptCommands.CREATE_PICKUP_WITH_AMMO, model.Id,
                (int)PickupType.OnStreetSlow, ammo, position.X, position.Y, position.Z,
                new LocalVar(0));
            int handle = ScriptCall.IntAt(locals, 0);
            Pickup pickup = handle < 0 ? default(Pickup) : new Pickup(handle);
            MissionScope.Track(pickup);
            return pickup;
        }

        /// <summary>Creates a money pickup.</summary>
        public static Pickup CreateMoney(int amount, CVector position)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.CREATE_MONEY_PICKUP,
                position.X, position.Y, position.Z, amount, new LocalVar(0));
            int handle = ScriptCall.IntAt(locals, 0);
            Pickup pickup = handle < 0 ? default(Pickup) : new Pickup(handle);
            MissionScope.Track(pickup);
            return pickup;
        }

        /// <summary>Wraps a pickup handle obtained from an opcode.</summary>
        public static Pickup FromHandle(int handle)
        {
            return handle < 0 ? default(Pickup) : new Pickup(handle);
        }

        /// <summary>Adds a radar blip for this pickup.</summary>
        public Blip AddBlip(BlipColor color = BlipColor.Red, BlipDisplay display = BlipDisplay.Both)
        {
            return Blip.AddForPickup(this, color, display);
        }

        /// <summary>Removes the pickup.</summary>
        public void Remove()
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.REMOVE_PICKUP, Handle);
        }

        public bool Equals(Pickup other) => _bound == other._bound && Handle == other.Handle;

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("pickup", action);
        }

        public override bool Equals(object obj) => obj is Pickup other && Equals(other);

        public override int GetHashCode() => Handle;

        public static bool operator ==(Pickup a, Pickup b) => a.Equals(b);

        public static bool operator !=(Pickup a, Pickup b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "Pickup(" + Handle + ")" : "Pickup(invalid)";
        }
    }
}
