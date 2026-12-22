using System;
using TMPro;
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
        [Tooltip("Only for a letter that can be small or capital.")]
        [SerializeField] private TMP_Text label;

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

        internal void Show(bool isCapital)
        {
            text = isCapital ? text.ToUpperInvariant() : text.ToLowerInvariant();
            label.text = text;
        }

        private void Press() => Pressed?.Invoke(text);
    }
}
