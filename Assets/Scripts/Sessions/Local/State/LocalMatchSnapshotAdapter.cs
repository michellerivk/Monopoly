using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class LocalMatchSnapshotAdapter : IGameStateReader
{
    private readonly LocalGameSession game;
    private readonly TurnController turns;
    private readonly BoardSpaceResolver resolver;
    private readonly LocalCommandCatalog roster;
    private readonly LocalMatchContentCatalog content;
    private readonly MatchProgress progress;
    private readonly LocalCardResolution cards;
    private readonly LocalLandingResolution landing;
    private readonly LocalAuctionCommandHandler auction;
    private readonly LocalTradeCommandHandler trade;
    private GameCommandDispatcher dispatcher;
    private readonly MatchSnapshotValidator validator;

    public LocalMatchSnapshotAdapter(LocalGameSession game, TurnController turns, BoardSpaceResolver resolver,
        LocalCommandCatalog roster, LocalMatchContentCatalog content, MatchProgress progress, LocalCardResolution cards,
        LocalLandingResolution landing, LocalAuctionCommandHandler auction, LocalTradeCommandHandler trade)
    {
        this.game = game;
        this.turns = turns;
        this.resolver = resolver;
        this.roster = roster;
        this.content = content;
        this.progress = progress;
        this.cards = cards;
        this.landing = landing;
        this.auction = auction;
        this.trade = trade;
        validator = new MatchSnapshotValidator(content);
    }

    public void Connect(GameCommandDispatcher commands) => dispatcher = commands;

    public MatchSnapshot Capture() => dispatcher.CaptureAtBoundary((revision, receipts) =>
    {
        if (resolver.Payments.HasTransientObserver)
            throw new InvalidOperationException("A transient payment observer cannot be captured.");
        MatchSnapshot snapshot = CaptureState(revision, receipts);
        Validate(snapshot);
        return snapshot;
    });

    private MatchSnapshot CaptureState(long revision, IReadOnlyList<CommandReceiptSnapshot> receipts) =>
        new(MatchSnapshot.CurrentSchema, content.Version, game.MatchId, revision,
            game.ActivePlayerIndex, game.IsGameOver, game.Winner?.PlayerId, progress.BankruptcyPending,
            CapturePlayers(), CaptureProperties(), turns.Capture(content), cards.CaptureDecks(), cards.CaptureHeldCards(),
            progress.Landing, progress.Purchase, progress.Card, auction.Capture(content), trade.Capture(content),
            CaptureDebt(), receipts);

    internal LocalMatchMemento CaptureMemento() => new(
        CaptureState(0, Array.Empty<CommandReceiptSnapshot>()),
        game.PawnControllers.Select(pawn => pawn.PlayerState.GetOutOfJailCardCount).ToArray(),
        resolver.Payments.TransientObserver, auction.Auction);

    internal void Rollback(LocalMatchMemento memento) =>
        RestoreRules(memento.Snapshot, memento.HeldCardCounts, memento.PaymentObserver, memento.Auction);

    public string PrepareRestore(MatchSnapshot snapshot)
    {
        string error = validator.Validate(snapshot);
        if (error != null) return error;

        LocalMatchLaunchInput.Stage(snapshot, enableAutosave: game.AutosaveEnabled);
        resolver.IsPreparingRestore = true;
        return null;
    }

    public void Restore(MatchSnapshot snapshot)
    {
        Validate(snapshot);
        int[] heldCardCounts = new int[snapshot.Players.Count];
        foreach (HeldCardSnapshot held in snapshot.HeldCards) heldCardCounts[held.PlayerId]++;
        RestoreRules(snapshot, heldCardCounts, null, null);
        dispatcher.RestoreReceipts(snapshot);
        turns.PresentRestoredTurn();

        foreach (PawnController pawn in game.PawnControllers)
        {
            pawn.SnapToCurrentSpace();
            if (pawn.PlayerState.IsBankrupt) pawn.gameObject.SetActive(false);
        }
        foreach (PropertySnapshot property in snapshot.Properties)
            resolver.BoardState.PublishRestoredProperty(content.Find<PropertyDefinitionSO>(property.SpaceId));

        landing.PublishPurchase();
        cards.Publish();
        auction.PublishPending();
    }

    private void Validate(MatchSnapshot snapshot)
    {
        string error = validator.Validate(snapshot);
        if (error != null) throw new InvalidOperationException(error);
    }

    private void RestoreRules(MatchSnapshot snapshot, IReadOnlyList<int> heldCardCounts,
        Action<PaymentResult> paymentObserver, PropertyAuctionSession existingAuction)
    {
        game.RestoreRules(snapshot);
        foreach (PlayerSnapshot player in snapshot.Players)
            roster.FindPlayer(player.PlayerId).Restore(player, content.SpaceIndex(player.SpaceId),
                heldCardCounts[player.PlayerId]);

        resolver.BoardState.ClearForRestore();
        foreach (PropertySnapshot property in snapshot.Properties.OrderBy(item => item.PortfolioIndex))
            resolver.BoardState.RestoreProperty(content.Find<PropertyDefinitionSO>(property.SpaceId),
                property.OwnerId is int owner ? roster.FindPlayer(owner) : null, property.DevelopmentLevel, property.IsMortgaged);

        cards.RestoreDecks(snapshot.Decks);
        cards.RestoreHeldCards(snapshot.HeldCards);
        progress.Landing = snapshot.Landing;
        progress.Purchase = snapshot.Purchase;
        progress.Card = snapshot.Card;
        progress.BankruptcyPending = snapshot.BankruptcyPending;
        auction.Restore(snapshot.Auction, content, roster, existingAuction);
        trade.Restore(snapshot.Trade, content);
        RestoreDebt(snapshot.Debt, paymentObserver);
        turns.RestoreRules(snapshot.Turn, game.PawnControllers[snapshot.ActiveSeatId], content);
    }

    public GameStateView Read(GameCommandActor actor) => dispatcher.ReadAtBoundary(revision =>
        new GameStateView(revision, turns.LogicalPhase, game.ActivePlayerIndex, game.IsGameOver,
            game.Winner?.PlayerId, CapturePlayers(), CaptureProperties(), DecisionFor(actor)));

    private Guid? DecisionFor(GameCommandActor actor)
    {
        if (actor == null || !roster.ContainsSeat(actor.SeatId) || game.IsGameOver) return null;
        int seat = actor.SeatId;
        if (turns.LogicalPhase == LogicalTurnPhase.ResolvingDebt)
            return resolver.Payments.CurrentDebt?.Payment.Debtor.PlayerId == seat
                ? resolver.Payments.CurrentDebt.DecisionId : null;
        if (turns.LogicalPhase == LogicalTurnPhase.Trading)
            return trade.Proposer?.PlayerId == seat || trade.Current?.Offer?.Recipient.PlayerId == seat
                ? trade.DecisionId : null;
        if (auction.Auction?.CurrentBidder?.PlayerId == seat) return auction.DecisionId;
        if (progress.Purchase?.BuyerId == seat) return progress.Purchase.DecisionId;
        if (progress.Card?.PlayerId == seat && progress.Card.Stage == CardProgressStage.AwaitingAcknowledgement)
            return progress.Card.Id;
        return turns.ActivePlayer?.PlayerId == seat && turns.CommandWindow != Guid.Empty ? turns.CommandWindow : null;
    }

    private IEnumerable<PlayerSnapshot> CapturePlayers()
    {
        for (int seat = 0; seat < game.PlayerCount; seat++)
        {
            PlayerState player = game.PawnControllers[seat].PlayerState;
            yield return new PlayerSnapshot(player.PlayerId, seat, player.DisplayName, game.SetupData.Players[seat].PawnId,
                player.Money, content.IdOf(content.SpaceAt(player.CurrentSpaceIndex)),
                player.IsInJail, player.JailTurnCount, player.IsBankrupt, player.MatchStatistics.RentCollected);
        }
    }

    private IEnumerable<PropertySnapshot> CaptureProperties()
    {
        BoardState board = resolver.BoardState;
        foreach (string id in content.PropertyIds)
        {
            PropertyDefinitionSO property = content.Find<PropertyDefinitionSO>(id);
            PlayerState owner = board.GetOwner(property);
            int portfolio = owner == null ? -1 : owner.OwnedProperties.ToList().IndexOf(property);
            yield return new PropertySnapshot(id, owner?.PlayerId, portfolio, board.GetDevelopmentLevel(property),
                board.Mortgages.IsMortgaged(property));
        }
    }

    private DebtSnapshot CaptureDebt()
    {
        PendingDebt debt = resolver.Payments.CurrentDebt;
        if (debt == null) return null;
        PaymentRequest payment = debt.Payment;
        return new DebtSnapshot(debt.DecisionId, payment.Debtor.PlayerId, payment.Creditor?.PlayerId,
            payment.Amount, payment.Reason, debt.Continuation);
    }

    private void RestoreDebt(DebtSnapshot snapshot, Action<PaymentResult> paymentObserver)
    {
        if (snapshot == null)
        {
            resolver.Payments.Restore(null);
            return;
        }
        PlayerState creditor = snapshot.CreditorId is int id ? roster.FindPlayer(id) : null;
        PaymentRequest payment = new(roster.FindPlayer(snapshot.DebtorId), creditor, snapshot.Amount, snapshot.Reason);
        resolver.Payments.Restore(new PendingDebt(payment, snapshot.Continuation, snapshot.DecisionId), paymentObserver);
    }
}
