using System;
using UnityEngine;
using UnityEngine.UI;

namespace GameControls
{
    // The frame around the selected button. There is one for the whole screen, on a canvas above all windows.
    [DisallowMultipleComponent]
    public sealed class ControlFrame : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private Image frame;
        [SerializeField] private FrameFeel feel = new();

        private FrameMotion motion;

        private void Awake()
        {
            if (canvas == null || frame == null)
                throw new InvalidOperationException($"{name}'s control frame is incomplete.");

            motion = new FrameMotion(feel);
            Hide();
        }

        internal void Show(Selectable target, bool jump)
        {
            Rect place = PlaceOf(target);
            if (jump || !frame.enabled) motion.JumpTo(place);
            else motion.Advance(place, Time.unscaledDeltaTime);

            frame.enabled = true;
            frame.rectTransform.anchoredPosition = motion.Place.center;
            frame.rectTransform.sizeDelta = motion.Place.size;
        }

        internal void Hide() => frame.enabled = false;

        private Rect PlaceOf(Selectable target)
        {
            Rect pixels = ScreenPlace.Of(target);
            return new Rect(pixels.position / canvas.scaleFactor, pixels.size / canvas.scaleFactor);
        }
    }
}
