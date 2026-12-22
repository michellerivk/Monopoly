using System;
using UnityEngine;

namespace GameFeedback
{
    // Shakes a decoration for a moment, again and again.
    [DisallowMultipleComponent]
    public sealed class WobbleFeedback : MonoBehaviour
    {
        [SerializeField] private WobbleFeelSO settings;

        [Tooltip("Starts this much later, so that neighbours do not move alike.")]
        [SerializeField, Min(0f)] private float delaySeconds;

        private WobbleMotion motion;
        private Quaternion normalRotation;
        private Vector3 normalScale;

        private void Awake()
        {
            if (settings == null) throw new InvalidOperationException($"{name}'s wobble feedback has no settings.");

            motion = new WobbleMotion(settings.Feel, delaySeconds);
            normalRotation = transform.localRotation;
            normalScale = transform.localScale;
        }

        private void OnDisable()
        {
            motion.Reset();
            Apply();
        }

        private void Update()
        {
            bool wasMoving = motion.IsMoving;
            motion.Advance(FeedbackClock.Step);
            if (wasMoving || motion.IsMoving) Apply();
        }

        private void Apply()
        {
            transform.localRotation = normalRotation * Quaternion.Euler(0f, 0f, motion.Angle);
            transform.localScale = normalScale * motion.Size;
        }
    }
}
