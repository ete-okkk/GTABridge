using System;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// The <c>wait</c> of CLEO, in C#. A script yields one of these and the scheduler resumes
    /// it when the condition is true.
    ///
    /// <code>
    /// yield return Wait.Frames(1);                       // one frame
    /// yield return Wait.Ms(500);                         // half a second of game time
    /// yield return Wait.Until(() => Game.IsPlaying);     // until there is a session
    /// yield return Wait.While(() => ped.Exists);         // while it exists
    /// </code>
    ///
    /// <para>
    /// <c>yield return null</c> is also accepted and means "next frame". A nested
    /// <see cref="System.Collections.IEnumerator"/> runs to completion before the parent
    /// continues, which is how <see cref="Streaming.LoadModel(Model)"/> composes.
    /// </para>
    /// </summary>
    public sealed class Wait
    {
        private readonly Func<bool> _condition;
        private readonly bool _whileCondition;
        private readonly int _frames;
        private readonly int _milliseconds;

        private int _startFrame;
        private int _startMilliseconds;

        private Wait(Func<bool> condition, bool whileCondition, int frames, int milliseconds)
        {
            _condition = condition;
            _whileCondition = whileCondition;
            _frames = frames;
            _milliseconds = milliseconds;
        }

        /// <summary>Resumes when <paramref name="condition"/> returns true.</summary>
        public static Wait Until(Func<bool> condition)
        {
            if (condition == null)
                throw new ArgumentNullException(nameof(condition));
            return new Wait(condition, false, -1, -1);
        }

        /// <summary>Resumes when <paramref name="condition"/> returns false.</summary>
        public static Wait While(Func<bool> condition)
        {
            if (condition == null)
                throw new ArgumentNullException(nameof(condition));
            return new Wait(condition, true, -1, -1);
        }

        /// <summary>Resumes after <paramref name="frames"/> game frames.</summary>
        public static Wait Frames(int frames)
        {
            if (frames < 0)
                frames = 0;
            return new Wait(null, false, frames, -1);
        }

        /// <summary>Resumes after <paramref name="milliseconds"/> of game time.</summary>
        public static Wait Ms(int milliseconds)
        {
            if (milliseconds < 0)
                milliseconds = 0;
            return new Wait(null, false, -1, milliseconds);
        }

        internal void Start(int frame, int nowMilliseconds)
        {
            _startFrame = frame;
            _startMilliseconds = nowMilliseconds;
        }

        internal bool IsSatisfied(int frame, int nowMilliseconds)
        {
            if (_condition != null)
            {
                bool value = _condition();
                return _whileCondition ? !value : value;
            }

            if (_frames >= 0)
                return frame - _startFrame >= _frames;

            if (_milliseconds >= 0)
                return nowMilliseconds - _startMilliseconds >= _milliseconds;

            return true;
        }
    }
}
