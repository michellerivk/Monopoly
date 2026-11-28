using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class PropertyUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PropertyUITextChanger propertyUITextChanger;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private GameObject purchasePanel;
    [SerializeField] private Button buyButton;
    [SerializeField] private Button declineButton;

    private LocalCommandBinding pendingDecision;
    private PlayerState pendingBuyer;
    private PropertyDefinitionSO pendingProperty;
    private bool decisionVisible;

    private void Awake()
    {
        ValidateReferences();
        DisableDecisionControls();
        purchasePanel.SetActive(false);
    }

    private void OnEnable()
    {
        boardSpaceResolver.PurchaseOffered += HandlePurchaseOffered;
    }

    private void OnDisable()
    {
        boardSpaceResolver.PurchaseOffered -= HandlePurchaseOffered;

        // If the UI controller gets disabled while the player is still choosing, automatically decline the offer.
        SubmitDecision(false);
    }

    private void HandlePurchaseOffered(PlayerState player,
                                       PropertyDefinitionSO property,
                                       Action<bool> onDecision)
    {
        if (pendingDecision != null)
        {
            throw new InvalidOperationException(
                $"{name} received another purchase offer before resolving the current one.");
        }

        Guid id = boardSpaceResolver.LandingCommands.RegisterPurchase(player, property, onDecision);
        LocalCommandBinding binding = boardSpaceResolver.CommandInput.Bind(player, id);
        pendingBuyer = player;
        pendingProperty = property;
        pendingDecision = binding;
        boardSpaceResolver.Presentation.Show(() => ShowPurchase(binding));
    }

    private void ShowPurchase(LocalCommandBinding decision)
    {
        if (!isActiveAndEnabled || pendingDecision != decision || boardSpaceResolver.Presentation.IsMatchOver) return;

        PlayerState player = pendingBuyer;
        PropertyDefinitionSO property = pendingProperty;
        decisionVisible = true;
        propertyUITextChanger.SetHeadlineColor(property.PropertyColor);

        int balanceAfterPurchase = player.Money - property.PurchasePrice;

        propertyUITextChanger.SetUILabels(property, player.Money, balanceAfterPurchase);
        EnableDecisionControls(player.Money >= property.PurchasePrice);
        purchasePanel.SetActive(true);
    }

    public void Buy()
    {
        if (decisionVisible) SubmitDecision(true);
    }

    public void Decline()
    {
        if (decisionVisible) SubmitDecision(false);
    }

    private void SubmitDecision(bool shouldPurchase)
    {
        LocalCommandBinding decision = pendingDecision;
        if (decision == null) return;

        DisableDecisionControls();
        decisionVisible = false;

        PlayerState buyer = pendingBuyer;
        PropertyDefinitionSO property = pendingProperty;
        pendingDecision = null;
        pendingBuyer = null;
        pendingProperty = null;
        purchasePanel.SetActive(false);
        if (boardSpaceResolver.Presentation.IsMatchOver) return;

        GameCommandKind kind = shouldPurchase ? GameCommandKind.BuyProperty : GameCommandKind.DeclinePurchase;
        GameCommandResult result = decision.Submit(kind, boardSpaceResolver.CommandInput.Catalog.IndexOf(property));
        if (!result.IsAccepted && isActiveAndEnabled && boardSpaceResolver.LandingCommands.IsPendingPurchase(decision.DecisionId))
        {
            pendingDecision = decision;
            pendingBuyer = buyer;
            pendingProperty = property;
            ShowPurchase(decision);
        }
    }

    private void EnableDecisionControls(bool canBuy)
    {
        buyButton.interactable = canBuy;
        declineButton.interactable = true;
    }

    private void DisableDecisionControls()
    {
        buyButton.interactable = false;
        declineButton.interactable = false;
    }

    private void ValidateReferences()
    {
        if (propertyUITextChanger == null || boardSpaceResolver == null ||
            purchasePanel == null || buyButton == null || declineButton == null)
        {
            throw new InvalidOperationException(
                $"{name}'s purchase UI references are incomplete.");
        }
    }
}
