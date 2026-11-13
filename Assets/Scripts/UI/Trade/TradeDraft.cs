using System;
using System.Collections.Generic;

public sealed class TradeDraft
{
    private readonly HashSet<PropertyDefinitionSO> offered = new();
    private readonly HashSet<PropertyDefinitionSO> requested = new();
    public PlayerState Proposer { get; }
    public PlayerState Recipient { get; private set; }
    public string OfferedCashText { get; set; } = "0";
    public string RequestedCashText { get; set; } = "0";
    public TradeDraft(PlayerState proposer, PlayerState recipient)
    {
        Proposer = proposer ?? throw new ArgumentNullException(nameof(proposer));
        SetRecipient(recipient);
    }
    public void SetRecipient(PlayerState recipient)
    {
        Recipient = recipient ?? throw new ArgumentNullException(nameof(recipient));
        requested.Clear();
        RequestedCashText = "0";
    }
    public void Select(PropertyDefinitionSO property, bool proposerSide, bool selected)
    {
        HashSet<PropertyDefinitionSO> list = proposerSide ? offered : requested;
        if (selected) list.Add(property);
        else list.Remove(property);
    }
    public bool IsSelected(PropertyDefinitionSO property, bool proposerSide) =>
        (proposerSide ? offered : requested).Contains(property);
    public TradeCheck CreateOffer(out TradeOffer offer)
    {
        offer = null;
        if (!TradeCashParser.TryParse(OfferedCashText, out int offeredCash) ||
            !TradeCashParser.TryParse(RequestedCashText, out int requestedCash))
            return TradeCheck.Denied("Enter whole-dollar cash amounts between 0 and 2,147,483,647.");
        offer = new TradeOffer(Proposer, Recipient, offeredCash, requestedCash, offered, requested);
        return TradeCheck.Allowed();
    }
}
