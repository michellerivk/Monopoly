using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace GameControls
{
    // Changes the letters on the screen between capital and small ones.
    [DisallowMultipleComponent]
    public sealed class ControlShift : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private ControlKey[] letters;
        [Tooltip("Only visible while the letters are capitals.")]
        [SerializeField] private Graphic mark;

        private LetterCase letterCase = new LetterCase(onlyCapitals: false);

        private void Awake()
        {
            if (button == null || letters == null || letters.Length == 0 || letters.Contains(null) || mark == null)
                throw new InvalidOperationException($"{name}'s shift key is incomplete.");

            button.onClick.AddListener(Switch);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Switch);
        }

        internal void Begin(bool onlyCapitals)
        {
            letterCase = new LetterCase(onlyCapitals);
            button.interactable = !onlyCapitals;
            Show();
        }

        internal void Follow(string text)
        {
            letterCase.Follow(text);
            Show();
        }

        private void Switch()
        {
            letterCase.Switch();
            Show();
        }

        private void Show()
        {
            mark.enabled = letterCase.IsCapital;
            foreach (ControlKey letter in letters) letter.Show(letterCase.IsCapital);
        }
    }
}
