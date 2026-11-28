using System;
using System.Collections.Generic;
using System.Linq;

public sealed class AuctionSnapshot
{
    public AuctionSnapshot(
        Guid landingId, string spaceId, IEnumerable<int> participants, IEnumerable<int> withdrawn,
        int cursor, int? currentBidderId, int? highestBidderId, int highestBid, Guid decisionId,
        bool settled, bool awarded)
    {
        LandingId = landingId;
        SpaceId = spaceId;
        Participants = Array.AsReadOnly(participants.ToArray());
        Withdrawn = Array.AsReadOnly(withdrawn.ToArray());
        Cursor = cursor;
        CurrentBidderId = currentBidderId;
        HighestBidderId = highestBidderId;
        HighestBid = highestBid;
        DecisionId = decisionId;
        Settled = settled;
        Awarded = awarded;
    }

    public Guid LandingId { get; }
    public string SpaceId { get; }
    public IReadOnlyList<int> Participants { get; }
    public IReadOnlyList<int> Withdrawn { get; }
    public int Cursor { get; }
    public int? CurrentBidderId { get; }
    public int? HighestBidderId { get; }
    public int HighestBid { get; }
    public Guid DecisionId { get; }
    public bool Settled { get; }
    public bool Awarded { get; }
}
