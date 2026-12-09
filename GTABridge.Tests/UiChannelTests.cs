using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;
using GTABridge.Gameplay;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The typed bridge between the game thread and the window thread:
    /// <see cref="UiChannel{T}"/> (data, game to window) and
    /// <see cref="UiWindow{TForm}.InvokeInGame{T}(Func{T},int)"/> (work with a result, window to
    /// game). Opening the real window needs the game, so these tests exercise the plumbing
    /// with <see cref="UiWindow{TForm}.Tick()"/>, which is safe with no window open.
    /// </summary>
    public class UiChannelTests
    {
        // Own form type: the channel registry and the queues are static per UiWindow<TForm>, so
        // this keeps the state of the other UiWindow tests out.
        private sealed class TestForm : Form
        {
        }

        [Fact]
        public void SendKeepsTheLatestValueAndQueuesInOrder()
        {
            UiChannel<int> channel = UiWindow<TestForm>.Channel<int>("order");
            channel.Clear();

            channel.Send(1);
            channel.Send(2);
            channel.Send(3);

            Assert.True(channel.HasValue);
            Assert.Equal(3, channel.Last);
            Assert.Equal(3, channel.Pending);

            int value;
            Assert.True(channel.TryReceive(out value));
            Assert.Equal(1, value);
            Assert.True(channel.TryReceive(out value));
            Assert.Equal(2, value);
            Assert.True(channel.TryReceive(out value));
            Assert.Equal(3, value);
            Assert.False(channel.TryReceive(out value));
        }

        [Fact]
        public void TheSameNameReturnsTheSameChannel()
        {
            UiChannel<int> first = UiWindow<TestForm>.Channel<int>("same");
            UiChannel<int> second = UiWindow<TestForm>.Channel<int>("same");

            Assert.Same(first, second);
            Assert.Equal("same", first.Name);
        }

        [Fact]
        public void TheNameDefaultsToTheTypeName()
        {
            UiChannel<string> channel = UiWindow<TestForm>.Channel<string>();

            Assert.Equal(typeof(string).Name, channel.Name);
        }

        [Fact]
        public void ANameReusedWithAnotherTypeThrows()
        {
            UiWindow<TestForm>.Channel<int>("mixed");

            Assert.Throws<InvalidOperationException>(
                () => UiWindow<TestForm>.Channel<string>("mixed"));
        }

        [Fact]
        public void AnEmptyNameThrows()
        {
            Assert.Throws<ArgumentException>(() => UiWindow<TestForm>.Channel<int>(string.Empty));
            Assert.Throws<ArgumentException>(() => UiWindow<TestForm>.Channel<int>(null));
        }

        [Fact]
        public void DeliverRaisesReceivedInOrderAndDrainsTheQueue()
        {
            UiChannel<int> channel = UiWindow<TestForm>.Channel<int>("deliver");
            channel.Clear();

            List<int> received = new List<int>();
            Action<int> handler = delegate (int value) { received.Add(value); };
            channel.Received += handler;

            try
            {
                channel.Send(10);
                channel.Send(20);
                channel.Deliver();

                Assert.Equal(new[] { 10, 20 }, received);
                Assert.Equal(0, channel.Pending);
            }
            finally
            {
                channel.Received -= handler;
            }
        }

        [Fact]
        public void ValuesSentBeforeSubscribingAreDeliveredAfter()
        {
            UiChannel<int> channel = UiWindow<TestForm>.Channel<int>("late");
            channel.Clear();
            channel.Send(7);

            List<int> received = new List<int>();
            Action<int> handler = delegate (int value) { received.Add(value); };
            channel.Received += handler;

            try
            {
                channel.Deliver();

                Assert.Equal(new[] { 7 }, received);
            }
            finally
            {
                channel.Received -= handler;
            }
        }

        [Fact]
        public void OneBrokenHandlerDoesNotStopTheOthers()
        {
            UiChannel<int> channel = UiWindow<TestForm>.Channel<int>("broken");
            channel.Clear();

            int calls = 0;
            Action<int> broken = delegate { throw new InvalidOperationException("broken handler"); };
            Action<int> counter = delegate { calls++; };

            channel.Received += broken;
            channel.Received += counter;

            try
            {
                channel.Send(1);
                channel.Deliver();

                Assert.Equal(1, calls);
            }
            finally
            {
                channel.Received -= broken;
                channel.Received -= counter;
            }
        }

        [Fact]
        public void DiscardDropsTheQueueButKeepsTheLastValue()
        {
            UiChannel<int> channel = UiWindow<TestForm>.Channel<int>("discard");
            channel.Clear();
            channel.Send(7);

            channel.Discard();

            Assert.Equal(0, channel.Pending);
            Assert.Equal(7, channel.Last);
            Assert.True(channel.HasValue);
        }

        [Fact]
        public void FullChannelDropsTheOldestValue()
        {
            UiChannel<int> channel = UiWindow<TestForm>.Channel<int>("full");
            channel.Clear();

            for (int i = 1; i <= UiChannel<int>.MaxPending + 44; i++)
                channel.Send(i);

            Assert.Equal(UiChannel<int>.MaxPending, channel.Pending);

            int first;
            Assert.True(channel.TryReceive(out first));
            Assert.Equal(45, first);
        }

        [Fact]
        public void InvokeInGameRunsOnTheThreadThatTicks()
        {
            TestSupport.SetGameThread(-1);
            try
            {
                int ranOn = 0;
                int result = 0;
                bool ran = false;

                Thread window = new Thread(delegate ()
                {
                    ran = UiWindow<TestForm>.TryInvokeInGame(
                        delegate
                        {
                            ranOn = Thread.CurrentThread.ManagedThreadId;
                            return 42;
                        },
                        out result,
                        5000);
                });
                window.Start();

                while (window.IsAlive)
                {
                    UiWindow<TestForm>.Tick();
                    Thread.Sleep(1);
                }

                window.Join();

                Assert.True(ran);
                Assert.Equal(42, result);
                Assert.Equal(Thread.CurrentThread.ManagedThreadId, ranOn);
            }
            finally
            {
                TestSupport.SetGameThread(0);
            }
        }

        [Fact]
        public void InvokeInGameRethrowsTheGameExceptionOnTheCaller()
        {
            TestSupport.SetGameThread(-1);
            try
            {
                Exception caught = null;

                Thread window = new Thread(delegate ()
                {
                    try
                    {
                        UiWindow<TestForm>.InvokeInGame<int>(
                            delegate { throw new InvalidOperationException("boom"); });
                    }
                    catch (Exception ex)
                    {
                        caught = ex;
                    }
                });
                window.Start();

                while (window.IsAlive)
                {
                    UiWindow<TestForm>.Tick();
                    Thread.Sleep(1);
                }

                window.Join();

                Assert.IsType<InvalidOperationException>(caught);
                Assert.Equal("boom", caught.Message);
            }
            finally
            {
                TestSupport.SetGameThread(0);
            }
        }

        [Fact]
        public void InvokeInGameTimesOutWhenNobodyTicks()
        {
            TestSupport.SetGameThread(-1);
            try
            {
                int result;
                bool ran = UiWindow<TestForm>.TryInvokeInGame(delegate { return 1; }, out result, 50);

                Assert.False(ran);
                Assert.Equal(0, result);
            }
            finally
            {
                TestSupport.SetGameThread(0);
            }
        }

        [Fact]
        public void InvokeInGameRunsInlineOnTheGameThread()
        {
            TestSupport.SetGameThread(Thread.CurrentThread.ManagedThreadId);
            try
            {
                int ranOn = 0;
                int result = UiWindow<TestForm>.InvokeInGame(
                    delegate
                    {
                        ranOn = Thread.CurrentThread.ManagedThreadId;
                        return 9;
                    },
                    5000);

                Assert.Equal(9, result);
                Assert.Equal(Thread.CurrentThread.ManagedThreadId, ranOn);
            }
            finally
            {
                TestSupport.SetGameThread(0);
            }
        }

        [Fact]
        public void TryInvokeInGameReturnsTrueWhenTheActionRan()
        {
            TestSupport.SetGameThread(Thread.CurrentThread.ManagedThreadId);
            try
            {
                int calls = 0;

                Assert.True(UiWindow<TestForm>.TryInvokeInGame(delegate { calls++; }, 5000));
                Assert.Equal(1, calls);
            }
            finally
            {
                TestSupport.SetGameThread(0);
            }
        }
    }
}
