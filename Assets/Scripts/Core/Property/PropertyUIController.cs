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

    private Action<bool> pendingDecision;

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

        pendingDecision = onDecision;

        propertyUITextChanger.SetHeadlineColor(property.PropertyColor);

        int balanceAfterPurchase = player.Money - property.PurchasePrice;

        propertyUITextChanger.SetUILabels(property, player.Money, balanceAfterPurchase);
        EnableDecisionControls(player.Money >= property.PurchasePrice);
        purchasePanel.SetActive(true);
    }

    public void Buy() => SubmitDecision(true);
    public void Decline() => SubmitDecision(false);

    private void SubmitDecision(bool shouldPurchase)
    {
        if (pendingDecision == null)
        {
            return;
        }

        DisableDecisionControls();

        Action<bool> callback = pendingDecision;
        pendingDecision = null;

        purchasePanel.SetActive(false);
        callback.Invoke(shouldPurchase);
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
