using System;

public sealed class TradeOfferSession : ITradeOfferReader
{
    private readonly ITradeService trades;
    private bool deciding;
    public TradeStage Stage { get; private set; }
    public TradeOffer Offer { get; private set; }
    public TradeOfferSession(ITradeService trades)
    {
        this.trades = trades ?? throw new ArgumentNullException(nameof(trades));
    }

    internal static TradeOfferSession Restore(ITradeService trades, TradeStage stage, TradeOffer offer) =>
        new(trades) { Stage = stage, Offer = offer };
    public TradeCheck Propose(TradeOffer offer)
    {
        if (Stage != TradeStage.Draft) return TradeCheck.Denied("This offer is already under review.");
        TradeCheck check = trades.Validate(offer);
        if (!check.IsAllowed) return check;
        Offer = offer;
        Stage = TradeStage.Review;
        return check;
    }
    public TradeCheck Accept(PlayerState reviewer)
    {
        if (deciding || Stage != TradeStage.Review || reviewer != Offer.Recipient)
            return TradeCheck.Denied("Only the recipient can accept a pending offer.");
        deciding = true;
        try
        {
            TradeCheck check = trades.TryExecute(Offer);
            if (check.IsAllowed) Stage = TradeStage.Accepted;
            return check;
        }
        finally { deciding = false; }
    }
    public bool Decline(PlayerState reviewer)
    {
        if (deciding || Stage != TradeStage.Review || reviewer != Offer.Recipient) return false;
        Stage = TradeStage.Declined;
        return true;
    }
    public bool Edit()
    {
        if (deciding || Stage != TradeStage.Review) return false;
        Offer = null;
        Stage = TradeStage.Draft;
        return true;
    }
}
