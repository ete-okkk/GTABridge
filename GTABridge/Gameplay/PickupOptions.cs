using System;
using System.Collections;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>What a <see cref="CustomPickup"/> gives the player when it is collected.</summary>
    public enum PickupEffect
    {
        /// <summary>The pickup only runs its callback; it does not change the player.</summary>
        None = 0,
        /// <summary>Gives a weapon with <see cref="PickupKind.Amount"/> rounds.</summary>
        Weapon = 1,
        /// <summary>Adds <see cref="PickupKind.Amount"/> cash.</summary>
        Money = 2,
        /// <summary>Restores the player's health to <c>CPlayerInfo.MaxHealth</c>.</summary>
        Health = 3,
        /// <summary>Restores the player's armour to <c>CPlayerInfo.MaxArmour</c>.</summary>
        Armour = 4,
        /// <summary>Awards cash like the hidden packages and counts the collection.</summary>
        Collectable = 5,
    }

    /// <summary>
    /// The effect of a custom pickup. It is a small value type with static factories so the
    /// call site reads like the Sanny command:
    ///
    /// <code>
    /// Kind = PickupKind.Weapon(eWeaponType.WEAPONTYPE_M4, 200),
    /// Kind = PickupKind.Money(2500),
    /// Kind = PickupKind.Health,
    /// </code>
    /// </summary>
    public readonly struct PickupKind
    {
        /// <summary>Which effect the pickup applies.</summary>
        public readonly PickupEffect Effect;

        /// <summary>Weapon given by <see cref="PickupEffect.Weapon"/>.</summary>
        public readonly eWeaponType WeaponType;

        /// <summary>Ammo, cash or collectable reward, depending on <see cref="Effect"/>.</summary>
        public readonly int Amount;

        private PickupKind(PickupEffect effect, eWeaponType weaponType, int amount)
        {
            Effect = effect;
            WeaponType = weaponType;
            Amount = amount;
        }

        /// <summary>No effect; only <see cref="PickupOptions.OnCollected"/> runs.</summary>
        public static PickupKind None
        {
            get { return new PickupKind(PickupEffect.None, eWeaponType.WEAPONTYPE_UNARMED, 0); }
        }

        /// <summary>Restores health to the player's maximum.</summary>
        public static PickupKind Health
        {
            get { return new PickupKind(PickupEffect.Health, eWeaponType.WEAPONTYPE_UNARMED, 0); }
        }

        /// <summary>Restores armour to the player's maximum.</summary>
        public static PickupKind Armour
        {
            get { return new PickupKind(PickupEffect.Armour, eWeaponType.WEAPONTYPE_ARMOUR, 0); }
        }

        /// <summary>A hidden-package style collectable; it awards <paramref name="reward"/> cash.</summary>
        public static PickupKind Collectable(int reward = 100)
        {
            return new PickupKind(PickupEffect.Collectable, eWeaponType.WEAPONTYPE_UNARMED, reward);
        }

        /// <summary>A cash pickup.</summary>
        public static PickupKind Money(int amount)
        {
            return new PickupKind(PickupEffect.Money, eWeaponType.WEAPONTYPE_UNARMED, amount);
        }

        /// <summary>A weapon pickup with an explicit amount of ammo.</summary>
        public static PickupKind Weapon(eWeaponType weapon, int ammo)
        {
            return new PickupKind(PickupEffect.Weapon, weapon, ammo);
        }

        /// <summary>Readable form used by logs and <see cref="CustomPickup.ToString"/>.</summary>
        public override string ToString()
        {
            switch (Effect)
            {
                case PickupEffect.Weapon:
                    return "Weapon(" + WeaponType + ", " + Amount + ")";
                case PickupEffect.Money:
                    return "Money(" + Amount + ")";
                case PickupEffect.Collectable:
                    return "Collectable(" + Amount + ")";
                default:
                    return Effect.ToString();
            }
        }
    }

    /// <summary>
    /// Everything <see cref="CustomPickup.Create"/> needs. The object is mutable and every
    /// property is optional except a position (or a model for a weapon) when the pickup is
    /// actually spawned.
    ///
    /// <code>
    /// CustomPickup health = CustomPickup.SpawnAt(position, new PickupOptions
    /// {
    ///     Kind = PickupKind.Health,
    ///     Radius = 2.5f,
    ///     AuraColor = new CRGBA(255, 40, 40),
    ///     Respawn = TimeSpan.FromSeconds(30),
    ///     OnCollected = p => Text.Print("+health", 2000),
    /// });
    /// </code>
    ///
    /// <para>
    /// The model is loaded by the mod, like every other entity: request it with
    /// <see cref="Streaming.LoadModel(Model)"/> before creating the pickup. When
    /// <see cref="Model"/> is left unset, the layer uses the standard <c>health</c>,
    /// <c>bodyarmour</c>, <c>Money</c> or <c>package1</c> model for the kind.
    /// </para>
    /// </summary>
    public sealed class PickupOptions
    {
        /// <summary>Visual model. Leave unset to use the default for <see cref="Kind"/>.</summary>
        public Model Model { get; set; }

        /// <summary>World position. <see cref="CustomPickup.SpawnAt"/> overwrites it.</summary>
        public CVector Position { get; set; }

        /// <summary>
        /// Native pickup type passed to <c>CPickups::GenerateNewOne</c>. It decides how the
        /// object is built (weapon model, shop message, bonus flag); the custom manager owns
        /// collection, so it does not decide when the pickup is taken.
        /// </summary>
        public PickupType Type { get; set; } = PickupType.Once;

        /// <summary>Effect applied when the player enters <see cref="Radius"/>.</summary>
        public PickupKind Kind { get; set; } = PickupKind.None;

        /// <summary>Collection radius in world units. Must be greater than zero.</summary>
        public float Radius { get; set; } = 2f;

        /// <summary>Colour of the managed aura. Unset uses the colour of the kind.</summary>
        public CRGBA? AuraColor { get; set; }

        /// <summary>Radius of the aura corona in world units.</summary>
        public float AuraSize { get; set; } = 0.75f;

        /// <summary>
        /// How long the pickup takes to come back after it is collected, or <c>null</c> to
        /// remove it for good. The manager owns the timer; there is no per-pickup thread.
        /// </summary>
        public TimeSpan? Respawn { get; set; }

        /// <summary>Optional radar blip colour. The manager adds and removes it.</summary>
        public BlipColor? Blip { get; set; }

        /// <summary>
        /// Optional GXT key stored in the native pickup (the game's own pickup label). The
        /// managed aura does not draw it; it is kept for native consumers.
        /// </summary>
        public string TextKey { get; set; }

        /// <summary>
        /// Recreate the pickup after a new game or a loaded save. The default is
        /// <c>false</c>: a mission pickup is transient and disappears with the world, even if
        /// the player had not collected it yet.
        /// </summary>
        public bool Persistent { get; set; }

        /// <summary>
        /// Extra condition checked on the game thread every tick while the player is inside
        /// <see cref="Radius"/>. Returning <c>false</c> leaves the pickup in the world, so it
        /// can be taken later; a throwing handler is logged and treated as <c>false</c>.
        ///
        /// <para>
        /// When it is left unset the native rule is used: a <see cref="PickupEffect.Health"/>
        /// pickup is only taken below <c>CPlayerInfo.MaxHealth</c>, an
        /// <see cref="PickupEffect.Armour"/> pickup below <c>CPlayerInfo.MaxArmour</c>, and every
        /// other kind is always taken. Set it to force a different rule (return <c>true</c> to
        /// ignore the default).
        /// </para>
        /// </summary>
        public Func<CustomPickup, bool> CanCollect { get; set; }

        /// <summary>Runs on the game thread when the pickup is collected.</summary>
        public Action<CustomPickup> OnCollected { get; set; }

        /// <summary>
        /// Coroutine version of <see cref="OnCollected"/>: it is driven by the same
        /// <see cref="Wait"/> rules as a <see cref="Script"/>, so it can wait and use the rest
        /// of the catalog.
        /// </summary>
        public Func<CustomPickup, IEnumerator> OnCollectedRoutine { get; set; }

        /// <summary>Copy of this object, used by <see cref="CustomPickup.SpawnAt"/>.</summary>
        public PickupOptions Clone()
        {
            return new PickupOptions
            {
                Model = Model,
                Position = Position,
                Type = Type,
                Kind = Kind,
                Radius = Radius,
                AuraColor = AuraColor,
                AuraSize = AuraSize,
                Respawn = Respawn,
                Blip = Blip,
                TextKey = TextKey,
                Persistent = Persistent,
                CanCollect = CanCollect,
                OnCollected = OnCollected,
                OnCollectedRoutine = OnCollectedRoutine,
            };
        }

        /// <summary>
        /// Pure validation (no game memory). It runs before the native pickup is created so a
        /// typo fails with a readable message instead of a native access violation.
        /// </summary>
        internal void Validate()
        {
            if (float.IsNaN(Radius) || float.IsInfinity(Radius) || Radius <= 0f || Radius > 100f)
                throw new GameplayException(
                    "CustomPickup: Radius must be greater than 0 and at most 100 world units " +
                    "(got " + Radius + ").");

            if (float.IsNaN(AuraSize) || float.IsInfinity(AuraSize) || AuraSize <= 0f || AuraSize > 10f)
                throw new GameplayException(
                    "CustomPickup: AuraSize must be greater than 0 and at most 10 (got " +
                    AuraSize + ").");

            if (Respawn.HasValue)
            {
                if (Respawn.Value <= TimeSpan.Zero || Respawn.Value > TimeSpan.FromDays(1))
                    throw new GameplayException(
                        "CustomPickup: Respawn must be greater than zero and at most one day, or " +
                        "null for a pickup that never comes back.");
            }

            if (float.IsNaN(Position.X) || float.IsNaN(Position.Y) || float.IsNaN(Position.Z) ||
                float.IsInfinity(Position.X) || float.IsInfinity(Position.Y) ||
                float.IsInfinity(Position.Z))
                throw new GameplayException(
                    "CustomPickup: the position must be a finite vector (check the coordinates).");

            switch (Kind.Effect)
            {
                case PickupEffect.Weapon:
                    if (Kind.Amount <= 0)
                        throw new GameplayException(
                            "CustomPickup: PickupKind.Weapon needs a positive ammo count (got " +
                            Kind.Amount + ").");
                    break;

                case PickupEffect.Money:
                    if (Kind.Amount <= 0)
                        throw new GameplayException(
                            "CustomPickup: PickupKind.Money needs a positive amount (got " +
                            Kind.Amount + ").");
                    break;

                case PickupEffect.Collectable:
                    if (Kind.Amount < 0)
                        throw new GameplayException(
                            "CustomPickup: the collectable reward cannot be negative.");
                    break;
            }

            if (!string.IsNullOrEmpty(TextKey) && TextKey.Length > 7)
                throw new GameplayException(
                    "CustomPickup: TextKey is copied into an 8-byte native field; use at most " +
                    "7 characters (got " + TextKey.Length + ").");
        }
    }
}
