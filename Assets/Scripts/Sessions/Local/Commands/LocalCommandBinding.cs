using System;

internal sealed class LocalCommandBinding : IGameCommandBinding
{
    private readonly LocalCommandInput input;
    private readonly GameCommandActor actor;

    public LocalCommandBinding(LocalCommandInput input, GameCommandActor actor, Guid decisionId)
    {
        this.input = input;
        this.actor = actor;
        DecisionId = decisionId;
    }

    public Guid DecisionId { get; }

    public void Submit(GameCommandKind kind, int? propertyIndex = null, int? bid = null, TradeCommandTerms trade = null,
        Action<GameCommandResult> completed = null) =>
        Send(Create(kind, propertyIndex, bid, trade), completed);

    internal GameCommand Create(GameCommandKind kind, int? propertyIndex = null,
        int? bid = null, TradeCommandTerms trade = null) =>
        new(kind, Guid.NewGuid(), input.Revision, DecisionId, propertyIndex, bid, trade);

    internal void Send(GameCommand command, Action<GameCommandResult> completed) =>
        input.Submit(actor, command, completed);
}
