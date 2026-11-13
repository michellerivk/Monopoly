using System;

public sealed class TradeService : ITradeService
{
    private readonly TradeOfferValidator validator;
    private readonly ITradeSettlement settlement;
    private bool executing;
    public TradeService(TradeOfferValidator validator, ITradeSettlement settlement)
    {
        this.validator = validator ?? throw new ArgumentNullException(nameof(validator));
        this.settlement = settlement ?? throw new ArgumentNullException(nameof(settlement));
    }
    public TradeCheck Validate(TradeOffer offer) => validator.Validate(offer);
    public TradeCheck TryExecute(TradeOffer offer)
    {
        if (executing) return TradeCheck.Denied("A trade is already being settled.");
        TradeCheck check = Validate(offer);
        if (!check.IsAllowed) return check;
        executing = true;
        try
        {
            return settlement.TryCommit(offer) ? TradeCheck.Allowed() :
                TradeCheck.Denied("Ownership changed. Edit the offer before trying again.");
        }
        finally { executing = false; }
    }
}
