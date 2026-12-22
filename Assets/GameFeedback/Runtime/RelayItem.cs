using System;
using UnityEngine;

namespace GameFeedback
{
    // One item of a relay and the stop on which it stands at first.
    [Serializable]
    public sealed class RelayItem
    {
        [SerializeField] private RectTransform item;
        [Tooltip("The number of the stop, starting at 0.")]
        [SerializeField, Min(0)] private int post;
        [Tooltip("The picture looks to the left, so it is mirrored on the way to the right.")]
        [SerializeField] private bool looksLeft;

        public RectTransform Item => item;
        public int Post => post;
        public bool LooksLeft => looksLeft;
    }
}
