using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class LocalAuctionCommandHandler : IGameCommandHandler, IDisposable
{
    private readonly LocalGameSession game;
    private readonly TurnController turns;
    private readonly BoardState board;
    private readonly IPropertyAuctionSettlement settlement;
    private Action completeLanding;
    private bool settling;

    public LocalAuctionCommandHandler(LocalGameSession game, TurnController turns, BoardState board)
    {
        this.game = game;
        this.turns = turns;
        this.board = board;
        settlement = new PropertyAuctionSettlement(board);
        game.GameEnded += HandleGameEnded;
    }

    public IReadOnlyList<GameCommandKind> Kinds { get; } =
        new[] { GameCommandKind.PlaceAuctionBid, GameCommandKind.WithdrawAuction };

    public PropertyAuctionSession Auction { get; private set; }
    public PropertyDefinitionSO Property { get; private set; }
    public PropertyAuctionResult Result { get; private set; }
    public Guid DecisionId { get; private set; }
    public event Action Changed;

    public void Begin(PlayerState firstBidder, PropertyDefinitionSO property, Action completed)
    {
        if (game.IsGameOver) return;
        if (completeLanding != null) throw new InvalidOperationException("An auction is already active.");
        if (completed == null) throw new ArgumentNullException(nameof(completed));
        if (board.GetOwner(property) != null)
        {
            completed();
            return;
        }

        Property = property;
        Result = null;
        completeLanding = completed;
        Auction = new PropertyAuctionSession(game.PawnControllers.Select(pawn => pawn.PlayerState), firstBidder);
        foreach (PlayerState player in Auction.Participants) player.OnMoneyChanged += HandleMoneyChanged;
        UpdateDecision();
    }

    public GameCommandStatus Execute(GameCommandActor actor, GameCommand command)
    {
        if (turns.LogicalPhase != LogicalTurnPhase.ResolvingLanding) return GameCommandStatus.WrongPhase;
        if (completeLanding == null || command.DecisionId != DecisionId) return GameCommandStatus.InvalidDecision;

        PlayerState bidder = Auction.CurrentBidder;
        if (bidder == null || bidder.PlayerId != actor.SeatId || bidder.IsBankrupt) return GameCommandStatus.WrongActor;

        bool accepted = command.Kind == GameCommandKind.PlaceAuctionBid
            ? Auction.CanBid(bidder, command.Bid.Value) && Auction.TryBid(bidder, command.Bid.Value)
            : Auction.CanWithdraw(bidder) && Auction.TryWithdraw(bidder);
        if (!accepted) return GameCommandStatus.RuleRejected;

        UpdateDecision();
        return GameCommandStatus.Accepted;
    }

    private void HandleMoneyChanged()
    {
        if (settling || completeLanding == null || game.IsGameOver) return;
        PlayerState previousBidder = Auction.CurrentBidder;
        Auction.RefreshEligibility();
        if (Auction.IsComplete || Auction.CurrentBidder != previousBidder) UpdateDecision();
        else Changed?.Invoke();
    }

    private void UpdateDecision()
    {
        if (!Auction.IsComplete)
        {
            DecisionId = Guid.NewGuid();
            Changed?.Invoke();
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
        Action completed = completeLanding;
        completeLanding = null;
        DecisionId = Guid.Empty;
        Changed?.Invoke();
        completed();
    }

    private void HandleGameEnded(PlayerState winner)
    {
        UnsubscribeFromMoney();
        completeLanding = null;
        DecisionId = Guid.Empty;
        Auction = null;
        Property = null;
        Result = null;
    }

    private void UnsubscribeFromMoney()
    {
        if (Auction == null) return;
        foreach (PlayerState player in Auction.Participants) player.OnMoneyChanged -= HandleMoneyChanged;
    }

    public void Dispose()
    {
        UnsubscribeFromMoney();
        game.GameEnded -= HandleGameEnded;
    }
}
