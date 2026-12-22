using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameControls
{
    // Moves lists with the right stick, and brings the selected row into sight.
    [DisallowMultipleComponent]
    public sealed class ControlScroll : MonoBehaviour
    {
        [SerializeField] private EventSystem events;
        [SerializeField] private ControlStateSO state;
        [SerializeField] private ControlInput input;
        [Tooltip("How far a list moves in one second, in units of the canvas.")]
        [SerializeField, Min(0f)] private float speed = 1100f;
        [Tooltip("Space that is left above and below the selected row.")]
        [SerializeField, Min(0f)] private float margin = 14f;

        private readonly Vector3[] corners = new Vector3[4];

        private void Awake()
        {
            if (events == null || state == null || input == null)
                throw new InvalidOperationException($"{name}'s control scroll is incomplete.");
        }

        private void Update()
        {
            float way = input.Scroll.y;
            if (way == 0f || state.TopArea == null) return;

            ScrollRect list = FindNearestList(state.TopArea.transform, events.currentSelectedGameObject);
            if (list != null) Move(list, way * speed * Time.unscaledDeltaTime);
        }

        internal void Reveal(Selectable control)
        {
            ScrollRect list = FindListAround(control);
            if (list == null) return;

            Rect view = ViewOf(list).rect;
            Vector2 row = FindHeight(control, ViewOf(list));
            Move(list, -ListShift.Find(row.x - margin, row.y + margin, view.yMin, view.yMax));
        }

        internal bool IsInSight(Selectable control)
        {
            ScrollRect list = FindListAround(control);
            if (list == null) return true;

            Rect view = ViewOf(list).rect;
            Vector2 row = FindHeight(control, ViewOf(list));
            float middle = (row.x + row.y) * 0.5f;
            return middle >= view.yMin && middle <= view.yMax;
        }

        // From outside, a list only offers the rows that it shows. The others lie behind the buttons next to it.
        internal bool CanReach(Selectable from, Selectable to)
        {
            ScrollRect list = FindListAround(to);
            return list == null || list == FindListAround(from) || IsInSight(to);
        }

        // Two lists can lie side by side. The one closest to the selection moves.
        private static ScrollRect FindNearestList(Transform area, GameObject selected)
        {
            Transform part = selected != null && selected.transform.IsChildOf(area) ? selected.transform : area;
            ScrollRect list = part.GetComponentInChildren<ScrollRect>();
            while (list == null && part != area)
            {
                part = part.parent;
                list = part.GetComponentInChildren<ScrollRect>();
            }
            return list;
        }

        // A scroll bar belongs to the list as well, but it does not move with it.
        private static ScrollRect FindListAround(Selectable control)
        {
            ScrollRect list = control.GetComponentInParent<ScrollRect>();
            return list != null && control.transform.IsChildOf(list.content) ? list : null;
        }

        // A positive distance shows what is further up.
        private static void Move(ScrollRect list, float distance)
        {
            float hidden = list.content.rect.height - ViewOf(list).rect.height;
            if (hidden <= 0f || distance == 0f) return;

            list.verticalNormalizedPosition = Mathf.Clamp01(list.verticalNormalizedPosition + distance / hidden);
        }

        private static RectTransform ViewOf(ScrollRect list) =>
            list.viewport != null ? list.viewport : (RectTransform)list.transform;

        // The lower and the upper edge of a row, as seen from the list.
        private Vector2 FindHeight(Selectable control, RectTransform view)
        {
            ((RectTransform)control.transform).GetWorldCorners(corners);
            float one = view.InverseTransformPoint(corners[0]).y;
            float other = view.InverseTransformPoint(corners[2]).y;
            return new Vector2(Mathf.Min(one, other), Mathf.Max(one, other));
        }
    }
}
