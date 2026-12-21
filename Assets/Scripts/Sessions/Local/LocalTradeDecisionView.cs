using System;
using System.Linq;

internal sealed class LocalTradeDecisionView : ITradeDecisionView
{
    private readonly LocalTradeCommandHandler trade;
    private readonly LocalCommandInput commands;

    public LocalTradeDecisionView(LocalTradeCommandHandler trade, LocalCommandInput commands,
        LocalMatchNotifications notifications)
    {
        this.trade = trade;
        this.commands = commands;
        notifications.EventPublished += HandleEvent;
    }

    public ITradeOfferReader Current => trade.Current;
    public PlayerState Proposer => trade.Proposer;
    public bool IsTrading => trade.IsTrading;

    public event Action ResultReady;

    public event Action Restored
    {
        add => trade.Restored += value;
        remove => trade.Restored -= value;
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

    private void HandleEvent(MatchEvent matchEvent)
    {
        if (matchEvent is TradeAnsweredEvent) ResultReady?.Invoke();
    }
}
