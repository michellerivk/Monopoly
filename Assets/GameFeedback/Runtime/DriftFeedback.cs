using UnityEngine;

namespace GameFeedback
{
    // Lets a decoration, such as a cloud, pass slowly through its parent's area from side to side.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class DriftFeedback : MonoBehaviour
    {
        [Tooltip("To the right, in canvas units each second. Below 0 it moves to the left.")]
        [SerializeField] private float speed = 10f;

        private RectTransform item;
        private RectTransform area;

        private void Awake()
        {
            item = (RectTransform)transform;
            area = (RectTransform)item.parent;
        }

        private void Update()
        {
            Vector3 position = item.localPosition;
            position.x = DriftPath.Wrap(position.x + speed * FeedbackClock.Step,
                area.rect.xMin - item.rect.xMax, area.rect.xMax - item.rect.xMin);
            item.localPosition = position;
        }
    }
}
