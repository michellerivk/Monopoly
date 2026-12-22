using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameControls
{
    // The window with keys that opens when a controller chooses a text field. The field changes with every key.
    [DisallowMultipleComponent]
    public sealed class ControlKeys : MonoBehaviour, ITextKeys
    {
        [SerializeField] private ControlStateSO state;
        [SerializeField] private GameObject window;
        [Tooltip("Shows what has been typed, because the window may cover the field.")]
        [SerializeField] private TMP_Text display;
        [SerializeField] private ControlKey[] keys;
        [SerializeField] private Button eraseButton;
        [SerializeField] private Button doneButton;
        [Tooltip("For number fields only.")]
        [SerializeField] private bool onlyNumbers;

        private TMP_InputField field;
        private KeyText text;

        private void Awake()
        {
            if (state == null || window == null || display == null || keys == null || keys.Length == 0 || keys.Contains(null) ||
                eraseButton == null || doneButton == null)
                throw new InvalidOperationException($"{name}'s keys are incomplete.");

            foreach (ControlKey key in keys) key.Pressed += Type;
            eraseButton.onClick.AddListener(Erase);
            doneButton.onClick.AddListener(Close);
            window.SetActive(false);
        }

        private void OnEnable() => state.Add(this);

        private void OnDisable() => state.Remove(this);

        // The window behind it may close by itself, for example when an auction ends.
        private void Update()
        {
            if (text != null && (field == null || !field.isActiveAndEnabled || !field.IsInteractable())) Close();
        }

        bool ITextKeys.Fits(TMP_InputField candidate) =>
            !onlyNumbers || candidate.contentType == TMP_InputField.ContentType.IntegerNumber;

        void ITextKeys.Open(TMP_InputField target)
        {
            field = target;
            text = new KeyText(target.text, target.characterLimit);
            display.text = text.Value;
            window.SetActive(true);
        }

        private void Type(string key)
        {
            text.Add(key);
            Show();
        }

        private void Erase()
        {
            text.Erase();
            Show();
        }

        private void Show()
        {
            display.text = text.Value;
            field.text = text.Value;
        }

        private void Close()
        {
            field = null;
            text = null;
            window.SetActive(false);
        }
    }
}
