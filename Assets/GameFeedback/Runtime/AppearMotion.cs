using UnityEngine;

namespace GameFeedback
{
    // Works out how far each one of a group has appeared, from 0 to 1.
    internal sealed class AppearMotion
    {
        private readonly AppearFeel feel;
        private readonly float duration;
        private float time;

        public AppearMotion(AppearFeel feel, int count)
        {
            this.feel = feel;
            duration = feel.FirstDelay + feel.NextDelay * Mathf.Max(0, count - 1) + feel.Seconds;
            Finish();
        }

        public bool IsPlaying => time < duration;

        public float ProgressOf(int index)
        {
            if (!IsPlaying) return 1f;

            float passed = (time - feel.FirstDelay - feel.NextDelay * index) / feel.Seconds;
            float left = 1f - Mathf.Clamp01(passed);
            return 1f - left * left * left;
        }

        public void Restart() => time = 0f;
        public void Finish() => time = duration;
        public void Advance(float seconds) => time += seconds;
    }
}
