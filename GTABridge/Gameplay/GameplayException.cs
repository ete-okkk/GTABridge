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
                operation + ": el modelo " + name + " no está cargado.\n" +
                "        Dentro de un Script: yield return Streaming.LoadModel(\"" + (model.Name ?? name) + "\");\n" +
                "        Fuera: Streaming.RequestModel(\"" + (model.Name ?? name) + "\");\n" +
                "        Streaming.Pump(); y comprueba Streaming.HasModelLoaded(\"" + (model.Name ?? name) + "\").");
        }

        /// <summary>Error for a handle whose native object no longer exists.</summary>
        internal static GameplayException Stale(string handle, string action)
        {
            return new GameplayException(
                action + ": el " + handle + " ya no existe (se borró, se recicló la pool o se cargó otra partida).\n" +
                "        Comprueba `handle.Exists` antes de usarlo y no guardes handles entre partidas.");
        }

        /// <summary>Error for a call made outside the game thread.</summary>
        internal static GameplayException OffGameThread(string operation)
        {
            return new GameplayException(
                operation + ": se llamó desde un hilo que no es el del juego.\n" +
                "        Los opcodes y las entidades tocan estado global: llama desde OnTick/OnDraw o\n" +
                "        desde un Script de GTABridge.Gameplay (que corre en el hilo del juego).");
        }

        /// <summary>Error for a value that the command cannot encode.</summary>
        internal static GameplayException BadModel(string model)
        {
            return new GameplayException(
                "El modelo '" + model + "' no existe en el .ide de Vice City.\n" +
                "        Revisa el nombre (minúsculas, como en el .ide) o usa el id numérico.");
        }
    }
}
