using System;
using System.IO;
using GTABridge;
using GTABridge.Gameplay;

namespace VCGlobalVarDemo
{
    /// <summary>Estado de la variable propia tras reclamarla o releerla.</summary>
    public enum GlobalVariableState
    {
        /// <summary>La cabecera del main.scm no es valida o el slot esta fuera del espacio.</summary>
        Invalid,

        /// <summary>El slot estaba a cero y se ha marcado con el magic (primera vez en esta partida).</summary>
        Created,

        /// <summary>El slot ya tenia el magic: el valor viene de una partida guardada.</summary>
        Loaded,

        /// <summary>El slot contiene otra cosa: es una variable del juego o de otro mod.</summary>
        Occupied,

        /// <summary>Tenia el magic y el juego lo ha sobrescrito (colision detectada en caliente).</summary>
        Lost
    }

    /// <summary>
    /// Variable global "propia" dentro del espacio de variables del <c>main.scm</c>, la misma
    /// que usa el SCM para <c>$n</c>: <c>offset = n * 4</c>.
    ///
    /// <para>
    /// El acceso y las validaciones de rango las pone <see cref="ScriptGlobals"/> (el helper del
    /// SDK); lo propio de este ejemplo es el <b>magic</b>: el valor se guarda como
    /// <c>Magic | valor</c> (24 bits de marca + byte bajo con el valor 0..255). Si el slot tiene
    /// cualquier otra cosa, el mod lo trata como ocupado y no escribe; si lo pisa el juego
    /// despues, <see cref="Poll"/> lo detecta.
    /// </para>
    ///
    /// <para>
    /// El slot se reclama en el registro del SDK (<see cref="ScriptGlobals.Claim"/>). Ese registro
    /// evita que dos plugins de GTABridge usen el mismo slot a la vez; no puede saber que
    /// variables usa el script del juego, para eso esta el magic y elegir bien el slot.
    /// </para>
    /// </summary>
    public sealed class ModGlobalVariable
    {
        /// <summary>"GVB\0" en los 24 bits altos; el valor va en el byte bajo.</summary>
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

        /// <summary>Indice de la global, en la misma numeracion que <c>$n</c> en Sanny.</summary>
        public int Slot
        {
            get { return _slot; }
        }

        /// <summary>Offset en bytes desde <c>ScriptSpaceBase</c> (<c>n * 4</c>).</summary>
        public int Offset
        {
            get { return _slot * 4; }
        }

        /// <summary>Tamano del espacio de variables leido al abrir.</summary>
        public int VariableSpace
        {
            get { return _variableSpace; }
        }

        /// <summary>Ultima global valida para ese espacio (<c>varSpace / 4 - 1</c>).</summary>
        public int LastSlot
        {
            get { return _variableSpace / 4 - 1; }
        }

        /// <summary>Valor actual (byte bajo del slot).</summary>
        public int Value { get; private set; }

        /// <summary>Valor crudo del slot, con el magic incluido.</summary>
        public int Raw { get; private set; }

        /// <summary>Estado actual.</summary>
        public GlobalVariableState State { get; private set; }

        /// <summary>True si el slot es nuestro y se puede escribir.</summary>
        public bool IsWritable
        {
            get
            {
                return _handle != null
                    && (State == GlobalVariableState.Created || State == GlobalVariableState.Loaded);
            }
        }

        /// <summary>
        /// True si el <c>main.scm</c> reserva mas espacio que el original: hay hueco por encima
        /// de los indices que el juego puede referenciar.
        /// </summary>
        public bool HasSlack
        {
            get { return _variableSpace > ScriptGlobals.OriginalVariableSpace; }
        }

        /// <summary>
        /// Abre (o crea) la variable. <paramref name="requestedSlot"/> 0 = automatico. Nunca
        /// lanza: un slot invalido o un <c>main.scm</c> sin cabecera dejan el estado en
        /// <see cref="GlobalVariableState.Invalid"/> y el mod no toca memoria.
        /// </summary>
        public static ModGlobalVariable Open(int requestedSlot)
        {
            int variableSpace = ScriptGlobals.VariableSpace;
            if (variableSpace == 0)
            {
                Diagnostics.Warn("main.scm: sin cabecera valida o sin partida; no se toca la variable global.");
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
        /// Slot automatico: el primero por encima del espacio original si el <c>main.scm</c> tiene
        /// hueco; si no, el ultimo (con el riesgo de que sea una variable del juego).
        /// </summary>
        public static int AutoSlot(int variableSpace)
        {
            if (variableSpace > ScriptGlobals.OriginalVariableSpace)
                return ScriptGlobals.OriginalVariableSpace / 4; // 8584

            return variableSpace / 4 - 1;                        // 8583 en el main.scm original
        }

        private void Claim()
        {
            if (!ScriptGlobals.IsValidSlot(_slot, _variableSpace))
            {
                State = GlobalVariableState.Invalid;
                Diagnostics.Warn("slot $" + _slot + " fuera del espacio de variables (maximo $" +
                    LastSlot + " para varSpace=" + _variableSpace + ").");
                return;
            }

            // El handle del SDK: registra el slot en el proceso y valida en cada acceso.
            _handle = ScriptGlobals.Claim(Owner, "mission", _slot);
            Raw = _handle.Value;

            if (Raw == 0)
            {
                // Partida nueva (o slot libre): lo marcamos como nuestro.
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
                // No es nuestro: no lo tocamos ni lo dejamos reclamado.
                ScriptGlobals.Release(Owner, _slot);
                _handle = null;
                State = GlobalVariableState.Occupied;
            }
        }

        /// <summary>
        /// Relee el slot y actualiza <see cref="Value"/>. Si el juego escribe encima,
        /// <see cref="State"/> pasa a <see cref="GlobalVariableState.Lost"/> y el mod deja de
        /// escribir. Llamalo una vez por frame mientras la variable este viva.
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

        /// <summary>Escribe el valor (0..255) conservando el magic. Devuelve false si no es nuestro.</summary>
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
    /// Configuracion minima del ejemplo: <c>VCGlobalVarDemo.ini</c> junto al <c>.net.dll</c>.
    /// <c>slot=0</c> (o el fichero ausente) deja el slot automatico.
    /// </summary>
    public static class DemoConfig
    {
        /// <summary>Nombre del fichero de configuracion.</summary>
        public const string FileName = "VCGlobalVarDemo.ini";

        private static string FilePath
        {
            get
            {
                string directory = Path.GetDirectoryName(typeof(DemoConfig).Assembly.Location);
                return Path.Combine(directory ?? ".", FileName);
            }
        }

        /// <summary>Lee <c>slot=n</c>. 0 = automatico.</summary>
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
                Diagnostics.Warn("no se pudo leer " + FileName + " (" + ex.Message + "); uso el slot automatico.");
            }

            return 0;
        }
    }
}
