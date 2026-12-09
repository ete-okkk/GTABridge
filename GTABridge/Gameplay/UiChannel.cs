using System;
using System.Collections.Generic;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Typed one-way channel between the game thread and the window thread of a
    /// <see cref="UiWindow{TForm}"/>.
    ///
    /// <para>
    /// It removes the need to write a form method with a huge signature (one parameter per
    /// value): the mod declares the channel once, sends a whole object through it and the form
    /// subscribes to <see cref="Received"/> with the type it already knows. The handler runs on
    /// the window thread, so it can touch the controls directly.
    /// </para>
    ///
    /// <code>
    /// // Plugin.cs (game thread)
    /// UiWindow&lt;MenuForm&gt;.Channel&lt;Snapshot&gt;().Send(new Snapshot(health, money));
    ///
    /// // MenuForm.cs (window thread)
    /// public MenuForm()
    /// {
    ///     InitializeComponent();
    ///     UiWindow&lt;MenuForm&gt;.Channel&lt;Snapshot&gt;().Received += s =&gt;
    ///     {
    ///         healthLabel.Text = s.Health.ToString();
    ///         moneyLabel.Text = s.Money.ToString();
    ///     };
    /// }
    /// </code>
    ///
    /// <para>
    /// <see cref="Send"/> can be called from any thread (normally the game thread);
    /// <see cref="Received"/> is raised by <see cref="UiWindow{TForm}.Tick()"/> on the window
    /// thread, 20 times per second. Values sent before the form subscribes are kept (up to
    /// <see cref="MaxPending"/>) and delivered once it does. While the window is closed or the
    /// game is minimized the queued values are discarded, but <see cref="Last"/> still holds the
    /// latest one.
    /// </para>
    ///
    /// <para>
    /// A channel is identified by its name inside its <c>UiWindow&lt;TForm&gt;</c>: two calls with
    /// the same name return the same instance, and reusing a name with a different type throws.
    /// <c>Channel&lt;T&gt;()</c> uses the type name, so the usual case needs no string.
    /// </para>
    /// </summary>
    /// <typeparam name="T">Type of the values sent to the window.</typeparam>
    public sealed class UiChannel<T>
    {
        /// <summary>
        /// Maximum values waiting for a subscriber. When the queue is full the oldest value is
        /// dropped, so a channel that nobody reads cannot grow without limit.
        /// </summary>
        public const int MaxPending = 256;

        private readonly Queue<T> _queue = new Queue<T>();
        private readonly object _gate = new object();
        private T _last;
        private bool _hasValue;
        private Action<T> _received;

        internal UiChannel(string name)
        {
            Name = name;
        }

        /// <summary>Name of the channel inside its <c>UiWindow&lt;TForm&gt;</c>.</summary>
        public string Name { get; }

        /// <summary>True once a value has been sent (and not cleared).</summary>
        public bool HasValue
        {
            get { lock (_gate) return _hasValue; }
        }

        /// <summary>
        /// Latest value sent, even when it was already delivered: useful to paint a fresh open
        /// with the last known state. Default when nothing was sent yet.
        /// </summary>
        public T Last
        {
            get { lock (_gate) return _last; }
        }

        /// <summary>Values waiting to be delivered.</summary>
        public int Pending
        {
            get { lock (_gate) return _queue.Count; }
        }

        /// <summary>
        /// Raised on the window thread for every value sent, in order, while the window is
        /// open. Subscribe from the form (its constructor is the natural place).
        /// </summary>
        public event Action<T> Received
        {
            add { lock (_gate) _received += value; }
            remove { lock (_gate) _received -= value; }
        }

        /// <summary>
        /// Sends a value to the window. Thread-safe: normally called from the game thread
        /// (<c>OnTick</c>). The value is delivered on the next tick of the window.
        /// </summary>
        public void Send(T value)
        {
            lock (_gate)
            {
                if (_queue.Count >= MaxPending)
                    _queue.Dequeue();

                _queue.Enqueue(value);
                _last = value;
                _hasValue = true;
            }
        }

        /// <summary>
        /// Takes the oldest value without waiting. It is the manual alternative to
        /// <see cref="Received"/> (poll it from a form timer); do not mix both for the same
        /// data, because the delivery of <see cref="UiWindow{TForm}.Tick()"/> drains the queue
        /// first.
        /// </summary>
        public bool TryReceive(out T value)
        {
            lock (_gate)
            {
                if (_queue.Count == 0)
                {
                    value = default(T);
                    return false;
                }

                value = _queue.Dequeue();
                return true;
            }
        }

        /// <summary>Drops the pending values and forgets <see cref="Last"/>.</summary>
        public void Clear()
        {
            lock (_gate)
            {
                _queue.Clear();
                _last = default(T);
                _hasValue = false;
            }
        }

        /// <summary>
        /// Drains the queue and raises <see cref="Received"/> on the calling thread (the window
        /// thread). Called by <see cref="UiWindow{TForm}.Tick()"/>.
        /// </summary>
        internal void Deliver()
        {
            T[] values;
            Delegate[] handlers;

            lock (_gate)
            {
                Action<T> received = _received;
                if (received == null || _queue.Count == 0)
                    return;

                values = _queue.ToArray();
                _queue.Clear();
                handlers = received.GetInvocationList();
            }

            for (int i = 0; i < values.Length; i++)
            {
                for (int h = 0; h < handlers.Length; h++)
                {
                    try
                    {
                        ((Action<T>)handlers[h])(values[i]);
                    }
                    catch (Exception ex)
                    {
                        // One broken handler must not stop the others or the timer.
                        Diagnostics.Error("UiChannel<" + typeof(T).Name + ">.Received", ex);
                    }
                }
            }
        }

        /// <summary>Drops the pending values but keeps <see cref="Last"/> (window closed).</summary>
        internal void Discard()
        {
            lock (_gate)
                _queue.Clear();
        }
    }
}
