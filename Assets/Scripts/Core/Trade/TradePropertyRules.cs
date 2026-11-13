using System;

public sealed class TradePropertyRules : ITradePropertyRules
{
    private readonly PropertyOwnershipTransferService transfers;
    public TradePropertyRules(PropertyOwnershipTransferService transfers)
    {
        this.transfers = transfers ?? throw new ArgumentNullException(nameof(transfers));
    }

    public TradeCheck CanTransfer(PlayerState owner, PlayerState recipient, PropertyDefinitionSO property)
    {
        if (property == null) return TradeCheck.Denied("A selected property is missing.");
        PropertyOwnershipTransferCheck check = transfers.CanTransfer(owner, recipient, property);
        return check.IsAllowed ? TradeCheck.Allowed() : TradeCheck.Denied(check.FailureReason switch
        {
            PropertyOwnershipTransferFailureReason.ColorGroupHasDevelopment =>
                "Sell every building in this color group before trading its properties.",
            PropertyOwnershipTransferFailureReason.PropertyIsNotOwnedBySeller =>
                "A selected property has changed owners. Edit the offer.",
            PropertyOwnershipTransferFailureReason.RecipientIsBankrupt => "A bankrupt player cannot trade.",
            _ => "Choose two different players."
        });
    }
}
