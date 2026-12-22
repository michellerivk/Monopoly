using System;
using System.Collections.Generic;

// Takes this player into the match, one confirmed step at a time: with everyone at the start, or alone when coming back.
// The host also watches the clock and hands out the state of the match.
public sealed class MatchStart
{
    private readonly OnlineLobby lobby;
    private readonly OnlineMatch match;
    private readonly double stepSeconds;
    private readonly HashSet<string> welcomed = new(StringComparer.Ordinal);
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
        if (state == null || state.Phase == LobbyPhase.Open || !lobby.IsInContact) return;

        if (state.MatchId != matchId) Begin(state.MatchId);
        if (lobby.IsHost && state.IsStarting && IsLate(state, now))
        {
            lobby.CancelStart();
            return;
        }

        Report(StartStep.PlayersKnown);
        if (state.Phase == LobbyPhase.Confirming || scene?.IsReady(matchId) != true) return;

        Report(StartStep.SceneReady);
        if (lobby.IsHost && state.IsStarting) SendState(state, scene);
        else if (lobby.IsHost) WelcomeBack(state, scene);
        else if (match.IsShown) Report(StartStep.MatchShown);
    }

    private void Begin(Guid match)
    {
        matchId = match;
        reported = StartStep.None;
        sent = false;
        stage = -1;
        welcomed.Clear();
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

    private void WelcomeBack(LobbyState state, IMatchScene scene)
    {
        foreach (LobbySeat seat in state.Seats)
        {
            if (seat.IsHost) continue;
            if (seat.Step < StartStep.SceneReady) welcomed.Remove(seat.Key);
            else if (seat.Step == StartStep.SceneReady && welcomed.Add(seat.Key)) match.ShareWith(seat.Key, scene.Capture());
        }
    }

    private void Report(StartStep step)
    {
        if (step <= reported) return;

        reported = step;
        lobby.Submit(LobbyRequest.Confirm(matchId, step));
    }
}
