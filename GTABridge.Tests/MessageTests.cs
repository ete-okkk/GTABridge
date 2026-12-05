using System;
using System.Text;
using GTABridge;
using GTABridge.ViceCity;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// <see cref="CMessages.PinMessage"/> is the safe half of the wrapper (rule 10): it must
    /// copy the text to a persistent native buffer and never hand the game a temporary .NET
    /// string pointer. These tests only touch <c>PinMessage</c>, so they never call a native
    /// function and can run outside <c>gta-vc.exe</c>.
    /// </summary>
    public class MessageTests
    {
        [Fact]
        public void PinMessageWritesNullTerminatedUtf16()
        {
            IntPtr buffer = CMessages.PinMessage("Hola, Vice City");

            Assert.NotEqual(IntPtr.Zero, buffer);
            Assert.Equal("Hola, Vice City", Memory.ReadUnicodeString(buffer));

            // The terminator must be a real zero word right after the text.
            int bytes = Encoding.Unicode.GetByteCount("Hola, Vice City");
            Assert.Equal(0, Memory.ReadInt16(buffer.ToInt32() + bytes));
        }

        [Fact]
        public void PinMessageNullIsEmpty()
        {
            IntPtr buffer = CMessages.PinMessage(null);

            Assert.NotEqual(IntPtr.Zero, buffer);
            Assert.Equal(string.Empty, Memory.ReadUnicodeString(buffer));
        }

        [Fact]
        public void ConsecutivePinsUseDifferentBuffersAndKeepContent()
        {
            IntPtr first = CMessages.PinMessage("primero");
            IntPtr second = CMessages.PinMessage("segundo");

            Assert.NotEqual(first, second);
            // A later pin must not overwrite an earlier one: the game reads them several
            // frames later, so both pointers have to stay valid.
            Assert.Equal("primero", Memory.ReadUnicodeString(first));
            Assert.Equal("segundo", Memory.ReadUnicodeString(second));
        }

        [Fact]
        public void PinMessageTruncatesToMaxLength()
        {
            string longText = new string('x', CMessages.MaxMessageLength + 500);

            IntPtr buffer = CMessages.PinMessage(longText);
            string stored = Memory.ReadUnicodeString(buffer);

            Assert.Equal(CMessages.MaxMessageLength, stored.Length);
            Assert.Equal(new string('x', CMessages.MaxMessageLength), stored);
        }

        [Fact]
        public void RingWrapsWithoutLosingTheFirstSlots()
        {
            // One full turn of the ring (the 31 slots after the first) must not corrupt the
            // message that is still being displayed.
            IntPtr first = CMessages.PinMessage("inicio");
            IntPtr[] later = new IntPtr[31];
            for (int i = 0; i < later.Length; i++)
                later[i] = CMessages.PinMessage("vuelta " + i);

            Assert.Equal("inicio", Memory.ReadUnicodeString(first));
            Assert.Equal("vuelta 0", Memory.ReadUnicodeString(later[0]));
            Assert.Equal("vuelta 30", Memory.ReadUnicodeString(later[30]));
        }
    }
}
