using System;
using System.Collections.Generic;

internal sealed class LocalLandingCommandHandler : IGameCommandHandler
{
    private readonly TurnController turns;
    private readonly LocalCommandCatalog catalog;
    private (Guid Id, PlayerState Buyer, int Property, Action<bool> Apply) purchase;
    private (Guid Id, PlayerState Recipient, Action Apply) card;

    public LocalLandingCommandHandler(TurnController turns, LocalCommandCatalog catalog)
    {
        this.turns = turns;
        this.catalog = catalog;
    }

    public IReadOnlyList<GameCommandKind> Kinds { get; } = new[]
    {
        GameCommandKind.BuyProperty, GameCommandKind.DeclinePurchase, GameCommandKind.AcknowledgeCard
    };

    public Guid RegisterPurchase(PlayerState buyer, PropertyDefinitionSO property, Action<bool> apply)
    {
        if (purchase.Apply != null) throw new InvalidOperationException("A purchase decision is already pending.");
        purchase = (Guid.NewGuid(), buyer, catalog.IndexOf(property), apply);
        return purchase.Id;
    }

    public Guid RegisterCard(PlayerState recipient, Action apply)
    {
        if (card.Apply != null) throw new InvalidOperationException("A card acknowledgement is already pending.");
        card = (Guid.NewGuid(), recipient, apply);
        return card.Id;
    }

    public bool IsPendingPurchase(Guid id) => purchase.Apply != null && purchase.Id == id;

    public GameCommandStatus Execute(GameCommandActor actor, GameCommand command)
    {
        if (turns.LogicalPhase != LogicalTurnPhase.ResolvingLanding) return GameCommandStatus.WrongPhase;

        return command.Kind == GameCommandKind.AcknowledgeCard
            ? AcknowledgeCard(actor, command)
            : DecidePurchase(actor, command);
    }

    private GameCommandStatus DecidePurchase(GameCommandActor actor, GameCommand command)
    {
        if (!IsPendingPurchase(command.DecisionId)) return GameCommandStatus.InvalidDecision;
        if (purchase.Buyer.PlayerId != actor.SeatId || purchase.Buyer.IsBankrupt) return GameCommandStatus.WrongActor;
        if (purchase.Property != command.PropertyIndex) return GameCommandStatus.InvalidTarget;

        Action<bool> apply = purchase.Apply;
        purchase = default;
        apply(command.Kind == GameCommandKind.BuyProperty);
        return GameCommandStatus.Accepted;
    }

    private GameCommandStatus AcknowledgeCard(GameCommandActor actor, GameCommand command)
    {
        if (card.Apply == null || card.Id != command.DecisionId) return GameCommandStatus.InvalidDecision;
        if (card.Recipient.PlayerId != actor.SeatId || card.Recipient.IsBankrupt) return GameCommandStatus.WrongActor;

        Action apply = card.Apply;
        card = default;
        apply();
        return GameCommandStatus.Accepted;
    }
}
