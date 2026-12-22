using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class LocalAuctionCommandHandler : IGameCommandHandler, IDisposable
{
    private readonly LocalGameSession game;
    private readonly TurnController turns;
    private readonly BoardState board;
    private readonly LocalMatchNotifications notifications;
    private readonly IPropertyAuctionSettlement settlement;
    private Guid landingId;
    private bool settling;

    public LocalAuctionCommandHandler(LocalGameSession game, TurnController turns, BoardState board,
        LocalMatchNotifications notifications)
    {
        this.game = game;
        this.turns = turns;
        this.board = board;
        this.notifications = notifications;
        settlement = new PropertyAuctionSettlement(board);
        game.GameEndedForRules += HandleGameEnded;
    }

    public IReadOnlyList<GameCommandKind> Kinds { get; } =
        new[] { GameCommandKind.PlaceAuctionBid, GameCommandKind.WithdrawAuction };

    public PropertyAuctionSession Auction { get; private set; }
    public PropertyDefinitionSO Property { get; private set; }
    public PropertyAuctionResult Result { get; private set; }
    public Guid DecisionId { get; private set; }
    public event Action Changed;
    public event Action<Guid> LandingCompleted;
    private bool IsPending => Auction != null && Result == null;

    public void Begin(PlayerState firstBidder, PropertyDefinitionSO property, Guid landing)
    {
        if (game.IsGameOver) return;
        if (IsPending) throw new InvalidOperationException("An auction is already active.");
        if (board.GetOwner(property) != null)
        {
            LandingCompleted?.Invoke(landing);
            return;
        }

        Property = property;
        Result = null;
        landingId = landing;
        Auction = new PropertyAuctionSession(game.PawnControllers.Select(pawn => pawn.PlayerState), firstBidder);
        foreach (PlayerState player in Auction.Participants) player.BalanceChangedForRules += HandleMoneyChanged;
        UpdateDecision();
    }

    public GameCommandStatus Execute(GameCommandActor actor, GameCommand command)
    {
        if (turns.LogicalPhase != LogicalTurnPhase.ResolvingLanding) return GameCommandStatus.WrongPhase;
        if (!IsPending || command.DecisionId != DecisionId) return GameCommandStatus.InvalidDecision;

        PlayerState bidder = Auction.CurrentBidder;
        if (bidder == null || bidder.PlayerId != actor.SeatId || bidder.IsBankrupt) return GameCommandStatus.WrongActor;

        bool isBid = command.Kind == GameCommandKind.PlaceAuctionBid;
        bool accepted = isBid
            ? Auction.CanBid(bidder, command.Bid.Value) && Auction.TryBid(bidder, command.Bid.Value)
            : Auction.CanWithdraw(bidder) && Auction.TryWithdraw(bidder);
        if (!accepted) return GameCommandStatus.RuleRejected;

        if (isBid) notifications.Record(new AuctionBidEvent(bidder.PlayerId, command.Bid.Value));

        UpdateDecision();
        return GameCommandStatus.Accepted;
    }

    private void HandleMoneyChanged()
    {
        if (settling || !IsPending || game.IsGameOver) return;
        PlayerState previousBidder = Auction.CurrentBidder;
        Auction.RefreshEligibility();
        if (Auction.IsComplete || Auction.CurrentBidder != previousBidder) UpdateDecision();
        else notifications.Notify(Changed);
    }

    private void UpdateDecision()
    {
        if (!Auction.IsComplete)
        {
            DecisionId = Guid.NewGuid();
            notifications.Notify(Changed);
            return;
        }

        settling = true;
        try
        {
            PlayerState winner = Auction.HighestBidder;
            bool awarded = winner != null && settlement.TryAward(Property, winner, Auction.HighestBid);
            Result = new PropertyAuctionResult(winner, Auction.HighestBid, awarded);
        }
        finally { settling = false; }

        UnsubscribeFromMoney();
        DecisionId = Guid.Empty;
        notifications.Record(new AuctionEndedEvent(Result.WasAwarded ? Result.Winner.PlayerId : null, Result.Price));
        LandingCompleted?.Invoke(landingId);
    }

    public AuctionSnapshot Capture(LocalMatchContentCatalog content) =>
        Auction?.Capture(landingId, content.IdOf(Property), DecisionId, Result?.WasAwarded ?? false);

    public void Restore(AuctionSnapshot snapshot, LocalMatchContentCatalog content, LocalCommandCatalog roster,
        PropertyAuctionSession existing)
    {
        Clear();
        if (snapshot == null) return;
        landingId = snapshot.LandingId;
        DecisionId = snapshot.DecisionId;
        Property = content.Find<PropertyDefinitionSO>(snapshot.SpaceId);
        if (existing == null) Auction = PropertyAuctionSession.Restore(snapshot, roster.FindPlayer);
        else
        {
            existing.RestoreRules(snapshot, roster.FindPlayer);
            Auction = existing;
        }
        if (snapshot.Settled)
            Result = new PropertyAuctionResult(Auction.HighestBidder, Auction.HighestBid, snapshot.Awarded);
        else
            foreach (PlayerState player in Auction.Participants) player.BalanceChangedForRules += HandleMoneyChanged;
    }

    // The auction panel follows one session object, so later states of the same auction reuse it.
    public PropertyAuctionSession SessionFor(AuctionSnapshot snapshot) =>
        Auction != null && landingId == snapshot?.LandingId ? Auction : null;

    public void AnnounceRestored() => notifications.Notify(Changed);

    private void HandleGameEnded(PlayerState _) => Clear();

    private void Clear()
    {
        UnsubscribeFromMoney();
        landingId = Guid.Empty;
        DecisionId = Guid.Empty;
        Auction = null;
        Property = null;
        Result = null;
    }

    private void UnsubscribeFromMoney()
    {
        if (Auction == null) return;
        foreach (PlayerState player in Auction.Participants) player.BalanceChangedForRules -= HandleMoneyChanged;
    }

    public void Dispose()
    {
        UnsubscribeFromMoney();
        game.GameEndedForRules -= HandleGameEnded;
    }
}
