public enum NetworkConnectionState
{
    Idle,
    Connecting,
    Connected,
    // The host was lost. The room waits for Fusion to offer a new one and then moves to it.
    Migrating,
    Leaving
}
