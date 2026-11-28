using System;

public sealed class GameCommand
{
    public GameCommand(GameCommandKind kind, Guid commandId, long expectedRevision, Guid decisionId,
        int? propertyIndex = null, int? bid = null, TradeCommandTerms trade = null)
    {
        Kind = kind;
        CommandId = commandId;
        ExpectedRevision = expectedRevision;
        DecisionId = decisionId;
        PropertyIndex = propertyIndex;
        Bid = bid;
        Trade = trade;
    }

    public GameCommandKind Kind { get; }
    public Guid CommandId { get; }
    public long ExpectedRevision { get; }
    public Guid DecisionId { get; }
    public int? PropertyIndex { get; }
    public int? Bid { get; }
    public TradeCommandTerms Trade { get; }

    internal bool IsWellFormed =>
        CommandId != Guid.Empty && DecisionId != Guid.Empty && ExpectedRevision >= 0 &&
        PropertyIndex.HasValue == RequiresProperty && (!PropertyIndex.HasValue || PropertyIndex >= 0) &&
        Bid.HasValue == (Kind == GameCommandKind.PlaceAuctionBid) && (!Bid.HasValue || Bid > 0) &&
        (Trade != null) == (Kind == GameCommandKind.ProposeTrade);

    private bool RequiresProperty => Kind is GameCommandKind.BuyProperty or GameCommandKind.DeclinePurchase
        or GameCommandKind.MortgageProperty or GameCommandKind.RedeemMortgage
        or GameCommandKind.BuyDevelopment or GameCommandKind.SellDevelopment;

    internal bool HasSameContents(GameCommand other) =>
        other != null && Kind == other.Kind && CommandId == other.CommandId &&
        ExpectedRevision == other.ExpectedRevision && DecisionId == other.DecisionId &&
        PropertyIndex == other.PropertyIndex && Bid == other.Bid &&
        (Trade == null ? other.Trade == null : Trade.HasSameContents(other.Trade));
}
