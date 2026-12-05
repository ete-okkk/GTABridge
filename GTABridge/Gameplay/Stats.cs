using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Persistent game statistics (<see cref="CStats"/>). These are the counters the game shows
    /// in the stats menu and use for 100% progress; unlike mission variables, they survive a
    /// save.
    /// </summary>
    public static partial class Stats
    {
        public static int PeopleKilledByPlayer
        {
            get { return CStats.PeopleKilledByPlayer; }
            set { CStats.PeopleKilledByPlayer = value; }
        }

        public static int PeopleKilledByOthers
        {
            get { return CStats.PeopleKilledByOthers; }
            set { CStats.PeopleKilledByOthers = value; }
        }

        public static int CarsExploded
        {
            get { return CStats.CarsExploded; }
            set { CStats.CarsExploded = value; }
        }

        public static int BoatsExploded
        {
            get { return CStats.BoatsExploded; }
            set { CStats.BoatsExploded = value; }
        }

        public static int HelisDestroyed
        {
            get { return CStats.HelisDestroyed; }
            set { CStats.HelisDestroyed = value; }
        }

        public static int BulletsThatHit
        {
            get { return CStats.BulletsThatHit; }
            set { CStats.BulletsThatHit = value; }
        }

        public static int RoundsFired
        {
            get { return CStats.RoundsFiredByPlayer; }
            set { CStats.RoundsFiredByPlayer = value; }
        }

        public static int TyresPopped
        {
            get { return CStats.TyresPopped; }
            set { CStats.TyresPopped = value; }
        }

        public static int KgsOfExplosivesUsed
        {
            get { return CStats.KgsOfExplosivesUsed; }
            set { CStats.KgsOfExplosivesUsed = value; }
        }

        public static int TimesDied
        {
            get { return CStats.TimesDied; }
            set { CStats.TimesDied = value; }
        }

        public static int TimesArrested
        {
            get { return CStats.TimesArrested; }
            set { CStats.TimesArrested = value; }
        }

        public static int DaysPassed
        {
            get { return CStats.DaysPassed; }
            set { CStats.DaysPassed = value; }
        }

        public static int SafeHouseVisits
        {
            get { return CStats.SafeHouseVisits; }
            set { CStats.SafeHouseVisits = value; }
        }

        public static int Sprayings
        {
            get { return CStats.Sprayings; }
            set { CStats.Sprayings = value; }
        }

        public static int SeagullsKilled
        {
            get { return CStats.SeagullsKilled; }
            set { CStats.SeagullsKilled = value; }
        }

        public static int MissionsPassed
        {
            get { return CStats.MissionsPassed; }
            set { CStats.MissionsPassed = value; }
        }

        public static int MissionsGiven
        {
            get { return CStats.MissionsGiven; }
            set { CStats.MissionsGiven = value; }
        }

        public static int NumberOfUniqueJumpsFound
        {
            get { return CStats.NumberOfUniqueJumpsFound; }
            set { CStats.NumberOfUniqueJumpsFound = value; }
        }

        public static int WantedStarsAttained
        {
            get { return CStats.WantedStarsAttained; }
            set { CStats.WantedStarsAttained = value; }
        }

        public static int WantedStarsEvaded
        {
            get { return CStats.WantedStarsEvaded; }
            set { CStats.WantedStarsEvaded = value; }
        }

        /// <summary>Progress made towards 100% (0-100).</summary>
        public static float ProgressMade
        {
            get { return CStats.ProgressMade; }
            set { CStats.ProgressMade = value; }
        }

        /// <summary>Total progress configured for this save (0-100).</summary>
        public static float TotalProgress
        {
            get { return CStats.TotalProgressInGame; }
            set { CStats.TotalProgressInGame = value; }
        }

        /// <summary>Percentage of the game completed, as the game computes it.</summary>
        public static float Percentage
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CStats.GetPercentageProgress();
            }
        }

        /// <summary>Adds progress towards 100%.</summary>
        public static void AddProgress(int amount)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.PLAYER_MADE_PROGRESS, amount);
        }

        /// <summary>Sets the maximum progress used by the game.</summary>
        public static void SetProgressTotal(int maxProgress)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_PROGRESS_TOTAL, maxProgress);
        }

        /// <summary>Sets the total number of missions.</summary>
        public static void SetTotalMissions(int total)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_TOTAL_NUMBER_OF_MISSIONS, total);
        }

        /// <summary>Sets the total number of unique jumps.</summary>
        public static void SetUniqueJumpsTotal(int total)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_UNIQUE_JUMPS_TOTAL, total);
        }
    }
}
