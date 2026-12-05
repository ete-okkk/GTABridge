using System;
using System.Collections;
using System.Collections.Generic;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A plugin whose entry point is a coroutine with a real <c>wait</c>, the way CLEO scripts
    /// work:
    ///
    /// <code>
    /// [PluginInfo(Author = "you", Version = "1.0.0", Id = "MiMision", Game = "VC")]
    /// public sealed class MiMision : Script
    /// {
    ///     protected override IEnumerator Main()
    ///     {
    ///         yield return Wait.Until(() => Game.IsPlaying);
    ///         yield return Streaming.LoadModel(Model.Male01);
    ///
    ///         var ped = Ped.Create(Model.Male01, Game.Player.Placement.pos);
    ///         ped.GiveWeapon(eWeaponType.WEAPONTYPE_M4, 500);
    ///
    ///         yield return Wait.Ms(5000);
    ///         ped.Delete();
    ///     }
    /// }
    /// </code>
    ///
    /// <para>
    /// The loader discovers it as a normal <c>VCPlugin</c>: no extra registration, no new
    /// file name. <see cref="OnTick"/> runs on the game thread once per frame, advances the
    /// coroutine at most one step and isolates any exception (the game keeps running and the
    /// log says which script failed and why).
    /// </para>
    ///
    /// <para>
    /// On <c>RestartGame</c> (new game or load) the coroutine is reset and <see cref="Main"/>
    /// starts again: handles from the previous save are invalid, so continuing would be a
    /// crash. Override <see cref="OnRestart"/> to clear your own state.
    /// </para>
    /// </summary>
    public abstract class Script : GTABridge.ViceCity.VCPlugin, IPlugin
    {
        /// <summary>Safety stop for a coroutine that chains nested yields without waiting.</summary>
        private const int MaxContinuationsPerTick = 256;

        private readonly Stack<IEnumerator> _stack = new Stack<IEnumerator>();
        private IEnumerator _root;
        private Wait _wait;
        private int _frame;
        private bool _started;
        private bool _finished;
        private bool _subscribed;

        protected Script()
        {
            GameEvents.RestartGame += OnRestartGame;
            GameEvents.ExitGame += OnExitGame;
            _subscribed = true;
        }

        /// <summary>
        /// The script body. The base implementation does nothing, so a <see cref="Script"/>
        /// used only as a plain plugin still compiles.
        /// </summary>
        protected virtual IEnumerator Main()
        {
            yield break;
        }

        /// <summary>True between the first tick and the end of <see cref="Main"/>.</summary>
        public bool IsRunning
        {
            get { return _started && !_finished; }
        }

        /// <summary>
        /// Called by the loader once per frame on the game thread. It starts <see cref="Main"/>
        /// lazily and advances it; if the coroutine throws, the error is logged and the script
        /// stops without touching the game loop.
        /// </summary>
        public void OnTick()
        {
            GameplayRuntime.EnsureGameThread();

            using (ScriptContext.Enter(this))
            {
                if (_finished)
                    return;

                if (!_started)
                    StartScript();

                if (_finished)
                    return;

                try
                {
                    Step();
                }
                catch (Exception ex)
                {
                    Fail(ex);
                }
            }
        }

        /// <summary>Scripts do not draw by default; override if the mod needs an overlay.</summary>
        public virtual void OnDraw()
        {
        }

        /// <summary>Stops the coroutine and releases its event subscriptions.</summary>
        public virtual void Shutdown()
        {
            using (ScriptContext.Enter(this))
            {
                Stop();
            }
            Unsubscribe();
        }

        /// <summary>Called once, before the first step of <see cref="Main"/>.</summary>
        protected virtual void OnScriptStarted()
        {
        }

        /// <summary>Called when a new game starts or a save is loaded, after the coroutine reset.</summary>
        protected virtual void OnRestart()
        {
        }

        /// <summary>Called when <see cref="Main"/> finishes or the script stops.</summary>
        protected virtual void OnScriptStopped()
        {
        }

        /// <summary>Called with the exception that stopped the script, after it is logged.</summary>
        protected virtual void OnError(Exception error)
        {
        }

        private void StartScript()
        {
            _started = true;
            _finished = false;
            _frame = 0;
            _wait = null;
            ClearRoutine();

            try
            {
                _root = Main();
                if (_root == null)
                {
                    _finished = true;
                    NotifyStopped();
                    return;
                }

                _stack.Push(_root);
                OnScriptStarted();
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private void Step()
        {
            _frame++;
            int now = GameplayRuntime.NowMilliseconds;
            int continuations = 0;

            while (_stack.Count > 0)
            {
                if (++continuations > MaxContinuationsPerTick)
                    throw new GameplayException(
                        "El script encadenó más de " + MaxContinuationsPerTick +
                        " continuaciones en un frame. ¿Un bucle sin `yield return`?");

                if (_wait != null)
                {
                    if (!_wait.IsSatisfied(_frame, now))
                        return;

                    _wait = null;
                }

                IEnumerator current = _stack.Peek();
                if (!current.MoveNext())
                {
                    _stack.Pop();
                    DisposeEnumerator(current);
                    continue;
                }

                object yielded = current.Current;

                // yield return null => next frame, the C# spelling of `wait 0`.
                if (yielded == null)
                {
                    _wait = Wait.Frames(1);
                    _wait.Start(_frame, now);
                    return;
                }

                Wait wait = yielded as Wait;
                if (wait != null)
                {
                    wait.Start(_frame, now);
                    if (!wait.IsSatisfied(_frame, now))
                    {
                        _wait = wait;
                        return;
                    }

                    // Condition already true: keep going in this same tick.
                    continue;
                }

                IEnumerator nested = yielded as IEnumerator;
                if (nested != null)
                {
                    _stack.Push(nested);
                    continue;
                }

                throw new GameplayException(
                    "Un `yield return` de " + yielded.GetType().FullName +
                    " no está soportado. Usa Wait.Frames, Wait.Ms, Wait.Until, Wait.While, `null` o un IEnumerator.");
            }

            _finished = true;
            NotifyStopped();
        }

        private void Fail(Exception error)
        {
            if (_finished)
                return;

            _finished = true;
            ClearRoutine();
            _wait = null;

            Diagnostics.Error(GetType().Name, error);

            try
            {
                OnError(error);
            }
            catch (Exception nested)
            {
                Diagnostics.Error(GetType().Name, nested);
            }

            NotifyStopped();
        }

        private void Stop()
        {
            if (_finished)
                return;

            _finished = true;
            ClearRoutine();
            _wait = null;
            NotifyStopped();
        }

        private void NotifyStopped()
        {
            // A script can end (or fail, or be shut down) while a MissionScope is still open.
            // Close it here so the classic mission leak does not depend on the modder
            // remembering a finally block. On a game restart/exit the scope is already marked
            // gone and does not call opcodes.
            MissionScope.CleanupForScript(this);

            try
            {
                OnScriptStopped();
            }
            catch (Exception ex)
            {
                Diagnostics.Error(GetType().Name, ex);
            }
        }

        private void OnRestartGame()
        {
            // The pools and the script space were rebuilt: every handle is stale. Start over.
            // Deliberately do NOT dispose the iterators: a user `finally` that calls an opcode
            // while the game is reinitialising its script/pool state is an AV risk. The old
            // world is gone anyway; per-mod state cleanup belongs in OnRestart.
            _started = false;
            _finished = false;
            _stack.Clear();
            _root = null;
            _wait = null;

            try
            {
                OnRestart();
            }
            catch (Exception ex)
            {
                Diagnostics.Error(GetType().Name, ex);
            }
        }

        private void OnExitGame()
        {
            // Do not dispose here: a `finally` would touch subsystems that CGame::Shutdown is
            // tearing down. Cleanup during ExitGame belongs in Shutdown, where the mod decides.
            _finished = true;
            _stack.Clear();
            _root = null;
            _wait = null;
        }

        /// <summary>
        /// Empties the coroutine stack and disposes every iterator, so its <c>finally</c>
        /// blocks run. Without this a cancel/restart would skip the cleanup of a mission.
        /// </summary>
        private void ClearRoutine()
        {
            while (_stack.Count > 0)
                DisposeEnumerator(_stack.Pop());
            _root = null;
        }

        private void DisposeEnumerator(IEnumerator enumerator)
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
                Diagnostics.Error(GetType().Name, ex);
            }
        }

        private void Unsubscribe()
        {
            if (!_subscribed)
                return;

            GameEvents.RestartGame -= OnRestartGame;
            GameEvents.ExitGame -= OnExitGame;
            _subscribed = false;
        }
    }
}
