using System;
using System.Collections;
using System.Collections.Generic;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Small coroutine driver for callbacks that are not a <see cref="Script"/> (for example
    /// <see cref="PickupOptions.OnCollectedRoutine"/>). It follows the same rules: a
    /// <see cref="Wait"/>, <c>null</c> for one frame and a nested <see cref="IEnumerator"/>
    /// work exactly as they do inside <see cref="Script.Main"/>.
    ///
    /// <para>It is always advanced from the game thread by <see cref="PickupManager"/>.</para>
    /// </summary>
    internal sealed class CoroutineRunner
    {
        private const int MaxContinuationsPerTick = 256;

        private readonly Stack<IEnumerator> _stack = new Stack<IEnumerator>();
        private readonly string _name;
        private Wait _wait;
        private int _frame;

        public CoroutineRunner(IEnumerator root, string name)
        {
            _stack.Push(root);
            _name = name ?? "coroutine";
        }

        /// <summary>The pickup that owns the routine, or <c>null</c> for a standalone runner.</summary>
        internal CustomPickup Owner { get; set; }

        public bool IsFinished
        {
            get { return _stack.Count == 0; }
        }

        /// <summary>Advances the routine at most one wait per tick.</summary>
        public void Tick(int nowMilliseconds)
        {
            _frame++;
            int continuations = 0;

            try
            {
                while (_stack.Count > 0)
                {
                    if (++continuations > MaxContinuationsPerTick)
                        throw new GameplayException(
                            _name + " chained more than " + MaxContinuationsPerTick +
                            " continuations in one frame. A loop without `yield return`?");

                    if (_wait != null)
                    {
                        if (!_wait.IsSatisfied(_frame, nowMilliseconds))
                            return;

                        _wait = null;
                    }

                    IEnumerator current = _stack.Peek();
                    if (!current.MoveNext())
                    {
                        _stack.Pop();
                        Dispose(current);
                        continue;
                    }

                    object yielded = current.Current;

                    if (yielded == null)
                    {
                        _wait = Wait.Frames(1);
                        _wait.Start(_frame, nowMilliseconds);
                        return;
                    }

                    Wait wait = yielded as Wait;
                    if (wait != null)
                    {
                        wait.Start(_frame, nowMilliseconds);
                        if (!wait.IsSatisfied(_frame, nowMilliseconds))
                        {
                            _wait = wait;
                            return;
                        }

                        continue;
                    }

                    IEnumerator nested = yielded as IEnumerator;
                    if (nested != null)
                    {
                        _stack.Push(nested);
                        continue;
                    }

                    throw new GameplayException(
                        _name + ": a `yield return` of " + yielded.GetType().FullName +
                        " is not supported. Use Wait.Frames, Wait.Ms, Wait.Until, Wait.While, " +
                        "`null` or an IEnumerator.");
                }
            }
            catch (Exception ex)
            {
                Diagnostics.Error(_name, ex);
                Cancel();
            }
        }

        /// <summary>Stops the routine and disposes its iterators (their <c>finally</c> runs).</summary>
        public void Cancel()
        {
            while (_stack.Count > 0)
                Dispose(_stack.Pop());
            _wait = null;
        }

        private static void Dispose(IEnumerator enumerator)
        {
            IDisposable disposable = enumerator as IDisposable;
            if (disposable == null)
                return;

            try
            {
                disposable.Dispose();
            }
            catch (Exception ex)
            {
                Diagnostics.Error("CoroutineRunner", ex);
            }
        }
    }
}
