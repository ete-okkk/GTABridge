using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace GTASDK.CommandGen
{
    internal static partial class Emit
    {
        /// <summary>
        /// Clases Sanny del piloto de la Fase 1. El valor es el tipo C# sobre el que se
        /// emiten los wrappers (Char -&gt; Ped porque el SDK llama Ped al wrapper curado).
        /// </summary>
        private static readonly Dictionary<string, string> TypedCommandTypes =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Char", "Ped" },
                { "Text", "Text" },
            };

        /// <summary>Clases cuyo tipo C# es estatico: todos sus wrappers son static.</summary>
        private static readonly HashSet<string> StaticCommandHosts =
            new HashSet<string>(StringComparer.Ordinal) { "Text" };

        /// <summary>
        /// Comandos que ya cubre un miembro curado con la misma firma. Se marcan como
        /// CoveredBy en vez de duplicar el metodo (C# no admite dos miembros iguales).
        /// </summary>
        private static readonly Dictionary<string, string> CuratedCommandCoverage =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Char.AddAmmo", "Ped.AddAmmo(WeaponType, int)" },
                { "Char.Delete", "Ped.Delete" },
                { "Char.GiveWeapon", "Ped.GiveWeapon(WeaponType, int)" },
                { "Char.IsDucking", "Ped.IsDucking" },
                { "Char.IsInAnyCar", "Ped.IsInCar" },
                { "Char.IsInCar", "Ped.IsInCarWith(Car)" },
                { "Char.IsInWater", "Ped.IsInWater" },
                { "Char.IsMale", "Ped.IsMale" },
                { "Char.IsOnFoot", "Ped.IsOnFoot" },
                { "Char.IsOnScreen", "Ped.IsOnScreen" },
                { "Char.IsShooting", "Ped.IsShooting" },
                { "Char.IsSittingInAnyCar", "Ped.IsSittingInAnyCar" },
                { "Char.IsDead", "Ped.IsDead" },
                { "Char.ClearThreatSearch", "Ped.ClearThreatSearch" },
                { "Char.ClearWaitState", "Ped.ClearWaitState" },
                { "Char.MarkAsNoLongerNeeded", "Ped.MarkAsNoLongerNeeded" },
                { "Char.RemoveAllWeapons", "Ped.RemoveAllWeapons" },
                { "Char.SetAccuracy", "Ped.SetAccuracy(int)" },
                { "Char.SetAnimGroup", "Ped.SetAnimGroup(AnimGroup)" },
                { "Char.SetAsPlayerFriend", "Ped.SetAsPlayerFriend(bool)" },
                { "Char.SetBleeding", "Ped.SetBleeding(bool)" },
                { "Char.SetCanBeShotInVehicle", "Ped.SetCanBeShotInVehicle(bool)" },
                { "Char.SetCantBeDraggedOut", "Ped.SetCantBeDraggedOut(bool)" },
                { "Char.SetCrouch", "Ped.SetCrouch(bool, int)" },
                { "Char.SetCurrentWeapon", "Ped.SetCurrentWeapon(WeaponType)" },
                { "Char.SetDrownsInWater", "Ped.SetDrownsInWater(bool)" },
                { "Char.SetHeading", "Ped.SetHeading(float)" },
                { "Char.SetMoney", "Ped.SetMoney(int)" },
                { "Char.SetNeverTargeted", "Ped.SetNeverTargeted(bool)" },
                { "Char.SetOnlyDamagedByPlayer", "Ped.SetOnlyDamagedByPlayer(bool)" },
                { "Char.SetPersonality", "Ped.SetPersonality(PedStat)" },
                { "Char.SetProofs", "Ped.SetProofs(bool, bool, bool, bool, bool)" },
                { "Char.SetRunning", "Ped.SetRunning(bool)" },
                { "Char.SetStayInCarWhenJacked", "Ped.SetStayInCarWhenJacked(bool)" },
                { "Char.SetStayInSamePlace", "Ped.SetStayInSamePlace(bool)" },
                { "Char.SetThreatSearch", "Ped.SetThreatSearch(int)" },
                { "Char.SetVisible", "Ped.SetVisible(bool)" },
                { "Char.StopLooking", "Ped.StopLooking" },
                { "Char.WarpIntoCar", "Ped.WarpIntoCar(Car)" },
                { "Char.GetWeaponInSlot", "Ped.GetWeapon(int)" },
                { "Text.ClearHelp", "Text.ClearHelp" },
                { "Text.PrintHelp", "Text.PrintHelp(GxtKey)" },
            };

        private static readonly Dictionary<string, string> EnumAliases =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "GangType", "GangId" },
            };

        private static readonly HashSet<string> ExternalEnums =
            new HashSet<string>(StringComparer.Ordinal) { "PedType", "MoveState", "GangType" };

        internal static IEnumerable<KeyValuePair<string, string>> EmitTypedCommandFiles(
            NativeSnapshot snapshot, EnumSnapshot enums)
        {
            var enumNames = new HashSet<string>(enums.Enums.Select(e => e.Name), StringComparer.Ordinal);

            foreach (var mapping in TypedCommandTypes.OrderBy(m => m.Value, StringComparer.Ordinal))
            {
                var commands = snapshot.Commands
                    .Where(c => string.Equals(c.Class, mapping.Key, StringComparison.Ordinal))
                    .Where(c => !IsCuratedCovered(c))
                    .ToList();

                string code = EmitTypedCommandFile(mapping.Key, mapping.Value, commands, enumNames);
                yield return new KeyValuePair<string, string>(
                    Rel("GTASDKNET/Gameplay/Generated/Commands/" + mapping.Value + ".g.cs"), code);
            }
        }

        private static bool IsCuratedCovered(NativeCommand command)
        {
            return CuratedCommandCoverage.ContainsKey(command.Class + "." + command.Member);
        }

        internal static int CountTypedCommands(NativeSnapshot snapshot)
        {
            return snapshot.Commands.Count(c => !string.IsNullOrEmpty(c.Class) &&
                TypedCommandTypes.ContainsKey(c.Class) && !IsCuratedCovered(c));
        }

        internal static int CountEmittedCommands(NativeSnapshot snapshot, string sannyClass,
            EnumSnapshot enums)
        {
            var enumNames = new HashSet<string>(enums.Enums.Select(e => e.Name), StringComparer.Ordinal);
            string typeName = TypedCommandTypes[sannyClass];
            bool staticHost = StaticCommandHosts.Contains(sannyClass);
            int count = 0;
            var sb = new StringBuilder();
            foreach (NativeCommand command in snapshot.Commands.Where(c =>
                string.Equals(c.Class, sannyClass, StringComparison.Ordinal) && !IsCuratedCovered(c)))
            {
                int before = sb.Length;
                AppendCommand(sb, command, sannyClass, typeName, enumNames, staticHost);
                if (sb.Length > before)
                    count++;
            }

            return count;
        }

        internal static int CountCuratedCoveredCommands(NativeSnapshot snapshot, string sannyClass)
        {
            return snapshot.Commands.Count(c => string.Equals(c.Class, sannyClass,
                StringComparison.Ordinal) && IsCuratedCovered(c));
        }

        private static string EmitTypedCommandFile(string sannyClass, string typeName,
            List<NativeCommand> commands, HashSet<string> enumNames)
        {
            bool staticHost = StaticCommandHosts.Contains(sannyClass);
            string declaration = staticHost
                ? "    public static partial class " + typeName
                : "    public readonly partial struct " + typeName;

            var sb = new StringBuilder();
            sb.Append("// <auto-generated />\n");
            sb.Append("// Generado por tools/CommandGen desde vc.json. No editar a mano.\n");
            sb.Append("// Fase 1 (piloto): wrappers tipados de la clase Sanny '").Append(sannyClass)
                .Append("'.\n\n");
            sb.Append("using System;\n");
            sb.Append("using GTASDK.ViceCity;\n\n");
            sb.Append("namespace GTASDK.Gameplay\n{\n");
            sb.Append(declaration).Append("\n    {\n");

            foreach (NativeCommand command in commands.OrderBy(c => c.Member, StringComparer.Ordinal))
            {
                AppendCommand(sb, command, sannyClass, typeName, enumNames, staticHost);
            }

            sb.Append("    }\n}\n");
            return sb.ToString();
        }

        private static void AppendCommand(StringBuilder sb, NativeCommand command, string sannyClass,
            string typeName, HashSet<string> enumNames, bool staticHost)
        {
            bool constructor = command.Constructor;
            bool isStatic = command.Static || constructor || staticHost;
            var inputs = command.Args.Where(a => a.Direction == "in").ToList();
            var outputs = command.Args.Where(a => a.Direction == "out").ToList();

            bool implicitSelf = !isStatic && inputs.Count > 0 &&
                string.Equals(inputs[0].Type, sannyClass, StringComparison.Ordinal);
            if (!isStatic && !implicitSelf)
                return;
            if (implicitSelf)
                inputs.RemoveAt(0);

            var parameterTypes = new List<string>();
            var parameterNames = new List<string>();
            foreach (NativeArg input in inputs)
            {
                string type = InputType(input.Type, enumNames);
                if (type == null)
                    return;
                parameterTypes.Add(type);
                parameterNames.Add(Naming.Identifier(input.Name));
            }

            if (command.Condition && outputs.Count > 0)
                return;

            string returnType = null;
            if (constructor)
            {
                if (outputs.Count != 1)
                    return;
                returnType = OutputType(outputs[0].Type, enumNames);
                if (returnType == null)
                    return;
            }
            else if (outputs.Count == 1)
            {
                returnType = OutputType(outputs[0].Type, enumNames);
                if (returnType == null)
                    return;
            }
            else if (outputs.Count == 3 && outputs.All(o => o.Type == "float"))
            {
                returnType = "CVector";
            }
            else if (outputs.Count > 1)
            {
                return;
            }

            string member = Naming.Identifier(command.Member);
            string sanny = "        [Sanny(\"" + command.Name + "\", 0x" +
                command.Id.PadLeft(4, '0') + ", ClassName = \"" + sannyClass + "\")]\n";
            string summary = "        /// <summary>Sanny <c>" + command.Name + "</c>.</summary>\n";

            bool property = command.Condition && !isStatic && parameterNames.Count == 0;
            if (property)
            {
                sb.Append(summary);
                sb.Append(sanny);
                sb.Append("        public bool ").Append(member).Append("\n        {\n");
                sb.Append("            get\n            {\n");
                AppendGuardAndCondition(sb, command, typeName, inputs);
                sb.Append("            }\n        }\n\n");
                return;
            }

            string modifier = isStatic ? "        public static " : "        public ";
            string resultType = command.Condition ? "bool" : (returnType ?? "void");
            sb.Append(summary);
            sb.Append(sanny);
            sb.Append(modifier).Append(resultType).Append(' ').Append(member).Append('(');
            for (int i = 0; i < parameterTypes.Count; i++)
            {
                if (i > 0)
                    sb.Append(", ");
                sb.Append(parameterTypes[i]).Append(' ').Append(parameterNames[i]);
            }
            sb.Append(")\n        {\n");

            if (!isStatic)
                sb.Append("            Ensure(\"").Append(typeName).Append('.').Append(member)
                    .Append("\");\n");

            var callArgs = new List<string>();
            if (!isStatic)
                callArgs.Add("Handle");
            for (int i = 0; i < inputs.Count; i++)
                callArgs.Add(PassArgument(inputs[i].Type, parameterNames[i], enumNames));
            for (int i = 0; i < outputs.Count; i++)
                callArgs.Add("new LocalVar(" + i + ")");

            string call = "ScriptCall." + (command.Condition ? "Condition" :
                (outputs.Count == 0 && !constructor ? "Call" : "Run"));
            string args = string.Join(", ", callArgs);

            if (command.Condition)
            {
                sb.Append("            return ").Append(call).Append('(')
                    .Append(InvokeArguments(command.Id, args)).Append(");\n");
            }
            else if (constructor || outputs.Count > 0)
            {
                sb.Append("            int[] locals = ").Append(call).Append('(')
                    .Append(InvokeArguments(command.Id, args)).Append(");\n");
                sb.Append("            return ").Append(OutputExpression(outputs, returnType, enumNames))
                    .Append(";\n");
            }
            else
            {
                sb.Append("            ").Append(call).Append('(')
                    .Append(InvokeArguments(command.Id, args)).Append(");\n");
            }

            sb.Append("        }\n\n");
        }

        private static void AppendGuardAndCondition(StringBuilder sb, NativeCommand command,
            string typeName, List<NativeArg> inputs)
        {
            sb.Append("                Ensure(\"").Append(typeName).Append('.')
                .Append(Naming.Identifier(command.Member)).Append("\");\n");
            var args = new List<string> { "Handle" };
            foreach (NativeArg input in inputs)
                args.Add(PassArgument(input.Type, Naming.Identifier(input.Name), null));

            sb.Append("                return ScriptCall.Condition(")
                .Append(InvokeArguments(command.Id, string.Join(", ", args))).Append(");\n");
        }

        private static string InvokeArguments(string opcode, string args)
        {
            string command = "(ScriptCommands)0x" + opcode;
            return string.IsNullOrEmpty(args) ? command : command + ", " + args;
        }

        private static string InputType(string type, HashSet<string> enumNames)
        {
            switch (type)
            {
                case "int":
                case "unsigned int":
                case "short":
                case "unsigned short":
                case "char":
                case "unsigned char":
                case "any":
                    return "int";
                case "float":
                    return "float";
                case "bool":
                    return "bool";
                case "string":
                    return "ScriptString";
                case "gxt_key":
                    return "GxtKey";
                case "zone_key":
                    return "NavZoneKey";
                case "model_any":
                case "model_char":
                case "model_vehicle":
                case "model_object":
                    return "Model";
                case "Char":
                    return "Ped";
                case "Car":
                    return "Car";
                case "Object":
                    return "MapObject";
                case "Player":
                    return "Player";
                case "Blip":
                    return "Blip";
            }

            return EnumType(type, enumNames);
        }

        private static string OutputType(string type, HashSet<string> enumNames)
        {
            switch (type)
            {
                case "int":
                case "unsigned int":
                case "short":
                case "unsigned short":
                case "char":
                case "unsigned char":
                case "any":
                    return "int";
                case "float":
                    return "float";
                case "bool":
                    return "bool";
                case "model_any":
                case "model_char":
                case "model_vehicle":
                case "model_object":
                    return "Model";
                case "Char":
                    return "Ped";
                case "Car":
                    return "Car";
                case "Object":
                    return "MapObject";
                case "Player":
                    return "Player";
                case "Blip":
                    return "Blip";
            }

            return EnumType(type, enumNames);
        }

        private static string EnumType(string type, HashSet<string> enumNames)
        {
            if (string.IsNullOrEmpty(type))
                return null;

            string alias;
            if (EnumAliases.TryGetValue(type, out alias))
                return alias;
            if (enumNames.Contains(type) || ExternalEnums.Contains(type))
                return type;
            return null;
        }

        private static string PassArgument(string type, string expression, HashSet<string> enumNames)
        {
            switch (type)
            {
                case "gxt_key":
                case "zone_key":
                    return expression + ".ToScriptString()";
                case "model_any":
                case "model_char":
                case "model_vehicle":
                case "model_object":
                    return expression + ".Id";
                case "Char":
                case "Car":
                case "Object":
                case "Blip":
                    return expression + ".Handle";
                case "Player":
                    return expression + ".Index";
            }

            return expression;
        }

        private static string OutputExpression(List<NativeArg> outputs, string returnType,
            HashSet<string> enumNames)
        {
            if (returnType == "CVector")
            {
                return "new CVector(ScriptCall.FloatAt(locals, 0), " +
                    "ScriptCall.FloatAt(locals, 1), ScriptCall.FloatAt(locals, 2))";
            }

            string type = outputs[0].Type;
            switch (type)
            {
                case "float":
                    return "ScriptCall.FloatAt(locals, 0)";
                case "bool":
                    return "ScriptCall.IntAt(locals, 0) != 0";
                case "model_any":
                case "model_char":
                case "model_vehicle":
                case "model_object":
                    return "Model.FromId(ScriptCall.IntAt(locals, 0))";
                case "Char":
                    return "Ped.FromHandle(ScriptCall.IntAt(locals, 0))";
                case "Car":
                    return "Car.FromHandle(ScriptCall.IntAt(locals, 0))";
                case "Object":
                    return "MapObject.FromHandle(ScriptCall.IntAt(locals, 0))";
            }

            if (enumNames != null && EnumType(type, enumNames) != null)
                return "(" + returnType + ")ScriptCall.IntAt(locals, 0)";
            return "ScriptCall.IntAt(locals, 0)";
        }
    }
}
