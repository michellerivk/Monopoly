using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The way from a local match to the main menu. An online match has its own Leave button.
[DisallowMultipleComponent]
public sealed class LocalMatchExit : MonoBehaviour
{
    [SerializeField] private LocalGameSession session;
    [SerializeField] private GameEconomyBootstrap economy;
    [SerializeField] private SceneSwitcher scenes;
    [SerializeField] private Button openButton;
    [SerializeField] private GameObject window;
    [SerializeField] private TMP_Text saveMessage;
    [SerializeField] private Button stayButton;
    [SerializeField] private Button leaveButton;

    private void Awake()
    {
        if (session == null || economy == null || scenes == null || openButton == null || window == null ||
            saveMessage == null || stayButton == null || leaveButton == null)
            throw new InvalidOperationException($"{name}'s references are incomplete.");

        openButton.onClick.AddListener(Ask);
        stayButton.onClick.AddListener(Close);
        leaveButton.onClick.AddListener(Leave);
        session.GameEnded += HideForResults;
        window.SetActive(false);
    }

    private void Start()
    {
        if (session.IsOnline || session.IsGameOver) Hide();
    }

    private void OnDestroy()
    {
        if (session != null) session.GameEnded -= HideForResults;
    }

    private void Ask()
    {
        saveMessage.text = MatchSaveMessages.Describe(economy.SaveState);
        window.SetActive(true);
    }

    private void Close() => window.SetActive(false);

    private void Leave()
    {
        Close();
        scenes.LoadMainMenu();
    }

    // The screen with the results has its own way to the main menu.
    private void HideForResults(PlayerState winner) => Hide();

    private void Hide() => gameObject.SetActive(false);
}
