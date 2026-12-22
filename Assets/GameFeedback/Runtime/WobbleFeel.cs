using System;
using UnityEngine;

namespace GameFeedback
{
    // How something shakes for a moment, again and again.
    [Serializable]
    public sealed class WobbleFeel
    {
        [Tooltip("The rest between two shakes.")]
        [SerializeField, Range(0f, 30f)] private float pauseSeconds = 4f;
        [SerializeField, Range(0.1f, 5f)] private float shakeSeconds = 1f;
        [SerializeField, Range(1, 10)] private int swings = 3;

        [Tooltip("How far it tilts to each side.")]
        [SerializeField, Range(0f, 45f)] private float degrees = 5f;

        [Tooltip("How much it grows with every swing. 0.1 is a tenth of its size.")]
        [SerializeField, Range(0f, 1f)] private float growth;

        public float PauseSeconds => pauseSeconds;
        public float ShakeSeconds => shakeSeconds;
        public int Swings => swings;
        public float Degrees => degrees;
        public float Growth => growth;
    }
}
