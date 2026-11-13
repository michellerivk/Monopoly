namespace Monopoly.Tests
{
    internal sealed class CashOnlyTradePropertyRules : ITradePropertyRules
    {
        public TradeCheck CanTransfer(PlayerState owner, PlayerState recipient, PropertyDefinitionSO property) =>
            TradeCheck.Denied("This fixture only exchanges cash.");
    }
}
