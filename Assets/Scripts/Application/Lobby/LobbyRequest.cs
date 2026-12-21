public sealed class LobbyRequest
{
    private LobbyRequest(LobbyRequestKind kind, string value, bool isReady)
    {
        Kind = kind;
        Value = value ?? string.Empty;
        IsReady = isReady;
    }

    public LobbyRequestKind Kind { get; }
    public string Value { get; }
    public bool IsReady { get; }

    public static LobbyRequest Rename(string name) => new(LobbyRequestKind.Rename, name, false);
    public static LobbyRequest ChoosePawn(string pawnId) => new(LobbyRequestKind.ChoosePawn, pawnId, false);
    public static LobbyRequest SetReady(bool isReady) => new(LobbyRequestKind.SetReady, null, isReady);
}
