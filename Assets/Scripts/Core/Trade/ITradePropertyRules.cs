public interface ITradePropertyRules
{
    TradeCheck CanTransfer(PlayerState owner, PlayerState recipient, PropertyDefinitionSO property);
}
