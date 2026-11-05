using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public sealed class PlayerSetupController : MonoBehaviour
{
    [SerializeField] private PlayerSetupPresentation presentation;
    [SerializeField] private PawnSelectionController pawnSelectionController;
    [SerializeField] private StartGameButton startGameButton;

    public event Action<PlayerSetupData> SetupSubmitted;

    public PlayerSetupData CurrentSetup { get; private set; }

    private void Awake()
    {
        ValidateConfiguration();
    }

    private void OnEnable()
    {
        startGameButton.StartGamePressed += SavePlayerInfo;
    }

    private void OnDisable()
    {
        if (startGameButton != null)
        {
            startGameButton.StartGamePressed -= SavePlayerInfo;
        }
    }

    private void SavePlayerInfo()
    {
        CurrentSetup = BuildSetupData();
        PlayerSetupDataStore.Set(CurrentSetup);
        SetupSubmitted?.Invoke(CurrentSetup);
    }

    public PlayerSetupData BuildSetupData()
    {
        int playerCount = presentation.PlayerCount;

        IReadOnlyList<TMP_InputField> playerNameFields = presentation.PlayerNameFields;
        
        var players = new List<PlayerSetupEntry>(playerCount);

        for (int index = 0; index < playerCount; index++)
        {
            string displayName = playerNameFields[index].text.Trim();

            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = $"Player {index + 1}";
            }

            players.Add(new PlayerSetupEntry(
                displayName,
                pawnSelectionController.GetSelectedPawnId(index)));
        }

        return new PlayerSetupData(players);
    }

    private void ValidateConfiguration()
    {
        if (presentation == null || pawnSelectionController == null || startGameButton == null)
        {
            throw new InvalidOperationException(
                $"{name}'s player-setup dependencies are incomplete.");
        }

        for (int index = 0; index < presentation.PlayerNameFields.Count; index++)
        {
            if (presentation.PlayerNameFields[index] == null)
            {
                throw new InvalidOperationException(
                    $"{name} has no player-name field assigned at index {index}.");
            }
        }
    }
}
