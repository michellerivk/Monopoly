using System;
using UnityEngine;

namespace GameControls
{
    // Hides the mouse pointer while a controller is used.
    [DisallowMultipleComponent]
    public sealed class ControlCursor : MonoBehaviour
    {
        [SerializeField] private ControlStateSO state;

        private void Awake()
        {
            if (state == null) throw new InvalidOperationException($"{name}'s control cursor has no control state.");
        }

        private void OnEnable()
        {
            state.ModeChanged += Show;
            Show();
        }

        private void OnDisable()
        {
            state.ModeChanged -= Show;
            Cursor.visible = true;
        }

        private void Show() => Cursor.visible = !state.UsesController;
    }
}
