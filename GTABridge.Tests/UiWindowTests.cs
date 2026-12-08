using System.Drawing;
using System.Windows.Forms;
using GTABridge.Gameplay;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Pure parts of <see cref="UiWindow{TForm}"/>: where the window lands inside the game's
    /// client area and the defaults of the configuration. Opening the window needs the game
    /// (it reads the player and enters <c>UiMode</c>), so that half is validated in game.
    /// </summary>
    public class UiWindowTests
    {
        private static readonly Rectangle Client = new Rectangle(100, 200, 800, 600);
        private static readonly Size Window = new Size(300, 150);

        [Fact]
        public void TopLeftIsTheClientOriginPlusTheMargin()
        {
            Point point = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.TopLeft, 24);

            Assert.Equal(new Point(124, 224), point);
        }

        [Fact]
        public void TopRightSubtractsTheWindowWidth()
        {
            Point point = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.TopRight, 24);

            Assert.Equal(new Point(576, 224), point);
        }

        [Fact]
        public void BottomLeftSubtractsTheWindowHeight()
        {
            Point point = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.BottomLeft, 24);

            Assert.Equal(new Point(124, 626), point);
        }

        [Fact]
        public void BottomRightSubtractsBoth()
        {
            Point point = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.BottomRight, 24);

            Assert.Equal(new Point(576, 626), point);
        }

        [Fact]
        public void AZeroMarginSitsOnTheCorner()
        {
            Point point = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.TopLeft, 0);

            Assert.Equal(new Point(100, 200), point);
        }

        [Fact]
        public void AWindowBiggerThanTheClientIsPinnedInsideIt()
        {
            Rectangle small = new Rectangle(0, 0, 100, 100);

            Point point = UiWindow<Form>.CornerPosition(small, new Size(300, 150),
                UiCorner.BottomRight, 8);

            Assert.Equal(new Point(8, 8), point);
        }

        [Fact]
        public void ANegativeMarginIsTreatedAsZero()
        {
            Point point = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.TopLeft, -50);

            Assert.Equal(new Point(100, 200), point);
        }

        [Fact]
        public void TheMarginPropertyClampsNegatives()
        {
            try
            {
                UiWindow<Form>.Margin = -10;

                Assert.Equal(0, UiWindow<Form>.Margin);
            }
            finally
            {
                UiWindow<Form>.Margin = 24;
            }
        }

        [Fact]
        public void TheDefaultsAreAnInteractiveWindowInTheTopLeftCorner()
        {
            Assert.Equal(24, UiWindow<Form>.Margin);
            Assert.Equal(UiCorner.TopLeft, UiWindow<Form>.Corner);
            Assert.False(UiWindow<Form>.ClickThrough);
            Assert.True(UiWindow<Form>.ControlPlayer);
            Assert.False(UiWindow<Form>.IsOpen);
        }

        [Fact]
        public void NullActionsAreIgnored()
        {
            UiWindow<Form>.RunInGame(null);
            UiWindow<Form>.Post(null);
        }
    }
}
