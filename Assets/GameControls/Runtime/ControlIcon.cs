using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GameControls
{
    // Shows which button of the player's controller does something. Without a controller it is not visible.
    [DisallowMultipleComponent]
    public sealed class ControlIcon : MonoBehaviour
    {
        [SerializeField] private ControlStateSO state;
        [SerializeField] private ControlIconsSO icons;
        [SerializeField] private InputActionReference action;
        [SerializeField] private Image picture;

        private void Awake()
        {
            if (state == null || icons == null || action == null || picture == null)
                throw new InvalidOperationException($"{name}'s control icon is incomplete.");
        }

        private void OnEnable()
        {
            state.ModeChanged += Show;
            Show();
        }

        private void OnDisable() => state.ModeChanged -= Show;

        private void Show()
        {
            picture.sprite = state.Controller == null ? null : icons.Find(action.action, state.Controller);
            picture.enabled = picture.sprite != null;
        }
    }
}
