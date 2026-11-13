using System;

public interface IPropertyAuctionView
{
    event Action BidRequested;
    event Action WithdrawRequested;
    event Action ContinueRequested;
    event Action BidAmountChanged;

    string BidText { get; }
    void SetBidText(string text);
    void Render(PropertyAuctionModel model);
    void SetVisible(bool visible);
}
