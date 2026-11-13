public sealed class PropertyAuctionResult
{
    public PlayerState Winner { get; }
    public int Price { get; }
    public bool WasAwarded { get; }

    public PropertyAuctionResult(PlayerState winner, int price, bool wasAwarded)
    {
        Winner = winner;
        Price = price;
        WasAwarded = wasAwarded;
    }
}
