public interface IPropertyAuctionReader
{
    PlayerState CurrentBidder { get; }
    PlayerState HighestBidder { get; }
    int HighestBid { get; }
    int MinimumBid { get; }
    bool IsComplete { get; }
    bool CanBid(PlayerState player, int amount);
}
