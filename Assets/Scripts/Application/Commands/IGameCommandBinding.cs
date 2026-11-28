using System;

public interface IGameCommandBinding
{
    Guid DecisionId { get; }
    GameCommandResult Submit(GameCommandKind kind, int? propertyIndex = null,
        int? bid = null, TradeCommandTerms trade = null);
}
