using System;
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
        [Tooltip("Pixels in one frame. A mouse on a table is never completely still.")]
        [SerializeField, Min(0f)] private float mouseMovement = 3f;

        public Vector2 Direction => module.move.action.ReadValue<Vector2>();

        public bool WentBack => back.action.WasPerformedThisFrame();

        private void Awake()
        {
            if (module == null || back == null)
                throw new InvalidOperationException($"{name}'s control input is incomplete.");
        }

        private void OnEnable() => back.action.Enable();

        private void OnDisable() => back.action.Disable();

        public InputUse Read()
        {
            InputAction used = FindUsedAction();
            bool byKeyboard = used?.activeControl?.device is Keyboard;
            return new InputUse(used != null && !byKeyboard, byKeyboard, IsMouseUsed());
        }

        private InputAction FindUsedAction()
        {
            if (WentBack) return back.action;
            if (module.submit.action.WasPerformedThisFrame()) return module.submit.action;
            return Direction != Vector2.zero ? module.move.action : null;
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
