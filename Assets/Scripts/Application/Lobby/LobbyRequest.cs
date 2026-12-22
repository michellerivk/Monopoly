using System;

public sealed class LobbyRequest
{
    private LobbyRequest(LobbyRequestKind kind, string value, bool isReady, Guid matchId = default,
        StartStep step = StartStep.None)
    {
        Kind = kind;
        Value = value ?? string.Empty;
        IsReady = isReady;
        MatchId = matchId;
        Step = step;
    }

    public LobbyRequestKind Kind { get; }
    public string Value { get; }
    public bool IsReady { get; }
    public Guid MatchId { get; }
    public StartStep Step { get; }

    public static LobbyRequest Rename(string name) => new(LobbyRequestKind.Rename, name, false);
    public static LobbyRequest ChoosePawn(string pawnId) => new(LobbyRequestKind.ChoosePawn, pawnId, false);
    public static LobbyRequest SetReady(bool isReady) => new(LobbyRequestKind.SetReady, null, isReady);
    public static LobbyRequest LeaveMatch() => new(LobbyRequestKind.LeaveMatch, null, false);
    public static LobbyRequest Confirm(Guid matchId, StartStep step) =>
        new(LobbyRequestKind.ConfirmStart, null, false, matchId, step);
}
