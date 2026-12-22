using UnityEngine;

namespace GameControls
{
    // Lets the frame glide from one button to the next and breathe gently around it.
    internal sealed class FrameMotion
    {
        private readonly FrameFeel feel;
        private Rect place;
        private float seconds;

        public FrameMotion(FrameFeel feel) => this.feel = feel;

        public Rect Place
        {
            get
            {
                float wave = Mathf.Sin(seconds / feel.BreathSeconds * 2f * Mathf.PI);
                float gap = feel.Gap + feel.Breath * wave;
                return new Rect(place.position - Vector2.one * gap, place.size + Vector2.one * (2f * gap));
            }
        }

        public void JumpTo(Rect target)
        {
            place = target;
            seconds = 0f;
        }

        public void Advance(Rect target, float step)
        {
            seconds += step;
            float share = feel.GlideSeconds > 0f ? 1f - Mathf.Exp(-3f * step / feel.GlideSeconds) : 1f;
            place = new Rect(Vector2.Lerp(place.position, target.position, share), Vector2.Lerp(place.size, target.size, share));
        }
    }
}
