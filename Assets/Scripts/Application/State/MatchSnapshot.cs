using System;
using System.Collections.Generic;
using System.Linq;

public sealed class MatchSnapshot
{
    public MatchSnapshot(
        int schemaVersion, string contentVersion, Guid matchId, long revision, int activeSeatId,
        bool isGameOver, int? winnerId, bool bankruptcyPending, IEnumerable<PlayerSnapshot> players,
        IEnumerable<PropertySnapshot> properties, TurnSnapshot turn, IEnumerable<DeckSnapshot> decks,
        IEnumerable<HeldCardSnapshot> heldCards, LandingProgress landing, PurchaseDecision purchase,
        CardProgress card, AuctionSnapshot auction, TradeSnapshot trade, DebtSnapshot debt,
        IEnumerable<CommandReceiptSnapshot> receipts)
    {
        SchemaVersion = schemaVersion;
        ContentVersion = contentVersion;
        MatchId = matchId;
        Revision = revision;
        ActiveSeatId = activeSeatId;
        IsGameOver = isGameOver;
        WinnerId = winnerId;
        BankruptcyPending = bankruptcyPending;
        Players = Array.AsReadOnly(players.ToArray());
        Properties = Array.AsReadOnly(properties.ToArray());
        Turn = turn;
        Decks = Array.AsReadOnly(decks.ToArray());
        HeldCards = Array.AsReadOnly(heldCards.ToArray());
        Landing = landing;
        Purchase = purchase;
        Card = card;
        Auction = auction;
        Trade = trade;
        Debt = debt;
        Receipts = Array.AsReadOnly(receipts.ToArray());
    }

    public int SchemaVersion { get; }
    public string ContentVersion { get; }
    public Guid MatchId { get; }
    public long Revision { get; }
    public int ActiveSeatId { get; }
    public bool IsGameOver { get; }
    public int? WinnerId { get; }
    public bool BankruptcyPending { get; }
    public IReadOnlyList<PlayerSnapshot> Players { get; }
    public IReadOnlyList<PropertySnapshot> Properties { get; }
    public TurnSnapshot Turn { get; }
    public IReadOnlyList<DeckSnapshot> Decks { get; }
    public IReadOnlyList<HeldCardSnapshot> HeldCards { get; }
    public LandingProgress Landing { get; }
    public PurchaseDecision Purchase { get; }
    public CardProgress Card { get; }
    public AuctionSnapshot Auction { get; }
    public TradeSnapshot Trade { get; }
    public DebtSnapshot Debt { get; }
    public IReadOnlyList<CommandReceiptSnapshot> Receipts { get; }

    // Schema 1 kept a receipt for every command. Schema 2 keeps the latest one per seat.
    public const int CurrentSchema = 2;
    public const int FullHistorySchema = 1;
}
