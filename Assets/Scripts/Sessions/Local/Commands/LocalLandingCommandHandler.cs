internal sealed class LocalLandingCommandHandler : IGameCommandHandler
{
    private readonly TurnController turns;
    private readonly LocalCommandCatalog catalog;
    private readonly LocalLandingResolution landing;
    private readonly LocalCardResolution cards;
    private readonly MatchProgress progress;

    public LocalLandingCommandHandler(TurnController turns, LocalCommandCatalog catalog,
        LocalLandingResolution landing, LocalCardResolution cards, MatchProgress progress)
    {
        this.turns = turns;
        this.catalog = catalog;
        this.landing = landing;
        this.cards = cards;
        this.progress = progress;
    }

    public System.Collections.Generic.IReadOnlyList<GameCommandKind> Kinds { get; } = new[]
    {
        GameCommandKind.BuyProperty, GameCommandKind.DeclinePurchase, GameCommandKind.AcknowledgeCard
    };

    public bool IsPendingPurchase(System.Guid id) => progress.Purchase?.DecisionId == id;

    public GameCommandStatus Execute(GameCommandActor actor, GameCommand command)
    {
        if (turns.LogicalPhase != LogicalTurnPhase.ResolvingLanding) return GameCommandStatus.WrongPhase;
        return command.Kind == GameCommandKind.AcknowledgeCard
            ? AcknowledgeCard(actor, command)
            : DecidePurchase(actor, command);
    }

    private GameCommandStatus DecidePurchase(GameCommandActor actor, GameCommand command)
    {
        PurchaseDecision purchase = progress.Purchase;
        if (purchase == null || purchase.DecisionId != command.DecisionId) return GameCommandStatus.InvalidDecision;
        if (purchase.BuyerId != actor.SeatId || catalog.FindPlayer(actor.SeatId).IsBankrupt) return GameCommandStatus.WrongActor;
        PropertyDefinitionSO property = catalog.FindProperty(command.PropertyIndex.Value);
        if (property == null || landing.IdOf(property) != purchase.SpaceId) return GameCommandStatus.InvalidTarget;

        landing.DecidePurchase(command.Kind == GameCommandKind.BuyProperty);
        return GameCommandStatus.Accepted;
    }

    private GameCommandStatus AcknowledgeCard(GameCommandActor actor, GameCommand command)
    {
        CardProgress card = progress.Card;
        if (card?.Stage != CardProgressStage.AwaitingAcknowledgement || card.Id != command.DecisionId)
            return GameCommandStatus.InvalidDecision;
        if (card.PlayerId != actor.SeatId || catalog.FindPlayer(actor.SeatId).IsBankrupt) return GameCommandStatus.WrongActor;

        cards.Acknowledge();
        return GameCommandStatus.Accepted;
    }
}
