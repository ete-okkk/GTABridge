using System;
using System.IO;
using GTABridge;
using GTABridge.ViceCity;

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
    /// que usa el SCM para <c>$n</c>: <c>offset = n * 4</c> desde
    /// <see cref="CTheScripts.ScriptSpaceBase"/>.
    ///
    /// <para>
    /// El juego guarda el espacio de variables completo en la partida y lo restaura al cargar
    /// (<c>CTheScripts::SaveAllScripts</c> / <c>LoadAllScripts</c>), asi que una variable de
    /// aqui sobrevive a guardar y cargar sin escribir ningun fichero propio.
    /// </para>
    ///
    /// <para>
    /// Para no pisar una variable del <c>main.scm</c> sin darse cuenta, el valor se guarda como
    /// <c>magic | valor</c>: los 24 bits altos llevan <see cref="Magic"/> y el byte bajo el valor
    /// (0..255). Si el slot contiene cualquier otra cosa, el mod lo trata como ocupado y no
    /// escribe; si lo pisara el juego despues, <see cref="Poll"/> lo detecta.
    /// </para>
    /// </summary>
    public sealed class ModGlobalVariable
    {
        /// <summary>
        /// Tamano del espacio de variables del <c>main.scm</c> original de VC 1.0 EN
        /// (<c>0x8620</c>). Todo lo que quede por encima de este offset no lo puede referenciar
        /// el script original (sus indices llegan como mucho a 0x8620 / 4 - 1).
        /// </summary>
        public const int OriginalVariableSpace = 34336;

        /// <summary>"GVB\0" en los 24 bits altos; el valor va en el byte bajo.</summary>
        public const int Magic = 0x47564200;

        private const int ValueMask = 0xFF;

        private readonly int _slot;
        private readonly int _variableSpace;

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

        /// <summary>Offset en bytes desde <see cref="CTheScripts.ScriptSpaceBase"/> (<c>n * 4</c>).</summary>
        public int Offset
        {
            get { return _slot * 4; }
        }

        /// <summary>Tamano del espacio de variables leido de la cabecera del main.scm.</summary>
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
                return State == GlobalVariableState.Created || State == GlobalVariableState.Loaded;
            }
        }

        /// <summary>
        /// True si el <c>main.scm</c> reserva mas espacio que el original: hay hueco por encima
        /// de los indices que el juego puede referenciar.
        /// </summary>
        public bool HasSlack
        {
            get { return _variableSpace > OriginalVariableSpace; }
        }

        /// <summary>
        /// Lee el tamano del espacio de variables de la cabecera del main.scm cargado en
        /// <c>ScriptSpace</c>: <c>02 00 01 | uint32 fin del espacio | 'm'</c>. La partida
        /// guardada restaura esos 8 bytes, asi que tras cargar refleja el main.scm con el que
        /// se guardo.
        /// </summary>
        public static int ReadVariableSpace()
        {
            return Memory.ReadInt32(CTheScripts.ScriptSpaceBase + 3);
        }

        /// <summary>
        /// Slot automatico: el primero por encima del espacio original si el main.scm tiene
        /// hueco; si no, el ultimo (con el riesgo de que sea una variable del juego).
        /// </summary>
        public static int AutoSlot(int variableSpace)
        {
            if (variableSpace > OriginalVariableSpace)
                return OriginalVariableSpace / 4; // 8584

            return variableSpace / 4 - 1;         // 8583 en el main.scm original
        }

        /// <summary>Valida que el slot quepa entero dentro del espacio de variables.</summary>
        public static bool IsValidSlot(int slot, int variableSpace)
        {
            return slot >= 2 && variableSpace >= 8 && slot * 4 + 4 <= variableSpace;
        }

        /// <summary>
        /// Abre (o crea) la variable. <paramref name="requestedSlot"/> 0 = automatico.
        /// Nunca lanza: un slot invalido o un main.scm raro dejan el estado en
        /// <see cref="GlobalVariableState.Invalid"/> y el mod no toca memoria.
        /// </summary>
        public static ModGlobalVariable Open(int requestedSlot)
        {
            int variableSpace = ReadVariableSpace();
            if (variableSpace < 8 || variableSpace > CTheScripts.ScriptSpaceLength)
            {
                Diagnostics.Warn("main.scm: cabecera no valida (varSpace=" + variableSpace +
                    "); no se toca la variable global.");
                ModGlobalVariable invalid = new ModGlobalVariable(0, 0);
                invalid.State = GlobalVariableState.Invalid;
                return invalid;
            }

            int slot = requestedSlot > 0 ? requestedSlot : AutoSlot(variableSpace);
            ModGlobalVariable variable = new ModGlobalVariable(slot, variableSpace);
            variable.Claim();
            return variable;
        }

        private void Claim()
        {
            if (!IsValidSlot(_slot, _variableSpace))
            {
                State = GlobalVariableState.Invalid;
                Diagnostics.Warn("slot $" + _slot + " fuera del espacio de variables (maximo $" +
                    LastSlot + " para varSpace=" + _variableSpace + ").");
                return;
            }

            Raw = CTheScripts.Globals(Offset);
            if (Raw == 0)
            {
                // Partida nueva (o slot libre): lo marcamos como nuestro.
                CTheScripts.Globals(Offset, Magic);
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
                Value = 0;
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

            Raw = CTheScripts.Globals(Offset);
            if (!IsOurs(Raw))
            {
                State = GlobalVariableState.Lost;
                return;
            }

            Value = Raw & ValueMask;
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

            CTheScripts.Globals(Offset, Magic | value);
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
