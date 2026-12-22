using System;
using UnityEngine;

public sealed class PropertyAcquisitionResolver : IPropertyAcquisitionResolver
{
    private readonly BoardState board;

    public event Action<PlayerState, PropertyDefinitionSO, Action<bool>> PurchaseOffered;
    public event Action<PlayerState, PropertyDefinitionSO> PropertyPurchased;
    public event Action<PlayerState, PropertyDefinitionSO, Action> AuctionRequested;

    public PropertyAcquisitionResolver(BoardState board)
    {
        this.board = board ?? throw new ArgumentNullException(nameof(board));
    }

    public void Resolve(PlayerState player, PropertyDefinitionSO property, Action completed)
    {
        if (player == null) throw new ArgumentNullException(nameof(player));
        if (property == null) throw new ArgumentNullException(nameof(property));
        if (completed == null) throw new ArgumentNullException(nameof(completed));

        if (board.GetOwner(property) != null)
        {
            completed();
            return;
        }

        if (!CanOffer(player, property))
        {
            RequestAuction(player, property, completed);
            return;
        }

        Action<PlayerState, PropertyDefinitionSO, Action<bool>> handlers = PurchaseOffered;
        if (handlers == null)
        {
            RequestAuction(player, property, completed);
            return;
        }

        bool decisionHandled = false;
        handlers(player, property, shouldPurchase =>
        {
            if (decisionHandled) return;
            decisionHandled = true;
            if (ApplyDecision(player, property, shouldPurchase))
            {
                completed();
                return;
            }
            RequestAuction(player, property, completed);
        });
    }

    public bool CanOffer(PlayerState player, PropertyDefinitionSO property) =>
        board.GetOwner(property) == null && player.Money >= property.PurchasePrice;

    public bool ApplyDecision(PlayerState player, PropertyDefinitionSO property, bool shouldPurchase)
    {
        if (shouldPurchase && board.TryPurchase(property, player))
        {
            Debug.Log($"[Property] {player.DisplayName} purchased " +
                $"{property.DisplayName} for ${property.PurchasePrice} and now has {player.Money}.");
            board.Notifications.Notify(PropertyPurchased, handler => handler(player, property));
            return true;
        }

        Debug.Log(shouldPurchase
            ? $"[Property] {player.DisplayName} could not purchase {property.DisplayName} and still has {player.Money}."
            : $"[Property] {player.DisplayName} declined {property.DisplayName} and still has {player.Money}.");
        return false;
    }
    private void RequestAuction(PlayerState player, PropertyDefinitionSO property, Action completed)
    {
        if (board.GetOwner(property) != null)
        {
            completed();
            return;
        }

        Action<PlayerState, PropertyDefinitionSO, Action> handlers = AuctionRequested;
        if (handlers == null)
        {
            // The UI may already be disabled during scene teardown. Leave the property unsold.
            completed();
            return;
        }

        bool auctionCompleted = false;
        handlers(player, property, () =>
        {
            if (auctionCompleted) return;
            auctionCompleted = true;
            completed();
        });
    }
}
