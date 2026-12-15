using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// The player, as a task-oriented handle. <see cref="Local"/> is player 0, the one a
    /// single-player mission normally controls; <see cref="Ped"/> exposes the same person as
    /// a <see cref="GTABridge.Gameplay.Ped"/> so tasks and checks are shared.
    ///
    /// <code>
    /// Player.Local.SetWantedLevel(3);
    /// Player.Local.AddMoney(5000);
    /// Player.Local.GiveWeapon(eWeaponType.WEAPONTYPE_M4, 200);
    /// </code>
    ///
    /// <para>All methods check that a game is being played; in the menu they do nothing or
    /// return <c>false</c>.</para>
    /// </summary>
    public readonly partial struct Player : IEquatable<Player>
    {
        // Ownership of the custom input freeze, per player. Releasing the freeze must not clear
        // a bit a mission set with its own SET_PLAYER_CONTROL 0, so every freeze remembers
        // whether the pad was already disabled when it took the bit.
        private static readonly bool[] InputFrozenByMod = new bool[2];
        private static readonly bool[] PadHadInputBit = new bool[2];

        private readonly bool _bound;

        /// <summary>Player index (0 for the single-player protagonist).</summary>
        public readonly int Index;

        private Player(int index)
        {
            Index = index;
            _bound = true;
        }

        /// <summary>The player controlled by this game session.</summary>
        public static Player Local
        {
            get { return new Player(0); }
        }

        /// <summary>Wraps a player index (0-1).</summary>
        public static Player From(int index)
        {
            if (index < 0 || index > 1)
                return default(Player);
            return new Player(index);
        }

        /// <summary>True when there is a game in progress and the player exists.</summary>
        public bool Exists
        {
            get { return _bound && Game.IsPlaying; }
        }

        /// <summary>The player as a <see cref="Ped"/>.</summary>
        public Ped Ped
        {
            get
            {
                if (!Exists)
                    return default(Ped);

                CPlayerPed ped = Game.Player;
                return ped == null ? default(Ped) : Ped.From(ped);
            }
        }

        /// <summary>World position of the player.</summary>
        public CVector Position
        {
            get
            {
                CPlayerPed ped = Game.Player;
                return ped == null ? default(CVector) : ped.Placement.pos;
            }
            set
            {
                if (!Exists)
                    return;
                ScriptCall.Call(ScriptCommands.SET_PLAYER_COORDINATES, Index,
                    value.X, value.Y, value.Z);
            }
        }

        /// <summary>
        /// Information zone the player is standing in, the readable form of <c>Zone.At</c>.
        /// It is <c>default(ZoneInfo)</c> when there is no game in progress.
        /// </summary>
        public ZoneInfo Zone
        {
            get
            {
                if (!Exists)
                    return default(ZoneInfo);

                return GTABridge.Gameplay.Zone.At(Position);
            }
        }

        /// <summary>Heading in degrees (Sanny convention).</summary>
        public float Heading
        {
            get
            {
                if (!Exists)
                    return 0f;

                int[] locals = ScriptCall.Run(ScriptCommands.GET_PLAYER_HEADING, Index, new LocalVar(0));
                return ScriptCall.FloatAt(locals, 0);
            }
            set
            {
                if (!Exists)
                    return;
                ScriptCall.Call(ScriptCommands.SET_PLAYER_HEADING, Index, value);
            }
        }

        /// <summary>Player health.</summary>
        public float Health
        {
            get
            {
                CPlayerPed ped = Game.Player;
                return ped == null ? 0f : ped.Health;
            }
            set
            {
                if (!Exists)
                    return;
                ScriptCall.Call(ScriptCommands.SET_PLAYER_HEALTH, Index, (int)value);
            }
        }

        /// <summary>Player armour.</summary>
        public float Armour
        {
            get
            {
                CPlayerPed ped = Game.Player;
                return ped == null ? 0f : ped.Armour;
            }
            set
            {
                CPlayerPed ped = Game.Player;
                if (ped != null)
                    ped.Armour = value;
            }
        }

        /// <summary>
        /// Ceiling the game applies when it restores or rewards health
        /// (<c>CPlayerInfo::m_nMaxHealth</c>, 0x143). It is 100 in a normal game; it rises with
        /// <see cref="IncreaseMaxHealth"/> (<c>INCREASE_PLAYER_MAX_HEALTH</c>, 0x055E) and can
        /// also be written through <c>CPlayerInfo.MaxHealth</c>. Read-only here: use one of those
        /// two to raise it.
        /// </summary>
        public int MaxHealth
        {
            get
            {
                if (!Exists)
                    return 0;

                CPlayerInfo info = Game.PlayerInfo;
                return info == null ? 0 : info.MaxHealth;
            }
        }

        /// <summary>
        /// Ceiling the game applies to armour (<c>CPlayerInfo::m_nMaxArmour</c>, 0x144); 100 in a
        /// normal game. It rises with <see cref="IncreaseMaxArmor"/>
        /// (<c>INCREASE_PLAYER_MAX_ARMOUR</c>, 0x055F) and can also be written through
        /// <c>CPlayerInfo.MaxArmour</c>. Read-only here: use one of those two to raise it.
        /// </summary>
        public int MaxArmour
        {
            get
            {
                if (!Exists)
                    return 0;

                CPlayerInfo info = Game.PlayerInfo;
                return info == null ? 0 : info.MaxArmour;
            }
        }

        /// <summary>Cash of the player.</summary>
        public int Money
        {
            get
            {
                CPlayerInfo info = Game.PlayerInfo;
                return info == null ? 0 : info.Money;
            }
            set
            {
                CPlayerInfo info = Game.PlayerInfo;
                if (info != null)
                    info.Money = value;
            }
        }

        /// <summary>Current wanted level (0-6).</summary>
        public int WantedLevel
        {
            get
            {
                CPlayerPed ped = Game.Player;
                return ped == null ? 0 : ped.GetWantedLevel();
            }
            set
            {
                CPlayerPed ped = Game.Player;
                if (ped != null)
                    ped.SetWantedLevel(value);
            }
        }

        /// <summary>True while the game is actually in play (not the menu or a load).</summary>
        public bool IsPlaying
        {
            get { return Exists; }
        }

        /// <summary>True when the player is dead.</summary>
        public bool IsDead
        {
            get
            {
                if (!Exists)
                    return true;
                CPlayerInfo info = Game.PlayerInfo;
                return info != null && info.HasDied || Health <= 0f;
            }
        }

        /// <summary>Vehicle the player is in, or an invalid handle on foot.</summary>
        public Car CurrentCar
        {
            get
            {
                CPlayerPed ped = Game.Player;
                return ped == null || ped.Vehicle == null ? default(Car) : Car.From(ped.Vehicle);
            }
        }

        /// <summary>Alias of <see cref="CurrentCar"/>, the name the task list uses.</summary>
        public Car Vehicle
        {
            get { return Exists ? CurrentCar : default(Car); }
        }

        /// <summary>
        /// Weapon in hand. It reads the active slot of <c>CPed::m_aWeapons</c> (the same value
        /// <c>GET_CURRENT_PLAYER_WEAPON</c> returns), so it is <see cref="WeaponType.Unarmed"/>
        /// when the player carries nothing.
        /// </summary>
        public WeaponType CurrentWeapon
        {
            get
            {
                if (!Exists)
                    return WeaponType.Unarmed;

                CPlayerPed ped = Game.Player;
                if (ped == null)
                    return WeaponType.Unarmed;

                int slot = ped.ActiveWeaponSlot;
                if (slot < 0 || slot >= CPed.WeaponSlots)
                    return WeaponType.Unarmed;

                return (WeaponType)(int)ped.GetWeapon(slot).WeaponType;
            }
        }

        /// <summary>True when the player is inside a vehicle.</summary>
        public bool InCar
        {
            get { return CurrentCar.Exists; }
        }

        /// <summary>True when the player is on foot.</summary>
        public bool IsOnFoot
        {
            get { return Ped.IsOnFoot; }
        }

        /// <summary>
        /// True while the player is in a mission (<see cref="Mission.IsActive"/>, the native
        /// <c>CTheScripts::IsPlayerOnAMission</c>). It is the same state the engine's mission
        /// flag holds, not "has a mission script loaded".
        /// </summary>
        public bool IsOnMission
        {
            get { return Exists && Mission.IsActive; }
        }

        /// <summary>Current skin name, or an empty string when unavailable.</summary>
        public string SkinName
        {
            get
            {
                CPlayerInfo info = Game.PlayerInfo;
                return info == null ? string.Empty : info.SkinName;
            }
        }

        /// <summary>Changes the player skin by model name.</summary>
        public void SetSkin(string skinName)
        {
            CPlayerInfo info = Game.PlayerInfo;
            if (info != null && !string.IsNullOrEmpty(skinName))
                info.SetPlayerSkin(skinName);
        }

        /// <summary>Adds cash.</summary>
        public void AddMoney(int amount)
        {
            if (!Exists)
                return;
            Money += amount;
        }

        /// <summary>Sets the wanted level (clamped by the game).</summary>
        public void SetWantedLevel(int level)
        {
            WantedLevel = level;
        }

        /// <summary>Clears the wanted level.</summary>
        public void ClearWantedLevel()
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.CLEAR_WANTED_LEVEL, Index);
        }

        /// <summary>Changes the wanted level without the normal drop.</summary>
        public void AlterWantedLevel(int level, bool noDrop = false)
        {
            if (!Exists)
                return;
            ScriptCall.Call(noDrop ? ScriptCommands.ALTER_WANTED_LEVEL_NO_DROP
                : ScriptCommands.ALTER_WANTED_LEVEL, Index, level);
        }

        /// <summary>Maximum wanted level the game allows.</summary>
        public static void SetMaxWantedLevel(int level)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_MAX_WANTED_LEVEL, level);
        }

        /// <summary>Gives a weapon with ammo.</summary>
        public void GiveWeapon(eWeaponType weapon, int ammo = 1)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.GIVE_WEAPON_TO_PLAYER, Index, (int)weapon, ammo);
        }

        /// <summary>Gives a weapon using the typed Sanny <see cref="WeaponType"/> enum.</summary>
        public void GiveWeapon(WeaponType weapon, int ammo = 1)
        {
            GiveWeapon((eWeaponType)(int)weapon, ammo);
        }

        /// <summary>Sets ammo for a weapon the player owns, using the typed Sanny enum.</summary>
        public void SetAmmo(WeaponType weapon, int ammo)
        {
            SetAmmo((eWeaponType)(int)weapon, ammo);
        }

        /// <summary>Sets the held weapon using the typed Sanny enum.</summary>
        public void SetCurrentWeapon(WeaponType weapon)
        {
            SetCurrentWeapon((eWeaponType)(int)weapon);
        }

        /// <summary>Sets ammo for a weapon the player owns.</summary>
        public void SetAmmo(eWeaponType weapon, int ammo)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.SET_PLAYER_AMMO, Index, (int)weapon, ammo);
        }

        /// <summary>Sets the currently held weapon.</summary>
        public void SetCurrentWeapon(eWeaponType weapon)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.SET_CURRENT_PLAYER_WEAPON, Index, (int)weapon);
        }

        /// <summary>Removes every weapon.</summary>
        public void RemoveAllWeapons()
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.REMOVE_ALL_PLAYER_WEAPONS, Index);
        }

        /// <summary>
        /// Enables or disables the player control. In Vice City the opcode is
        /// <c>CPlayerInfo::MakePlayerSafe(!state)</c>: disabling it also makes the ped
        /// <b>invulnerable</b> (bullet, fire, explosion and collision proof and
        /// <c>m_bCanBeDamaged = false</c>), stops the law enforcers and clears fires and
        /// projectiles around it.
        ///
        /// <para>
        /// That coupling is not always wanted. Use <see cref="SetControl(bool,bool)"/> with
        /// <c>invulnerable: false</c> to take the control away and keep the player damageable, or
        /// <see cref="FreezeInput"/> / <see cref="SetProtected"/> to handle the two halves
        /// separately.
        /// </para>
        /// </summary>
        public void SetControl(bool state)
        {
            if (!Exists)
                return;

            ScriptCall.Call(ScriptCommands.SET_PLAYER_CONTROL, Index, state);

            // The opcode owns the pad bit now: forget the custom freeze so releasing it later
            // does not clear what the opcode set.
            InputFrozenByMod[Index] = false;
            PadHadInputBit[Index] = false;
        }

        /// <summary>
        /// Enables or disables the player control and chooses whether the player becomes
        /// invulnerable.
        ///
        /// <para>
        /// With <paramref name="invulnerable"/> true this is the classic <see cref="SetControl(bool)"/>
        /// (<c>SET_PLAYER_CONTROL</c> → <c>MakePlayerSafe</c>). With it false it undoes any
        /// protection <c>MakePlayerSafe</c> left (the five proofs and
        /// <c>bOnlyDamagedByPlayer</c>) and only takes the input away, so the ped is frozen but
        /// can still be shot, run over or killed:
        /// <c>SetControl(false, false)</c> freezes, <c>SetControl(true, false)</c> gives the
        /// control back. It is the same freeze <see cref="FreezeInput"/> does, with the safety
        /// that it never leaves the invulnerability behind.
        /// </para>
        /// </summary>
        /// <param name="state">True to give the control back, false to take it away.</param>
        /// <param name="invulnerable">True for <c>MakePlayerSafe</c>, false to leave the ped damageable.</param>
        public void SetControl(bool state, bool invulnerable)
        {
            if (!Exists)
                return;

            if (invulnerable)
            {
                SetControl(state);
                return;
            }

            // MakePlayerSafe(false) is the only way to undo every flag MakePlayerSafe(true)
            // touched (proofs, immunity, wanted). It also re-enables the input, so it runs
            // first and the freeze is applied after it.
            FreezeInput(false);
            ScriptCall.Call(ScriptCommands.SET_PLAYER_CONTROL, Index, true);

            if (!state)
                FreezeInput(true);
        }

        /// <summary>
        /// Freezes or releases the input of the player without touching the damage flags: no
        /// WASD, jump, shoot or camera input, but the ped can still be hurt. It switches the
        /// <c>PLAYERCONTROL_PLAYERINFO</c> bit of <c>CPad.DisablePlayerControls</c>, the same
        /// mask the game reads in every input getter (what <c>UiWindow.FreezePlayer</c> uses).
        /// Use <see cref="IsInputFrozen"/> to read it.
        ///
        /// <para>
        /// It only clears the bit when it was the one that set it: if a mission had disabled the
        /// controls with its own <c>SET_PLAYER_CONTROL 0</c>, releasing the freeze leaves them
        /// disabled. Freezing twice or releasing twice is safe.
        /// </para>
        /// </summary>
        public void FreezeInput(bool state)
        {
            if (!Exists)
                return;

            CPad pad = CPad.GetPad(Index);
            short bit = (short)ePlayerControl.PLAYERCONTROL_PLAYERINFO;

            if (state)
            {
                if (InputFrozenByMod[Index])
                    return;

                PadHadInputBit[Index] = (pad.DisablePlayerControls & bit) != 0;
                pad.SetDisablePlayerControls(ePlayerControl.PLAYERCONTROL_PLAYERINFO);
                InputFrozenByMod[Index] = true;
            }
            else
            {
                if (!InputFrozenByMod[Index])
                    return;

                InputFrozenByMod[Index] = false;

                if (!PadHadInputBit[Index])
                    pad.SetEnablePlayerControls(ePlayerControl.PLAYERCONTROL_PLAYERINFO);
            }
        }

        /// <summary>
        /// Makes the player invulnerable (or damageable again) without touching the input or the
        /// camera. It writes <c>CPlayerPed.CanBeDamaged</c> (reVC: <c>m_bCanBeDamaged</c>), the
        /// flag <c>CPed::InflictDamage</c> and <c>CPed::SetDie</c> check for the player, so no
        /// source hurts or kills it: bullets, fire, explosions, collisions, falls and drowning.
        ///
        /// <para>
        /// Turning it off also clears the five proofs and <c>bOnlyDamagedByPlayer</c>, so a ped
        /// protected earlier by <c>SET_PLAYER_CONTROL 0</c> (or <see cref="SetControl(bool)"/>)
        /// really goes back to normal. Unlike <c>MakePlayerSafe</c> it does not stop the law
        /// enforcers, clear fires or alter the wanted level. Use <see cref="IsProtected"/> to
        /// read it.
        /// </para>
        /// </summary>
        public void SetProtected(bool state)
        {
            if (!Exists)
                return;

            CPlayerPed player = Game.Player;
            if (player == null)
                return;

            player.CanBeDamaged = !state;

            if (state)
                return;

            // "Off" must undo what MakePlayerSafe(true) leaves behind, not only the damage gate.
            CPed raw = Ped.Raw;
            if (raw == null)
                return;

            raw.BulletProof = false;
            raw.FireProof = false;
            raw.ExplosionProof = false;
            raw.CollisionProof = false;
            raw.MeleeProof = false;
            raw.ImmuneToNonPlayerDamage = false;
        }

        /// <summary>
        /// True while the pad mask has the input of this player disabled, whether this API or the
        /// game (a mission, a cutscene) took it.
        /// </summary>
        public bool IsInputFrozen
        {
            get
            {
                if (!Exists)
                    return false;

                return (CPad.GetPad(Index).DisablePlayerControls &
                    (short)ePlayerControl.PLAYERCONTROL_PLAYERINFO) != 0;
            }
        }

        /// <summary>True while <see cref="CPlayerPed.CanBeDamaged"/> is false for the player.</summary>
        public bool IsProtected
        {
            get
            {
                if (!Exists)
                    return false;

                CPlayerPed player = Game.Player;
                return player != null && !player.CanBeDamaged;
            }
        }

        /// <summary>
        /// Makes the player invulnerable or damageable again, with the input untouched.
        ///
        /// <para>
        /// Vice City does not implement <c>SET_PLAYER_INVINCIBLE</c> (0x012D is marked
        /// unsupported; the game has no handler for it), so this is an alias of
        /// <see cref="SetProtected"/> and not a call to that opcode.
        /// </para>
        /// </summary>
        public void SetInvincible(bool state)
        {
            SetProtected(state);
        }

        /// <summary>Shows or hides the player.</summary>
        public void SetVisible(bool state)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.SET_PLAYER_VISIBLE, Index, state);
        }

        /// <summary>Player never gets tired while sprinting.</summary>
        public void SetNeverGetsTired(bool state)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.SET_PLAYER_NEVER_GETS_TIRED, Index, state);
        }

        /// <summary>Player reloads faster.</summary>
        public void SetFastReload(bool state)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.SET_PLAYER_FAST_RELOAD, Index, state);
        }

        /// <summary>Allows or forbids drive-by shooting.</summary>
        public void SetCanDoDriveBy(bool state)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.SET_PLAYER_CAN_DO_DRIVE_BY, Index, state);
        }

        /// <summary>Enables or disables auto-aim.</summary>
        public void SetAutoAim(bool state)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.SET_PLAYER_AUTO_AIM, Index, state);
        }

        /// <summary>Makes the player fire proof.</summary>
        public void SetFireProof(bool state)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.MAKE_PLAYER_FIRE_PROOF, Index, state);
        }

        /// <summary>Adds armour to the player.</summary>
        public void AddArmour(int amount)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.ADD_ARMOUR_TO_PLAYER, Index, amount);
        }

        /// <summary>Warps the player into a vehicle as driver.</summary>
        public void WarpIntoCar(Car car)
        {
            if (Exists && car.Exists)
                ScriptCall.Call(ScriptCommands.WARP_PLAYER_INTO_CAR, Index, car.Handle);
        }

        /// <summary>Warps the player out of a car to a coordinate.</summary>
        public void WarpFromCarTo(CVector position)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.WARP_PLAYER_FROM_CAR_TO_COORD, Index,
                    position.X, position.Y, position.Z);
        }

        /// <summary>Changes the player's position.</summary>
        public void SetPosition(CVector position)
        {
            Position = position;
        }

        /// <summary>Changes the player's heading (degrees).</summary>
        public void SetHeading(float headingDegrees)
        {
            Heading = headingDegrees;
        }

        public static implicit operator Ped(Player player) => player.Ped;

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("player", action);
        }

        public bool Equals(Player other) => _bound == other._bound && Index == other.Index;

        public override bool Equals(object obj) => obj is Player other && Equals(other);

        public override int GetHashCode() => Index;

        public static bool operator ==(Player a, Player b) => a.Equals(b);

        public static bool operator !=(Player a, Player b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "Player(" + Index + ")" : "Player(invalid)";
        }
    }
}
