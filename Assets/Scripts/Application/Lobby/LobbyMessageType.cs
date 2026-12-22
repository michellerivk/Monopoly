public enum LobbyMessageType : byte
{
    Invalid,
    Request,
    State,
    Result,
    OtherVersion = byte.MaxValue
}
