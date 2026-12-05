using GTABridge;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The pure half of <see cref="GameMouse"/>: per-frame delta and button edges. It never
    /// touches game memory, so it runs in CI without gta-vc.exe.
    /// </summary>
    public class MouseTests
    {
        [Fact]
        public void FirstSampleHasNoDelta()
        {
            var tracker = new MouseStateTracker();

            tracker.Update(new MouseSnapshot { X = 100f, Y = 50f });

            Assert.Equal(0f, tracker.DeltaX);
            Assert.Equal(0f, tracker.DeltaY);
        }

        [Fact]
        public void DeltaIsTheMovementOfTheFrame()
        {
            var tracker = new MouseStateTracker();

            tracker.Update(new MouseSnapshot { X = 100f, Y = 50f });
            tracker.Update(new MouseSnapshot { X = 110f, Y = 45f });

            Assert.Equal(10f, tracker.DeltaX);
            Assert.Equal(-5f, tracker.DeltaY);
        }

        [Fact]
        public void ResetDropsTheJumpOfARecenter()
        {
            var tracker = new MouseStateTracker();

            tracker.Update(new MouseSnapshot { X = 10f, Y = 10f });
            tracker.Update(new MouseSnapshot { X = 200f, Y = 200f });
            Assert.Equal(190f, tracker.DeltaX);

            tracker.Reset(200f, 200f);
            tracker.Update(new MouseSnapshot { X = 201f, Y = 200f });

            Assert.Equal(1f, tracker.DeltaX);
            Assert.Equal(0f, tracker.DeltaY);
        }

        [Fact]
        public void JustPressedAndJustReleasedLastOneFrame()
        {
            var tracker = new MouseStateTracker();

            tracker.Update(new MouseSnapshot { Left = false });
            Assert.False(tracker.IsDown(MouseButton.Left));

            tracker.Update(new MouseSnapshot { Left = true });
            Assert.True(tracker.IsDown(MouseButton.Left));
            Assert.True(tracker.JustPressed(MouseButton.Left));
            Assert.False(tracker.JustReleased(MouseButton.Left));

            tracker.Update(new MouseSnapshot { Left = true });
            Assert.False(tracker.JustPressed(MouseButton.Left));
            Assert.False(tracker.JustReleased(MouseButton.Left));

            tracker.Update(new MouseSnapshot { Left = false });
            Assert.False(tracker.IsDown(MouseButton.Left));
            Assert.False(tracker.JustPressed(MouseButton.Left));
            Assert.True(tracker.JustReleased(MouseButton.Left));
        }

        [Fact]
        public void WheelGesturesAreEdgesLikeButtons()
        {
            var tracker = new MouseStateTracker();

            tracker.Update(new MouseSnapshot { WheelUp = false });
            tracker.Update(new MouseSnapshot { WheelUp = true });
            Assert.True(tracker.JustPressed(MouseButton.WheelUp));

            tracker.Update(new MouseSnapshot { WheelUp = false });
            Assert.True(tracker.JustReleased(MouseButton.WheelUp));
            Assert.False(tracker.JustPressed(MouseButton.WheelDown));
        }

        [Fact]
        public void EveryButtonMapsToItsOwnField()
        {
            var tracker = new MouseStateTracker();

            tracker.Update(new MouseSnapshot
            {
                Left = true,
                Right = true,
                Middle = true,
                WheelUp = true,
                WheelDown = true,
                X1 = true,
                X2 = true
            });

            for (int i = 0; i < 7; i++)
                Assert.True(tracker.IsDown((MouseButton)i), "button " + (MouseButton)i);
        }

        [Fact]
        public void ButtonsAreIndependent()
        {
            var tracker = new MouseStateTracker();

            tracker.Update(new MouseSnapshot());
            tracker.Update(new MouseSnapshot { Right = true, X1 = true });

            Assert.True(tracker.JustPressed(MouseButton.Right));
            Assert.True(tracker.JustPressed(MouseButton.X1));
            Assert.False(tracker.JustPressed(MouseButton.Left));
            Assert.False(tracker.JustPressed(MouseButton.X2));
        }
    }
}
