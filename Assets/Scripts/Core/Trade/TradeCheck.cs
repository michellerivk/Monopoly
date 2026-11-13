public readonly struct TradeCheck
{
    public bool IsAllowed { get; }
    public string Message { get; }
    private TradeCheck(bool allowed, string message) { IsAllowed = allowed; Message = message; }
    public static TradeCheck Allowed() => new(true, string.Empty);
    public static TradeCheck Denied(string message) => new(false, message);
}
