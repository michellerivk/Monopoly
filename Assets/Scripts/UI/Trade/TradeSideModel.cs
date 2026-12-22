using System.Collections.Generic;
using UnityEngine;

public sealed class TradeSideModel
{
    public string Title { get; set; }
    public Color PlayerColor { get; set; }
    public string CashText { get; set; }
    public string CashAmount { get; set; } = string.Empty;
    public string BalanceText { get; set; } = string.Empty;
    public string ChosenText { get; set; } = string.Empty;
    public string EmptyText { get; set; }
    public List<TradePropertyOptionModel> Properties { get; } = new();
}
