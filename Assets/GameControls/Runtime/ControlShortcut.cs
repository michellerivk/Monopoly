using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GameControls
{
    // Gives a button on the screen its own button on the controller. It works while nothing covers it.
    [DisallowMultipleComponent]
    public sealed class ControlShortcut : MonoBehaviour
    {
        [SerializeField] private ControlStateSO state;
        [SerializeField] private InputActionReference action;
        [SerializeField] private Button button;

        private bool IsCovered => state.TopArea != null && state.TopArea.Layer >= CanvasLayer.Of(this);

        private void Awake()
        {
            if (state == null || action == null || button == null)
                throw new InvalidOperationException($"{name}'s control shortcut is incomplete.");
        }

        private void Update()
        {
            if (action.action.WasPerformedThisFrame() && !IsCovered && ButtonPress.CanPress(button)) ButtonPress.Press(button);
        }
    }
}
