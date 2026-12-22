using UnityEngine;

namespace GameFeedback
{
    // Works out the size during a pop. It knows nothing about the scene, so it can be tested on its own.
    internal sealed class PopMotion
    {
        private readonly PopFeel feel;
        private float time;

        public PopMotion(PopFeel feel)
        {
            this.feel = feel;
            Finish();
        }

        public bool IsPlaying => time < feel.Seconds;

        public float Size
        {
            get
            {
                if (!IsPlaying) return 1f;

                float left = time / feel.Seconds - 1f;
                float progress = 1f + (feel.Swing + 1f) * left * left * left + feel.Swing * left * left;
                return Mathf.LerpUnclamped(feel.StartSize, 1f, progress);
            }
        }

        public void Restart() => time = 0f;
        public void Finish() => time = feel.Seconds;
        public void Advance(float seconds) => time += seconds;
    }
}
