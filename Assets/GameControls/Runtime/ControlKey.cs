using System;
using UnityEngine;
using UnityEngine.UI;

namespace GameControls
{
    // One key that writes something.
    [DisallowMultipleComponent]
    public sealed class ControlKey : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private string text;

        public event Action<string> Pressed;

        private void Awake()
        {
            if (button == null || string.IsNullOrEmpty(text))
                throw new InvalidOperationException($"{name}'s key is incomplete.");

            button.onClick.AddListener(Press);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Press);
        }

        private void Press() => Pressed?.Invoke(text);
    }
}
