using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PawnChoiceOptionView : MonoBehaviour
{
    [SerializeField, Min(0)] private int optionIndex;
    [SerializeField] private Button button;
    [SerializeField] private Image preview;
    [SerializeField] private TMP_Text label;

    public event Action<int> Selected;

    private void OnEnable()
    {
        button.onClick.AddListener(HandleSelected);
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleSelected);
        }
    }

    public void Render(PawnSelectionOption option, PawnChoiceStatus status)
    {
        preview.sprite = option.PreviewSprite;
        preview.preserveAspect = option.PreviewSprite != null;
        preview.color = option.PreviewColor;
        label.text =
            $"<b>{option.DisplayName.ToUpperInvariant()}</b>\n" +
            $"<size=65%>{status.Text}</size>";
        button.interactable = status.IsAvailable;
    }

    private void HandleSelected()
    {
        Selected?.Invoke(optionIndex);
    }
}
