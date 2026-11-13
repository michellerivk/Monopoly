namespace Monopoly.Tests
{
    internal sealed class RejectedTradeSettlement : ITradeSettlement
    {
        public bool TryCommit(TradeOffer offer) => false;
    }
}
