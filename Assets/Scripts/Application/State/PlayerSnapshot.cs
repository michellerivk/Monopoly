public sealed class PlayerSnapshot
{
    public PlayerSnapshot(
        int playerId, int seatId, string displayName, string pawnId, int money, string spaceId,
        bool isInJail, int jailTurns, bool isBankrupt, long rentCollected)
    {
        PlayerId = playerId;
        SeatId = seatId;
        DisplayName = displayName;
        PawnId = pawnId;
        Money = money;
        SpaceId = spaceId;
        IsInJail = isInJail;
        JailTurns = jailTurns;
        IsBankrupt = isBankrupt;
        RentCollected = rentCollected;
    }

    public int PlayerId { get; }
    public int SeatId { get; }
    public string DisplayName { get; }
    public string PawnId { get; }
    public int Money { get; }
    public string SpaceId { get; }
    public bool IsInJail { get; }
    public int JailTurns { get; }
    public bool IsBankrupt { get; }
    public long RentCollected { get; }
}
