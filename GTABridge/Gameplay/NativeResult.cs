using System;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Result of <see cref="Native.Run"/>: the 16 local variables after the command ran plus the
    /// condition flag. Outputs are read by the index the opcode uses.
    /// </summary>
    public readonly struct NativeResult
    {
        /// <summary>Sanny name of the command.</summary>
        public readonly string Name;

        /// <summary>Opcode that was executed.</summary>
        public readonly ushort Opcode;

        /// <summary><c>m_bCondResult</c> of the private script after the call.</summary>
        public readonly bool ConditionResult;

        /// <summary>Number of output parameters declared by the catalog.</summary>
        public readonly int OutputCount;

        private readonly int[] _locals;

        internal NativeResult(NativeInfo info, bool condition, int[] locals)
        {
            Name = info.Name;
            Opcode = info.Opcode;
            ConditionResult = condition;
            _locals = locals;
            OutputCount = info.Outputs;
        }

        /// <summary>
        /// Reads a local variable as an integer. With <see cref="Native.Run"/> the automatic
        /// outputs start at index 0 (first declared output), then 1, 2...
        /// </summary>
        public int GetInt(int index)
        {
            return ScriptCall.IntAt(_locals, index);
        }

        /// <summary>Reads a local variable as a float (the raw bits the opcode wrote).</summary>
        public float GetFloat(int index)
        {
            return ScriptCall.FloatAt(_locals, index);
        }

        /// <summary>Reads a local variable as a model id.</summary>
        public Model GetModel(int index)
        {
            return Model.FromId(GetInt(index));
        }

        /// <summary>Reads a local variable as a ped handle.</summary>
        public Ped GetPed(int index)
        {
            return Ped.FromHandle(GetInt(index));
        }

        /// <summary>Reads a local variable as a vehicle handle.</summary>
        public Car GetCar(int index)
        {
            return Car.FromHandle(GetInt(index));
        }

        public override string ToString()
        {
            return Name + " (0x" + Opcode.ToString("X4") + ")";
        }
    }
}
