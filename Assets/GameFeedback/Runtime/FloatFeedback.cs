using System;
using UnityEngine;

namespace GameFeedback
{
    // Lets a title, button or picture float gently in its place.
    // Other effects can move the same object: this one only adds its own part, after they are done.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class FloatFeedback : MonoBehaviour
    {
        [SerializeField] private FloatFeelSO settings;

        [Tooltip("Where in the movement it starts. Give neighbours different values.")]
        [SerializeField, Range(0f, 1f)] private float phase;

        private FloatMotion motion;
        private RectTransform item;
        private Vector2 added;
        private Vector2 written;
        private Quaternion addedTurn = Quaternion.identity;
        private Quaternion writtenTurn;

        private void Awake()
        {
            if (settings == null) throw new InvalidOperationException($"{name}'s float feedback has no settings.");

            motion = new FloatMotion(settings.Feel, phase);
            item = (RectTransform)transform;
        }

        private void OnEnable()
        {
            written = item.anchoredPosition;
            writtenTurn = item.localRotation;
        }

        private void OnDisable()
        {
            motion.Reset();
            Apply();
        }

        private void LateUpdate()
        {
            motion.Advance(FeedbackClock.Step);
            Apply();
        }

        private void Apply()
        {
            Vector2 place = item.anchoredPosition;
            if (place == written) place -= added;

            added = Vector2.up * motion.Height;
            item.anchoredPosition = place + added;
            written = item.anchoredPosition;

            Quaternion turn = item.localRotation;
            if (turn.Equals(writtenTurn)) turn *= Quaternion.Inverse(addedTurn);

            addedTurn = Quaternion.Euler(0f, 0f, motion.Angle);
            item.localRotation = turn * addedTurn;
            writtenTurn = item.localRotation;
        }
    }
}
