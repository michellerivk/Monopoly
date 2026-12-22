using System.Collections.Generic;
using System.Linq;

// Brings the match to a state that was not reached by a local command: a saved match or a newer state of this one.
internal sealed class MatchStateUpdater
{
    private readonly LocalGameSession game;
    private readonly TurnController turns;
    private readonly BoardSpaceResolver resolver;
    private readonly LocalMatchSnapshotAdapter snapshots;
    private readonly GameCommandDispatcher dispatcher;
    private readonly MatchEventPresenter presenter;
    private readonly LocalMatchContentCatalog content;
    private readonly LocalLandingResolution landing;
    private readonly LocalCardResolution cards;
    private readonly LocalAuctionCommandHandler auction;
    private readonly LocalTradeCommandHandler trade;

    public MatchStateUpdater(LocalGameSession game, TurnController turns, BoardSpaceResolver resolver,
        LocalMatchSnapshotAdapter snapshots, GameCommandDispatcher dispatcher, MatchEventPresenter presenter,
        LocalMatchContentCatalog content, LocalLandingResolution landing, LocalCardResolution cards,
        LocalAuctionCommandHandler auction, LocalTradeCommandHandler trade)
    {
        this.game = game;
        this.turns = turns;
        this.resolver = resolver;
        this.snapshots = snapshots;
        this.dispatcher = dispatcher;
        this.presenter = presenter;
        this.content = content;
        this.landing = landing;
        this.cards = cards;
        this.auction = auction;
        this.trade = trade;
    }

    public void Apply(MatchSnapshot snapshot, MatchUpdate update)
    {
        MatchSnapshot previous = snapshots.CaptureMemento().Snapshot;
        bool followsCurrentState = update != null && update.Revision == snapshot.Revision &&
            snapshot.Revision == dispatcher.Revision + 1;
        snapshots.Restore(snapshot);

        if (followsCurrentState) Play(update, previous, snapshot);
        else ShowAtOnce(previous, snapshot);
    }

    private void Play(MatchUpdate update, MatchSnapshot previous, MatchSnapshot current) =>
        resolver.Presentation.Run(() =>
        {
            foreach (MatchEvent matchEvent in update.Events) resolver.Presentation.Notifications.Record(matchEvent);
            AnnounceState(previous, current);
            if (previous.Debt?.DecisionId != current.Debt?.DecisionId) resolver.Payments.AnnounceRestored();
        });

    private void ShowAtOnce(MatchSnapshot previous, MatchSnapshot current) => resolver.Presentation.Jump(() =>
    {
        presenter.ShowCurrentState(turns.DescribePhase());
        AnnounceState(previous, current);
        resolver.Payments.AnnounceRestored();
        if (game.IsGameOver) game.AnnounceEnd();
        else game.AnnounceTurn(game.ActivePlayerIndex);
    });

    private void AnnounceState(MatchSnapshot previous, MatchSnapshot current)
    {
        foreach (PawnController pawn in game.PawnControllers) pawn.PlayerState.AnnounceRestored();
        foreach (string property in ChangedProperties(previous, current))
            resolver.BoardState.PublishRestoredProperty(content.Find<PropertyDefinitionSO>(property));

        landing.AnnounceRestored();
        cards.Publish();
        auction.AnnounceRestored();
        trade.AnnounceRestored();
    }

    private static IEnumerable<string> ChangedProperties(MatchSnapshot previous, MatchSnapshot current)
    {
        Dictionary<string, PropertySnapshot> before = previous.Properties.ToDictionary(property => property.SpaceId);
        return current.Properties.Where(property => !IsSame(before[property.SpaceId], property))
            .Select(property => property.SpaceId);
    }

    private static bool IsSame(PropertySnapshot before, PropertySnapshot now) => before.OwnerId == now.OwnerId &&
        before.PortfolioIndex == now.PortfolioIndex && before.DevelopmentLevel == now.DevelopmentLevel &&
        before.IsMortgaged == now.IsMortgaged;
}
