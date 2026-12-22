using System;
using System.Linq;
using UnityEngine;

namespace GameFeedback
{
    // Lets items change places again and again, by hopping from stop to stop until each one reaches the next post.
    [DisallowMultipleComponent]
    public sealed class RelayFeedback : MonoBehaviour
    {
        private const float TurnsPerHop = 4f;

        [SerializeField] private RelayFeelSO settings;
        [Tooltip("All stops, in the order in which they are visited. After the last one comes the first.")]
        [SerializeField] private RectTransform[] stops;
        [Tooltip("In the order of their posts.")]
        [SerializeField] private RelayItem[] items;

        private RelayMotion motion;
        private float[] facing;

        private void Awake()
        {
            if (settings == null || stops == null || stops.Length == 0 || stops.Any(stop => stop == null) ||
                items == null || items.Length == 0 || items.Any(item => item.Item == null))
                throw new InvalidOperationException($"{name}'s relay feedback has no settings or an empty place.");
        }

        private void OnEnable()
        {
            motion = new RelayMotion(settings.Feel, stops.Length, items.Select(item => item.Post));
            facing = Enumerable.Repeat(1f, items.Length).ToArray();
            Apply(0f);
        }

        private void OnDisable()
        {
            motion = new RelayMotion(settings.Feel, stops.Length, items.Select(item => item.Post));
            Apply(0f);
        }

        private void Update()
        {
            float seconds = FeedbackClock.Step;
            motion.Advance(seconds);
            Apply(seconds);
        }

        private void Apply(float seconds)
        {
            for (int index = 0; index < items.Length; index++) Show(index, motion.PlaceOf(index), seconds);
        }

        private void Show(int index, RelayPlace place, float seconds)
        {
            RectTransform item = items[index].Item;
            Transform area = item.parent;
            Vector3 from = area.InverseTransformPoint(stops[place.From].position);
            Vector3 to = area.InverseTransformPoint(stops[place.To].position);
            float height = HopMotion.HeightAt(place.Progress);
            float side = Mathf.Abs(to.x - from.x) > Mathf.Abs(to.y - from.y) ? Mathf.Sign(to.x - from.x) : 0f;

            item.localPosition = Vector3.Lerp(from, to, HopMotion.DistanceAt(place.Progress)) +
                Vector3.up * (height * settings.Feel.HopHeight);
            item.localRotation = Quaternion.Euler(0f, 0f, -side * height * settings.Feel.LeanDegrees);

            if (items[index].LooksLeft && place.Travelled > 0f && side != 0f)
                facing[index] = Mathf.MoveTowards(facing[index], -side, TurnsPerHop * seconds / settings.Feel.HopSeconds);
            float size = Mathf.Lerp(1f, settings.Feel.TravelSize, place.Travelled);
            float tallness = HopMotion.TallnessAt(place.Progress);
            item.localScale = new Vector3(facing[index] * size / tallness, size * tallness, 1f);
        }
    }
}
