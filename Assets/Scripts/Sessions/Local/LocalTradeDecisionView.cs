using System;
using System.Linq;

internal sealed class LocalTradeDecisionView : ITradeDecisionView
{
    private readonly LocalTradeCommandHandler trade;
    private readonly LocalCommandInput commands;

    public LocalTradeDecisionView(LocalTradeCommandHandler trade, LocalCommandInput commands)
    {
        this.trade = trade;
        this.commands = commands;
    }

    public ITradeOfferReader Current => trade.Current;
    public PlayerState Proposer => trade.Proposer;
    public bool IsTrading => trade.IsTrading;

    public event Action ResultReady
    {
        add => trade.ResultReady += value;
        remove => trade.ResultReady -= value;
    }

    public IGameCommandBinding BindProposer() => commands.Bind(trade.Proposer, trade.DecisionId);

    public IGameCommandBinding BindRecipient()
    {
        ITradeOfferReader offer = Current;
        return offer?.Stage == TradeStage.Review ? commands.Bind(offer.Offer.Recipient, trade.DecisionId) : null;
    }

    public TradeCommandTerms CreateTerms(TradeOffer offer) =>
        new(offer.Recipient.PlayerId, offer.OfferedCash, offer.RequestedCash,
            offer.OfferedProperties.Select(commands.Catalog.IndexOf),
            offer.RequestedProperties.Select(commands.Catalog.IndexOf));
}
