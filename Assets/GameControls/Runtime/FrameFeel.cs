using System;
using UnityEngine;

namespace GameControls
{
    // How the frame around the selected button looks alive.
    [Serializable]
    public sealed class FrameFeel
    {
        [Tooltip("Space between the button and the frame.")]
        [SerializeField, Range(0f, 30f)] private float gap = 6f;
        [Tooltip("How far the frame grows and shrinks.")]
        [SerializeField, Range(0f, 10f)] private float breath = 2f;
        [SerializeField, Range(0.2f, 5f)] private float breathSeconds = 1.4f;
        [Tooltip("How long the frame takes to reach the next button.")]
        [SerializeField, Range(0f, 0.5f)] private float glideSeconds = 0.12f;

        public float Gap => gap;
        public float Breath => breath;
        public float BreathSeconds => breathSeconds;
        public float GlideSeconds => glideSeconds;
    }
}
