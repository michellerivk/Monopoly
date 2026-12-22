using System;
using UnityEngine;

namespace GameFeedback
{
    // How a group of things appears, one after another.
    [Serializable]
    public sealed class AppearFeel
    {
        [Tooltip("The wait before the first one.")]
        [SerializeField, Range(0f, 1f)] private float firstDelay = 0.1f;

        [Tooltip("The wait between one and the next.")]
        [SerializeField, Range(0f, 0.5f)] private float nextDelay = 0.07f;

        [SerializeField, Range(0.05f, 1f)] private float seconds = 0.3f;

        [Tooltip("How far below its place each one starts.")]
        [SerializeField, Range(0f, 200f)] private float rise = 28f;

        public float FirstDelay => firstDelay;
        public float NextDelay => nextDelay;
        public float Seconds => seconds;
        public float Rise => rise;
    }
}
