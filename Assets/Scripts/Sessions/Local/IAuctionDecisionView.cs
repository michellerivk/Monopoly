using System;

internal interface IAuctionDecisionView
{
    IPropertyAuctionReader Current { get; }
    PropertyDefinitionSO Property { get; }
    PropertyAuctionResult Result { get; }
    event Action Changed;
    event Action Ended;

    IGameCommandBinding BindBidder();
}
