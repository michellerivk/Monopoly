using System;
using UnityEngine;

public class PropertyUIController : MonoBehaviour
{
    [Header("Referenecs")]
    [SerializeField] private PropertyUITextChanger propertyUITextChanger;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private GameObject purchasePanel;

    private Action<bool> pendingDecision;

    private void Awake() 
    {
        if (purchasePanel != null) purchasePanel.SetActive(false);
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
        pendingDecision = onDecision;

        propertyUITextChanger.SetHeadlineColor(property.PropertyColor);

        int balanceAfterPurchase = player.Money - property.PurchasePrice;

        propertyUITextChanger.SetUILabels(property.PurchasePrice, property.GetRent(0), property.MortgageValue, player.Money, balanceAfterPurchase);
        purchasePanel.SetActive(true);
    }

    public void Buy() => SubmitDecision(true);
    public void Decline() => SubmitDecision(false);

    private void SubmitDecision(bool shouldPurchase)
    {
        if (pendingDecision == null)
            return;

        Action<bool> callback = pendingDecision;
        pendingDecision = null;

        purchasePanel.SetActive(false);
        callback.Invoke(shouldPurchase);
    }
}
