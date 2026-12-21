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

    private IGameCommandBinding pendingDecision;
    private PropertyDefinitionSO pendingProperty;

    private void Awake()
    {
        ValidateReferences();
        DisableDecisionControls();
        purchasePanel.SetActive(false);
    }

    private void OnEnable()
    {
        boardSpaceResolver.PurchaseOffered += HandlePurchaseOffered;
        boardSpaceResolver.PurchaseClosed += QueueCurrentPurchase;
        // The offer may have been made while this panel was off.
        QueueCurrentPurchase();
    }

    // Hiding the panel leaves the offer open. Only the player decides.
    private void OnDisable()
    {
        boardSpaceResolver.PurchaseOffered -= HandlePurchaseOffered;
        boardSpaceResolver.PurchaseClosed -= QueueCurrentPurchase;
        // Without an open offer there is nothing to hide, and the scene may already be closing.
        if (pendingProperty != null) ClosePanel();
    }

    private void HandlePurchaseOffered(PlayerState player, PropertyDefinitionSO property, Guid id) =>
        QueueCurrentPurchase();

    private void QueueCurrentPurchase() => boardSpaceResolver.Presentation.Show(ShowCurrentPurchase);

    private void ShowCurrentPurchase()
    {
        if (!isActiveAndEnabled || boardSpaceResolver.Presentation.IsMatchOver) return;
        if (!boardSpaceResolver.TryReadPurchase(out PlayerState buyer, out PropertyDefinitionSO property, out Guid id))
        {
            ClosePanel();
            return;
        }

        if (pendingDecision?.DecisionId == id) return;

        // Online, the others see the offer but cannot answer it.
        pendingDecision = boardSpaceResolver.BindPurchase(buyer, id);
        pendingProperty = property;
        propertyUITextChanger.SetHeadlineColor(property.PropertyColor);
        propertyUITextChanger.SetUILabels(property, buyer.Money, buyer.Money - property.PurchasePrice);
        EnableDecisionControls(buyer.Money >= property.PurchasePrice);
        purchasePanel.SetActive(true);
    }

    private void ClosePanel()
    {
        pendingDecision = null;
        pendingProperty = null;
        DisableDecisionControls();
        purchasePanel.SetActive(false);
    }

    public void Buy() => SubmitDecision(GameCommandKind.BuyProperty);

    public void Decline() => SubmitDecision(GameCommandKind.DeclinePurchase);

    private void SubmitDecision(GameCommandKind kind)
    {
        IGameCommandBinding decision = pendingDecision;
        if (decision == null) return;

        int property = boardSpaceResolver.GetPropertyCommandIndex(pendingProperty);
        ClosePanel();
        if (boardSpaceResolver.Presentation.IsMatchOver) return;

        decision.Submit(kind, property, completed: result =>
        {
            // A refused answer leaves the offer open, so it is shown again.
            if (!result.IsAccepted) ShowCurrentPurchase();
        });
    }

    private void EnableDecisionControls(bool canBuy)
    {
        buyButton.interactable = canBuy && pendingDecision != null;
        declineButton.interactable = pendingDecision != null;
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
