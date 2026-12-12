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
        public void TopCenterCentersHorizontallyAtTheTopMargin()
        {
            Point point = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.TopCenter, 24);

            Assert.Equal(new Point(350, 224), point);
        }

        [Fact]
        public void BottomCenterCentersHorizontallyAtTheBottomMargin()
        {
            Point point = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.BottomCenter, 24);

            Assert.Equal(new Point(350, 626), point);
        }

        [Fact]
        public void CenterCentersInTheClientArea()
        {
            Point point = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.Center, 24);

            Assert.Equal(new Point(350, 425), point);
        }

        [Fact]
        public void CenterIgnoresTheMarginWhenTheWindowFits()
        {
            Point tight = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.Center, 0);
            Point wide = UiWindow<Form>.CornerPosition(Client, Window, UiCorner.Center, 200);

            Assert.Equal(tight, wide);
        }

        [Fact]
        public void OffsetMovesTheCenteredWindow()
        {
            Point point = UiWindow<Form>.ResolvePosition(Client, Window, UiCorner.Center, 24,
                null, new Point(10, -10));

            Assert.Equal(new Point(360, 415), point);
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
        public void PositionIsTakenFromTheClientOrigin()
        {
            Point point = UiWindow<Form>.ResolvePosition(Client, Window, UiCorner.TopLeft, 24,
                new Point(50, 60), Point.Empty);

            Assert.Equal(new Point(150, 260), point);
        }

        [Fact]
        public void PositionOverridesTheCornerTheMarginAndTheOffset()
        {
            Point point = UiWindow<Form>.ResolvePosition(Client, Window, UiCorner.BottomRight, 24,
                new Point(10, 20), new Point(500, 500));

            Assert.Equal(new Point(110, 220), point);
        }

        [Fact]
        public void OffsetShiftsTheCornerAnchor()
        {
            Point point = UiWindow<Form>.ResolvePosition(Client, Window, UiCorner.BottomRight, 24,
                null, new Point(-8, -6));

            Assert.Equal(new Point(568, 620), point);
        }

        [Fact]
        public void WithoutPositionOrOffsetTheCornerIsUsed()
        {
            Point point = UiWindow<Form>.ResolvePosition(Client, Window, UiCorner.TopLeft, 24,
                null, Point.Empty);

            Assert.Equal(new Point(124, 224), point);
        }

        [Fact]
        public void PositionAndOffsetAreStored()
        {
            try
            {
                UiWindow<Form>.Position = new Point(12, 34);
                UiWindow<Form>.Offset = new Point(-5, 6);

                Assert.Equal(new Point(12, 34), UiWindow<Form>.Position.Value);
                Assert.Equal(new Point(-5, 6), UiWindow<Form>.Offset);
            }
            finally
            {
                UiWindow<Form>.Position = null;
                UiWindow<Form>.Offset = Point.Empty;
            }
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
        public void TheBackgroundOpacityIsClamped()
        {
            try
            {
                UiWindow<Form>.BackgroundOpacity = -0.5;
                Assert.Equal(0, UiWindow<Form>.BackgroundOpacity);

                UiWindow<Form>.BackgroundOpacity = 1.5;
                Assert.Equal(1, UiWindow<Form>.BackgroundOpacity);

                UiWindow<Form>.BackgroundOpacity = double.NaN;
                Assert.Equal(0, UiWindow<Form>.BackgroundOpacity);

                UiWindow<Form>.BackgroundOpacity = 0.6;
                Assert.Equal(0.6, UiWindow<Form>.BackgroundOpacity);
            }
            finally
            {
                UiWindow<Form>.BackgroundOpacity = 0;
            }
        }

        [Fact]
        public void TheDefaultsAreAnInteractiveWindowInTheTopLeftCorner()
        {
            Assert.Equal(24, UiWindow<Form>.Margin);
            Assert.Equal(UiCorner.TopLeft, UiWindow<Form>.Corner);
            Assert.Null(UiWindow<Form>.Position);
            Assert.Equal(Point.Empty, UiWindow<Form>.Offset);
            Assert.False(UiWindow<Form>.ClickThrough);
            Assert.True(UiWindow<Form>.FreezePlayer);
            Assert.False(UiWindow<Form>.ProtectPlayer);
            Assert.Equal(0, UiWindow<Form>.BackgroundOpacity);
            Assert.Equal(Color.Black, UiWindow<Form>.BackgroundColor);
            Assert.False(UiWindow<Form>.IsOpen);
        }

        [Fact]
        public void NullActionsAreIgnored()
        {
            UiWindow<Form>.RunInGame(null);
            UiWindow<Form>.Post(null);
        }

        [Theory]
        [InlineData(true, false, true)]
        [InlineData(true, true, false)]
        [InlineData(false, false, false)]
        [InlineData(false, true, false)]
        public void TheWindowHidesWhenTheGameIsMinimizedOrHidden(bool visible, bool iconic,
            bool expected)
        {
            Assert.Equal(expected, UiWindow<Form>.GameIsVisible(visible, iconic));
        }
    }
}
