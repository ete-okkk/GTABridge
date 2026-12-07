using System;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Handle a una global concreta (<c>$n</c>) creado por <see cref="ScriptGlobals.Claim"/> o
    /// por <see cref="ScriptBindings.Add"/>.
    ///
    /// <para>
    /// Guarda el nombre, el duenyo y el slot, y lee/escribe con las validaciones de
    /// <see cref="ScriptGlobals"/>: si el slot se sale del espacio del <c>main.scm</c> cargado
    /// o no hay partida, lanza <see cref="GameplayException"/> en vez de corromper el script.
    /// </para>
    ///
    /// <code>
    /// ScriptVariable stage = ScriptGlobals.Claim("MiMision", "stage", 300);
    /// stage.Value = 2;              // $300 como entero
    /// float f = stage.FloatValue;   // el mismo slot, leido como float
    /// </code>
    /// </summary>
    public sealed class ScriptVariable
    {
        internal ScriptVariable(string owner, string name, int slot)
        {
            Owner = owner;
            Name = name;
            Slot = slot;
        }

        /// <summary>Duenyo que reclamo el slot (normalmente el Id del plugin).</summary>
        public string Owner { get; private set; }

        /// <summary>Nombre legible de la variable, para el registro y los errores.</summary>
        public string Name { get; private set; }

        /// <summary>Indice <c>$n</c> de la global.</summary>
        public int Slot { get; private set; }

        /// <summary>Offset en bytes dentro de <c>ScriptSpace</c> (<c>n * 4</c>).</summary>
        public int Offset
        {
            get { return Slot * 4; }
        }

        /// <summary>
        /// True si el slot cabe en el espacio de variables del <c>main.scm</c> cargado ahora
        /// mismo. No dice si el script del juego lo usa.
        /// </summary>
        public bool IsValid
        {
            get { return ScriptGlobals.IsValidSlot(Slot); }
        }

        /// <summary>
        /// True si el slot esta por encima del espacio del <c>main.scm</c> original y cabe en el
        /// actual: la zona recomendada para variables de mods.
        /// </summary>
        public bool IsSafe
        {
            get { return ScriptGlobals.IsSafeSlot(Slot); }
        }

        /// <summary>Valor del slot como entero. Lee o escribe con validacion de rango.</summary>
        public int Value
        {
            get { return ScriptGlobals.GetInt(Slot); }
            set { ScriptGlobals.SetInt(Slot, value); }
        }

        /// <summary>
        /// El mismo slot leido o escrito como <c>float</c>. El juego no distingue tipos: es el
        /// mismo int32 interpretado como IEEE 754, igual que <c>$var</c> y <c>$var@</c> en Sanny.
        /// </summary>
        public float FloatValue
        {
            get { return ScriptGlobals.GetFloat(Slot); }
            set { ScriptGlobals.SetFloat(Slot, value); }
        }

        /// <summary>Identificacion corta para logs: <c>$300 (stage, MiMision)</c>.</summary>
        public override string ToString()
        {
            return "$" + Slot + " (" + Name + ", " + Owner + ")";
        }
    }
}
