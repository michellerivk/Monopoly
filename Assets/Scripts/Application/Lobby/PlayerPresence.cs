public enum PlayerPresence : byte
{
    Connected,
    // The connection was lost. The player may be back any moment.
    Away,
    // The player left the match on purpose, but may still come back.
    Left
}
