using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Access to the <c>main.scm</c> global variables (<c>$n</c>) with range validation and
    /// registration of the slots claimed by each plugin.
    ///
    /// <para>
    /// An <c>$n</c> lives in <see cref="CTheScripts.ScriptSpaceBase"/> at offset <c>n * 4</c>
    /// (the first valid global is <c>$2</c>). The game saves the whole variable space
    /// in the save game, so any slot inside the range persists on save and load.
    /// </para>
    ///
    /// <para>
    /// The size is not fixed: the <c>main.scm</c> declares it in its header. This helper reads it on
    /// every access and rejects the slots that fall outside; writing outside the variable space
    /// overwrites the script bytecode. <see cref="IsSafeSlot(int)"/> also tells whether the slot
    /// is above the space of VC's original <c>main.scm</c>, which is the area
    /// recommended for a mod's variables.
    /// </para>
    ///
    /// <para>
    /// It is the equivalent of CLEO Redux's <c>SCM.readVar</c>/<c>writeVar</c>/<c>bind</c>:
    /// the ids are the same <c>$n</c> and the offset is <c>n * 4</c>. One difference: here
    /// <see cref="Claim"/> registers the slot in the process so that two GTABridge plugins do not
    /// use it at the same time, and <see cref="Bind"/> returns named handles.
    /// </para>
    /// </summary>
    public static class ScriptGlobals
    {
        /// <summary>First valid global: <c>$2</c> (offset 8). <c>$0</c> and <c>$1</c> are not used.</summary>
        public const int FirstSlot = 2;

        /// <summary>
        /// Last slot that fits in the SCM's 16-bit argument: <c>$16383</c> (offset 65532).
        /// The real limit can be lower, whichever the <c>main.scm</c> declares.
        /// </summary>
        public const int MaxSlot = 16383;

        /// <summary>
        /// Size of the variable space of VC 1.0 EN's original <c>main.scm</c>
        /// (<c>0x8620</c> = 34,336 bytes, up to <c>$8583</c>). Anything above it cannot be
        /// referenced by the original script.
        /// </summary>
        public const int OriginalVariableSpace = 34336;

        private static readonly object ClaimLock = new object();
        private static readonly Dictionary<int, string> ClaimedSlots = new Dictionary<int, string>();

        /// <summary>
        /// Size in bytes of the variable space of the loaded <c>main.scm</c>, read from its
        /// header (<c>ScriptSpace[3..6]</c>). Returns 0 when there is no save game or when the
        /// header is not valid. The save game restores those bytes, so after loading it reflects
        /// the <c>main.scm</c> it was saved with.
        /// </summary>
        public static int VariableSpace
        {
            get
            {
                // Outside the game memory is not touched: the address is only valid with gta-vc.exe
                // behind it (in a test or in the menu before loading it would be an uncatchable AV).
                if (!GameplayRuntime.IsAttached)
                    return 0;

                int size = Memory.ReadInt32(CTheScripts.ScriptSpaceBase + 3);
                return size >= 8 && size <= CTheScripts.ScriptSpaceLength ? size : 0;
            }
        }

        /// <summary>
        /// Last valid global for the loaded <c>main.scm</c>: <c>varSpace / 4 - 1</c>, capped
        /// at <see cref="MaxSlot"/>. Returns 0 when there is no save game. With the original
        /// <c>main.scm</c> it is <c>$8583</c>; with one of 51,204 bytes, <c>$12800</c>.
        /// </summary>
        public static int LastSlot
        {
            get
            {
                int size = VariableSpace;
                if (size == 0)
                    return 0;

                int last = size / 4 - 1;
                return last > MaxSlot ? MaxSlot : last;
            }
        }

        /// <summary>
        /// True when the slot fits entirely in the variable space of the loaded <c>main.scm</c>
        /// (<c>slot &gt;= FirstSlot</c> and <c>slot * 4 + 4 &lt;= varSpace</c>). It does not
        /// check whether the script uses it: that cannot be known from the binary.
        /// </summary>
        public static bool IsValidSlot(int slot)
        {
            return IsValidSlot(slot, VariableSpace);
        }

        /// <summary>
        /// Same as <see cref="IsValidSlot(int)"/> but with an explicit
        /// <paramref name="variableSpace"/>, to check a slot against a known size
        /// without touching memory.
        /// </summary>
        public static bool IsValidSlot(int slot, int variableSpace)
        {
            if (variableSpace < 8 || variableSpace > CTheScripts.ScriptSpaceLength)
                return false;
            if (slot < FirstSlot)
                return false;

            int last = variableSpace / 4 - 1;
            if (last > MaxSlot)
                last = MaxSlot;
            return slot <= last;
        }

        /// <summary>
        /// True when the slot is above the space of the original <c>main.scm</c>
        /// (<c>$8584</c> onwards) and fits in the current space. It is the area an
        /// original script cannot reference, so it is the recommended one for mods; it does not
        /// guarantee that a custom <c>main.scm</c> does not use it.
        /// </summary>
        public static bool IsSafeSlot(int slot)
        {
            return IsSafeSlot(slot, VariableSpace);
        }

        /// <summary>
        /// Same as <see cref="IsSafeSlot(int)"/> with an explicit
        /// <paramref name="variableSpace"/>, for tests or to check against a known size.
        /// </summary>
        public static bool IsSafeSlot(int slot, int variableSpace)
        {
            return slot >= FirstSlot
                && slot * 4 >= OriginalVariableSpace
                && IsValidSlot(slot, variableSpace);
        }

        /// <summary>
        /// Reads a global as an integer. It validates the slot against the space of the loaded
        /// <c>main.scm</c> and throws <see cref="GameplayException"/> when there is no save game or
        /// the slot is out of range; writing outside the variable space would corrupt the bytecode.
        /// </summary>
        public static int GetInt(int slot)
        {
            EnsureSlot(slot, "ScriptGlobals.GetInt");
            return CTheScripts.Globals(slot * 4);
        }

        /// <summary>Writes a global as an integer. Same validations as <see cref="GetInt"/>.</summary>
        public static void SetInt(int slot, int value)
        {
            EnsureSlot(slot, "ScriptGlobals.SetInt");
            CTheScripts.Globals(slot * 4, value);
        }

        /// <summary>Reads a global as <c>float</c>. Same validations as <see cref="GetInt"/>.</summary>
        public static float GetFloat(int slot)
        {
            EnsureSlot(slot, "ScriptGlobals.GetFloat");
            return CTheScripts.GlobalsFloat(slot * 4);
        }

        /// <summary>Writes a global as <c>float</c>. Same validations as <see cref="GetInt"/>.</summary>
        public static void SetFloat(int slot, float value)
        {
            EnsureSlot(slot, "ScriptGlobals.SetFloat");
            CTheScripts.GlobalsFloat(slot * 4, value);
        }

        /// <summary>
        /// Non-throwing version of <see cref="GetInt"/>: returns false when there is no save
        /// game or the slot does not fit. Useful to probe slots (for example, to pick a free one).
        /// </summary>
        public static bool TryGetInt(int slot, out int value)
        {
            value = 0;
            if (!GameplayRuntime.IsAttached)
                return false;

            GameplayRuntime.EnsureGameThread();
            if (!IsValidSlot(slot, VariableSpace))
                return false;

            value = CTheScripts.Globals(slot * 4);
            return true;
        }

        /// <summary>Non-throwing version of <see cref="SetInt"/>.</summary>
        public static bool TrySetInt(int slot, int value)
        {
            if (!GameplayRuntime.IsAttached)
                return false;

            GameplayRuntime.EnsureGameThread();
            if (!IsValidSlot(slot, VariableSpace))
                return false;

            CTheScripts.Globals(slot * 4, value);
            return true;
        }

        /// <summary>Non-throwing version of <see cref="GetFloat"/>.</summary>
        public static bool TryGetFloat(int slot, out float value)
        {
            value = 0f;
            if (!GameplayRuntime.IsAttached)
                return false;

            GameplayRuntime.EnsureGameThread();
            if (!IsValidSlot(slot, VariableSpace))
                return false;

            value = CTheScripts.GlobalsFloat(slot * 4);
            return true;
        }

        /// <summary>Non-throwing version of <see cref="SetFloat"/>.</summary>
        public static bool TrySetFloat(int slot, float value)
        {
            if (!GameplayRuntime.IsAttached)
                return false;

            GameplayRuntime.EnsureGameThread();
            if (!IsValidSlot(slot, VariableSpace))
                return false;

            CTheScripts.GlobalsFloat(slot * 4, value);
            return true;
        }

        /// <summary>
        /// Claims a slot for a plugin and returns a named <see cref="ScriptVariable"/>.
        /// It does not touch memory: it only checks the static range (<c>$2..$16383</c>) and
        /// registers the slot in the process. If another plugin already claimed it, it throws
        /// <see cref="GameplayException"/> with the owner's name.
        ///
        /// <para>
        /// The real range of the <c>main.scm</c> is validated on read or write (the size can
        /// change between save games). Claiming a slot does not make it yours against the game's
        /// script: the registry only covers GTABridge plugins. For a mod variable use
        /// <see cref="IsSafeSlot(int)"/> (the area above <c>$8583</c>) or declare the
        /// variable in the <c>main.scm</c>.
        /// </para>
        /// </summary>
        /// <param name="owner">Owner of the slot; use the plugin Id (for example "MiMision").</param>
        /// <param name="name">Readable name of the variable, for the registry and errors.</param>
        /// <param name="slot">Index <c>$n</c> of the global.</param>
        public static ScriptVariable Claim(string owner, string name, int slot)
        {
            if (string.IsNullOrEmpty(owner))
                throw new ArgumentException("The owner cannot be empty (use the plugin Id).", nameof(owner));
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("The variable name cannot be empty.", nameof(name));
            if (slot < FirstSlot || slot > MaxSlot)
            {
                throw new ArgumentOutOfRangeException(nameof(slot),
                    "The slot must be between $" + FirstSlot + " and $" + MaxSlot +
                    " (received $" + slot + "). The real main.scm limit is checked on read or write.");
            }

            lock (ClaimLock)
            {
                string existing;
                if (ClaimedSlots.TryGetValue(slot, out existing) &&
                    !string.Equals(existing, owner, StringComparison.Ordinal))
                {
                    throw new GameplayException(
                        "ScriptGlobals.Claim: slot $" + slot + " was already claimed by '" + existing + "'.\n" +
                        "        Use another slot or share the variable with the same owner on purpose.");
                }

                ClaimedSlots[slot] = owner;
            }

            return new ScriptVariable(owner, name, slot);
        }

        /// <summary>
        /// Creates a set of named variables, in the <c>SCM.bind</c> style of CLEO Redux.
        /// Each <see cref="ScriptBindings.Add"/> calls <see cref="Claim"/>.
        ///
        /// <code>
        /// private static readonly ScriptBindings Vars = ScriptGlobals.Bind("MiMision")
        ///     .Add("stage", 300)
        ///     .Add("flag_a", 301);
        ///
        /// Vars["stage"].Value = 2;
        /// int stage = Vars["stage"].Value;
        /// </code>
        /// </summary>
        public static ScriptBindings Bind(string owner)
        {
            return new ScriptBindings(owner);
        }

        /// <summary>True if any plugin has claimed the slot in this process.</summary>
        public static bool IsClaimed(int slot)
        {
            lock (ClaimLock)
                return ClaimedSlots.ContainsKey(slot);
        }

        /// <summary>Owner that claimed the slot, or <c>null</c> when it is free.</summary>
        public static string ClaimOwner(int slot)
        {
            lock (ClaimLock)
            {
                string owner;
                return ClaimedSlots.TryGetValue(slot, out owner) ? owner : null;
            }
        }

        /// <summary>Releases a slot claimed by <paramref name="owner"/>. Returns false if it was not theirs.</summary>
        public static bool Release(string owner, int slot)
        {
            if (string.IsNullOrEmpty(owner))
                return false;

            lock (ClaimLock)
            {
                string existing;
                if (!ClaimedSlots.TryGetValue(slot, out existing) ||
                    !string.Equals(existing, owner, StringComparison.Ordinal))
                {
                    return false;
                }

                ClaimedSlots.Remove(slot);
                return true;
            }
        }

        /// <summary>Releases all slots of an owner (useful in tests or when reconfiguring a mod).</summary>
        public static void ReleaseAll(string owner)
        {
            if (string.IsNullOrEmpty(owner))
                return;

            lock (ClaimLock)
            {
                List<int> slots = null;
                foreach (KeyValuePair<int, string> pair in ClaimedSlots)
                {
                    if (!string.Equals(pair.Value, owner, StringComparison.Ordinal))
                        continue;

                    if (slots == null)
                        slots = new List<int>();
                    slots.Add(pair.Key);
                }

                if (slots == null)
                    return;

                for (int i = 0; i < slots.Count; i++)
                    ClaimedSlots.Remove(slots[i]);
            }
        }

        private static void EnsureSlot(int slot, string operation)
        {
            GameplayRuntime.EnsureGameThread();

            int size = VariableSpace;
            if (size == 0)
            {
                throw new GameplayException(
                    operation + ": there is no main.scm loaded.\n" +
                    "        Call with an active game (Game.IsPlaying) and from the game thread\n" +
                    "        (OnTick/OnDraw or a GTABridge.Gameplay Script).");
            }

            if (IsValidSlot(slot, size))
                return;

            int last = size / 4 - 1;
            if (last > MaxSlot)
                last = MaxSlot;

            throw new GameplayException(
                operation + ": $" + slot + " is outside the main.scm variable space.\n" +
                "        Valid range: $" + FirstSlot + "..$" + last + " (varSpace=" + size + " bytes).\n" +
                "        For a mod use the area above $" + (OriginalVariableSpace / 4 - 1) +
                " or declare the variable in main.scm.");
        }
    }
}
