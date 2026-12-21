public sealed class SessionTimeouts
{
    public SessionTimeouts(double hostLoss, double lobbyReturn, double migration, double firstState, double startStep)
    {
        HostLoss = hostLoss;
        LobbyReturn = lobbyReturn;
        Migration = migration;
        FirstState = firstState;
        StartStep = startStep;
    }

    // Fusion can report a lost connection shortly before it offers a new host.
    public double HostLoss { get; }

    // How long the seat of a missing player is kept.
    public double LobbyReturn { get; }
    public double Migration { get; }
    public double FirstState { get; }

    // How long everyone may take for each step of starting a match.
    public double StartStep { get; }
}
