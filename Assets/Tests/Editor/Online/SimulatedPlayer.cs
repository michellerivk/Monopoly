using System;

namespace Monopoly.Tests
{
    // One player's computer: a lobby, a starting match and a scene that opens when the lobby says so.
    internal sealed class SimulatedPlayer
    {
        private readonly MatchStart start;
        private readonly AbsentPlayers absentPlayers;

        public SimulatedPlayer(OnlineLobby lobby, SimulatedTransport transport, double stepSeconds)
        {
            Lobby = lobby;
            Transport = transport;
            Match = new OnlineMatch(lobby);
            Scene = new SimulatedMatchScene(Match);
            start = new MatchStart(lobby, Match, stepSeconds);
            absentPlayers = new AbsentPlayers(lobby, new AbsenceTimes(30, 1.5, 180));
        }

        public OnlineLobby Lobby { get; }
        public OnlineMatch Match { get; }
        public SimulatedTransport Transport { get; }
        public SimulatedMatchScene Scene { get; }
        public bool OpensScenes { get; set; } = true;
        public LobbyPhase? Phase => Lobby.State?.Phase;

        public void Tick(double now)
        {
            Lobby.Tick(now);
            if (OpensScenes) Scene.Opened = Phase is LobbyPhase.Loading or LobbyPhase.Playing ? Lobby.State.MatchId : Guid.Empty;
            Match.Tick(Scene);
            start.Tick(now, Scene);
            absentPlayers.Tick(now, Scene);
        }
    }
}
