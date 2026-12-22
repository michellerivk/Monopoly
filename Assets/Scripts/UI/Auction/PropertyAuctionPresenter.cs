using System;
using System.Globalization;

public sealed class PropertyAuctionPresenter
{
    public PropertyAuctionModel Present(
        PropertyDefinitionSO property, IPropertyAuctionReader auction,
        string bidText, PropertyAuctionResult result, bool canAct = true)
    {
        if (property == null) throw new ArgumentNullException(nameof(property));
        if (auction == null) throw new ArgumentNullException(nameof(auction));

        PlayerState bidder = auction.CurrentBidder;
        bool canBid = canAct && AuctionBidParser.TryParse(bidText, out int amount) && auction.CanBid(bidder, amount);
        string group = string.IsNullOrWhiteSpace(property.CityName) ? property.Group.ToString() : property.CityName;
        string highest = auction.HighestBidder == null
            ? "No bids yet"
            : $"Highest bid: {Money(auction.HighestBid)} by {auction.HighestBidder.DisplayName}";

        return new PropertyAuctionModel(
            result == null ? "PROPERTY AUCTION" : "AUCTION RESULT",
            property.DisplayName,
            property.PropertyColor,
            $"Bank price: {Money(property.PurchasePrice)}    |    {group}",
            highest,
            bidder == null ? "Bidding complete" : $"{bidder.DisplayName}'s bid",
            bidder == null ? "" : $"Available cash: {Money(bidder.Money)}",
            canAct || result != null || bidder == null
                ? FormatStatus(auction, bidText, result)
                : $"Waiting for {bidder.DisplayName} to bid or withdraw.",
            canBid,
            canAct && !auction.IsComplete && bidder != null,
            result != null);
    }

    private static string FormatStatus(IPropertyAuctionReader auction, string bidText, PropertyAuctionResult result)
    {
        if (result != null)
        {
            if (result.WasAwarded) return $"{result.Winner.DisplayName} won for {Money(result.Price)}.";
            return result.Winner == null
                ? "No bids. The property remains with the bank."
                : "No sale completed. No auction payment was taken.";
        }

        if (!AuctionBidParser.TryParse(bidText, out int amount)) return "Enter a positive whole-dollar bid.";
        if (amount < auction.MinimumBid) return $"Minimum bid: {Money(auction.MinimumBid)}.";
        if (auction.CurrentBidder != null && amount > auction.CurrentBidder.Money)
        {
            return $"This player has only {Money(auction.CurrentBidder.Money)}.";
        }

        return $"Minimum bid: {Money(auction.MinimumBid)}. Only the winner pays.";
    }

    private static string Money(int amount) => "$" + amount.ToString("N0", CultureInfo.InvariantCulture);
}
