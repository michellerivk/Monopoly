public interface ITradeService
{
    TradeCheck Validate(TradeOffer offer);
    TradeCheck TryExecute(TradeOffer offer);
}
