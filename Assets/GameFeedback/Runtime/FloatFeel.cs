using System;
using UnityEngine;

namespace GameFeedback
{
    // How something floats gently in its place, without ever resting.
    [Serializable]
    public sealed class FloatFeel
    {
        [Tooltip("How far it rises and sinks from its place, in canvas units.")]
        [SerializeField, Range(0f, 50f)] private float height = 6f;
        [Tooltip("The time from the highest point to the next one.")]
        [SerializeField, Range(0.5f, 20f)] private float seconds = 4f;

        [Tooltip("How far it tilts to each side.")]
        [SerializeField, Range(0f, 30f)] private float degrees = 1f;
        [Tooltip("Another time than for the height keeps the movement from looking mechanical.")]
        [SerializeField, Range(0.5f, 20f)] private float tiltSeconds = 5.5f;

        public float Height => height;
        public float Seconds => seconds;
        public float Degrees => degrees;
        public float TiltSeconds => tiltSeconds;
    }
}
