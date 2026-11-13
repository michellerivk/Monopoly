using System.Globalization;

public static class AuctionBidParser
{
    public static bool TryParse(string text, out int amount)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out amount) && amount > 0;
    }
}
