using System;

namespace Monopoly.Tests
{
    // One player's computer: a lobby, a match and a scene that opens when the lobby says so.
    internal sealed class SimulatedPlayer
    {
        private readonly double stepSeconds;
        private MatchStart start;
        private AbsentPlayers absentPlayers;

        public SimulatedPlayer(OnlineLobby lobby, SimulatedTransport transport, double stepSeconds)
        {
            this.stepSeconds = stepSeconds;
            Scene = new SimulatedMatchScene();
            Connect(lobby, transport);
        }

        public OnlineLobby Lobby { get; private set; }
        public OnlineMatch Match { get; private set; }
        public SimulatedTransport Transport { get; private set; }
        public SimulatedMatchScene Scene { get; }
        public bool OpensScenes { get; set; } = true;
        public LobbyPhase? Phase => Lobby.State?.Phase;

        // After the host was lost: a new connection, but the same screen.
        public void ContinueWith(SimulatedTransport transport, LobbyRules rules, double returnSeconds) =>
            Connect(OnlineLobby.Resume(transport, rules, transport.Key, Lobby.State, returnSeconds, Match.ShownMatch),
                transport, Match.ShownMatch);

        public void Tick(double now)
        {
            Lobby.Tick(now);
            if (OpensScenes) Scene.Opened = Phase is LobbyPhase.Loading or LobbyPhase.Playing ? Lobby.State.MatchId : Guid.Empty;
            Match.Tick(Scene);
            start.Tick(now, Scene);
            absentPlayers.Tick(now, Scene);
        }

        private void Connect(OnlineLobby lobby, SimulatedTransport transport, Guid shownMatch = default)
        {
            Lobby = lobby;
            Transport = transport;
            Match = Scene.Match = new OnlineMatch(lobby, shownMatch);
            start = new MatchStart(lobby, Match, stepSeconds);
            absentPlayers = new AbsentPlayers(lobby, new AbsenceTimes(30, 1.5, 180));
        }
    }
}
