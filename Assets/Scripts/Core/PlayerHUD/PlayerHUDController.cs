using GameFeedback;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHUDController : MonoBehaviour
{
    [SerializeField] private PropertiesWindowView propertiesWindow;
    [SerializeField] private BoardDefinitionSO boardDefinition;
    [SerializeField] private LocalGameSession localGameSession;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private TextMeshProUGUI currentPlayerText;
    [SerializeField] private TextMeshProUGUI playerNameText;
    [SerializeField] private MoneyLabel playerMoney;
    [SerializeField] private TextMeshProUGUI propertiesHeading;
    [SerializeField] private Image currentPlayerColor;
    [SerializeField] private Image playerColor;
    [SerializeField] private PopFeedback turnSign;

    private PlayerState displayedPlayer;

    private void OnEnable()
    {
        localGameSession.TurnStarted += HandleTurnStarted;
        boardSpaceResolver.BoardState.OwnershipChanged += HandleOwnershipChanged;
        boardSpaceResolver.BoardState.Mortgages.Changed += HandleMortgageChanged;

        // Also refresh if the HUD is enabled after the turn has already started.
        if (localGameSession.CurrentPlayer != null)
        {
            ShowTurn(localGameSession.CurrentPlayer);
        }
    }

    private void OnDisable()
    {
        localGameSession.TurnStarted -= HandleTurnStarted;
        boardSpaceResolver.BoardState.OwnershipChanged -= HandleOwnershipChanged;
        boardSpaceResolver.BoardState.Mortgages.Changed -= HandleMortgageChanged;
        UnsubscribeFromDisplayedPlayer();
    }
    private void OnDestroy()
    {
        UnsubscribeFromDisplayedPlayer();
    }

    private void HandleOwnershipChanged(PropertyDefinitionSO property, PlayerState owner)
    {
        // Refresh on removals too, where owner is null.
        RefreshProperties();
    }

    private void HandleMortgageChanged(PropertyDefinitionSO property, bool mortgaged) => RefreshProperties();

    private void HandleTurnStarted(PlayerState current)
    {
        ShowTurn(current);
        // Online the sign only calls the player who sits at this computer.
        if (localGameSession.IsLocal(current) && !boardSpaceResolver.Presentation.IsJumping) turnSign.Play();
    }

    // A local game shows the player whose turn it is. Online everyone sees themselves.
    private void ShowTurn(PlayerState current)
    {
        PlayerState local = localGameSession.LocalPlayer;
        currentPlayerText.text = current == local ? "Your turn" : $"{current.DisplayName}'s turn";
        currentPlayerColor.color = ColorOf(current);
        ShowPlayer(local ?? current);
    }

    private void ShowPlayer(PlayerState player)
    {
        // Only a change of the same player's money is counted.
        bool isSamePlayer = player == displayedPlayer;
        UnsubscribeFromDisplayedPlayer();

        displayedPlayer = player;
        displayedPlayer.OnMoneyChanged += RefreshMoney;

        QueueMoney(atOnce: !isSamePlayer || boardSpaceResolver.Presentation.IsJumping);

        bool isYou = player == localGameSession.LocalPlayer;
        playerNameText.text = isYou ? $"You · {player.DisplayName}" : player.DisplayName;
        propertiesHeading.text = isYou ? "Your properties" : $"{player.DisplayName}'s properties";
        playerColor.color = ColorOf(player);

        RefreshProperties();
    }

    private Color ColorOf(PlayerState player)
    {
        Color color = localGameSession.GetPawnForPlayer(player).GetComponentInChildren<Renderer>(true).sharedMaterial.color;
        color.a = 1f;
        return color;
    }

    private void UnsubscribeFromDisplayedPlayer()
    {
        if (displayedPlayer == null)
        {
            return;
        }

        displayedPlayer.OnMoneyChanged -= RefreshMoney;
        displayedPlayer = null;
    }

    private void RefreshProperties()
    {
        if (displayedPlayer == null)
            return;

        propertiesWindow.Refresh(displayedPlayer, boardDefinition, boardSpaceResolver.BoardState.Mortgages);
    }

    private void RefreshMoney() => QueueMoney(atOnce: boardSpaceResolver.Presentation.IsJumping);

    private void QueueMoney(bool atOnce)
    {
        if (displayedPlayer == null)
        {
            return;
        }

        PlayerState player = displayedPlayer;
        int money = player.Money;
        boardSpaceResolver.Presentation.Show(() =>
        {
            if (!isActiveAndEnabled || displayedPlayer != player) return;
            if (atOnce) playerMoney.Show(money);
            else playerMoney.CountTo(money);
        });
    }
}
