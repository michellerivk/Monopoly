using System;

internal interface IAuctionDecisionView
{
    IPropertyAuctionReader Current { get; }
    PropertyDefinitionSO Property { get; }
    PropertyAuctionResult Result { get; }
    event Action Changed;

    IGameCommandBinding BindBidder();
}
