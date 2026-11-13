using System;
using System.Collections.Generic;

public sealed class TradeOfferValidator
{
    private readonly ITradePropertyRules properties;
    public TradeOfferValidator(ITradePropertyRules properties)
    {
        this.properties = properties ?? throw new ArgumentNullException(nameof(properties));
    }

    public TradeCheck Validate(TradeOffer offer)
    {
        if (offer == null) return TradeCheck.Denied("Create an offer first.");
        if (offer.Proposer == offer.Recipient) return TradeCheck.Denied("Choose another player.");
        if (offer.Proposer.IsBankrupt || offer.Recipient.IsBankrupt)
            return TradeCheck.Denied("A bankrupt player cannot trade.");
        if (offer.OfferedCash < 0 || offer.RequestedCash < 0)
            return TradeCheck.Denied("Cash amounts cannot be negative.");
        if (offer.OfferedCash > offer.Proposer.Money || offer.RequestedCash > offer.Recipient.Money)
            return TradeCheck.Denied("Each player must already have the cash they offer.");
        long proposerBalance = (long)offer.Proposer.Money - offer.OfferedCash + offer.RequestedCash;
        long recipientBalance = (long)offer.Recipient.Money - offer.RequestedCash + offer.OfferedCash;
        if (proposerBalance > int.MaxValue || recipientBalance > int.MaxValue)
            return TradeCheck.Denied("This trade would exceed a player's cash limit.");
        if (offer.OfferedCash == 0 && offer.RequestedCash == 0 &&
            offer.OfferedProperties.Count == 0 && offer.RequestedProperties.Count == 0)
            return TradeCheck.Denied("Select a property or enter a cash amount.");
        HashSet<PropertyDefinitionSO> selected = new();
        TradeCheck offered = ValidateProperties(offer.Proposer, offer.Recipient, offer.OfferedProperties, selected);
        return offered.IsAllowed
            ? ValidateProperties(offer.Recipient, offer.Proposer, offer.RequestedProperties, selected) : offered;
    }

    private TradeCheck ValidateProperties(PlayerState owner, PlayerState recipient,
        IReadOnlyList<PropertyDefinitionSO> list, HashSet<PropertyDefinitionSO> selected)
    {
        foreach (PropertyDefinitionSO property in list)
        {
            if (property == null) return TradeCheck.Denied("A selected property is missing.");
            if (!selected.Add(property)) return TradeCheck.Denied("A property can only appear once in an offer.");
            TradeCheck check = properties.CanTransfer(owner, recipient, property);
            if (!check.IsAllowed) return check;
        }
        return TradeCheck.Allowed();
    }
}
