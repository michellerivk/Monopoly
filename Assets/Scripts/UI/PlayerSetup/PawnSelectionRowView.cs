using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PawnSelectionRowView : MonoBehaviour
{
    [SerializeField, Min(0)] private int playerIndex;
    [SerializeField] private Button selectionButton;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Image previewImage;

    public event Action<int> SelectionRequested;

    public int PlayerIndex => playerIndex;

    private void Awake()
    {
        if (selectionButton == null || label == null || previewImage == null)
        {
            throw new InvalidOperationException(
                $"{name}'s pawn-selection row references are incomplete.");
        }
    }

    private void OnEnable()
    {
        selectionButton.onClick.AddListener(HandleSelectionRequested);
    }

    private void OnDisable()
    {
        if (selectionButton != null)
        {
            selectionButton.onClick.RemoveListener(HandleSelectionRequested);
        }
    }

    public void Render(PawnSelectionOption option)
    {
        if (option == null)
        {
            throw new ArgumentNullException(nameof(option));
        }

        previewImage.sprite = option.PreviewSprite;
        previewImage.preserveAspect = option.PreviewSprite != null;
        previewImage.color = option.PreviewSprite == null
            ? option.PreviewColor
            : Color.white;

        label.text =
            $"<b>PLAYER {playerIndex + 1}</b>" +
            "                                                                  " +
            $"<b>{option.DisplayName.ToUpperInvariant()} PAWN</b>   CHOOSE >";
    }

    private void HandleSelectionRequested()
    {
        SelectionRequested?.Invoke(playerIndex);
    }
}
