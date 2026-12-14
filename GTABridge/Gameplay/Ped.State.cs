using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Damage proofs of a ped, as the five flags <c>CEntity</c> keeps for the engine
    /// (<c>SET_CHAR_PROOFS</c>). <see cref="Ped.Proofs"/> reads them and
    /// <see cref="Ped.SetProofs(PedProofs)"/> writes them.
    /// </summary>
    [System.Flags]
    public enum PedProofs
    {
        /// <summary>No proof: every damage source hurts the ped.</summary>
        None = 0,

        /// <summary>Bullets do not damage the ped.</summary>
        Bullet = 1 << 0,

        /// <summary>Fire does not damage the ped.</summary>
        Fire = 1 << 1,

        /// <summary>Explosions do not damage the ped.</summary>
        Explosion = 1 << 2,

        /// <summary>Collisions (cars, falls) do not damage the ped.</summary>
        Collision = 1 << 3,

        /// <summary>Melee attacks do not damage the ped.</summary>
        Melee = 1 << 4,

        /// <summary>The five proofs at once, like <see cref="Ped.SetInvincible(bool)"/>.</summary>
        All = Bullet | Fire | Explosion | Collision | Melee
    }

    /// <summary>
    /// Mask of the ped types and the special threat sources the engine uses in
    /// <c>CPed::m_fearFlags</c>. It is what <c>SET_CHAR_THREAT_SEARCH</c>
    /// (<see cref="Ped.SetThreatSearch(PedThreat)"/>) combines and what
    /// <c>SET_THREAT_FOR_PED_TYPE</c> stores per ped type
    /// (<see cref="GameRules.SetThreatForPedType(PedType, PedThreat)"/>).
    /// <para>
    /// Bits 0 to 19 are the ped types (<c>PED_FLAG_*</c>); bits 20 to 25 are the special
    /// sources the AI scans (<c>Gun</c>, <c>CopCar</c>, ...). The names come from the Vice City
    /// decompilation: Sanny passes the same bits as an <c>int</c>.
    /// </para>
    /// </summary>
    [System.Flags]
    public enum PedThreat
    {
        /// <summary>Empty mask: no threat is searched.</summary>
        None = 0,

        Player1 = 1 << 0,
        Player2 = 1 << 1,
        Player3 = 1 << 2,
        Player4 = 1 << 3,
        CivilianMale = 1 << 4,
        CivilianFemale = 1 << 5,
        Cop = 1 << 6,
        Gang1 = 1 << 7,
        Gang2 = 1 << 8,
        Gang3 = 1 << 9,
        Gang4 = 1 << 10,
        Gang5 = 1 << 11,
        Gang6 = 1 << 12,
        Gang7 = 1 << 13,
        Gang8 = 1 << 14,
        Gang9 = 1 << 15,
        Emergency = 1 << 16,
        Prostitute = 1 << 17,
        Criminal = 1 << 18,
        Special = 1 << 19,

        /// <summary>Peds holding a gun.</summary>
        Gun = 1 << 20,

        /// <summary>Cop cars.</summary>
        CopCar = 1 << 21,

        /// <summary>Fast cars.</summary>
        FastCar = 1 << 22,

        /// <summary>Explosions.</summary>
        Explosion = 1 << 23,

        /// <summary>Firemen.</summary>
        Fireman = 1 << 24,

        /// <summary>Dead peds.</summary>
        DeadPeds = 1 << 25,

        /// <summary>Every ped type (bits 0 to 19).</summary>
        AllPedTypes = 0x000FFFFF,

        /// <summary>The six special sources (bits 20 to 25).</summary>
        AllThreats = 0x03F00000,

        /// <summary>Every bit the engine uses.</summary>
        All = AllPedTypes | AllThreats
    }

    /// <summary>
    /// Readable state of a ped. These properties read the engine fields directly: Vice City
    /// has no <c>IS_CHAR_*</c> opcode for most of them, so the setter wrote a bit and there was
    /// no way to ask it back. No property here calls a script opcode or allocates.
    /// </summary>
    public readonly partial struct Ped
    {
        // CPhysical::m_nCollFlags (0x11B), bit 0 = bIsFrozen. Verified against the Vice City
        // decompilation: FREEZE_CHAR_POSITION writes pPed->bIsFrozen.
        private const int FrozenFlagOffset = 0x11B;
        private const int FrozenFlagBit = 0;

        // CPed::bfFlagsA (0x14C) to bfFlagsM (0x158). The bit order is the one in the
        // decompiled CPed (bIsStanding, bWasStanding, ...):
        //   A 0x14C standing, pointing gun, looking, aiming gun
        //   B 0x14D talking, in the air, landing, running
        //   C 0x14E responds to threats, firing weapon
        //   D 0x14F bleeding, stop and shoot, dying animation
        //   E 0x150 stay in same place, ducking
        //   F 0x151 cannot be dragged out of the car
        //   G 0x152 being jacked, fade out
        //   H 0x153 knocked up into the air
        //   I 0x154 fallen down
        //   J 0x155 money from script, photographed
        //   K 0x156 drowning, drowns in water, player friend, stay in car on jack
        //   L 0x157 can be shot in vehicle
        //   M 0x158 never ever target this ped
        private const int PedFlagsAOffset = 0x14C;
        private const int PedFlagsBOffset = 0x14D;
        private const int PedFlagsCOffset = 0x14E;
        private const int PedFlagsDOffset = 0x14F;
        private const int PedFlagsEOffset = 0x150;
        private const int PedFlagsFOffset = 0x151;
        private const int PedFlagsGOffset = 0x152;
        private const int PedFlagsHOffset = 0x153;
        private const int PedFlagsIOffset = 0x154;
        private const int PedFlagsJOffset = 0x155;
        private const int PedFlagsKOffset = 0x156;
        private const int PedFlagsLOffset = 0x157;
        private const int PedFlagsMOffset = 0x158;

        private const int AccuracyOffset = 0x506;

        private bool Flag(int offset, byte bit)
        {
            return Exists && Raw != null && Memory.ReadBit(Raw.BaseAddress + offset, bit);
        }

        /// <summary>
        /// True while <c>FREEZE_CHAR_POSITION</c> holds the ped in place. It reads
        /// <c>CPhysical::bIsFrozen</c> (0x11B bit 0), so it also reports a freeze applied by
        /// the engine or by another mod.
        /// </summary>
        public bool IsFrozen
        {
            get { return Flag(FrozenFlagOffset, FrozenFlagBit); }
        }

        /// <summary>True while the ped is rendered (<c>SET_CHAR_VISIBLE</c>, <c>CEntity::bIsVisible</c>).</summary>
        public bool IsVisible
        {
            get { return Exists && Raw != null && Raw.IsVisible; }
        }

        /// <summary>Damage proofs currently active (<c>SET_CHAR_PROOFS</c>).</summary>
        public PedProofs Proofs
        {
            get
            {
                if (!Exists || Raw == null)
                    return PedProofs.None;

                PedProofs proofs = PedProofs.None;
                if (Raw.BulletProof)
                    proofs |= PedProofs.Bullet;
                if (Raw.FireProof)
                    proofs |= PedProofs.Fire;
                if (Raw.ExplosionProof)
                    proofs |= PedProofs.Explosion;
                if (Raw.CollisionProof)
                    proofs |= PedProofs.Collision;
                if (Raw.MeleeProof)
                    proofs |= PedProofs.Melee;
                return proofs;
            }
        }

        /// <summary>Sets the five proofs at once.</summary>
        public void SetProofs(PedProofs proofs)
        {
            SetProofs((proofs & PedProofs.Bullet) != 0,
                (proofs & PedProofs.Fire) != 0,
                (proofs & PedProofs.Explosion) != 0,
                (proofs & PedProofs.Collision) != 0,
                (proofs & PedProofs.Melee) != 0);
        }

        /// <summary>True while the ped loses blood (<c>SET_CHAR_BLEEDING</c>).</summary>
        public bool IsBleeding
        {
            get { return Flag(PedFlagsDOffset, 2); }
        }

        /// <summary>True while the ped is in the air (jumping, falling or knocked up).</summary>
        public bool IsInAir
        {
            get { return Flag(PedFlagsBOffset, 3); }
        }

        /// <summary>True while the ped is landing after a jump or a fall.</summary>
        public bool IsLanding
        {
            get { return Flag(PedFlagsBOffset, 4); }
        }

        /// <summary>True while the ped is running (<c>SET_CHAR_RUNNING</c>).</summary>
        public bool IsRunning
        {
            get { return Flag(PedFlagsBOffset, 5); }
        }

        /// <summary>True while the ped is aiming a gun (the engine flag, not a task query).</summary>
        public bool IsAimingGun
        {
            get { return Flag(PedFlagsAOffset, 7); }
        }

        /// <summary>True while the ped is pointing a gun at a target.</summary>
        public bool IsPointingGunAt
        {
            get { return Flag(PedFlagsAOffset, 3); }
        }

        /// <summary>True while the ped is turning its head to look at something.</summary>
        public bool IsLooking
        {
            get { return Flag(PedFlagsAOffset, 4); }
        }

        /// <summary>True while the ped is playing a talking animation.</summary>
        public bool IsTalking
        {
            get { return Flag(PedFlagsBOffset, 2); }
        }

        /// <summary>True while the ped is firing its weapon.</summary>
        public bool IsFiringWeapon
        {
            get { return Flag(PedFlagsCOffset, 6); }
        }

        /// <summary>True while the ped pays attention to threats (<c>SET_CHAR_HEED_THREATS</c>).</summary>
        public bool HeedsThreats
        {
            get { return Flag(PedFlagsCOffset, 1); }
        }

        /// <summary>True while the ped stays in place but can turn (<c>SET_CHAR_STAY_IN_SAME_PLACE</c>).</summary>
        public bool StaysInSamePlace
        {
            get { return Flag(PedFlagsEOffset, 0); }
        }

        /// <summary>True while the ped cannot be dragged out of a car (<c>SET_CHAR_CANT_BE_DRAGGED_OUT</c>).</summary>
        public bool CantBeDraggedOut
        {
            get { return Flag(PedFlagsFOffset, 2); }
        }

        /// <summary>True while the ped is knocked up into the air by a car collision.</summary>
        public bool KnockedUpIntoAir
        {
            get { return Flag(PedFlagsHOffset, 0); }
        }

        /// <summary>True after the ped has fallen down.</summary>
        public bool HasFallenDown
        {
            get { return Flag(PedFlagsIOffset, 4); }
        }

        /// <summary>True when the last money of the ped came from <c>SET_CHAR_MONEY</c>.</summary>
        public bool HasMoneyFromScript
        {
            get { return Flag(PedFlagsJOffset, 6); }
        }

        /// <summary>True when the ped drowns in water (<c>SET_CHAR_DROWNS_IN_WATER</c>).</summary>
        public bool DrownsInWater
        {
            get { return Flag(PedFlagsKOffset, 1); }
        }

        /// <summary>True when the ped can be shot inside a vehicle (<c>SET_CHAR_CAN_BE_SHOT_IN_VEHICLE</c>).</summary>
        public bool CanBeShotInVehicle
        {
            get { return Flag(PedFlagsLOffset, 2); }
        }

        /// <summary>True when the ped stays in the car while it is jacked (<c>SET_CHAR_STAY_IN_CAR_WHEN_JACKED</c>).</summary>
        public bool StaysInCarWhenJacked
        {
            get { return Flag(PedFlagsKOffset, 7); }
        }

        /// <summary>True when other peds cannot target this one (<c>SET_CHAR_NEVER_TARGETTED</c>).</summary>
        public bool NeverTargeted
        {
            get { return Flag(PedFlagsMOffset, 0); }
        }

        /// <summary>
        /// True when only the player can damage the ped (<c>SET_CHAR_ONLY_DAMAGED_BY_PLAYER</c>,
        /// <c>CEntity::bOnlyDamagedByPlayer</c>).
        /// </summary>
        public bool IsOnlyDamagedByPlayer
        {
            get { return Exists && Raw != null && Raw.ImmuneToNonPlayerDamage; }
        }

        /// <summary>Money the ped drops when it dies (<c>SET_CHAR_MONEY</c>, unsigned 16-bit field).</summary>
        public int Money
        {
            get
            {
                if (!Exists || Raw == null)
                    return 0;

                return (ushort)Raw.wPedMoney;
            }
        }

        /// <summary>Weapon accuracy from 0 to 100 (<c>SET_CHAR_ACCURACY</c>).</summary>
        public int Accuracy
        {
            get
            {
                if (!Exists || Raw == null)
                    return 0;

                return Memory.ReadByte(Raw.BaseAddress + AccuracyOffset);
            }
        }

        /// <summary>Animation group of the ped (<c>CPed::m_nAnimGroupId</c>).</summary>
        public AnimGroup AnimGroup
        {
            get
            {
                if (!Exists || Raw == null)
                    return default(AnimGroup);

                return (AnimGroup)Raw.AnimGroupId;
            }
        }

        /// <summary>
        /// Personality set with <c>SET_CHAR_PERSONALITY</c>, or <c>null</c> when the pointer does
        /// not match any entry of <c>CPedStats::ms_apPedStats</c>. It compares the 40 entries, so
        /// use it in a command or a log, not every frame.
        /// </summary>
        public PedStat? Personality
        {
            get
            {
                if (!Exists || Raw == null)
                    return null;

                int stats = Raw.pPedStats;
                if (stats == 0)
                    return null;

                for (int i = 0; i < 40; i++)
                {
                    CPedStats entry = CPedStats.GetByIndex(i);
                    if (entry != null && entry.BaseAddress == stats)
                        return (PedStat)i;
                }

                return null;
            }
        }

        /// <summary>Threat mask of the ped (<c>CPed::m_fearFlags</c>, <c>SET_CHAR_THREAT_SEARCH</c>).</summary>
        public PedThreat ThreatSearch
        {
            get
            {
                if (!Exists || Raw == null)
                    return PedThreat.None;

                return (PedThreat)Raw.FearFlags;
            }
        }

        /// <summary>
        /// Adds threat sources to the search (<c>SET_CHAR_THREAT_SEARCH</c>). The engine
        /// <b>ORs</b> the mask, so call <see cref="ClearThreatSearch"/> first when you want to
        /// replace it instead of adding to it.
        /// </summary>
        public void SetThreatSearch(PedThreat threats)
        {
            SetThreatSearch((int)threats);
        }

        /// <summary>
        /// Reads a weapon slot with the 1-based <see cref="WeaponSlot"/> enum
        /// (<c>GET_CHAR_WEAPON_IN_SLOT</c> subtracts one internally).
        /// </summary>
        public WeaponInfo GetWeapon(WeaponSlot slot)
        {
            int index = (int)slot;
            if (index < 1 || index > 10)
            {
                throw new GameplayException(
                    "Ped.GetWeapon: the slot must be 1..10 (WeaponSlot.Slot1..Slot10).\n" +
                    "        The SCM opcode is 1-based; WeaponSlot already carries that number.");
            }

            return GetWeapon(index);
        }
    }
}
