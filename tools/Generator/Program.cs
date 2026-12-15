using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace GTABridge.Generator
{
    // ---------------------------------------------------------------------------------------
    // Spec model. One JSON file per type (class or enum) in tools/Generator/spec.
    // ---------------------------------------------------------------------------------------
    internal sealed class TypeSpec
    {
        public string Kind { get; set; }
        public string Name { get; set; }
        public string Underlying { get; set; }

        // Class
        public string Size { get; set; }
        public bool NewSize { get; set; }
        public bool HookNew { get; set; }
        public bool? Methods { get; set; }
        public List<FieldSpec> Fields { get; set; } = new List<FieldSpec>();
        public List<MemberSpec> Members { get; set; } = new List<MemberSpec>();

        // Enum
        public List<EnumValueSpec> Values { get; set; } = new List<EnumValueSpec>();
    }

    internal sealed class EnumValueSpec
    {
        public string Name { get; set; }
        public int Value { get; set; }
    }

    internal sealed class FieldSpec
    {
        public string Kind { get; set; }
        public string Name { get; set; }
        public string Native { get; set; }
        public string Managed { get; set; }
        public string Type { get; set; }
        public string Offset { get; set; }
        public string Address { get; set; }
        public string Size { get; set; }
        public string Text { get; set; }
        public string Suffix { get; set; }
        public string Visibility { get; set; }
        public int Count { get; set; }
        public int Bit { get; set; }
        public int Width { get; set; }
        public bool Bool { get; set; }
        public bool? OneByte { get; set; }
        public List<string> Docs { get; set; }
        public string Getter { get; set; }
        public string Setter { get; set; }
        public string SetterDoc { get; set; }
        public string ErrorName { get; set; }
        public List<FieldSpec> Bits { get; set; }
        public List<FieldSpec> Members { get; set; }
        public string UnionOf { get; set; }
    }

    internal sealed class MemberSpec
    {
        public string Kind { get; set; } // vtable | method | partial
        public string Name { get; set; }
        public string Return { get; set; }
        public string ManagedReturn { get; set; }
        public string WrapReturn { get; set; }
        public string Address { get; set; }
        public string Convention { get; set; }
        public int Index { get; set; }
        public bool? Hook { get; set; }
        public string Impl { get; set; }
        public string Offset { get; set; }
        public List<ParamSpec> Params { get; set; } = new List<ParamSpec>();
    }

    internal sealed class ParamSpec
    {
        public string Native { get; set; }
        public string Name { get; set; }
        public string Managed { get; set; }
        public string Wrap { get; set; }
    }

    // ---------------------------------------------------------------------------------------
    // Emitter
    // ---------------------------------------------------------------------------------------
    internal static class Program
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        private static int Main(string[] args)
        {
            string root = FindRepoRoot();
            string specDir = Path.Combine(root, "tools", "Generator", "spec");
            string outDir = Path.Combine(root, "GTABridge", "Generated", "ViceCity");
            bool check = false;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--check":
                        check = true;
                        break;
                    case "--spec":
                        specDir = Path.GetFullPath(args[++i]);
                        break;
                    case "--out":
                        outDir = Path.GetFullPath(args[++i]);
                        break;
                    case "-h":
                    case "--help":
                        Console.WriteLine("usage: GTABridge.Generator [--check] [--spec DIR] [--out DIR]");
                        return 0;
                    default:
                        Console.Error.WriteLine("unknown argument: " + args[i]);
                        return 2;
                }
            }

            if (!Directory.Exists(specDir))
            {
                Console.Error.WriteLine("no existe el directorio de spec: " + specDir);
                return 2;
            }

            var specs = Directory.GetFiles(specDir, "*.json")
                .OrderBy(p => p, StringComparer.Ordinal)
                .Select(p => JsonSerializer.Deserialize<TypeSpec>(File.ReadAllText(p), JsonOptions))
                .ToList();

            var generated = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var spec in specs)
            {
                if (string.Equals(spec.Kind, "enum", StringComparison.OrdinalIgnoreCase))
                {
                    generated[spec.Name + ".cs"] = EmitEnum(spec);
                }
                else if (string.Equals(spec.Kind, "class", StringComparison.OrdinalIgnoreCase))
                {
                    generated[spec.Name + ".Fields.cs"] = EmitFields(spec);
                    if (spec.Methods != false)
                        generated[spec.Name + ".Methods.cs"] = EmitMethods(spec);
                }
                else
                {
                    Console.Error.WriteLine("kind desconocido en el spec de " + spec.Name + ": " + spec.Kind);
                    return 2;
                }
            }

            if (!check)
            {
                Directory.CreateDirectory(outDir);
                foreach (var file in generated)
                    File.WriteAllText(Path.Combine(outDir, file.Key), file.Value, new UTF8Encoding(false));
                Console.WriteLine("generated " + generated.Count + " files in " + outDir);
                return 0;
            }

            int failures = 0;
            foreach (var file in generated)
            {
                string path = Path.Combine(outDir, file.Key);
                if (!File.Exists(path))
                {
                    Console.Error.WriteLine("MISSING: " + file.Key);
                    failures++;
                    continue;
                }

                string actual = File.ReadAllText(path).Replace("\r\n", "\n");
                if (actual != file.Value)
                {
                    failures++;
                    Console.Error.WriteLine("DIFIERE: " + file.Key + " (" + FirstDifference(actual, file.Value) + ")");
                }
            }

            foreach (string path in Directory.GetFiles(outDir, "*.cs"))
            {
                string name = Path.GetFileName(path);
                if (!generated.ContainsKey(name))
                {
                    failures++;
                    Console.Error.WriteLine("SOBRA: " + name + " (no lo produce ningun spec)");
                }
            }

            if (failures == 0)
            {
                Console.WriteLine("Generated/ esta al dia (" + generated.Count + " ficheros).");
                return 0;
            }

            Console.Error.WriteLine(failures + " problem(s): regenerate with  dotnet run --project tools/Generator");
            return 1;
        }

        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "GTABridge.sln")))
                    return dir.FullName;
                dir = dir.Parent;
            }

            return Directory.GetCurrentDirectory();
        }

        private static string FirstDifference(string actual, string expected)
        {
            string[] a = actual.Split('\n');
            string[] e = expected.Split('\n');
            int max = Math.Min(a.Length, e.Length);
            for (int i = 0; i < max; i++)
            {
                if (a[i] != e[i])
                    return "primera diferencia en la linea " + (i + 1);
            }

            return "distinto numero de lineas: " + a.Length + " vs " + e.Length;
        }

        // ------------------------------- utilities -------------------------------

        private static string Hex(string value)
        {
            if (string.IsNullOrEmpty(value))
                throw new InvalidOperationException("missing address/offset in the spec");

            int parsed = value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                ? Convert.ToInt32(value.Substring(2), 16)
                : Convert.ToInt32(value);
            return "0x" + parsed.ToString("X");
        }

        private static string HexUnsigned(string value) => Hex(value) + "U";

        private static string ReadOp(string native) => native switch
        {
            "int" => "ReadInt32",
            "unsigned int" => "ReadUInt32",
            "short" => "ReadInt16",
            "unsigned short" => "ReadUInt16",
            "char" => "ReadByte",
            "unsigned char" => "ReadByte",
            "float" => "ReadFloat",
            "bool" => "ReadInt32",
            _ => throw new InvalidOperationException("scalar type without mapping: " + native),
        };

        private static string WriteOp(string native) => native switch
        {
            "int" => "WriteInt32",
            "unsigned int" => "WriteUInt32",
            "short" => "WriteInt16",
            "unsigned short" => "WriteUInt16",
            "char" => "WriteByte",
            "unsigned char" => "WriteByte",
            "float" => "WriteFloat",
            "bool" => "WriteInt32",
            _ => throw new InvalidOperationException("scalar type without mapping: " + native),
        };

        private static string ManagedType(string native)
        {
            if (native.EndsWith('&'))
                return "ref " + ManagedType(native.Substring(0, native.Length - 1));
            if (native.EndsWith('*'))
                return "IntPtr";

            return native switch
            {
                "int" => "int",
                "unsigned int" => "uint",
                "short" => "short",
                "unsigned short" => "ushort",
                "char" => "byte",
                "unsigned char" => "byte",
                "float" => "float",
                "bool" => "int",
                "void" => "void",
                "CVector" => "CVector",
                "CVector2D" => "CVector2D",
                "CRect" => "CRect",
                "CControllerState" => "CControllerState",
                _ => native,
            };
        }

        /// <summary>
        /// Read/write expressions for a scalar field. A native <c>bool</c> is normally a
        /// four-byte <c>int</c> in this game, but plugin-sdk declares some of them as a
        /// one-byte C++ <c>bool</c> (<c>"oneByte": true</c>); those need a byte accessor and
        /// a cast on write, otherwise the wrapper clobbers the three bytes that follow.
        /// </summary>
        private static void ScalarAccess(FieldSpec field, string address, out string managed, out string get, out string set)
        {
            bool oneByteBool = string.Equals(field.Native, "bool", StringComparison.Ordinal)
                && field.OneByte == true;
            managed = oneByteBool ? "bool" : (field.Managed ?? ManagedType(field.Native));
            if (oneByteBool)
            {
                get = "Memory.ReadByte(" + address + ") != 0";
                set = "Memory.WriteByte(" + address + ", value ? (byte)1 : (byte)0)";
                return;
            }

            get = "Memory." + ReadOp(field.Native) + "(" + address + ")";
            set = "Memory." + WriteOp(field.Native) + "(" + address + ", value)";
        }

        private static void AppendDocs(StringBuilder sb, IEnumerable<string> docs)
        {
            if (docs == null)
                return;
            foreach (string doc in docs)
                sb.Append("        ").Append(doc).Append('\n');
        }

        private static string FieldBlock(string comment, string signature, string get, string set, List<string> docs, string visibility = "public")
        {
            var sb = new StringBuilder();
            if (comment != null)
                sb.Append("        // ").Append(comment).Append('\n');
            AppendDocs(sb, docs);
            sb.Append("        ").Append(visibility).Append(' ').Append(signature).Append("\n        {\n");
            sb.Append("            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => ").Append(get).Append(";\n");
            sb.Append("            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => ").Append(set).Append(";\n");
            sb.Append("        }");
            return sb.ToString();
        }

        // ------------------------------- files -------------------------------

        private static string EmitEnum(TypeSpec spec)
        {
            var sb = new StringBuilder();
            sb.Append("namespace GTABridge.ViceCity\n{\n");
            sb.Append("    public enum ").Append(spec.Name).Append(" : ").Append(spec.Underlying ?? "int").Append("\n    {\n");
            foreach (var value in spec.Values)
                sb.Append("        ").Append(value.Name).Append(" = ").Append(value.Value).Append(",\n");
            sb.Append("    }\n}\n");
            return sb.ToString();
        }

        private static string EmitFields(TypeSpec spec)
        {
            var sb = new StringBuilder();
            sb.Append("using System;\nusing System.Runtime.CompilerServices;\n\n");
            sb.Append("namespace GTABridge.ViceCity\n{\n");
            sb.Append("    public partial class ").Append(spec.Name).Append("\n    {\n");
            sb.Append("        /// <summary>Size of this type in native code, in bytes.</summary>\n");
            sb.Append("        public ").Append(spec.NewSize ? "new " : "").Append("const uint _Size = ")
                .Append(HexUnsigned(spec.Size)).Append(";\n\n");
            sb.Append(string.Join("\n\n", spec.Fields.Select(EmitField)));
            sb.Append("\n    }\n}\n");
            return sb.ToString();
        }

        private static string EmitField(FieldSpec field)
        {
            switch (field.Kind)
            {
                case "scalar":
                {
                    string managed, get, set;
                    ScalarAccess(field, "BaseAddress + " + Hex(field.Offset), out managed, out get, out set);
                    return FieldBlock(
                        field.Native + " at offset " + Hex(field.Offset),
                        managed + " " + field.Name,
                        get,
                        set,
                        field.Docs,
                        field.Visibility ?? "public");
                }

                case "static":
                {
                    string managed, get, set;
                    ScalarAccess(field, Hex(field.Address), out managed, out get, out set);
                    return FieldBlock(
                        "static " + field.Native + " at " + Hex(field.Address),
                        "static " + managed + " " + field.Name,
                        get,
                        set,
                        field.Docs,
                        field.Visibility ?? "public");
                }

                case "vtable":
                case "pointer":
                {
                    var sb = new StringBuilder();
                    bool isPointer = string.Equals(field.Kind, "pointer", StringComparison.Ordinal);
                    if (isPointer)
                    {
                        sb.Append("        // PLACEHOLDER: Expose raw IntPtr\n");
                        sb.Append("        // ").Append(field.Type).Append(" at offset ").Append(Hex(field.Offset)).Append('\n');
                    }
                    AppendDocs(sb, field.Docs);
                    sb.Append("        ").Append(field.Visibility ?? "public").Append(" IntPtr ").Append(field.Name).Append("\n        {\n");
                    if (isPointer)
                    {
                        // Pointer fields hold the target address, not the address of the field.
                        sb.Append("            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => (IntPtr)Memory.ReadInt32(BaseAddress + ")
                            .Append(Hex(field.Offset)).Append(");\n");
                    }
                    else
                    {
                        // The vtable field is the object address: CallVirtualFunction reads the
                        // vtable pointer from there, so it must stay (BaseAddress + offset).
                        sb.Append("            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => (IntPtr)(BaseAddress + ")
                            .Append(Hex(field.Offset)).Append(");\n");
                    }
                    sb.Append("            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteInt32(BaseAddress + ")
                        .Append(Hex(field.Offset)).Append(", value.ToInt32());\n");
                    sb.Append("        }");
                    return sb.ToString();
                }

                case "object":
                {
                    return FieldBlock(
                        field.Type + " at offset " + Hex(field.Offset),
                        field.Type + " " + field.Name,
                        "new " + field.Type + "((IntPtr)BaseAddress + " + Hex(field.Offset) + ")",
                        "Memory.CopyRegion(BaseAddress + " + Hex(field.Offset) + ", value.BaseAddress, " + Hex(field.Size) + ")",
                        field.Docs);
                }

                case "struct":
                {
                    return FieldBlock(
                        field.Type + " at offset " + Hex(field.Offset),
                        field.Type + " " + field.Name,
                        "Memory.ReadStruct<" + field.Type + ">(BaseAddress + " + Hex(field.Offset) + ")",
                        "Memory.WriteStruct<" + field.Type + ">(BaseAddress + " + Hex(field.Offset) + ", value)",
                        field.Docs);
                }

                case "padding":
                {
                    return FieldBlock(
                        null,
                        "Span<byte> " + field.Name,
                        "Memory.GetSpan<byte>(BaseAddress + " + Hex(field.Offset) + ", " + field.Size + ")",
                        "Memory.WriteSpan<byte>(BaseAddress + " + Hex(field.Offset) + ", " + field.Size + ", value)",
                        field.Docs,
                        "private");
                }

                case "bitfield":
                {
                    var sb = new StringBuilder();
                    sb.Append("        // Beginning of bitfield ").Append(field.Native).Append("  Size: ").Append(field.Size).Append('\n');
                    sb.Append(string.Join("\n", field.Bits.Select(EmitBit)));
                    sb.Append("\n        // End of bitfield");
                    return sb.ToString();
                }

                case "union":
                {
                    var sb = new StringBuilder();
                    sb.Append("        // Beginning of union of [").Append(field.UnionOf).Append("]\n");
                    sb.Append(string.Join("\n", field.Members.Select(EmitField)));
                    sb.Append("\n        // End of union");
                    return sb.ToString();
                }

                case "array":
                    return EmitArray(field);

                case "comment":
                    return "        // " + field.Text;

                default:
                    throw new InvalidOperationException("kind de campo desconocido: " + field.Kind);
            }
        }

        private static string EmitBit(FieldSpec bit)
        {
            var sb = new StringBuilder();
            sb.Append("        public ").Append(bit.Bool ? "bool" : "byte").Append(' ').Append(bit.Name).Append("\n        {\n");
            if (bit.Bool)
            {
                sb.Append("            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadBit(BaseAddress + ")
                    .Append(Hex(bit.Offset)).Append(", ").Append(bit.Bit).Append(");\n");
                sb.Append("            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteBit(BaseAddress + ")
                    .Append(Hex(bit.Offset)).Append(", ").Append(bit.Bit).Append(", value);\n");
            }
            else
            {
                sb.Append("            [MethodImpl(MethodImplOptions.AggressiveInlining)] get => Memory.ReadBitsInt8(BaseAddress + ")
                    .Append(Hex(bit.Offset)).Append(", ").Append(bit.Bit).Append(", ").Append(bit.Width).Append(");\n");
                sb.Append("            [MethodImpl(MethodImplOptions.AggressiveInlining)] set => Memory.WriteBitsInt8(BaseAddress + ")
                    .Append(Hex(bit.Offset)).Append(", ").Append(bit.Bit).Append(", ").Append(bit.Width).Append(", value);\n");
            }

            sb.Append("        }");
            return sb.ToString();
        }

        private static string EmitArray(FieldSpec field)
        {
            string managed = field.Managed ?? ManagedType(field.Native);
            string size = string.IsNullOrEmpty(field.Size) ? "1" : Hex(field.Size).Substring(2);
            string stride = size == "1" ? " + index" : " + index * " + size;
            int last = field.Count - 1;
            var sb = new StringBuilder();

            sb.Append("        // ").Append(field.Native).Append('[').Append(field.Count).Append("] at offset ")
                .Append(Hex(field.Offset));
            if (!string.IsNullOrEmpty(field.Suffix))
                sb.Append(' ').Append(field.Suffix);
            sb.Append('\n');
            AppendDocs(sb, field.Docs);

            sb.Append("        public ").Append(managed).Append(' ').Append(field.Getter).Append("(int index)\n        {\n");
            sb.Append("            if (index < 0 || index >= ").Append(field.Count).Append(")\n");
            sb.Append("                throw new ArgumentOutOfRangeException(nameof(index), \"")
                .Append(field.ErrorName ?? field.Name).Append(" has ").Append(field.Count).Append(" slots (0..").Append(last).Append(").\");\n");
            sb.Append("            return Memory.").Append(ReadOp(field.Native)).Append("(BaseAddress + ")
                .Append(Hex(field.Offset)).Append(stride).Append(");\n");
            sb.Append("        }");

            if (!string.IsNullOrEmpty(field.Setter))
            {
                sb.Append("\n\n");
                sb.Append("        /// <summary>").Append(field.SetterDoc ?? "Writes one slot.").Append("</summary>\n");
                sb.Append("        public void ").Append(field.Setter).Append("(int index, ").Append(managed).Append(" value)\n        {\n");
                sb.Append("            if (index < 0 || index >= ").Append(field.Count).Append(")\n");
                sb.Append("                throw new ArgumentOutOfRangeException(nameof(index), \"")
                    .Append(field.ErrorName ?? field.Name).Append(" has ").Append(field.Count).Append(" slots (0..").Append(last).Append(").\");\n");
                sb.Append("            Memory.").Append(WriteOp(field.Native)).Append("(BaseAddress + ")
                    .Append(Hex(field.Offset)).Append(stride).Append(", value);\n");
                sb.Append("        }");
            }

            return sb.ToString();
        }

        private static string EmitMethods(TypeSpec spec)
        {
            var sb = new StringBuilder();
            sb.Append("using System;\nusing System.Runtime.CompilerServices;\nusing System.Runtime.InteropServices;\nusing EasyHook;\n\n");
            sb.Append("namespace GTABridge.ViceCity\n{\n");
            sb.Append("    public partial class ").Append(spec.Name).Append("\n    {\n");
            sb.Append("        public ").Append(spec.HookNew ? "new " : "").Append("static class Hook\n        {\n");

            var hooks = spec.Members
                .Where(m => m.Kind == "method" && m.Hook != false)
                .Select(m => "            public static LocalHook " + m.Name + "(" + spec.Name + "__" + m.Name +
                             " functionDelegate) => Memory.Hook((IntPtr)" + Hex(m.Address) + ", functionDelegate);");
            sb.Append(string.Join("\n\n", hooks));
            sb.Append("\n        }\n\n");

            sb.Append(string.Join("\n\n", spec.Members.Select(m => EmitMember(spec, m))));
            sb.Append("\n    }\n}\n");
            return sb.ToString();
        }

        private static string EmitMember(TypeSpec spec, MemberSpec member)
        {
            switch (member.Kind)
            {
                case "vtable":
                    return EmitVtable(spec, member);
                case "method":
                    return EmitNative(spec, member);
                case "partial":
                    return EmitPartial(member);
                default:
                    throw new InvalidOperationException("kind de miembro desconocido: " + member.Kind);
            }
        }

        private static string NativeSignature(MemberSpec member) =>
            member.Name + "(" + string.Join(", ", member.Params.Select(p => p.Native + " " + p.Name)) + ")";

        private static string EmitVtable(TypeSpec spec, MemberSpec member)
        {
            bool wrapReturn = !string.IsNullOrEmpty(member.WrapReturn);
            string ret = member.ManagedReturn ?? (wrapReturn ? member.WrapReturn : ManagedType(member.Return ?? "void"));
            string delegateRet = wrapReturn ? "IntPtr" : ret;
            string delegateName = spec.Name + "__" + member.Name;
            // The native `this` is the object pointer (BaseAddress), never the managed wrapper:
            // a delegate parameter typed as the wrapper class makes the CLR marshal the address
            // of the managed object instead (the pickup crash: Eip=0x489360, Ecx=managed object).
            var delegateParams = new List<string> { "IntPtr thisArg" };
            delegateParams.AddRange(member.Params.Select(p => ManagedParam(p, true)));
            var publicParams = member.Params.Select(p => ManagedParam(p, false)).ToList();
            var callArgs = new List<string> { "(IntPtr)BaseAddress" };
            callArgs.AddRange(member.Params.Select(CallArg));
            string call = "Memory.CallVirtualFunction<" + delegateName + ">(_vtable.ToInt32(), " +
                member.Index + ")(" + string.Join(", ", callArgs) + ")";

            var sb = new StringBuilder();
            sb.Append("        // VTable method: ").Append(NativeSignature(member)).Append('\n');
            sb.Append("        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]\n");
            sb.Append("        public delegate ").Append(delegateRet).Append(' ').Append(delegateName)
                .Append('(').Append(string.Join(", ", delegateParams)).Append(");\n");
            sb.Append("        public ").Append(ret).Append(' ').Append(member.Name)
                .Append('(').Append(string.Join(", ", publicParams)).Append(")\n        {\n");
            if (wrapReturn)
            {
                sb.Append("            IntPtr __result = ").Append(call).Append(";\n");
                sb.Append("            return __result != IntPtr.Zero ? new ").Append(member.WrapReturn)
                    .Append("(__result) : null;\n");
            }
            else
            {
                sb.Append("            ").Append(ret == "void" ? "" : "return ").Append(call).Append(";\n");
            }
            sb.Append("        }");
            return sb.ToString();
        }

        private static string EmitNative(TypeSpec spec, MemberSpec member)
        {
            string convention = member.Convention ?? "ThisCall";
            bool thisCall = string.Equals(convention, "ThisCall", StringComparison.OrdinalIgnoreCase);
            bool wrapReturn = !string.IsNullOrEmpty(member.WrapReturn);
            string ret = member.ManagedReturn ?? (wrapReturn ? member.WrapReturn : ManagedType(member.Return ?? "void"));
            string delegateRet = wrapReturn ? "IntPtr" : ret;
            string delegateName = spec.Name + "__" + member.Name;
            string callName = "Call_" + delegateName;

            var delegateParams = new List<string>();
            if (thisCall)
                delegateParams.Add("IntPtr thisArg");
            delegateParams.AddRange(member.Params.Select(p => ManagedParam(p, true)));

            var publicParams = member.Params.Select(p => ManagedParam(p, false)).ToList();
            var callArgs = new List<string>();
            if (thisCall)
                callArgs.Add("(IntPtr)BaseAddress");
            callArgs.AddRange(member.Params.Select(CallArg));
            string call = callName + "(" + string.Join(", ", callArgs) + ")";

            var sb = new StringBuilder();
            sb.Append("        // Method: ").Append(NativeSignature(member)).Append('\n');
            sb.Append("        [UnmanagedFunctionPointer(CallingConvention.").Append(convention).Append(")]\n");
            sb.Append("        public delegate ").Append(delegateRet).Append(' ').Append(delegateName)
                .Append('(').Append(string.Join(", ", delegateParams)).Append(");\n");
            // The delegate is bound on first use, not in a field initializer: a field
            // initializer runs as soon as the type is touched, and Marshal.GetDelegateForFunctionPointer
            // against an unmapped game address faults outside gta-vc.exe (test host, Studio,
            // preview). A lazy property keeps the wrapper type safe to touch.
            sb.Append("        private static ").Append(delegateName).Append(' ').Append(callName).Append("Storage;\n");
            sb.Append("        private static ").Append(delegateName).Append(' ').Append(callName).Append(" =>\n");
            sb.Append("            ").Append(callName).Append("Storage ?? (").Append(callName).Append("Storage = Memory.CallFunction<")
                .Append(delegateName).Append(">(").Append(Hex(member.Address)).Append("));\n");
            sb.Append("        public ").Append(thisCall ? "" : "static ").Append(ret).Append(' ').Append(member.Name)
                .Append('(').Append(string.Join(", ", publicParams)).Append(")\n        {\n");
            if (wrapReturn)
            {
                sb.Append("            IntPtr __result = ").Append(call).Append(";\n");
                sb.Append("            return __result != IntPtr.Zero ? new ").Append(member.WrapReturn)
                    .Append("(__result) : null;\n");
            }
            else
            {
                sb.Append("            ").Append(ret == "void" ? "" : "return ").Append(call).Append(";\n");
            }
            sb.Append("        }");
            return sb.ToString();
        }

        private static string EmitPartial(MemberSpec member)
        {
            string ret = member.ManagedReturn ?? ManagedType(member.Return ?? "void");
            var sb = new StringBuilder();
            sb.Append("        // Partial method: ").Append(member.Name).Append("()\n");
            sb.Append("        public ").Append(ret).Append(' ').Append(member.Name).Append("()\n        {\n");
            sb.Append("            return ").Append(member.Impl).Append('(').Append(Hex(member.Offset)).Append(");\n");
            sb.Append("        }");
            return sb.ToString();
        }

        private static string ManagedParam(ParamSpec param, bool forDelegate)
        {
            if (!string.IsNullOrEmpty(param.Wrap))
                return (forDelegate ? "IntPtr" : param.Wrap) + " " + param.Name;
            string type = param.Managed ?? ManagedType(param.Native);
            return type + " " + param.Name;
        }

        private static string CallArg(ParamSpec param)
        {
            if (!string.IsNullOrEmpty(param.Wrap))
                return "(IntPtr)" + param.Name + ".BaseAddress";
            if (param.Native.EndsWith('&'))
                return "ref " + param.Name;
            return param.Name;
        }
    }
}
