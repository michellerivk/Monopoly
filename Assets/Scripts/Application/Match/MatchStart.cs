using System;

// Takes this player from the lobby into the match, one confirmed step at a time. The host also watches the clock.
public sealed class MatchStart
{
    private readonly OnlineLobby lobby;
    private readonly OnlineMatch match;
    private readonly double stepSeconds;
    private Guid matchId;
    private StartStep reported;
    private bool sent;
    private int stage;
    private double deadline;

    public MatchStart(OnlineLobby lobby, OnlineMatch match, double stepSeconds)
    {
        this.lobby = lobby ?? throw new ArgumentNullException(nameof(lobby));
        this.match = match ?? throw new ArgumentNullException(nameof(match));
        this.stepSeconds = stepSeconds;
    }

    public void Tick(double now, IMatchScene scene)
    {
        LobbyState state = lobby.State;
        if (state?.IsStarting != true) return;

        if (state.MatchId != matchId) Begin(state.MatchId);
        if (lobby.IsHost && IsLate(state, now))
        {
            lobby.CancelStart();
            return;
        }

        Report(StartStep.PlayersKnown);
        if (state.Phase != LobbyPhase.Loading || scene?.IsReady(matchId) != true) return;

        Report(StartStep.SceneReady);
        if (lobby.IsHost) SendState(state, scene);
        else if (match.IsShown) Report(StartStep.MatchShown);
    }

    private void Begin(Guid match)
    {
        matchId = match;
        reported = StartStep.None;
        sent = false;
        stage = -1;
    }

    // Every step gets the full time, so a slow computer is not punished for the steps before.
    private bool IsLate(LobbyState state, double now)
    {
        int current = state.Phase == LobbyPhase.Confirming ? 0 : state.HasEveryone(StartStep.SceneReady) ? 2 : 1;
        if (current != stage)
        {
            stage = current;
            deadline = now + stepSeconds;
        }

        return now > deadline;
    }

    private void SendState(LobbyState state, IMatchScene scene)
    {
        if (sent || !state.HasEveryone(StartStep.SceneReady)) return;

        sent = true;
        match.Share(scene.Capture());
        Report(StartStep.MatchShown);
    }

    private void Report(StartStep step)
    {
        if (step <= reported) return;

        reported = step;
        lobby.Submit(LobbyRequest.Confirm(matchId, step));
    }
}
