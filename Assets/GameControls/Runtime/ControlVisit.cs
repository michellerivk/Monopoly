using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameControls
{
    // Takes the player to buttons outside every window, for example in a corner, and back again.
    [DisallowMultipleComponent]
    public sealed class ControlVisit : MonoBehaviour
    {
        [SerializeField] private ControlStateSO state;
        [SerializeField] private InputActionReference action;
        [Tooltip("Holds the buttons. Only on while the player is there.")]
        [SerializeField] private ControlArea area;

        private void Awake()
        {
            if (state == null || action == null || area == null)
                throw new InvalidOperationException($"{name}'s control visit is incomplete.");
        }

        private void OnEnable() => area.WentBack += Leave;

        private void OnDisable()
        {
            area.WentBack -= Leave;
            Leave();
        }

        private void Update()
        {
            bool isPressed = action.action.WasPerformedThisFrame();
            // A window that opens over the buttons ends the visit. Nobody should return to them by surprise.
            if (area.enabled && (isPressed || !area.IsOnTop || !state.UsesController)) Leave();
            else if (isPressed && !state.IsCovered(this)) area.enabled = true;
        }

        private void Leave() => area.enabled = false;
    }
}
