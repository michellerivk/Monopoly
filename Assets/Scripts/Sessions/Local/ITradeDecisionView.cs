using System;

internal interface ITradeDecisionView
{
    ITradeOfferReader Current { get; }
    PlayerState Proposer { get; }
    bool IsTrading { get; }
    event Action ResultReady;
    event Action Changed;

    IGameCommandBinding BindProposer();
    IGameCommandBinding BindRecipient();
    TradeCommandTerms CreateTerms(TradeOffer offer);
}
