// Shares the numbering with LobbyMessageType, because both use the same connection.
public enum MatchMessageType : byte
{
    State = 16,
    Move,
    Answer
}
