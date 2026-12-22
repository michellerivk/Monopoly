using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameControls
{
    // Keeps the selection inside the window on top while a controller is used, and removes it for the mouse.
    [DisallowMultipleComponent]
    public sealed class ControlSelection : MonoBehaviour
    {
        [SerializeField] private EventSystem events;
        [SerializeField] private ControlStateSO state;
        [SerializeField] private ControlInput input;
        [SerializeField] private ControlScroll lists;
        [SerializeField] private ControlFrame frame;

        private ControlArea area;
        private Selectable current;
        private bool wasTyping;

        // The player went from one button to another in the same window.
        public event Action Moved;

        private void Awake()
        {
            if (events == null || state == null || input == null || lists == null || frame == null)
                throw new InvalidOperationException($"{name}'s control selection is incomplete.");
        }

        // Unity has already moved the selection or pressed the button in this frame.
        private void LateUpdate()
        {
            InputUse use = input.Read();
            TMP_InputField field = FindOpenTextField();
            bool isTyping = field != null || wasTyping;

            bool showsSelection = use.ShowsSelection(state.UsesController, isTyping);
            state.Use(showsSelection, showsSelection ? input.Controller : null);
            if (field != null) HelpTyping(field, use);
            else if (!isTyping && input.WentBack && state.TopArea != null) state.TopArea.GoBack();

            if (state.UsesController) KeepInside(state.TopArea);
            else Release();
            wasTyping = FindOpenTextField() != null;
        }

        // A controller has no letters or numbers, so it gets keys on the screen for a field that it opened.
        // Enter and Escape are handled by the text field itself.
        private void HelpTyping(TMP_InputField field, InputUse use)
        {
            ITextKeys keys = input.Controller != null && !wasTyping ? state.FindKeys(field) : null;
            if (keys != null)
            {
                field.DeactivateInputField();
                keys.Open(field);
            }
            else if (use.Controller && (input.WentBack || input.Direction != Vector2.zero)) field.DeactivateInputField();
        }

        private void KeepInside(ControlArea top)
        {
            Selectable choice = top == null ? null : FindChoice(top);
            if (choice != null) top.Choose(choice);
            Selectable selected = top == null ? null : top.FindSelected();
            bool isNewArea = top != area;
            bool isNewControl = selected != current;

            area = top;
            current = selected;
            Select(selected);
            if (isNewControl && selected != null) lists.Reveal(selected);
            if (selected != null && lists.IsInSight(selected)) frame.Show(selected, isNewArea);
            else frame.Hide();
            if (choice != null && isNewControl && !isNewArea) Moved?.Invoke();
        }

        // Where the player went in this frame, or null.
        private Selectable FindChoice(ControlArea top)
        {
            bool isNewArea = top != area;
            Selectable selected = FindSelected();
            // Without an area, a text field may have been in use before the controller was.
            if (selected != current && top.Allows(selected) && (isNewArea ? area == null : CanReach(selected))) return selected;
            if (isNewArea || input.Direction == Vector2.zero) return null;
            if (current == null) return top.FindFirst();

            // Unity's navigation looks at the whole screen and may have left the window.
            return selected == current || !top.Allows(current) ? null : top.FindNeighbour(current, input.Direction, CanReach);
        }

        private bool CanReach(Selectable control) => current == null || lists.CanReach(current, control);

        private Selectable FindSelected()
        {
            GameObject selected = events.currentSelectedGameObject;
            return selected != null && selected.TryGetComponent(out Selectable control) ? control : null;
        }

        private void Select(Selectable control)
        {
            GameObject target = control == null ? null : control.gameObject;
            // The kind of event tells the buttons that no click was involved.
            if (events.currentSelectedGameObject != target) events.SetSelectedGameObject(target, new AxisEventData(events));
        }

        private void Release()
        {
            area = null;
            current = null;
            frame.Hide();
            Selectable selected = FindSelected();
            if (selected != null && !(selected is TMP_InputField)) events.SetSelectedGameObject(null);
        }

        private TMP_InputField FindOpenTextField() => FindSelected() is TMP_InputField { isFocused: true } field ? field : null;
    }
}
