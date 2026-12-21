public sealed class LobbySeat
{
    public LobbySeat(string key, string name, string pawnId, bool isReady, bool isHost)
    {
        Key = key;
        Name = name;
        PawnId = pawnId;
        IsReady = isReady;
        IsHost = isHost;
    }

    // Identifies the player for the lifetime of the room. It is a hash, so it proves nothing on its own.
    public string Key { get; }
    public string Name { get; }
    public string PawnId { get; }
    public bool IsReady { get; }
    public bool IsHost { get; }

    // A changed name or pawn has to be confirmed again.
    public LobbySeat WithName(string name) => new(Key, name, PawnId, false, IsHost);
    public LobbySeat WithPawn(string pawnId) => new(Key, Name, pawnId, false, IsHost);
    public LobbySeat WithReady(bool isReady) => new(Key, Name, PawnId, isReady, IsHost);
    public LobbySeat WithHost(bool isHost) => new(Key, Name, PawnId, IsReady, isHost);
}
