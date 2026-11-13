public interface ITradeSettlement
{
    // The caller must validate the offer immediately before committing it.
    bool TryCommit(TradeOffer offer);
}
