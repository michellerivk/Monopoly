using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public sealed class PropertyAuctionSession : IPropertyAuctionReader
{
    private readonly List<PlayerState> participants;
    private readonly ReadOnlyCollection<PlayerState> participantsView;
    private readonly HashSet<PlayerState> withdrawn = new();
    private int bidderIndex;

    public IReadOnlyList<PlayerState> Participants => participantsView;
    public PlayerState CurrentBidder { get; private set; }
    public PlayerState HighestBidder { get; private set; }
    public int HighestBid { get; private set; }
    public int MinimumBid => HighestBid == int.MaxValue ? 0 : HighestBid + 1;
    public bool IsComplete { get; private set; }

    public PropertyAuctionSession(IEnumerable<PlayerState> players, PlayerState firstBidder)
        : this(players)
    {
        if (firstBidder == null) throw new ArgumentNullException(nameof(firstBidder));
        bidderIndex = participants.IndexOf(firstBidder);
        if (bidderIndex < 0) throw new ArgumentException("The first bidder must belong to the auction.", nameof(firstBidder));
        AdvanceFrom(bidderIndex);
    }

    private PropertyAuctionSession(IEnumerable<PlayerState> players)
    {
        if (players == null) throw new ArgumentNullException(nameof(players));

        participants = new List<PlayerState>();
        HashSet<int> playerIds = new();
        foreach (PlayerState player in players)
        {
            if (player == null || !playerIds.Add(player.PlayerId))
            {
                throw new ArgumentException("Auction players must be non-null and have unique IDs.", nameof(players));
            }

            participants.Add(player);
        }

        participantsView = participants.AsReadOnly();
    }

    internal static PropertyAuctionSession Restore(AuctionSnapshot snapshot, Func<int, PlayerState> find)
    {
        List<PlayerState> players = new();
        foreach (int participant in snapshot.Participants) players.Add(find(participant));
        PropertyAuctionSession session = new(players);
        session.RestoreRules(snapshot, find);
        return session;
    }

    internal void RestoreRules(AuctionSnapshot snapshot, Func<int, PlayerState> find)
    {
        bidderIndex = snapshot.Cursor;
        IsComplete = snapshot.Settled;
        CurrentBidder = snapshot.CurrentBidderId is int bidder ? find(bidder) : null;
        HighestBidder = snapshot.HighestBidderId is int highBidder ? find(highBidder) : null;
        HighestBid = snapshot.HighestBid;
        withdrawn.Clear();
        foreach (int id in snapshot.Withdrawn) withdrawn.Add(find(id));
    }

    internal AuctionSnapshot Capture(Guid landingId, string spaceId, Guid decision, bool awarded)
    {
        List<int> seats = new();
        List<int> withdrawnSeats = new();
        foreach (PlayerState player in participants)
        {
            seats.Add(player.PlayerId);
            if (withdrawn.Contains(player)) withdrawnSeats.Add(player.PlayerId);
        }
        return new AuctionSnapshot(landingId, spaceId, seats, withdrawnSeats, bidderIndex,
            CurrentBidder?.PlayerId, HighestBidder?.PlayerId, HighestBid, decision, IsComplete, awarded);
    }

    public bool CanBid(PlayerState player, int amount)
    {
        return !IsComplete && player != null && player == CurrentBidder &&
            !player.IsBankrupt && !withdrawn.Contains(player) &&
            amount > HighestBid && amount <= player.Money;
    }

    public bool TryBid(PlayerState player, int amount)
    {
        RefreshEligibility();
        if (!CanBid(player, amount)) return false;

        HighestBidder = player;
        HighestBid = amount;
        AdvanceFrom((bidderIndex + 1) % participants.Count);
        return true;
    }

    public bool TryWithdraw(PlayerState player)
    {
        RefreshEligibility();
        if (!CanWithdraw(player)) return false;

        withdrawn.Add(player);
        AdvanceFrom((bidderIndex + 1) % participants.Count);
        return true;
    }

    public bool CanWithdraw(PlayerState player) => !IsComplete && player == CurrentBidder && CanOutbid(player);

    public void RefreshEligibility()
    {
        if (!IsComplete && !CanOutbid(CurrentBidder)) AdvanceFrom(bidderIndex);
    }

    private bool CanOutbid(PlayerState player)
    {
        return player != null && player != HighestBidder && !player.IsBankrupt &&
            !withdrawn.Contains(player) && HighestBid < int.MaxValue && player.Money > HighestBid;
    }

    private void AdvanceFrom(int startIndex)
    {
        CurrentBidder = null;
        for (int offset = 0; offset < participants.Count; offset++)
        {
            int index = (startIndex + offset) % participants.Count;
            if (!CanOutbid(participants[index])) continue;
            bidderIndex = index;
            CurrentBidder = participants[index];
            return;
        }

        IsComplete = true;
    }
}
