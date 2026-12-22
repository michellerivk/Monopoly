using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace GameControls
{
    // Reads what the player does with the controller, the keyboard and the mouse.
    [DisallowMultipleComponent]
    public sealed class ControlInput : MonoBehaviour
    {
        [SerializeField] private InputSystemUIInputModule module;
        [Tooltip("Not set in the input module, because Unity would open a text field with it.")]
        [SerializeField] private InputActionReference back;
        [SerializeField] private InputActionReference scroll;
        [Tooltip("Buttons that only have a meaning in this game.")]
        [SerializeField] private InputActionReference[] shortcuts;
        [Tooltip("Pixels in one frame. A mouse on a table is never completely still.")]
        [SerializeField, Min(0f)] private float mouseMovement = 3f;

        public Vector2 Direction => module.move.action.ReadValue<Vector2>();

        public Vector2 Scroll => scroll.action.ReadValue<Vector2>();

        public bool WentBack => back.action.WasPerformedThisFrame();

        public bool Submitted => module.submit.action.WasPerformedThisFrame();

        // Null if the mouse or the keyboard was used last. The arrow keys move through the menus too, but they come
        // with a whole keyboard.
        public InputDevice Controller { get; private set; }

        private InputAction[] OwnActions => shortcuts.Append(back).Append(scroll).Select(own => own.action).ToArray();

        private void Awake()
        {
            if (module == null || back == null || scroll == null || shortcuts == null || shortcuts.Contains(null))
                throw new InvalidOperationException($"{name}'s control input is incomplete.");
        }

        private void OnEnable()
        {
            foreach (InputAction action in OwnActions) action.Enable();
        }

        private void OnDisable()
        {
            foreach (InputAction action in OwnActions) action.Disable();
        }

        public InputUse Read()
        {
            InputAction used = FindUsedAction();
            InputDevice device = used?.activeControl?.device;
            bool byKeyboard = device is Keyboard;
            var use = new InputUse(used != null && !byKeyboard, byKeyboard, IsMouseUsed());
            // A very short press has already ended here, so Unity no longer knows where it came from.
            if (use.Controller) Controller = device ?? Controller ?? Gamepad.current;
            else if (use.Keyboard || use.Mouse) Controller = null;
            return use;
        }

        private InputAction FindUsedAction()
        {
            if (WentBack) return back.action;
            if (Submitted) return module.submit.action;
            if (Direction != Vector2.zero) return module.move.action;
            if (Scroll != Vector2.zero) return scroll.action;
            return shortcuts.Select(shortcut => shortcut.action).FirstOrDefault(action => action.WasPerformedThisFrame());
        }

        private bool IsMouseUsed()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;

            return mouse.delta.ReadValue().sqrMagnitude > mouseMovement * mouseMovement ||
                mouse.leftButton.wasPressedThisFrame || mouse.scroll.ReadValue() != Vector2.zero;
        }
    }
}
