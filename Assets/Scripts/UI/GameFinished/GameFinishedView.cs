using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class GameFinishedView : MonoBehaviour, IGameFinishedView
{
    [SerializeField] private GameObject screen;
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text winnerName;
    [SerializeField] private TMP_Text pawnLabel;
    [SerializeField] private Image pawnColorBand;
    [SerializeField] private TMP_Text finalMoney;
    [SerializeField] private TMP_Text properties;
    [SerializeField] private TMP_Text railroadsAndUtilities;
    [SerializeField] private TMP_Text buildings;
    [SerializeField] private TMP_Text rentCollected;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private TMP_Text playAgainLabel;
    [SerializeField] private Button mainMenuButton;

    public event Action PlayAgainRequested;
    public event Action MainMenuRequested;

    private void Awake()
    {
        if (screen == null || heading == null || winnerName == null ||
            pawnLabel == null || pawnColorBand == null || finalMoney == null ||
            properties == null || railroadsAndUtilities == null || buildings == null ||
            rentCollected == null || playAgainButton == null || playAgainLabel == null || mainMenuButton == null)
        {
            throw new InvalidOperationException($"{name}'s game-finished view references are incomplete.");
        }

        playAgainButton.onClick.AddListener(NotifyPlayAgainRequested);
        mainMenuButton.onClick.AddListener(NotifyMainMenuRequested);
    }

    private void OnDestroy()
    {
        if (playAgainButton != null)
        {
            playAgainButton.onClick.RemoveListener(NotifyPlayAgainRequested);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveListener(NotifyMainMenuRequested);
        }
    }

    public void Render(GameFinishedModel model)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        heading.text = model.Heading;
        winnerName.richText = false;
        winnerName.text = model.WinnerName;
        winnerName.fontSizeMax = winnerName.fontSize;
        winnerName.enableAutoSizing = true;
        winnerName.fontSizeMin = 18f;
        pawnLabel.text = model.PawnLabel;
        pawnColorBand.color = model.PawnColor;
        pawnLabel.color = model.PawnColor.grayscale > 0.5f ? Color.black : Color.white;
        finalMoney.text = model.FinalMoney;
        properties.text = model.Properties;
        railroadsAndUtilities.text = model.RailroadsAndUtilities;
        buildings.text = model.Buildings;
        rentCollected.text = model.RentCollected;
    }

    public void SetVisible(bool visible)
    {
        screen.SetActive(visible);
        if (visible && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(playAgainButton.gameObject);
        }
    }

    public void SetNavigationInteractable(bool interactable)
    {
        playAgainButton.interactable = interactable;
        mainMenuButton.interactable = interactable;
    }

    public void SetPlayAgain(string label, bool available)
    {
        playAgainLabel.text = label;
        playAgainButton.interactable = available;
    }

    private void NotifyPlayAgainRequested()
    {
        if (screen.activeInHierarchy && playAgainButton.interactable)
        {
            PlayAgainRequested?.Invoke();
        }
    }

    private void NotifyMainMenuRequested()
    {
        if (screen.activeInHierarchy && mainMenuButton.interactable)
        {
            MainMenuRequested?.Invoke();
        }
    }
}
