using System;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Tracks which <see cref="Script"/> is running right now. The game is single-threaded, but
    /// several scripts advance on the same tick; an ambient <see cref="MissionScope"/> must not
    /// capture an entity created by a different script.
    /// </summary>
    internal static class ScriptContext
    {
        [ThreadStatic]
        private static Script _current;

        /// <summary>The script whose coroutine is being stepped, or <c>null</c> outside one.</summary>
        public static Script Current
        {
            get { return _current; }
        }

        /// <summary>Marks <paramref name="script"/> as current until the returned scope is disposed.</summary>
        public static Scope Enter(Script script)
        {
            Scope scope = new Scope(_current);
            _current = script;
            return scope;
        }

        /// <summary>Restores the previous script when the nested step finishes.</summary>
        internal readonly struct Scope : IDisposable
        {
            private readonly Script _previous;

            internal Scope(Script previous)
            {
                _previous = previous;
            }

            public void Dispose()
            {
                _current = _previous;
            }
        }
    }
}
