using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PawnChoiceDialog : MonoBehaviour
{
    [SerializeField] private TMP_Text title;
    [SerializeField] private Button backdropButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private PawnChoiceOptionView[] optionViews;
    [SerializeField] private Color selectedColor = new(0.055f, 0.42f, 0.46f, 1f);
    [SerializeField] private Color availableColor = new(0.065f, 0.105f, 0.135f, 1f);

    private Action<int> selectionHandler;

    private void Awake()
    {
        if (title == null || backdropButton == null || closeButton == null ||
            optionViews == null || optionViews.Length == 0)
        {
            throw new InvalidOperationException(
                $"{name}'s pawn-choice dialog references are incomplete.");
        }
    }

    private void OnEnable()
    {
        backdropButton.onClick.AddListener(Hide);
        closeButton.onClick.AddListener(Hide);

        foreach (PawnChoiceOptionView optionView in optionViews)
        {
            optionView.Selected += HandleOptionSelected;
        }
    }

    private void OnDisable()
    {
        if (backdropButton != null)
        {
            backdropButton.onClick.RemoveListener(Hide);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Hide);
        }

        if (optionViews == null)
        {
            return;
        }

        foreach (PawnChoiceOptionView optionView in optionViews)
        {
            if (optionView != null)
            {
                optionView.Selected -= HandleOptionSelected;
            }
        }
    }

    public void Show(
        int playerIndex,
        IReadOnlyList<PawnSelectionOption> options,
        int selectedOptionIndex,
        IReadOnlyList<int> optionOwners,
        Action<int> onSelected)
    {
        if (options.Count > optionViews.Length || optionOwners.Count != options.Count)
        {
            throw new InvalidOperationException(
                $"{name} cannot display the supplied pawn choices.");
        }

        selectionHandler = onSelected ?? throw new ArgumentNullException(nameof(onSelected));
        title.text = $"CHOOSE PLAYER {playerIndex + 1}'S PAWN";

        for (int optionIndex = 0; optionIndex < optionViews.Length; optionIndex++)
        {
            bool hasOption = optionIndex < options.Count;
            optionViews[optionIndex].gameObject.SetActive(hasOption);
            if (!hasOption)
            {
                continue;
            }

            bool isSelected = optionIndex == selectedOptionIndex;
            int ownerIndex = optionOwners[optionIndex];
            string status = isSelected
                ? "SELECTED"
                : ownerIndex >= 0
                    ? $"SWAP WITH PLAYER {ownerIndex + 1}"
                    : "AVAILABLE";

            optionViews[optionIndex].Render(
                options[optionIndex],
                status,
                isSelected,
                selectedColor,
                availableColor);
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void Hide()
    {
        selectionHandler = null;
        gameObject.SetActive(false);
    }

    private void HandleOptionSelected(int optionIndex)
    {
        Action<int> handler = selectionHandler;
        Hide();
        handler?.Invoke(optionIndex);
    }
}
