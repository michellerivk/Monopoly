using UnityEngine;

namespace GameFeedback
{
    // Works out how far something that floats is away from its place.
    internal sealed class FloatMotion
    {
        private const float FullTurn = 2f * Mathf.PI;

        // Starts at rest and gets to its full strength, so nothing jumps when the scene opens.
        private const float StartSeconds = 1.5f;

        private readonly FloatFeel feel;
        private readonly float phase;
        private float time;

        // The phase, from 0 to 1, keeps neighbours from moving alike.
        public FloatMotion(FloatFeel feel, float phase)
        {
            this.feel = feel;
            this.phase = phase;
        }

        public float Height => feel.Height * Strength * Wave(feel.Seconds);
        public float Angle => feel.Degrees * Strength * Wave(feel.TiltSeconds);

        private float Strength => Mathf.SmoothStep(0f, 1f, time / StartSeconds);

        public void Reset() => time = 0f;

        public void Advance(float seconds) => time += seconds;

        private float Wave(float seconds) => Mathf.Sin(FullTurn * (time / seconds + phase));
    }
}
