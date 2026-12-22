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
    [SerializeField] private TextMeshProUGUI playerMoney;
    [SerializeField] private TextMeshProUGUI propertiesHeading;
    [SerializeField] private Image currentPlayerColor;
    [SerializeField] private Image playerColor;

    private PlayerState displayedPlayer;

    private void OnEnable()
    {
        localGameSession.TurnStarted += ShowTurn;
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
        localGameSession.TurnStarted -= ShowTurn;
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
        UnsubscribeFromDisplayedPlayer();

        displayedPlayer = player;
        displayedPlayer.OnMoneyChanged += RefreshMoney;

        RefreshMoney();
        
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

    private void RefreshMoney()
    {
        if (displayedPlayer == null)
        {
            return;
        }

        PlayerState player = displayedPlayer;
        int money = player.Money;
        boardSpaceResolver.Presentation.Show(() =>
        {
            if (isActiveAndEnabled && displayedPlayer == player) playerMoney.text = money.ToString();
        });
    }
}
