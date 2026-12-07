using System;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Error raised by <c>GTABridge.Gameplay</c> when the mod asked for something the game cannot
    /// do safely (a model that is not loaded, a handle that is stale, an off-thread call...).
    ///
    /// <para>
    /// The message always says <b>what failed and how to fix it</b>. The point is that a new
    /// modder gets the remedy in the log instead of a native <c>0xC0000005</c>, which .NET
    /// Framework 4 cannot catch and which gives no clue about the cause.
    /// </para>
    /// </summary>
    public sealed class GameplayException : Exception
    {
        public GameplayException(string message) : base(message) { }

        public GameplayException(string message, Exception innerException)
            : base(message, innerException) { }

        /// <summary>
        /// Error for a model that is not loaded. It names the exact calls to add, in the order
        /// Sanny Builder uses them.
        /// </summary>
        internal static GameplayException ModelNotLoaded(string operation, Model model)
        {
            string name = model.ToString();
            return new GameplayException(
                operation + ": model " + name + " is not loaded.\n" +
                "        Inside a Script: yield return Streaming.LoadModel(\"" + (model.Name ?? name) + "\");\n" +
                "        Outside: Streaming.RequestModel(\"" + (model.Name ?? name) + "\");\n" +
                "        Streaming.Pump(); then check Streaming.HasModelLoaded(\"" + (model.Name ?? name) + "\").");
        }

        /// <summary>Error for a handle whose native object no longer exists.</summary>
        internal static GameplayException Stale(string handle, string action)
        {
            return new GameplayException(
                action + ": the " + handle + " no longer exists (it was deleted, the pool was recycled " +
                "or another save was loaded).\n" +
                "        Check `handle.Exists` before using it and do not keep handles across saves.");
        }

        /// <summary>Error for a call made outside the game thread.</summary>
        internal static GameplayException OffGameThread(string operation)
        {
            return new GameplayException(
                operation + ": called from a thread that is not the game thread.\n" +
                "        Opcodes and entities touch global state: call from OnTick/OnDraw or\n" +
                "        from a GTABridge.Gameplay Script (which runs on the game thread).");
        }

        /// <summary>Error for a value that the command cannot encode.</summary>
        internal static GameplayException BadModel(string model)
        {
            return new GameplayException(
                "Model '" + model + "' does not exist in the Vice City .ide.\n" +
                "        Check the name (lowercase, as in the .ide) or use the numeric id.");
        }
    }
}
