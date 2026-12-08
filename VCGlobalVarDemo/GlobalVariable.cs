using System;
using System.IO;
using GTABridge;
using GTABridge.Gameplay;

namespace VCGlobalVarDemo
{
    /// <summary>State of the custom variable after claiming or re-reading it.</summary>
    public enum GlobalVariableState
    {
        /// <summary>The main.scm header is not valid or the slot is outside the space.</summary>
        Invalid,

        /// <summary>The slot was zero and has been marked with the magic (first time in this save game).</summary>
        Created,

        /// <summary>The slot already had the magic: the value comes from a saved game.</summary>
        Loaded,

        /// <summary>The slot holds something else: it is a game variable or another mod's variable.</summary>
        Occupied,

        /// <summary>It had the magic and the game overwrote it (collision detected at runtime).</summary>
        Lost
    }

    /// <summary>
    /// "Custom" global variable inside the <c>main.scm</c> variable space, the same one
    /// the SCM uses for <c>$n</c>: <c>offset = n * 4</c>.
    ///
    /// <para>
    /// Access and range validation come from <see cref="ScriptGlobals"/> (the SDK helper);
    /// what is specific to this example is the <b>magic</b>: the value is stored as
    /// <c>Magic | value</c> (24 mark bits + low byte with the value 0..255). If the slot holds
    /// anything else, the mod treats it as occupied and does not write; if the game stomps on
    /// it later, <see cref="Poll"/> detects it.
    /// </para>
    ///
    /// <para>
    /// The slot is claimed in the SDK registry (<see cref="ScriptGlobals.Claim"/>). That registry
    /// prevents two GTABridge plugins from using the same slot at once; it cannot know which
    /// variables the game script uses, that is what the magic is for, plus choosing the slot well.
    /// </para>
    /// </summary>
    public sealed class ModGlobalVariable
    {
        /// <summary>"GVB\0" in the 24 high bits; the value goes in the low byte.</summary>
        public const int Magic = 0x47564200;

        private const int ValueMask = 0xFF;
        private const string Owner = "VCGlobalVarDemo";

        private readonly int _slot;
        private readonly int _variableSpace;
        private ScriptVariable _handle;

        private ModGlobalVariable(int slot, int variableSpace)
        {
            _slot = slot;
            _variableSpace = variableSpace;
        }

        /// <summary>Index of the global, in the same numbering as <c>$n</c> in Sanny.</summary>
        public int Slot
        {
            get { return _slot; }
        }

        /// <summary>Offset in bytes from <c>ScriptSpaceBase</c> (<c>n * 4</c>).</summary>
        public int Offset
        {
            get { return _slot * 4; }
        }

        /// <summary>Size of the variable space read when opening.</summary>
        public int VariableSpace
        {
            get { return _variableSpace; }
        }

        /// <summary>Last valid global for that space (<c>varSpace / 4 - 1</c>).</summary>
        public int LastSlot
        {
            get { return _variableSpace / 4 - 1; }
        }

        /// <summary>Current value (low byte of the slot).</summary>
        public int Value { get; private set; }

        /// <summary>Raw value of the slot, including the magic.</summary>
        public int Raw { get; private set; }

        /// <summary>Current state.</summary>
        public GlobalVariableState State { get; private set; }

        /// <summary>True if the slot is ours and can be written.</summary>
        public bool IsWritable
        {
            get
            {
                return _handle != null
                    && (State == GlobalVariableState.Created || State == GlobalVariableState.Loaded);
            }
        }

        /// <summary>
        /// True if the <c>main.scm</c> reserves more space than the original: there is room above
        /// the indexes the game can reference.
        /// </summary>
        public bool HasSlack
        {
            get { return _variableSpace > ScriptGlobals.OriginalVariableSpace; }
        }

        /// <summary>
        /// Opens (or creates) the variable. <paramref name="requestedSlot"/> 0 = automatic. It never
        /// throws: an invalid slot or a <c>main.scm</c> without a header leave the state at
        /// <see cref="GlobalVariableState.Invalid"/> and the mod does not touch memory.
        /// </summary>
        public static ModGlobalVariable Open(int requestedSlot)
        {
            int variableSpace = ScriptGlobals.VariableSpace;
            if (variableSpace == 0)
            {
                Diagnostics.Warn("main.scm: no valid header or no game; the global variable is not touched.");
                ModGlobalVariable invalid = new ModGlobalVariable(0, 0);
                invalid.State = GlobalVariableState.Invalid;
                return invalid;
            }

            int slot = requestedSlot > 0 ? requestedSlot : AutoSlot(variableSpace);
            ModGlobalVariable variable = new ModGlobalVariable(slot, variableSpace);
            variable.Claim();
            return variable;
        }

        /// <summary>
        /// Automatic slot: the first one above the original space if the <c>main.scm</c> has
        /// room; otherwise the last one (with the risk that it is a game variable).
        /// </summary>
        public static int AutoSlot(int variableSpace)
        {
            if (variableSpace > ScriptGlobals.OriginalVariableSpace)
                return ScriptGlobals.OriginalVariableSpace / 4; // 8584

            return variableSpace / 4 - 1;                        // 8583 in the original main.scm
        }

        private void Claim()
        {
            if (!ScriptGlobals.IsValidSlot(_slot, _variableSpace))
            {
                State = GlobalVariableState.Invalid;
                Diagnostics.Warn("slot $" + _slot + " outside the variable space (maximum $" +
                    LastSlot + " for varSpace=" + _variableSpace + ").");
                return;
            }

            // The SDK handle: registers the slot in the process and validates on every access.
            _handle = ScriptGlobals.Claim(Owner, "mission", _slot);
            Raw = _handle.Value;

            if (Raw == 0)
            {
                // New save game (or free slot): we mark it as ours.
                _handle.Value = Magic;
                Raw = Magic;
                Value = 0;
                State = GlobalVariableState.Created;
            }
            else if (IsOurs(Raw))
            {
                Value = Raw & ValueMask;
                State = GlobalVariableState.Loaded;
            }
            else
            {
                // It is not ours: we do not touch it and we do not leave it claimed.
                ScriptGlobals.Release(Owner, _slot);
                _handle = null;
                State = GlobalVariableState.Occupied;
            }
        }

        /// <summary>
        /// Re-reads the slot and updates <see cref="Value"/>. If the game writes over it,
        /// <see cref="State"/> changes to <see cref="GlobalVariableState.Lost"/> and the mod stops
        /// writing. Call it once per frame while the variable is alive.
        /// </summary>
        public void Poll()
        {
            if (State != GlobalVariableState.Created && State != GlobalVariableState.Loaded)
                return;

            int raw;
            if (!ScriptGlobals.TryGetInt(_slot, out raw))
            {
                State = GlobalVariableState.Lost;
                return;
            }

            Raw = raw;
            if (!IsOurs(raw))
            {
                State = GlobalVariableState.Lost;
                return;
            }

            Value = raw & ValueMask;
        }

        /// <summary>Writes the value (0..255) keeping the magic. Returns false if it is not ours.</summary>
        public bool TrySet(int value)
        {
            if (!IsWritable)
                return false;

            if (value < 0)
                value = 0;
            if (value > ValueMask)
                value = ValueMask;

            _handle.Value = Magic | value;
            Raw = Magic | value;
            Value = value;
            return true;
        }

        private static bool IsOurs(int raw)
        {
            return (raw & ~ValueMask) == Magic;
        }
    }

    /// <summary>
    /// Minimal configuration for the sample: <c>VCGlobalVarDemo.ini</c> next to the <c>.net.dll</c>.
    /// <c>slot=0</c> (or a missing file) leaves the automatic slot.
    /// </summary>
    public static class DemoConfig
    {
        /// <summary>Configuration file name.</summary>
        public const string FileName = "VCGlobalVarDemo.ini";

        private static string FilePath
        {
            get
            {
                string directory = Path.GetDirectoryName(typeof(DemoConfig).Assembly.Location);
                return Path.Combine(directory ?? ".", FileName);
            }
        }

        /// <summary>Reads <c>slot=n</c>. 0 = automatic.</summary>
        public static int ReadSlotOverride()
        {
            try
            {
                string path = FilePath;
                if (!File.Exists(path))
                    return 0;

                foreach (string line in File.ReadAllLines(path))
                {
                    string text = line.Trim();
                    if (text.Length == 0 || text[0] == ';' || text[0] == '#')
                        continue;

                    int equals = text.IndexOf('=');
                    if (equals <= 0)
                        continue;

                    if (!text.Substring(0, equals).Trim().Equals("slot", StringComparison.OrdinalIgnoreCase))
                        continue;

                    int slot;
                    if (int.TryParse(text.Substring(equals + 1).Trim(), out slot) && slot > 0)
                        return slot;
                }
            }
            catch (Exception ex)
            {
                Diagnostics.Warn("could not read " + FileName + " (" + ex.Message + "); using the automatic slot.");
            }

            return 0;
        }
    }
}
