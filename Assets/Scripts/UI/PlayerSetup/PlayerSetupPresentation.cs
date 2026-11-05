using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PlayerSetupPresentation : MonoBehaviour
{
    [Header("Player count")]
    [SerializeField, Min(1)] private int minimumPlayers = 2;
    [SerializeField, Min(1)] private int maximumPlayers = 4;
    [SerializeField, Min(1)] private int initialPlayerCount = 2;
    [SerializeField] private Slider playerCountSlider;
    [SerializeField] private TMP_Text playerCountLabel;

    [Header("Player rows")]
    [SerializeField] private GameObject[] playerRows;
    [SerializeField] private TMP_InputField[] playerNameFields;

    public event Action<int> PlayerCountChanged;

    public int PlayerCount => playerCountSlider == null
        ? Mathf.Clamp(initialPlayerCount, minimumPlayers, maximumPlayers)
        : Mathf.RoundToInt(playerCountSlider.value);

    public int MaximumPlayers => maximumPlayers;
    public IReadOnlyList<TMP_InputField> PlayerNameFields => playerNameFields;

    private void Awake()
    {
        ValidateConfiguration();
        ApplyRange(initialPlayerCount);
    }

    private void OnEnable()
    {
        playerCountSlider.onValueChanged.AddListener(HandlePlayerCountChanged);
        HandlePlayerCountChanged(playerCountSlider.value);
    }

    private void OnDisable()
    {
        if (playerCountSlider != null)
        {
            playerCountSlider.onValueChanged.RemoveListener(HandlePlayerCountChanged);
        }
    }

    public void ConfigurePlayerCountRange(int minimum, int maximum, int selectedPlayerCount)
    {
        if (minimum < 1 || maximum < minimum)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximum),
                $"Player count range {minimum}-{maximum} is invalid.");
        }

        if (maximum > playerRows.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximum),
                $"{name} only has {playerRows.Length} player rows.");
        }

        minimumPlayers = minimum;
        maximumPlayers = maximum;
        initialPlayerCount = Mathf.Clamp(selectedPlayerCount, minimum, maximum);
        ApplyRange(initialPlayerCount);
    }

    private void ApplyRange(int selectedPlayerCount)
    {
        playerCountSlider.wholeNumbers = true;
        playerCountSlider.minValue = minimumPlayers;
        playerCountSlider.maxValue = maximumPlayers;
        playerCountSlider.SetValueWithoutNotify(
            Mathf.Clamp(selectedPlayerCount, minimumPlayers, maximumPlayers));
        HandlePlayerCountChanged(playerCountSlider.value);
    }

    private void HandlePlayerCountChanged(float value)
    {
        int selectedPlayerCount = Mathf.RoundToInt(value);
        playerCountLabel.text = selectedPlayerCount.ToString();

        for (int index = 0; index < playerRows.Length; index++)
        {
            bool isActivePlayer = index < selectedPlayerCount;
            CanvasGroup rowCanvasGroup = playerRows[index].GetComponent<CanvasGroup>();

            if (rowCanvasGroup == null)
            {
                continue;
            }

            rowCanvasGroup.alpha = isActivePlayer ? 1f : 0.48f;
            rowCanvasGroup.interactable = isActivePlayer;
            rowCanvasGroup.blocksRaycasts = isActivePlayer;
        }

        PlayerCountChanged?.Invoke(selectedPlayerCount);
    }

    private void ValidateConfiguration()
    {
        if (maximumPlayers < minimumPlayers)
        {
            throw new InvalidOperationException(
                $"{name}'s maximum player count is lower than its minimum.");
        }

        if (playerCountSlider == null || playerCountLabel == null)
        {
            throw new InvalidOperationException(
                $"{name}'s player-count presentation is incomplete.");
        }

        if (playerRows == null || playerNameFields == null ||
            playerRows.Length != playerNameFields.Length)
        {
            throw new InvalidOperationException(
                $"{name} must have one name field for every player row.");
        }

        if (maximumPlayers > playerRows.Length)
        {
            throw new InvalidOperationException(
                $"{name} supports {maximumPlayers} players but only has {playerRows.Length} rows.");
        }

        for (int index = 0; index < playerRows.Length; index++)
        {
            if (playerRows[index] == null || playerNameFields[index] == null)
            {
                throw new InvalidOperationException(
                    $"{name} has an incomplete player row at index {index}.");
            }
        }
    }
}
