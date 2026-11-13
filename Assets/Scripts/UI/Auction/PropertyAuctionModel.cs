using UnityEngine;

public sealed class PropertyAuctionModel
{
    public string Title { get; }
    public string PropertyName { get; }
    public Color PropertyColor { get; }
    public string PropertyDetails { get; }
    public string HighestBid { get; }
    public string Bidder { get; }
    public string Cash { get; }
    public string Status { get; }
    public bool CanBid { get; }
    public bool CanWithdraw { get; }
    public bool ShowResult { get; }

    public PropertyAuctionModel(
        string title, string propertyName, Color propertyColor, string propertyDetails,
        string highestBid, string bidder, string cash, string status,
        bool canBid, bool canWithdraw, bool showResult)
    {
        Title = title;
        PropertyName = propertyName;
        PropertyColor = propertyColor;
        PropertyDetails = propertyDetails;
        HighestBid = highestBid;
        Bidder = bidder;
        Cash = cash;
        Status = status;
        CanBid = canBid;
        CanWithdraw = canWithdraw;
        ShowResult = showResult;
    }
}
