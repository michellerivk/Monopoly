using System;
using UnityEngine;

namespace GameControls
{
    // Explains a button of the controller for as long as it can be used in a window.
    [DisallowMultipleComponent]
    public sealed class ControlHint : MonoBehaviour
    {
        [SerializeField] private ControlStateSO state;
        [SerializeField] private ControlArea area;
        [SerializeField] private GameObject content;

        private void Awake()
        {
            if (state == null || area == null || content == null)
                throw new InvalidOperationException($"{name}'s control hint is incomplete.");
        }

        private void LateUpdate() => content.SetActive(state.Controller != null && area.IsOnTop);
    }
}
