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
        /// projectiles around it. It is not the same as taking the input away: for that use
        /// <c>CPad.GetPad(0).SetDisablePlayerControls</c>, which leaves the player damageable.
        /// </summary>
        public void SetControl(bool state)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.SET_PLAYER_CONTROL, Index, state);
        }

        /// <summary>Makes the player invulnerable.</summary>
        public void SetInvincible(bool state)
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.SET_PLAYER_INVINCIBLE, Index, state);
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
