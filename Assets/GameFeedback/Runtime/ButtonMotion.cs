using UnityEngine;

namespace GameFeedback
{
    // Works out the size of a button. It knows nothing about the scene, so it can be tested on its own.
    internal sealed class ButtonMotion
    {
        private readonly ButtonFeel feel;
        private float pulseTime;

        public ButtonMotion(ButtonFeel feel) => this.feel = feel;

        public float Size { get; private set; } = 1f;

        public void Reset()
        {
            Size = 1f;
            pulseTime = 0f;
        }

        public void Advance(ButtonState state, float seconds)
        {
            pulseTime = state == ButtonState.Calling ? pulseTime + seconds : 0f;
            Size = Mathf.MoveTowards(Size, TargetSize(state), Speed(state) * seconds);
        }

        private float TargetSize(ButtonState state) => state switch
        {
            ButtonState.Hovered => feel.HoverSize,
            ButtonState.Pressed => feel.PressedSize,
            ButtonState.Calling => Pulse(),
            _ => 1f
        };

        private float Pulse()
        {
            float wave = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * pulseTime / feel.PulseSeconds);
            return Mathf.Lerp(1f, feel.PulseSize, wave);
        }

        private float Speed(ButtonState state)
        {
            float distance = feel.HoverSize - feel.PressedSize;
            float pulse = Mathf.PI * (feel.PulseSize - 1f) / feel.PulseSeconds;
            return Mathf.Max(distance / (state == ButtonState.Pressed ? feel.PressSeconds : feel.HoverSeconds), pulse);
        }
    }
}
