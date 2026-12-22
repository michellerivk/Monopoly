using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameControls.Editor
{
    // A stick that follows the mouse and jumps back to its middle.
    internal sealed class ControllerStick : VisualElement
    {
        private const float KnobShare = 0.6f;

        private readonly VisualElement knob = new VisualElement { pickingMode = PickingMode.Ignore };
        private readonly Action<Vector2> moved;
        private readonly float radius;

        public ControllerStick(string tooltip, Rect place, Action<Vector2> moved)
        {
            this.tooltip = tooltip;
            this.moved = moved;
            radius = place.width * 0.5f;
            Shapes.Place(this, place, radius, new Color(0.13f, 0.13f, 0.15f));
            Add(knob);
            Tilt(Vector2.zero);

            RegisterCallback<PointerDownEvent>(press =>
            {
                this.CapturePointer(press.pointerId);
                Follow(press.localPosition);
            });
            RegisterCallback<PointerMoveEvent>(move =>
            {
                if (this.HasPointerCapture(move.pointerId)) Follow(move.localPosition);
            });
            RegisterCallback<PointerUpEvent>(release => this.ReleasePointer(release.pointerId));
            RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                Tilt(Vector2.zero);
                moved(Vector2.zero);
            });
        }

        private void Follow(Vector2 mouse)
        {
            Vector2 direction = Vector2.ClampMagnitude((mouse - Vector2.one * radius) / (radius * (1f - KnobShare)), 1f);
            Tilt(direction);
            // The window counts downwards, a stick upwards.
            moved(new Vector2(direction.x, -direction.y));
        }

        private void Tilt(Vector2 direction)
        {
            float size = radius * 2f * KnobShare;
            Vector2 corner = Vector2.one * (radius - size * 0.5f) + direction * (radius * (1f - KnobShare));
            Shapes.Place(knob, new Rect(corner, Vector2.one * size), size * 0.5f, new Color(0.38f, 0.38f, 0.42f));
        }
    }
}
