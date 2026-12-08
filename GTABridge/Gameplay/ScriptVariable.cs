using System;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Handle to one specific global (<c>$n</c>) created by <see cref="ScriptGlobals.Claim"/> or
    /// by <see cref="ScriptBindings.Add"/>.
    ///
    /// <para>
    /// It stores the name, the owner and the slot, and reads/writes with the validations of
    /// <see cref="ScriptGlobals"/>: if the slot falls outside the space of the loaded
    /// <c>main.scm</c> or there is no save game, it throws <see cref="GameplayException"/>
    /// instead of corrupting the script.
    /// </para>
    ///
    /// <code>
    /// ScriptVariable stage = ScriptGlobals.Claim("MiMision", "stage", 300);
    /// stage.Value = 2;              // $300 as an integer
    /// float f = stage.FloatValue;   // the same slot, read as float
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

        /// <summary>Owner that claimed the slot (usually the plugin Id).</summary>
        public string Owner { get; private set; }

        /// <summary>Readable name of the variable, for logging and errors.</summary>
        public string Name { get; private set; }

        /// <summary>Index <c>$n</c> of the global.</summary>
        public int Slot { get; private set; }

        /// <summary>Offset in bytes inside <c>ScriptSpace</c> (<c>n * 4</c>).</summary>
        public int Offset
        {
            get { return Slot * 4; }
        }

        /// <summary>
        /// True when the slot fits in the variable space of the <c>main.scm</c> loaded right
        /// now. It does not say whether the game's script uses it.
        /// </summary>
        public bool IsValid
        {
            get { return ScriptGlobals.IsValidSlot(Slot); }
        }

        /// <summary>
        /// True when the slot is above the space of the original <c>main.scm</c> and fits in the
        /// current one: the area recommended for mod variables.
        /// </summary>
        public bool IsSafe
        {
            get { return ScriptGlobals.IsSafeSlot(Slot); }
        }

        /// <summary>Slot value as an integer. Reads or writes with range validation.</summary>
        public int Value
        {
            get { return ScriptGlobals.GetInt(Slot); }
            set { ScriptGlobals.SetInt(Slot, value); }
        }

        /// <summary>
        /// The same slot read or written as <c>float</c>. The game does not distinguish types: it
        /// is the same int32 interpreted as IEEE 754, just like <c>$var</c> and <c>$var@</c> in Sanny.
        /// </summary>
        public float FloatValue
        {
            get { return ScriptGlobals.GetFloat(Slot); }
            set { ScriptGlobals.SetFloat(Slot, value); }
        }

        /// <summary>Short identification for logs: <c>$300 (stage, MiMision)</c>.</summary>
        public override string ToString()
        {
            return "$" + Slot + " (" + Name + ", " + Owner + ")";
        }
    }
}
