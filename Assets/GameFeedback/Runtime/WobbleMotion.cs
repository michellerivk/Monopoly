using UnityEngine;

namespace GameFeedback
{
    // Works out the tilt and size of something that rests, shakes and rests again.
    internal sealed class WobbleMotion
    {
        private readonly WobbleFeel feel;
        private readonly float delay;
        private float time;

        public WobbleMotion(WobbleFeel feel, float delay)
        {
            this.feel = feel;
            this.delay = delay;
            Reset();
        }

        public bool IsMoving => time > feel.PauseSeconds && time < Cycle;
        public float Angle => IsMoving ? feel.Degrees * Strength * Swing : 0f;
        public float Size => IsMoving ? 1f + feel.Growth * Strength * Swing * Swing : 1f;

        private float Cycle => feel.PauseSeconds + feel.ShakeSeconds;
        private float Progress => (time - feel.PauseSeconds) / feel.ShakeSeconds;
        private float Strength => (1f - Progress) * (1f - Progress);
        private float Swing => Mathf.Sin(2f * Mathf.PI * feel.Swings * Progress);

        public void Reset() => time = -delay;

        public void Advance(float seconds)
        {
            time += seconds;
            if (time >= Cycle) time -= Cycle;
        }
    }
}
