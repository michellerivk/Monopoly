using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PawnSelectionController : MonoBehaviour
{
    [SerializeField] private PlayerSetupPresentation playerSetup;
    [SerializeField] private PawnSelectionRowView[] rows;
    [SerializeField] private PawnChoiceDialog dialogPrefab;
    [SerializeField] private RectTransform dialogParent;
    [SerializeField] private PawnSelectionOption[] options;

    private PawnSelectionModel model;
    private PawnChoiceDialog dialogInstance;

    internal IEnumerable<string> AvailablePawnIds
    {
        get
        {
            foreach (PawnSelectionOption option in options) yield return option.PawnId;
        }
    }

    private void Awake()
    {
        ValidateConfiguration();
        model = new PawnSelectionModel(rows.Length, options.Length);
        dialogInstance = Instantiate(dialogPrefab, dialogParent, false);
        dialogInstance.name = dialogPrefab.name;
        dialogInstance.gameObject.SetActive(false);
        Refresh(playerSetup.PlayerCount);
    }

    private void OnEnable()
    {
        playerSetup.PlayerCountChanged += HandlePlayerCountChanged;

        foreach (PawnSelectionRowView row in rows)
        {
            row.SelectionRequested += OpenDialog;
        }

        HandlePlayerCountChanged(playerSetup.PlayerCount);
    }

    private void OnDisable()
    {
        if (playerSetup != null)
        {
            playerSetup.PlayerCountChanged -= HandlePlayerCountChanged;
        }

        if (rows != null)
        {
            foreach (PawnSelectionRowView row in rows)
            {
                if (row != null)
                {
                    row.SelectionRequested -= OpenDialog;
                }
            }
        }

        if (dialogInstance != null)
        {
            dialogInstance.Hide();
        }
    }

    public string GetSelectedPawnId(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= playerSetup.PlayerCount)
        {
            throw new ArgumentOutOfRangeException(nameof(playerIndex));
        }

        return options[model.GetSelectedOptionIndex(playerIndex)].PawnId;
    }

    private void HandlePlayerCountChanged(int playerCount)
    {
        Refresh(playerCount);
        dialogInstance?.Hide();
    }

    private void OpenDialog(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= playerSetup.PlayerCount)
        {
            return;
        }

        var owners = new int[options.Length];
        for (int optionIndex = 0; optionIndex < options.Length; optionIndex++)
        {
            owners[optionIndex] = model.FindOwner(optionIndex, playerSetup.PlayerCount);
        }

        dialogInstance.Show(
            playerIndex,
            options,
            model.GetSelectedOptionIndex(playerIndex),
            owners,
            optionIndex => SelectOption(playerIndex, optionIndex));
    }

    private void SelectOption(int playerIndex, int optionIndex)
    {
        model.Select(playerIndex, optionIndex, playerSetup.PlayerCount);
        RefreshRows();
    }

    private void Refresh(int playerCount)
    {
        model.EnsureUniqueSelections(playerCount);
        RefreshRows();
    }

    private void RefreshRows()
    {
        for (int playerIndex = 0; playerIndex < rows.Length; playerIndex++)
        {
            int optionIndex = model.GetSelectedOptionIndex(playerIndex);
            rows[playerIndex].Render(options[optionIndex]);
        }
    }

    private void ValidateConfiguration()
    {
        if (playerSetup == null || dialogPrefab == null || dialogParent == null ||
            rows == null || rows.Length == 0 || options == null)
        {
            throw new InvalidOperationException(
                $"{name}'s pawn-selection dependencies are incomplete.");
        }

        if (rows.Length < playerSetup.MaximumPlayers ||
            options.Length < playerSetup.MaximumPlayers)
        {
            throw new InvalidOperationException(
                $"{name} needs a row and a unique pawn choice for every supported player.");
        }

        var pawnIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < options.Length; index++)
        {
            PawnSelectionOption option = options[index];
            if (option == null || string.IsNullOrWhiteSpace(option.PawnId) ||
                string.IsNullOrWhiteSpace(option.DisplayName))
            {
                throw new InvalidOperationException(
                    $"{name} has an incomplete pawn choice at index {index}.");
            }

            if (!pawnIds.Add(option.PawnId))
            {
                throw new InvalidOperationException(
                    $"{name} has duplicate pawn ID '{option.PawnId}'.");
            }
        }

        for (int index = 0; index < rows.Length; index++)
        {
            if (rows[index] == null || rows[index].PlayerIndex != index)
            {
                throw new InvalidOperationException(
                    $"{name} has an invalid pawn-selection row at index {index}.");
            }
        }
    }
}
