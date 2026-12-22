using System;
using UnityEngine;

namespace GameFeedback
{
    // How a group of items hops from post to post, again and again.
    [Serializable]
    public sealed class RelayFeel
    {
        [Tooltip("How long all items stand on their posts before they set off again.")]
        [SerializeField, Range(0f, 60f)] private float restSeconds = 5f;
        [Tooltip("Each item sets off this much later than the one before it.")]
        [SerializeField, Range(0f, 2f)] private float nextDelay = 0.15f;

        [SerializeField, Range(0.1f, 2f)] private float hopSeconds = 0.4f;
        [Tooltip("In canvas units.")]
        [SerializeField, Range(0f, 200f)] private float hopHeight = 30f;
        [Tooltip("How far an item leans into the direction in which it hops.")]
        [SerializeField, Range(0f, 45f)] private float leanDegrees = 8f;
        [Tooltip("The size on the way. 1 is as large as on a post.")]
        [SerializeField, Range(0.1f, 1f)] private float travelSize = 0.7f;

        public float RestSeconds => restSeconds;
        public float NextDelay => nextDelay;
        public float HopSeconds => hopSeconds;
        public float HopHeight => hopHeight;
        public float LeanDegrees => leanDegrees;
        public float TravelSize => travelSize;
    }
}
