using System;
using System.Linq;
using UnityEngine;

namespace GameFeedback
{
    // Lets a group of things fade in and rise into place, one after another. They can be used from the start.
    [DisallowMultipleComponent]
    public sealed class AppearFeedback : MonoBehaviour
    {
        [SerializeField] private AppearFeelSO settings;

        [Tooltip("In the order in which they appear.")]
        [SerializeField] private CanvasGroup[] items;

        private AppearMotion motion;
        private RectTransform[] places;
        private Vector2[] normalPositions;

        private void Awake()
        {
            if (settings == null || items == null || items.Any(item => item == null))
                throw new InvalidOperationException($"{name}'s appear feedback has no settings or an empty item.");

            motion = new AppearMotion(settings.Feel, items.Length);
            places = items.Select(item => (RectTransform)item.transform).ToArray();
            normalPositions = places.Select(place => place.anchoredPosition).ToArray();
        }

        private void OnEnable()
        {
            motion.Restart();
            Apply();
        }

        private void OnDisable()
        {
            motion.Finish();
            Apply();
        }

        private void Update()
        {
            if (!motion.IsPlaying) return;

            motion.Advance(FeedbackClock.Step);
            Apply();
        }

        private void Apply()
        {
            for (int index = 0; index < items.Length; index++)
            {
                float progress = motion.ProgressOf(index);
                items[index].alpha = progress;
                places[index].anchoredPosition =
                    normalPositions[index] + Vector2.down * (settings.Feel.Rise * (1f - progress));
            }
        }
    }
}
