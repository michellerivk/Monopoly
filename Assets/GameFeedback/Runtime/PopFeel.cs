using System;
using UnityEngine;

namespace GameFeedback
{
    // How something jumps to its normal size.
    [Serializable]
    public sealed class PopFeel
    {
        [Tooltip("The size at the start. Below 1 it grows into place, above 1 it settles down.")]
        [SerializeField, Range(0.5f, 1.5f)] private float startSize = 0.9f;
        [SerializeField, Range(0.05f, 1f)] private float seconds = 0.15f;

        [Tooltip("How far it swings past its normal size. 0 stops exactly there.")]
        [SerializeField, Range(0f, 3f)] private float swing = 1.7f;

        public float StartSize => startSize;
        public float Seconds => seconds;
        public float Swing => swing;
    }
}
