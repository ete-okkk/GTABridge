using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Gang slots used by the VC SCM commands (0-8).</summary>
    public enum GangId
    {
        Cuban = 0,
        Haitian = 1,
        Street = 2,
        Diaz = 3,
        Security = 4,
        Biker = 5,
        Player = 6,
        Golfer = 7,
        Gang9 = 8
    }

    /// <summary>
    /// Gang configuration (Sanny's <c>Gang</c> class): which ped models, car and weapons each
    /// gang uses. These commands change the global gang table used by the traffic system, so
    /// they are aimed at total conversions and mission scripts, not at spawning one ped.
    ///
    /// <code>
    /// Gang.SetPedModels(GangId.Cuban, "cuban1", "cuban2");
    /// Gang.SetCarModel(GangId.Cuban, "cubanhermes");
    /// Gang.SetWeapons(GangId.Cuban, eWeaponType.WEAPONTYPE_PISTOL, eWeaponType.WEAPONTYPE_UZI);
    /// </code>
    ///
    /// <para>
    /// The models must be valid <c>.ide</c> entries. As with every entity in this layer,
    /// loading is explicit: the streaming system must have them when a member actually spawns.
    /// </para>
    /// </summary>
    public static partial class Gang
    {
        /// <summary>Sets the two pedestrian models a gang uses.</summary>
        public static void SetPedModels(GangId gang, Model model1, Model model2)
        {
            Check(gang);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_GANG_PED_MODELS, (int)gang, model1.Id, model2.Id);
        }

        /// <summary>Sets the car model a gang drives.</summary>
        public static void SetCarModel(GangId gang, Model model)
        {
            Check(gang);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_GANG_CAR_MODEL, (int)gang, model.Id);
        }

        /// <summary>Sets the two weapons a gang can use.</summary>
        public static void SetWeapons(GangId gang, eWeaponType primary, eWeaponType secondary)
        {
            Check(gang);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_GANG_WEAPONS, (int)gang, (int)primary,
                (int)secondary);
        }

        /// <summary>Sets gang weapons with the typed Sanny <see cref="WeaponType"/> enum.</summary>
        public static void SetWeapons(GangId gang, WeaponType primary, WeaponType secondary)
        {
            SetWeapons(gang, (eWeaponType)(int)primary, (eWeaponType)(int)secondary);
        }

        /// <summary>
        /// Makes the gang act as law enforcement towards the player
        /// (<c>SET_GANG_ATTACK_PLAYER_WITH_COPS</c>).
        /// </summary>
        public static void SetAttackPlayerWithCops(GangId gang, bool state)
        {
            Check(gang);
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_GANG_ATTACK_PLAYER_WITH_COPS, (int)gang, state);
        }

        /// <summary>Vehicle model id currently assigned to the gang.</summary>
        public static int GetCarModelId(GangId gang)
        {
            Check(gang);
            return CGangs.GetGang((int)gang).nVehicleModel;
        }

        /// <summary>Ped model ids currently assigned to the gang.</summary>
        public static void GetPedModelIds(GangId gang, out int first, out int second)
        {
            Check(gang);
            CGangs info = CGangs.GetGang((int)gang);
            first = info.nPedModel0;
            second = info.nPedModel1;
        }

        /// <summary>Weapon ids currently assigned to the gang.</summary>
        public static void GetWeaponIds(GangId gang, out int first, out int second)
        {
            Check(gang);
            CGangs info = CGangs.GetGang((int)gang);
            first = info.nWeapon0;
            second = info.nWeapon1;
        }

        private static void Check(GangId gang)
        {
            if ((int)gang < 0 || (int)gang >= CGangs.NumGangs)
                throw new GameplayException(
                    "Gang: id " + (int)gang + " fuera de rango (0-" + (CGangs.NumGangs - 1) +
                    ").\n        Usa GangId.Cuban, GangId.Haitian, ... GangId.Gang9.");
        }
    }
}
