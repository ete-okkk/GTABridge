using System;
using System.Collections.Generic;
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

    /// <summary>Visits a live pickup. Return <c>false</c> to stop the scan early.</summary>
    public delegate bool PickupVisitor(Pickup pickup);

    /// <summary>
    /// A pickup on the map. Create it with <see cref="Create(Model, PickupType, CVector)"/>,
    /// <see cref="CreateWeapon(Model, int, CVector)"/> or <see cref="CreateMoney(int, CVector)"/>.
    /// The model must already be loaded, like every other entity in this layer.
    /// </summary>
    public readonly partial struct Pickup : IEquatable<Pickup>
    {
        /// <summary>Slots of <c>CPickups::aPickUps</c> (336 in Vice City).</summary>
        public const int MaxSlots = CPickups.MaxPickUps;

        private readonly bool _bound;
        private readonly int _generation;

        /// <summary>Pickup handle returned by the opcode.</summary>
        public readonly int Handle;

        /// <summary>
        /// Slot in <c>CPickups::aPickUps</c>: the low 16 bits of the handle
        /// (<c>slot | (m_nIndex &lt;&lt; 16)</c>), or -1 for <c>default</c>.
        /// </summary>
        public int Slot
        {
            get { return _bound ? Handle & 0xFFFF : -1; }
        }

        private Pickup(int handle)
        {
            Handle = handle;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        /// <summary>
        /// <c>true</c> while the handle was created by this API in the current world. Use
        /// <see cref="HasBeenCollected"/> for the game's own answer.
        /// </summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0 && GameplayRuntime.IsCurrentWorld(_generation); }
        }

        /// <summary>True after the player collected the pickup.</summary>
        public bool HasBeenCollected
        {
            get
            {
                return Exists && ScriptCall.Condition(ScriptCommands.HAS_PICKUP_BEEN_COLLECTED, Handle);
            }
        }

        /// <summary>
        /// True while the slot still holds a pickup the game processes (its
        /// <c>m_eType</c> is not <c>PICKUP_NONE</c>). It is the game's own answer, unlike
        /// <see cref="Exists"/>, which only says the value wraps a handle.
        /// </summary>
        public bool IsActive
        {
            get
            {
                CPickup raw;
                return TryGetRaw(out raw) && raw.IsActive;
            }
        }

        /// <summary>Model on the ground for this pickup.</summary>
        public Model Model
        {
            get
            {
                CPickup raw;
                if (!TryGetRaw(out raw))
                    return default(Model);

                int id = raw.ModelId;
                return id >= 0 && CModelInfo.GetModelInfo(id) != null ? Model.FromId(id) : default(Model);
            }
        }

        /// <summary>World position of the pickup.</summary>
        public CVector Position
        {
            get
            {
                CPickup raw;
                return TryGetRaw(out raw) ? raw.Pos : default(CVector);
            }
        }

        /// <summary>
        /// Live pickups in <c>CPickups::aPickUps</c> (the table holds 336 slots). It scans the
        /// whole table, so use it for a one-off query and not every frame.
        /// </summary>
        public static int Count
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                int count = 0;
                for (int slot = 0; slot < CPickups.MaxPickUps; slot++)
                {
                    if (CPickups.GetPickUp(slot).IsActive)
                        count++;
                }

                return count;
            }
        }

        /// <summary>
        /// A snapshot of every live pickup. It allocates one array per call: use it for a one-off
        /// query, not every frame.
        /// </summary>
        public static Pickup[] All()
        {
            GameplayRuntime.EnsureGameThread();
            var result = new List<Pickup>();
            for (int slot = 0; slot < CPickups.MaxPickUps; slot++)
            {
                Pickup pickup;
                if (TryGetAt(slot, out pickup))
                    result.Add(pickup);
            }

            return result.ToArray();
        }

        /// <summary>
        /// Scans the table and calls <paramref name="visitor"/> for each live pickup until it
        /// returns <c>false</c>. It does not allocate per pickup; the visitor is the only
        /// delegate. Returns how many pickups were visited.
        /// </summary>
        public static int ForEach(PickupVisitor visitor)
        {
            if (visitor == null)
                throw new ArgumentNullException(nameof(visitor));

            GameplayRuntime.EnsureGameThread();
            int visited = 0;
            for (int slot = 0; slot < CPickups.MaxPickUps; slot++)
            {
                Pickup pickup;
                if (!TryGetAt(slot, out pickup))
                    continue;

                visited++;
                if (!visitor(pickup))
                    break;
            }

            return visited;
        }

        /// <summary>
        /// Wraps a live slot of the native table. The handle is rebuilt from the slot and its
        /// <c>m_nIndex</c> (<c>slot | (index &lt;&lt; 16)</c>), which is what
        /// <c>CPickups::GetActualPickupIndex</c> validates, so <see cref="Remove"/> and the
        /// opcode queries work on it. Returns <c>false</c> when the slot is out of range or
        /// empty.
        /// </summary>
        public static bool TryGetAt(int slot, out Pickup pickup)
        {
            GameplayRuntime.EnsureGameThread();
            pickup = default(Pickup);
            if (slot < 0 || slot >= CPickups.MaxPickUps)
                return false;

            CPickup raw = CPickups.GetPickUp(slot);
            if (!raw.IsActive)
                return false;

            pickup = FromHandle(slot | ((int)raw.UniqueId << 16));
            return true;
        }

        private bool TryGetRaw(out CPickup raw)
        {
            raw = null;
            int slot = Slot;
            if (!Exists || slot < 0 || slot >= CPickups.MaxPickUps)
                return false;

            raw = CPickups.GetPickUp(slot);
            return true;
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

        public bool Equals(Pickup other) =>
            _bound == other._bound && _generation == other._generation && Handle == other.Handle;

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
