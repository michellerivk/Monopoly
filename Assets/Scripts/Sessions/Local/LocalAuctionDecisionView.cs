using System;

internal sealed class LocalAuctionDecisionView : IAuctionDecisionView
{
    private readonly LocalAuctionCommandHandler auction;
    private readonly LocalCommandInput commands;

    public LocalAuctionDecisionView(LocalAuctionCommandHandler auction, LocalCommandInput commands)
    {
        this.auction = auction;
        this.commands = commands;
    }

    public IPropertyAuctionReader Current => auction.Auction;
    public PropertyDefinitionSO Property => auction.Property;
    public PropertyAuctionResult Result => auction.Result;

    public event Action Changed
    {
        add => auction.Changed += value;
        remove => auction.Changed -= value;
    }

    public IGameCommandBinding BindBidder() => commands.Bind(auction.Auction?.CurrentBidder, auction.DecisionId);
}
