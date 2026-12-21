public sealed class SessionTimeouts
{
    public SessionTimeouts(double hostLoss, double lobbyReturn, double migration, double firstState)
    {
        HostLoss = hostLoss;
        LobbyReturn = lobbyReturn;
        Migration = migration;
        FirstState = firstState;
    }

    // Fusion can report a lost connection shortly before it offers a new host.
    public double HostLoss { get; }
    public double LobbyReturn { get; }
    public double Migration { get; }
    public double FirstState { get; }
}
