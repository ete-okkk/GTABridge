using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Mission cutscenes (Sanny <c>Cutscene</c>). The generated half is the raw opcode mapping;
    /// this half adds the string overloads and the state the game already tracks.
    ///
    /// <para>
    /// A cutscene needs its <c>.cut</c> animations to be present in the installation (the
    /// original <c>anim/cuts.img</c>). <see cref="Load"/> only asks the game to load it; the
    /// script must call <see cref="Start"/> and wait for <see cref="HasFinished"/> before
    /// <see cref="Clear"/>.
    /// </para>
    ///
    /// <code>
    /// Cutscene.Load("tax_1");
    /// Cutscene.Start();
    /// while (!Cutscene.HasFinished())
    ///     yield return null;
    /// Cutscene.Clear();
    /// </code>
    /// </summary>
    public static partial class Cutscene
    {
        /// <summary>True while a cutscene is running (native <c>CCutsceneMgr::Running</c>).</summary>
        public static bool Running
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CCutsceneMgr.Running;
            }
        }

        /// <summary>Time into the current cutscene in milliseconds (native query).</summary>
        public static int TimeMilliseconds
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CCutsceneMgr.GetCutsceneTimeInMilliseconds();
            }
        }

        /// <summary>Asks the game to load a cutscene by its 7-character name.</summary>
        public static void Load(string name)
        {
            Load(new ScriptString(name));
        }

        /// <summary>Loads an uncompressed animation by name (7-character Sanny string).</summary>
        public static void LoadUncompressedAnim(string animation)
        {
            LoadUncompressedAnim(new ScriptString(animation));
        }

        /// <summary>Marks an animation as looping, by name (7-character Sanny string).</summary>
        public static void SetAnimToLoop(string animName)
        {
            SetAnimToLoop(new ScriptString(animName));
        }
    }
}
