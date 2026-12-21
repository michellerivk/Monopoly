using System;

public interface IGameCommandBinding
{
    Guid DecisionId { get; }

    // A local game answers before this returns. An online match answers later.
    void Submit(GameCommandKind kind, int? propertyIndex = null, int? bid = null, TradeCommandTerms trade = null,
        Action<GameCommandResult> completed = null);
}
