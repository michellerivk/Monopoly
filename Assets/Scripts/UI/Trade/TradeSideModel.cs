using System.Collections.Generic;

public sealed class TradeSideModel
{
    public string PlayerName { get; set; }
    public string CashLabel { get; set; }
    public string CashText { get; set; }
    public string BalanceText { get; set; }
    public List<TradePropertyOptionModel> Properties { get; } = new();
}
