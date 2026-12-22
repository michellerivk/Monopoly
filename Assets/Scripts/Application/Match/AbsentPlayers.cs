using System;
using System.Collections.Generic;

// Makes moves for players who are away, so one lost connection cannot stop the match. Only the host does this.
public sealed class AbsentPlayers
{
    private readonly OnlineLobby lobby;
    private readonly AbsenceTimes times;
    private readonly Dictionary<string, double> awaySince = new(StringComparer.Ordinal);
    private double nextMove;
    private double? stuckSince;

    public AbsentPlayers(OnlineLobby lobby, AbsenceTimes times)
    {
        this.lobby = lobby ?? throw new ArgumentNullException(nameof(lobby));
        this.times = times ?? throw new ArgumentNullException(nameof(times));
    }

    public void Tick(double now, IMatchScene scene)
    {
        LobbyState state = lobby.State;
        if (!lobby.IsHost || state?.Phase != LobbyPhase.Playing || scene?.IsReady(state.MatchId) != true)
        {
            awaySince.Clear();
            stuckSince = null;
            return;
        }

        RememberAbsences(state, now);
        if (awaySince.Count == 0) stuckSince = null;
        else if (now >= nextMove)
        {
            nextMove = now + times.BetweenMoves;
            PlayForSomeone(state, now, scene);
        }
    }

    private void RememberAbsences(LobbyState state, double now)
    {
        foreach (LobbySeat seat in state.Seats)
        {
            // The host is only marked as away for a moment while leaving.
            if (seat.Presence == PlayerPresence.Connected || seat.IsHost) awaySince.Remove(seat.Key);
            else if (!awaySince.ContainsKey(seat.Key)) awaySince.Add(seat.Key, now);
        }
    }

    private void PlayForSomeone(LobbyState state, double now, IMatchScene scene)
    {
        for (int seat = 0; seat < state.Seats.Count; seat++)
        {
            if (!awaySince.ContainsKey(state.Seats[seat].Key) || !HasWaitedLongEnough(state.Seats[seat], now)) continue;
            GameCommand move = scene.ChooseMoveFor(seat);
            if (move == null) continue;

            if (scene.Execute(seat, move).IsAccepted) stuckSince = null;
            else WaitForTheDebtor(now);
            return;
        }

        stuckSince = null;
    }

    private bool HasWaitedLongEnough(LobbySeat seat, double now) => seat.Presence switch
    {
        PlayerPresence.Left => true,
        PlayerPresence.Away => now - awaySince[seat.Key] >= times.BeforePlaying,
        _ => false
    };

    // Only one simple move can be refused: a bankruptcy, while the player still owns enough to pay.
    private void WaitForTheDebtor(double now)
    {
        stuckSince ??= now;
        if (now - stuckSince >= times.UnpaidDebt) lobby.CancelStart();
    }
}
