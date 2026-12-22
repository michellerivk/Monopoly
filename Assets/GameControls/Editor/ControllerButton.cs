using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameControls.Editor
{
    // A round or square button that is held down for as long as the mouse is.
    internal sealed class ControllerButton : Label
    {
        private readonly Color normal;

        public ControllerButton(string text, string tooltip, Rect place, float corner, Color color, Action<bool> held) : base(text)
        {
            normal = color;
            this.tooltip = tooltip;
            Shapes.Place(this, place, corner, color);
            style.unityTextAlign = TextAnchor.MiddleCenter;
            style.unityFontStyleAndWeight = FontStyle.Bold;
            style.fontSize = 15;
            style.color = Color.white;

            RegisterCallback<PointerDownEvent>(press =>
            {
                this.CapturePointer(press.pointerId);
                Show(true);
                held(true);
            });
            RegisterCallback<PointerUpEvent>(release => this.ReleasePointer(release.pointerId));
            // Also comes when the window loses the mouse, so a button never stays down.
            RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                Show(false);
                held(false);
            });
        }

        private void Show(bool isDown) => style.backgroundColor = isDown ? Color.Lerp(normal, Color.white, 0.45f) : normal;
    }
}
