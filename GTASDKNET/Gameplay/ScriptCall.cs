using System;

namespace GTASDK.Gameplay
{
    /// <summary>
    /// Typed front door to the SCM opcode bridge.
    ///
    /// <para>
    /// It runs the command on the private script owned by <see cref="Scripting"/> and returns
    /// the 16 local variables <b>after</b> it ran. A wrapper puts a <see cref="LocalVar"/> in
    /// the argument list for every output, and reads it back by index. That is explicit and
    /// survives float outputs, unlike the old diff of <c>ScriptParams</c>.
    /// </para>
    ///
    /// <para>
    /// Every call checks that it is on the game thread. The opcodes mutate global state; using
    /// them from a background thread is a crash, not a style issue.
    /// </para>
    /// </summary>
    public static class ScriptCall
    {
        /// <summary>Runs a command and returns its local variables after execution.</summary>
        public static int[] Run(ScriptCommands opcode, params object[] args)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals;
            Scripting.Invoke((short)opcode, args, out locals);
            return locals;
        }

        /// <summary>Runs a command and returns its <c>m_bCondResult</c>.</summary>
        public static bool Condition(ScriptCommands opcode, params object[] args)
        {
            GameplayRuntime.EnsureGameThread();
            int[] ignored;
            return Scripting.Invoke((short)opcode, args, out ignored).ConditionResult;
        }

        /// <summary>Runs a command for its side effects.</summary>
        public static void Call(ScriptCommands opcode, params object[] args)
        {
            GameplayRuntime.EnsureGameThread();
            Scripting.InvokeVoid((short)opcode, args);
        }

        /// <summary>Reads a local variable that a command wrote as an integer.</summary>
        public static int IntAt(int[] locals, int index)
        {
            if (locals == null || index < 0 || index >= locals.Length)
                throw new ArgumentOutOfRangeException(nameof(index), "The script only has 16 local variables.");
            return locals[index];
        }

        /// <summary>Reads a local variable that a command wrote as a float.</summary>
        public static float FloatAt(int[] locals, int index)
        {
            int raw = IntAt(locals, index);
            return BitConverter.ToSingle(BitConverter.GetBytes(raw), 0);
        }
    }
}
