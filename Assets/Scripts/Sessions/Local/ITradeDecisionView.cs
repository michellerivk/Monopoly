using System;

internal interface ITradeDecisionView
{
    ITradeOfferReader Current { get; }
    PlayerState Proposer { get; }
    bool IsTrading { get; }
    event Action ResultReady;
    event Action Restored;

    IGameCommandBinding BindProposer();
    IGameCommandBinding BindRecipient();
    TradeCommandTerms CreateTerms(TradeOffer offer);
}
