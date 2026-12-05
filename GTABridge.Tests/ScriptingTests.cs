using System;
using System.Linq;
using System.Reflection;
using System.Text;
using GTABridge;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Encoding of the SCM parameters (the bytecode the game reads). Every tag here was
    /// derived from the VC 1.0 EN disassembly; a wrong tag silently changes the meaning of
    /// a command instead of failing, so it has to be pinned.
    /// </summary>
    public class ScriptingTests
    {
        private static readonly MethodInfo BuildCommand = typeof(Scripting).GetMethod(
            "BuildCommand", BindingFlags.NonPublic | BindingFlags.Static);

        private static byte[] Build(short opcode, params object[] args)
        {
            Assert.NotNull(BuildCommand);
            try
            {
                return (byte[])BuildCommand.Invoke(null, new object[] { opcode, args });
            }
            catch (TargetInvocationException tie)
            {
                throw tie.InnerException;
            }
        }

        [Fact]
        public void OpcodeIsLittleEndian()
        {
            byte[] command = Build(0x01B6, (byte)5);

            Assert.Equal(4, command.Length);
            Assert.Equal(0xB6, command[0]);
            Assert.Equal(0x01, command[1]);
        }

        [Fact]
        public void PrimitiveTagsMatchTheGame()
        {
            byte[] command = Build(0x0001, 42);
            Assert.Equal(0x01, command[2]);
            Assert.Equal(42, BitConverter.ToInt32(command, 3));

            command = Build(0x0001, 1.5f);
            Assert.Equal(0x06, command[2]);
            Assert.Equal(1.5f, BitConverter.ToSingle(command, 3));

            command = Build(0x0001, (byte)5);
            Assert.Equal(0x04, command[2]);
            Assert.Equal(5, command[3]);

            // bool used to throw InvalidCastException; it is encoded as the 1-byte tag.
            command = Build(0x0001, true);
            Assert.Equal(0x04, command[2]);
            Assert.Equal(1, command[3]);

            command = Build(0x0001, (short)-2);
            Assert.Equal(0x05, command[2]);
            Assert.Equal(-2, BitConverter.ToInt16(command, 3));
        }

        [Fact]
        public void VariableAndStringArguments()
        {
            byte[] command = Build(0x0001, new GlobalVar(0x1234));
            Assert.Equal(0x02, command[2]);
            Assert.Equal(0x34, command[3]);
            Assert.Equal(0x12, command[4]);

            command = Build(0x0001, new LocalVar(3));
            Assert.Equal(0x03, command[2]);
            Assert.Equal(3, BitConverter.ToUInt16(command, 3));

            // Script strings are 8 raw bytes, no tag, truncated to 7 characters + NUL.
            command = Build(0x0001, new ScriptString("Bridge"));
            Assert.Equal(10, command.Length);
            Assert.Equal(Encoding.ASCII.GetBytes("Bridge"), new ArraySegment<byte>(command, 2, 6).ToArray());
            Assert.Equal(0, command[2 + 6]);
            Assert.Equal(0, command[2 + 7]);

            command = Build(0x0001, new ScriptString("1234567890"));
            Assert.Equal("1234567", Encoding.ASCII.GetString(command, 2, 7));
            Assert.Equal(0, command[2 + 7]);
        }

        [Fact]
        public void UnsupportedArgumentsAreRejected()
        {
            Assert.Throws<NotSupportedException>(() => Build(0x0001, "text"));
            Assert.Throws<ArgumentNullException>(() => Build(0x0001, new object[] { null }));
        }
    }
}
