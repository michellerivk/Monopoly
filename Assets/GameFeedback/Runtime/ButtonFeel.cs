using System;
using UnityEngine;

namespace GameFeedback
{
    // How strongly and how fast a button reacts. A size of 1 is its normal size.
    [Serializable]
    public sealed class ButtonFeel
    {
        [SerializeField, Range(1f, 1.2f)] private float hoverSize = 1.05f;
        [SerializeField, Range(0.8f, 1f)] private float pressedSize = 0.96f;
        [SerializeField, Range(0.02f, 0.5f)] private float hoverSeconds = 0.1f;
        [SerializeField, Range(0.02f, 0.5f)] private float pressSeconds = 0.05f;

        [Tooltip("How visible the text and icons stay while the button cannot be used.")]
        [SerializeField, Range(0f, 1f)] private float disabledContentAlpha = 0.75f;

        [Header("Asking for attention")]
        [SerializeField, Range(1f, 1.2f)] private float pulseSize = 1.05f;
        [SerializeField, Range(0.5f, 5f)] private float pulseSeconds = 1.6f;

        public float HoverSize => hoverSize;
        public float PressedSize => pressedSize;
        public float HoverSeconds => hoverSeconds;
        public float PressSeconds => pressSeconds;
        public float DisabledContentAlpha => disabledContentAlpha;
        public float PulseSize => pulseSize;
        public float PulseSeconds => pulseSeconds;
    }
}
