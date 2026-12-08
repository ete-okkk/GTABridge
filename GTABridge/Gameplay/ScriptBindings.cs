using System;
using System.Collections.Generic;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Set of named <see cref="ScriptVariable"/> handles, created by
    /// <see cref="ScriptGlobals.Bind"/>. It is the equivalent of CLEO Redux's <c>SCM.bind</c>:
    /// it gives a name to an <c>$n</c> so the number (and the <c>* 4</c>) is not repeated
    /// all over the mod.
    ///
    /// <code>
    /// private static readonly ScriptBindings Vars = ScriptGlobals.Bind("MiMision")
    ///     .Add("stage", 300)
    ///     .Add("flag_a", 301);
    ///
    /// Vars["stage"].Value = 2;
    /// int stage = Vars["stage"].Value;
    /// Vars["flag_a"].FloatValue = 1.5f;
    /// </code>
    ///
    /// <para>
    /// Each <see cref="Add"/> claims the slot in the process (see <see cref="ScriptGlobals.Claim"/>):
    /// if another plugin already owns it, it throws <see cref="GameplayException"/> when
    /// declared, not when used. The real range of the <c>main.scm</c> is validated on every
    /// read or write.
    /// </para>
    /// </summary>
    public sealed class ScriptBindings
    {
        private readonly Dictionary<string, ScriptVariable> _variables =
            new Dictionary<string, ScriptVariable>(StringComparer.Ordinal);

        internal ScriptBindings(string owner)
        {
            if (string.IsNullOrEmpty(owner))
                throw new ArgumentException("The owner cannot be empty (use the plugin Id).", nameof(owner));

            Owner = owner;
        }

        /// <summary>Owner of all the variables in the set.</summary>
        public string Owner { get; private set; }

        /// <summary>Number of declared variables.</summary>
        public int Count
        {
            get { return _variables.Count; }
        }

        /// <summary>All declared variables.</summary>
        public IEnumerable<ScriptVariable> Variables
        {
            get { return _variables.Values; }
        }

        /// <summary>
        /// Returns the variable with that name. It throws <see cref="KeyNotFoundException"/> when it
        /// is not declared (a typo in the name is a mod error, not a game error).
        /// </summary>
        public ScriptVariable this[string name]
        {
            get
            {
                ScriptVariable variable;
                if (!_variables.TryGetValue(name, out variable))
                {
                    throw new KeyNotFoundException(
                        "ScriptGlobals: '" + Owner + "' has no variable named '" + name + "'.");
                }

                return variable;
            }
        }

        /// <summary>Declares (and claims) a named variable. Returns the set itself for chaining. Throws if the name already exists or if another plugin owns the slot.</summary>
        public ScriptBindings Add(string name, int slot)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("The variable name cannot be empty.", nameof(name));
            if (_variables.ContainsKey(name))
            {
                throw new ArgumentException(
                    "ScriptGlobals: '" + name + "' is already declared for '" + Owner + "'.", nameof(name));
            }

            _variables.Add(name, ScriptGlobals.Claim(Owner, name, slot));
            return this;
        }

        /// <summary>Looks up a variable without throwing. It returns false if the name does not exist.</summary>
        public bool TryGet(string name, out ScriptVariable variable)
        {
            return _variables.TryGetValue(name, out variable);
        }

        /// <summary>Releases the slots of this set (those that still belong to <see cref="Owner"/>).</summary>
        public void Release()
        {
            foreach (ScriptVariable variable in _variables.Values)
                ScriptGlobals.Release(Owner, variable.Slot);
        }
    }
}
