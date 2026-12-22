using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameControls
{
    // The pictures of the buttons. They are found by the name that a controller gives its own button, so the same
    // action shows a cross on one controller and an A on another.
    [CreateAssetMenu(fileName = "Control Icons", menuName = "Game Controls/Control Icons")]
    public sealed class ControlIconsSO : ScriptableObject
    {
        [Serializable]
        private sealed class Icon
        {
            [Tooltip("What Unity calls the button, for example Cross or Button South.")]
            public string[] buttons;
            public Sprite picture;
        }

        [SerializeField] private Icon[] icons;

        // Null if the controller has no button for the action, or one without a picture.
        internal Sprite Find(InputAction action, InputDevice controller)
        {
            InputControl button = action.controls.FirstOrDefault(control => control.device == controller);
            return button == null ? null : Find(button.displayName);
        }

        internal Sprite Find(string button) => icons.FirstOrDefault(icon => icon.buttons.Contains(button))?.picture;
    }
}
