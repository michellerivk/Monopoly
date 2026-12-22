using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameFeedback
{
    // Makes a button or toggle grow under the pointer, sink when pressed, and fade its text while it cannot be used.
    [DisallowMultipleComponent]
    public sealed class ButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
        IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private ButtonFeelSO settings;

        [Tooltip("Pulses gently while the button can be used and nobody points at it.")]
        [SerializeField] private bool asksForAttention;

        private Selectable control;
        private ButtonMotion motion;
        private Graphic[] content;
        private Vector3 normalScale;
        private Vector4 normalPadding;
        private bool isPointedAt;
        private bool isPressed;
        private bool isFocused;
        private bool wasUsable;

        private void Awake()
        {
            control = GetComponent<Selectable>();
            if (control == null || settings == null)
                throw new InvalidOperationException($"{name}'s button feedback has no button or no settings.");

            motion = new ButtonMotion(settings.Feel);
            normalScale = transform.localScale;
            if (control.targetGraphic != null) normalPadding = control.targetGraphic.raycastPadding;
            // A toggle shows and hides its own tick.
            Graphic tick = control is Toggle toggle ? toggle.graphic : null;
            content = GetComponentsInChildren<Graphic>(true)
                .Where(graphic => graphic != control.targetGraphic && graphic != tick).ToArray();
        }

        private void OnEnable() => ShowUsable(control.IsInteractable(), 0f);

        // A click can close the window. The button must have its normal size when the window opens again.
        private void OnDisable()
        {
            isPointedAt = isPressed = isFocused = false;
            motion.Reset();
            ApplySize();
        }

        private void Update()
        {
            bool isUsable = control.IsInteractable();
            if (isUsable != wasUsable) ShowUsable(isUsable, control.colors.fadeDuration);

            float before = motion.Size;
            motion.Advance(State(isUsable), Time.unscaledDeltaTime);
            if (!Mathf.Approximately(before, motion.Size)) ApplySize();
        }

        public void OnPointerEnter(PointerEventData pointer) => isPointedAt = true;
        public void OnPointerExit(PointerEventData pointer) => isPointedAt = false;

        public void OnPointerDown(PointerEventData pointer)
        {
            if (pointer.button == PointerEventData.InputButton.Left) isPressed = true;
        }

        public void OnPointerUp(PointerEventData pointer)
        {
            if (pointer.button == PointerEventData.InputButton.Left) isPressed = false;
        }

        // Only the keyboard or a gamepad moves the focus. After a click the button must not stay large.
        public void OnSelect(BaseEventData input) => isFocused = input is AxisEventData;
        public void OnDeselect(BaseEventData input) => isFocused = false;

        private ButtonState State(bool isUsable)
        {
            if (!isUsable) return ButtonState.Disabled;
            if (isPressed && isPointedAt) return ButtonState.Pressed;
            if (isPointedAt || isFocused) return ButtonState.Hovered;
            return asksForAttention ? ButtonState.Calling : ButtonState.Resting;
        }

        private void ShowUsable(bool isUsable, float seconds)
        {
            wasUsable = isUsable;
            float alpha = isUsable ? 1f : settings.Feel.DisabledContentAlpha;
            foreach (Graphic graphic in content) graphic.CrossFadeAlpha(alpha, seconds, true);
        }

        private void ApplySize()
        {
            transform.localScale = normalScale * motion.Size;
            KeepClickableArea();
        }

        // A sinking button would slip away from a pointer at its edge, and the click would be lost.
        private void KeepClickableArea()
        {
            Graphic area = control.targetGraphic;
            if (area == null) return;

            Vector2 edge = area.rectTransform.rect.size * (0.5f * Mathf.Max(0f, settings.Feel.HoverSize / motion.Size - 1f));
            area.raycastPadding = isPressed ? normalPadding - new Vector4(edge.x, edge.y, edge.x, edge.y) : normalPadding;
        }
    }
}
