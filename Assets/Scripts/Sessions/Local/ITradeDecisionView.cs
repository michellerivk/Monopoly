using System;

internal interface ITradeDecisionView
{
    ITradeOfferReader Current { get; }
    PlayerState Proposer { get; }
    bool IsTrading { get; }
    event Action ResultReady;

    IGameCommandBinding BindProposer();
    IGameCommandBinding BindRecipient();
    TradeCommandTerms CreateTerms(TradeOffer offer);
}
