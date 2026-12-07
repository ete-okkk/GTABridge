using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Acceso a las variables globales del <c>main.scm</c> (<c>$n</c>) con validacion de rango y
    /// registro de slots reclamados por cada plugin.
    ///
    /// <para>
    /// Un <c>$n</c> vive en <see cref="CTheScripts.ScriptSpaceBase"/> en el offset <c>n * 4</c>
    /// (la primera global valida es <c>$2</c>). El juego guarda el espacio de variables entero
    /// en la partida, asi que cualquier slot dentro del rango persiste al guardar y cargar.
    /// </para>
    ///
    /// <para>
    /// El tamano no es fijo: lo declara el <c>main.scm</c> en su cabecera. Este helper lo lee en
    /// cada acceso y rechaza los slots que se salgan; escribir fuera del espacio de variables
    /// machaca el bytecode del script. <see cref="IsSafeSlot(int)"/> dice ademas si el slot
    /// queda por encima del espacio del <c>main.scm</c> original de VC, que es la zona
    /// recomendada para las variables de un mod.
    /// </para>
    ///
    /// <para>
    /// Es el equivalente de <c>SCM.readVar</c>/<c>writeVar</c>/<c>bind</c> de CLEO Redux:
    /// los ids son los mismos <c>$n</c> y el offset es <c>n * 4</c>. Una diferencia: aqui
    /// <see cref="Claim"/> registra el slot en el proceso para que dos plugins de GTABridge no
    /// lo usen a la vez, y <see cref="Bind"/> devuelve handles con nombre.
    /// </para>
    /// </summary>
    public static class ScriptGlobals
    {
        /// <summary>Primera global valida: <c>$2</c> (offset 8). <c>$0</c> y <c>$1</c> no se usan.</summary>
        public const int FirstSlot = 2;

        /// <summary>
        /// Ultimo slot que cabe en el argumento de 16 bits del SCM: <c>$16383</c> (offset 65532).
        /// El limite real puede ser menor, el que declare el <c>main.scm</c>.
        /// </summary>
        public const int MaxSlot = 16383;

        /// <summary>
        /// Tamano del espacio de variables del <c>main.scm</c> original de VC 1.0 EN
        /// (<c>0x8620</c> = 34.336 bytes, hasta <c>$8583</c>). Todo lo que quede por encima no
        /// lo puede referenciar el script original.
        /// </summary>
        public const int OriginalVariableSpace = 34336;

        private static readonly object ClaimLock = new object();
        private static readonly Dictionary<int, string> ClaimedSlots = new Dictionary<int, string>();

        /// <summary>
        /// Tamano en bytes del espacio de variables del <c>main.scm</c> cargado, leido de su
        /// cabecera (<c>ScriptSpace[3..6]</c>). Devuelve 0 si no hay partida o si la cabecera no
        /// es valida. La partida guardada restaura esos bytes, asi que tras cargar refleja el
        /// <c>main.scm</c> con el que se guardo.
        /// </summary>
        public static int VariableSpace
        {
            get
            {
                // Fuera del juego no se toca memoria: la direccion solo es valida con gta-vc.exe
                // detras (en un test o en el menu antes de cargar daria una AV no capturable).
                if (!GameplayRuntime.IsAttached)
                    return 0;

                int size = Memory.ReadInt32(CTheScripts.ScriptSpaceBase + 3);
                return size >= 8 && size <= CTheScripts.ScriptSpaceLength ? size : 0;
            }
        }

        /// <summary>
        /// Ultima global valida para el <c>main.scm</c> cargado: <c>varSpace / 4 - 1</c>, limitada
        /// a <see cref="MaxSlot"/>. Devuelve 0 si no hay partida. Con el <c>main.scm</c> original
        /// es <c>$8583</c>; con uno de 51.204 bytes, <c>$12800</c>.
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
        /// True si el slot cabe entero en el espacio de variables del <c>main.scm</c> cargado
        /// (<c>slot &gt;= FirstSlot</c> y <c>slot * 4 + 4 &lt;= varSpace</c>). No comprueba si el
        /// script lo usa: eso no se puede saber desde el binario.
        /// </summary>
        public static bool IsValidSlot(int slot)
        {
            return IsValidSlot(slot, VariableSpace);
        }

        /// <summary>
        /// Igual que <see cref="IsValidSlot(int)"/> pero con un <paramref name="variableSpace"/>
        /// explicito, para comprobar un slot contra un tamano conocido sin tocar memoria.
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
        /// True si el slot esta por encima del espacio del <c>main.scm</c> original
        /// (<c>$8584</c> en adelante) y cabe en el espacio actual. Es la zona que un script
        /// original no puede referenciar, asi que es la recomendada para mods; no garantiza que
        /// un <c>main.scm</c> custom no la use.
        /// </summary>
        public static bool IsSafeSlot(int slot)
        {
            return IsSafeSlot(slot, VariableSpace);
        }

        /// <summary>
        /// Igual que <see cref="IsSafeSlot(int)"/> con un <paramref name="variableSpace"/>
        /// explicito, para tests o para comprobar contra un tamano conocido.
        /// </summary>
        public static bool IsSafeSlot(int slot, int variableSpace)
        {
            return slot >= FirstSlot
                && slot * 4 >= OriginalVariableSpace
                && IsValidSlot(slot, variableSpace);
        }

        /// <summary>
        /// Lee una global como entero. Valida el slot contra el espacio del <c>main.scm</c>
        /// cargado y lanza <see cref="GameplayException"/> si no hay partida o el slot se sale;
        /// escribir fuera del espacio de variables corromperia el bytecode.
        /// </summary>
        public static int GetInt(int slot)
        {
            EnsureSlot(slot, "ScriptGlobals.GetInt");
            return CTheScripts.Globals(slot * 4);
        }

        /// <summary>Escribe una global como entero. Mismas validaciones que <see cref="GetInt"/>.</summary>
        public static void SetInt(int slot, int value)
        {
            EnsureSlot(slot, "ScriptGlobals.SetInt");
            CTheScripts.Globals(slot * 4, value);
        }

        /// <summary>Lee una global como <c>float</c>. Mismas validaciones que <see cref="GetInt"/>.</summary>
        public static float GetFloat(int slot)
        {
            EnsureSlot(slot, "ScriptGlobals.GetFloat");
            return CTheScripts.GlobalsFloat(slot * 4);
        }

        /// <summary>Escribe una global como <c>float</c>. Mismas validaciones que <see cref="GetInt"/>.</summary>
        public static void SetFloat(int slot, float value)
        {
            EnsureSlot(slot, "ScriptGlobals.SetFloat");
            CTheScripts.GlobalsFloat(slot * 4, value);
        }

        /// <summary>
        /// Version que no lanza de <see cref="GetInt"/>: devuelve false si no hay partida o el
        /// slot no cabe. Util para sondear slots (por ejemplo, al elegir uno libre).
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

        /// <summary>Version que no lanza de <see cref="SetInt"/>.</summary>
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

        /// <summary>Version que no lanza de <see cref="GetFloat"/>.</summary>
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

        /// <summary>Version que no lanza de <see cref="SetFloat"/>.</summary>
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
        /// Reclama un slot para un plugin y devuelve un <see cref="ScriptVariable"/> con nombre.
        /// No toca memoria: solo comprueba el rango estatico (<c>$2..$16383</c>) y registra el
        /// slot en el proceso. Si otro plugin ya lo reclamo, lanza
        /// <see cref="GameplayException"/> con el nombre del duenyo.
        ///
        /// <para>
        /// El rango real del <c>main.scm</c> se valida al leer o escribir (el tamano puede
        /// cambiar entre partidas). Reclamar un slot no lo hace tuyo frente al script del juego:
        /// el registro solo cubre a los plugins de GTABridge. Para una variable de mod usa
        /// <see cref="IsSafeSlot(int)"/> (la zona por encima de <c>$8583</c>) o declara la
        /// variable en el <c>main.scm</c>.
        /// </para>
        /// </summary>
        /// <param name="owner">Duenyo del slot; usa el Id del plugin (por ejemplo "MiMision").</param>
        /// <param name="name">Nombre legible de la variable, para el registro y los errores.</param>
        /// <param name="slot">Indice <c>$n</c> de la global.</param>
        public static ScriptVariable Claim(string owner, string name, int slot)
        {
            if (string.IsNullOrEmpty(owner))
                throw new ArgumentException("El owner no puede estar vacio (usa el Id del plugin).", nameof(owner));
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("El nombre de la variable no puede estar vacio.", nameof(name));
            if (slot < FirstSlot || slot > MaxSlot)
            {
                throw new ArgumentOutOfRangeException(nameof(slot),
                    "El slot debe estar entre $" + FirstSlot + " y $" + MaxSlot +
                    " (recibido $" + slot + "). El limite real del main.scm se comprueba al leer o escribir.");
            }

            lock (ClaimLock)
            {
                string existing;
                if (ClaimedSlots.TryGetValue(slot, out existing) &&
                    !string.Equals(existing, owner, StringComparison.Ordinal))
                {
                    throw new GameplayException(
                        "ScriptGlobals.Claim: el slot $" + slot + " ya lo reclamo '" + existing + "'.\n" +
                        "        Usa otro slot o comparte la variable con el mismo owner a proposito.");
                }

                ClaimedSlots[slot] = owner;
            }

            return new ScriptVariable(owner, name, slot);
        }

        /// <summary>
        /// Crea un conjunto de variables con nombre, estilo <c>SCM.bind</c> de CLEO Redux.
        /// Cada <see cref="ScriptBindings.Add"/> llama a <see cref="Claim"/>.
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

        /// <summary>True si algun plugin ha reclamado el slot en este proceso.</summary>
        public static bool IsClaimed(int slot)
        {
            lock (ClaimLock)
                return ClaimedSlots.ContainsKey(slot);
        }

        /// <summary>Duenyo que reclamo el slot, o <c>null</c> si esta libre.</summary>
        public static string ClaimOwner(int slot)
        {
            lock (ClaimLock)
            {
                string owner;
                return ClaimedSlots.TryGetValue(slot, out owner) ? owner : null;
            }
        }

        /// <summary>Libera un slot reclamado por <paramref name="owner"/>. Devuelve false si no era suyo.</summary>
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

        /// <summary>Libera todos los slots de un duenyo (util en tests o al reconfigurar un mod).</summary>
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
                    operation + ": no hay un main.scm cargado.\n" +
                    "        Llama con una partida activa (Game.IsPlaying) y desde el hilo del juego\n" +
                    "        (OnTick/OnDraw o un Script de GTABridge.Gameplay).");
            }

            if (IsValidSlot(slot, size))
                return;

            int last = size / 4 - 1;
            if (last > MaxSlot)
                last = MaxSlot;

            throw new GameplayException(
                operation + ": $" + slot + " esta fuera del espacio de variables del main.scm.\n" +
                "        Rango valido: $" + FirstSlot + "..$" + last + " (varSpace=" + size + " bytes).\n" +
                "        Para un mod usa la zona por encima de $" + (OriginalVariableSpace / 4 - 1) +
                " o declara la variable en el main.scm.");
        }
    }
}
