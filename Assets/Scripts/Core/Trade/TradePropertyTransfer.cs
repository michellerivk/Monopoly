public readonly struct TradePropertyTransfer
{
    public PropertyDefinitionSO Property { get; }
    public PlayerState From { get; }
    public PlayerState To { get; }
    public TradePropertyTransfer(PropertyDefinitionSO property, PlayerState from, PlayerState to)
    {
        Property = property;
        From = from;
        To = to;
    }
}
