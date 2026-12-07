using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Escape hatch for the 100% of the native opcode catalog. It looks the command up by its
    /// Sanny name, validates arity and argument types, converts the typed Gameplay values to
    /// what the script bridge understands, runs it on the private script and returns the 16
    /// local variables.
    ///
    /// <para>
    /// This is not a dynamic free-for-all: a typo, a missing argument or an <c>int</c> where the
    /// command expects a model throws <see cref="GameplayException"/> before touching the game.
    /// </para>
    /// </summary>
    public static class Native
    {
        /// <summary>Runs any action or condition and returns its outputs and condition flag.</summary>
        public static NativeResult Run(string name, params object[] args)
        {
            NativeInfo info = Resolve(name);
            RejectUnsafe(info);
            GameplayRuntime.EnsureGameThread();
            object[] full = CompleteOutputs(info, args);
            Validate(info, full);

            int[] locals;
            CommandResult result = Scripting.Invoke((short)info.Opcode, Normalize(full), out locals);
            return new NativeResult(info, result.ConditionResult, locals);
        }

        /// <summary>Runs an action for its side effects. It must not be a condition or produce outputs.</summary>
        public static void Call(string name, params object[] args)
        {
            NativeInfo info = Resolve(name);
            RejectUnsafe(info);
            if ((info.Flags & NativeFlags.Condition) != 0)
                throw Error(name, "is a condition; use Native.Check (returns bool) or Native.Run.");
            if (info.Outputs != 0)
                throw Error(name, "has " + info.Outputs + " output(s); use Native.Run and read the result.");
            RequireInputs(info, args);
            GameplayRuntime.EnsureGameThread();
            Validate(info, args);
            Scripting.InvokeVoid((short)info.Opcode, Normalize(args));
        }

        /// <summary>Runs a condition and returns its <c>m_bCondResult</c>.</summary>
        public static bool Check(string name, params object[] args)
        {
            NativeInfo info = Resolve(name);
            RejectUnsafe(info);
            if ((info.Flags & NativeFlags.Condition) == 0)
                throw Error(name, "is not a condition; use Native.Call (action) or Native.Run.");
            if (info.Outputs != 0)
                throw Error(name, "has outputs; use Native.Run and check its ConditionResult.");
            RequireInputs(info, args);
            GameplayRuntime.EnsureGameThread();
            Validate(info, args);

            int[] ignored;
            return Scripting.Invoke((short)info.Opcode, Normalize(args), out ignored).ConditionResult;
        }

        /// <summary>
        /// Runs a command and reads the first output as <typeparamref name="T"/>. For several
        /// outputs use <see cref="Run"/> and the indexers of <see cref="NativeResult"/>.
        /// </summary>
        public static T Get<T>(string name, params object[] args)
        {
            NativeResult result = Run(name, args);
            if (result.OutputCount == 0)
                throw Error(name, "produces no output.");

            Type type = typeof(T);
            if (type == typeof(float))
                return (T)(object)result.GetFloat(0);
            if (type == typeof(double))
                return (T)(object)(double)result.GetFloat(0);
            if (type == typeof(bool))
                return (T)(object)(result.GetInt(0) != 0);
            if (type == typeof(Model))
                return (T)(object)result.GetModel(0);
            if (type == typeof(Ped))
                return (T)(object)Ped.FromHandle(result.GetInt(0));
            if (type == typeof(Car))
                return (T)(object)Car.FromHandle(result.GetInt(0));
            if (type == typeof(MapObject))
                return (T)(object)MapObject.FromHandle(result.GetInt(0));
            if (type.IsEnum)
                return (T)Enum.ToObject(type, result.GetInt(0));

            try
            {
                return (T)(object)result.GetInt(0);
            }
            catch (InvalidCastException)
            {
                throw Error(name, "cannot read the output as " + type.Name + ".");
            }
        }

        /// <summary>True when the exact Sanny name exists in the catalog.</summary>
        public static bool Exists(string name)
        {
            return !string.IsNullOrEmpty(name) && NativeTable.ByName.ContainsKey(name);
        }

        private static NativeInfo Resolve(string name)
        {
            if (string.IsNullOrEmpty(name))
                throw new GameplayException("Native: the command name is empty.\n" +
                    "        Use the Sanny name, for example \"SET_PLAYER_HEALTH\".");

            NativeInfo info;
            if (!NativeTable.ByName.TryGetValue(name, out info))
                throw new GameplayException("Native: command '" + name + "' does not exist in Vice City.\n" +
                    Suggestions.Remedy(name, NativeTable.ByName.Keys));

            return info;
        }

        private static void RejectUnsafe(NativeInfo info)
        {
            if ((info.Flags & NativeFlags.Unsupported) != 0)
                throw Error(info.Name, "is marked as unsupported by Sanny for Vice City.");
            if ((info.Flags & NativeFlags.Branch) != 0 || (info.Flags & NativeFlags.Segment) != 0)
                throw Error(info.Name, "is an SCM jump/label and cannot be executed from C#.");
            if ((info.Flags & NativeFlags.Nop) != 0)
                throw Error(info.Name, "is an SCM NOP and has no effect.");
        }

        private static void RequireInputs(NativeInfo info, object[] args)
        {
            int inputs = info.Params - info.Outputs;
            if (args.Length != inputs)
                throw Error(info.Name, "expects " + inputs + " input argument(s) and received " + args.Length + ".\n" +
                    "        Signature: " + Signature(info));
        }

        private static object[] CompleteOutputs(NativeInfo info, object[] args)
        {
            int inputs = info.Params - info.Outputs;
            if (info.Outputs == 0)
            {
                if (args.Length != info.Params)
                    throw Error(info.Name, "expects " + info.Params + " argument(s) and received " + args.Length + ".\n" +
                        "        Signature: " + Signature(info));
                return args;
            }

            if (args.Length == info.Params)
                return args;
            if (args.Length != inputs)
                throw Error(info.Name, "expects " + inputs + " input(s) and " + info.Outputs +
                    " automatic output(s); received " + args.Length + ".\n" +
                    "        Signature: " + Signature(info));

            var full = new object[info.Params];
            int next = 0;
            int output = 0;
            for (int i = 0; i < info.Params; i++)
            {
                if ((info.OutputMask & (1UL << i)) != 0)
                    full[i] = new LocalVar(output++);
                else
                    full[i] = args[next++];
            }

            return full;
        }

        private static void Validate(NativeInfo info, object[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (i < 64 && (info.OutputMask & (1UL << i)) != 0)
                {
                    if (!(args[i] is LocalVar))
                        throw Error(info.Name, "argument " + i + " is an output; pass a LocalVar.");
                    continue;
                }

                char code = i < info.ArgTypes.Length ? info.ArgTypes[i] : '?';
                ValidateArg(info, i, code, args[i]);
            }
        }

        private static void ValidateArg(NativeInfo info, int index, char code, object arg)
        {
            if (arg == null)
                throw Error(info.Name, "argument " + index + " is null.");

            switch (code)
            {
                case 'i':
                    if (!IsInteger(arg) && !(arg is Enum) && !(arg is Model) && !(arg is Ped) &&
                        !(arg is Car) && !(arg is Player) && !(arg is MapObject) && !(arg is Blip))
                        throw TypeError(info, index, "an integer", arg);
                    break;

                case 'f':
                    if (!IsNumber(arg))
                        throw TypeError(info, index, "a number (float)", arg);
                    break;

                case 'b':
                    if (!(arg is bool) && !IsInteger(arg))
                        throw TypeError(info, index, "a bool", arg);
                    break;

                case 's':
                    if (!(arg is string) && !(arg is ScriptString))
                        throw TypeError(info, index, "a string or ScriptString", arg);
                    break;

                case 'g':
                    if (!(arg is GxtKey) && !(arg is string))
                        throw TypeError(info, index, "a GxtKey or 7-character string", arg);
                    if (arg is string gxt)
                        GxtKey.Find(gxt);
                    break;

                case 'z':
                    if (!(arg is NavZoneKey) && !(arg is string))
                        throw TypeError(info, index, "a NavZoneKey or 7-character string", arg);
                    if (arg is string zone)
                        NavZoneKey.Find(zone);
                    break;

                case 'm':
                case 'c':
                case 'v':
                case 'o':
                    Model model = AsModel(info, index, arg);
                    if (code == 'c' && !model.IsPed)
                        throw KindError(info, index, model, "a ped model", "Ped.Create");
                    if (code == 'v' && !model.IsVehicle)
                        throw KindError(info, index, model, "a vehicle model", "Car.Create");
                    if (code == 'o' && (model.IsPed || model.IsVehicle))
                        throw KindError(info, index, model, "an object model", "MapObject.Create");
                    break;

                case 'h':
                    if (!(arg is Ped) && !IsInteger(arg))
                        throw TypeError(info, index, "a Ped or handle", arg);
                    break;

                case 'k':
                    if (!(arg is Car) && !IsInteger(arg))
                        throw TypeError(info, index, "a Car or handle", arg);
                    break;

                case 'p':
                    if (!(arg is Player) && !IsInteger(arg))
                        throw TypeError(info, index, "a Player or index", arg);
                    break;

                case 'j':
                    if (!(arg is MapObject) && !IsInteger(arg))
                        throw TypeError(info, index, "a MapObject or handle", arg);
                    break;

                case 'e':
                    if (!(arg is Enum))
                        throw TypeError(info, index, "an enum value", arg);
                    if (!Enum.IsDefined(arg.GetType(), arg))
                        throw Error(info.Name, "argument " + index + " is not a value of " +
                            arg.GetType().Name + ".\n        Values: " + EnumValues(arg.GetType()));
                    break;

                case 'l':
                    throw Error(info.Name, "uses an SCM label and cannot be executed from C#.");

                case '?':
                case 'a':
                    break;
            }
        }

        private static Model AsModel(NativeInfo info, int index, object arg)
        {
            if (arg is Model model)
                return model;
            if (arg is string name)
                return Model.Find(name);
            if (IsInteger(arg))
                return Model.FromId(Convert.ToInt32(arg, CultureInfo.InvariantCulture));

            throw TypeError(info, index, "a Model, .ide name or id", arg);
        }

        private static object[] Normalize(object[] args)
        {
            var result = new object[args.Length];
            for (int i = 0; i < args.Length; i++)
                result[i] = Normalize(args[i]);
            return result;
        }

        private static object Normalize(object arg)
        {
            if (arg is Model model) return model.Id;
            if (arg is GxtKey gxt) return gxt.ToScriptString();
            if (arg is ZoneKey zone) return zone.ToScriptString();
            if (arg is NavZoneKey navZone) return navZone.ToScriptString();
            if (arg is Ped ped) return ped.Handle;
            if (arg is Car car) return car.Handle;
            if (arg is Player player) return player.Index;
            if (arg is MapObject obj) return obj.Handle;
            if (arg is Blip blip) return blip.Handle;
            if (arg is long longValue) return unchecked((int)longValue);
            if (arg is ulong ulongValue) return unchecked((int)ulongValue);
            return arg;
        }

        private static bool IsInteger(object arg)
        {
            return arg is int || arg is uint || arg is short || arg is ushort || arg is byte ||
                   arg is sbyte || arg is long || arg is ulong;
        }

        private static bool IsNumber(object arg)
        {
            return IsInteger(arg) || arg is float || arg is double || arg is decimal;
        }

        private static GameplayException TypeError(NativeInfo info, int index, string expected, object actual)
        {
            return Error(info.Name, "argument " + index + " must be " + expected + " and is " +
                actual.GetType().Name + ".");
        }

        private static GameplayException KindError(NativeInfo info, int index, Model model,
            string expected, string remedy)
        {
            return Error(info.Name, "argument " + index + " must be " + expected + " and '" +
                model + "' is not.\n        Use " + remedy + " with that model.");
        }

        private static GameplayException Error(string name, string detail)
        {
            NativeInfo info;
            string signature = NativeTable.ByName.TryGetValue(name, out info) ? Signature(info) : name;
            return new GameplayException("Native." + name + ": " + detail + "\n        Signature: " + signature);
        }

        private static string Signature(NativeInfo info)
        {
            if (string.IsNullOrEmpty(info.ArgTypes))
                return info.Name + "()";
            return info.Name + "(" + string.Join(", ", ArgNames(info.ArgTypes)) + ")";
        }

        private static IEnumerable<string> ArgNames(string types)
        {
            for (int i = 0; i < types.Length; i++)
                yield return TypeName(types[i]) + " arg" + i;
        }

        private static string TypeName(char code)
        {
            switch (code)
            {
                case 'i': return "int";
                case 'f': return "float";
                case 'b': return "bool";
                case 's': return "string";
                case 'g': return "GxtKey";
                case 'z': return "NavZoneKey";
                case 'm': return "Model";
                case 'c': return "Model(ped)";
                case 'v': return "Model(vehicle)";
                case 'o': return "Model(object)";
                case 'h': return "Ped";
                case 'k': return "Car";
                case 'p': return "Player";
                case 'j': return "MapObject";
                case 'e': return "enum";
                case 'l': return "label";
                default: return "object";
            }
        }

        private static string EnumValues(Type type)
        {
            return string.Join(", ", Enum.GetValues(type).Cast<object>().Take(12)
                .Select(v => v + " (" + Convert.ToInt32(v, CultureInfo.InvariantCulture) + ")"));
        }
    }
}
