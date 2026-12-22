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
        [SerializeField] private ControlFrame frame;

        private ControlArea area;
        private Selectable current;
        private bool wasTyping;

        // The player went from one button to another in the same window.
        public event Action Moved;

        private void Awake()
        {
            if (events == null || state == null || input == null || frame == null)
                throw new InvalidOperationException($"{name}'s control selection is incomplete.");
        }

        // Unity has already moved the selection or pressed the button in this frame.
        private void LateUpdate()
        {
            InputUse use = input.Read();
            TMP_InputField field = FindOpenTextField();
            bool isTyping = field != null || wasTyping;

            state.UsesController = use.ShowsSelection(state.UsesController, isTyping);
            if (field != null) StopTyping(field, use);
            else if (!isTyping && input.WentBack && state.TopArea != null) state.TopArea.GoBack(events);

            if (state.UsesController) KeepInside(state.TopArea);
            else Release();
            wasTyping = FindOpenTextField() != null;
        }

        // Enter and Escape are handled by the text field itself.
        private void StopTyping(TMP_InputField field, InputUse use)
        {
            if (use.Controller && (input.WentBack || input.Direction != Vector2.zero)) field.DeactivateInputField();
        }

        private void KeepInside(ControlArea top)
        {
            Selectable selected = top == null ? null : Choose(top);
            bool isNewArea = top != area;
            bool hasMoved = selected != current;

            area = top;
            current = selected;
            Select(selected);
            if (selected == null)
            {
                frame.Hide();
                return;
            }

            top.Remember(selected);
            frame.Show(selected, isNewArea);
            if (hasMoved && !isNewArea) Moved?.Invoke();
        }

        private Selectable Choose(ControlArea top)
        {
            GameObject selected = events.currentSelectedGameObject;
            if (selected != null && selected.TryGetComponent(out Selectable control) && top.Allows(control)) return control;
            if (!top.Allows(current)) return top.FindStart();

            // Unity's navigation looks at the whole screen and may have left the window.
            Selectable neighbour = top.FindNeighbour(current, input.Direction);
            return neighbour != null ? neighbour : current;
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
            GameObject selected = events.currentSelectedGameObject;
            if (selected != null && !selected.TryGetComponent(out TMP_InputField _)) events.SetSelectedGameObject(null);
        }

        private TMP_InputField FindOpenTextField()
        {
            GameObject selected = events.currentSelectedGameObject;
            return selected != null && selected.TryGetComponent(out TMP_InputField field) && field.isFocused ? field : null;
        }
    }
}
