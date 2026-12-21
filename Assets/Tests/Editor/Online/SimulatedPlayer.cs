using System;

namespace Monopoly.Tests
{
    // One player's computer: a lobby, a starting match and a scene that opens when the lobby says so.
    internal sealed class SimulatedPlayer
    {
        private readonly MatchStart start;

        public SimulatedPlayer(OnlineLobby lobby, SimulatedTransport transport, double stepSeconds)
        {
            Lobby = lobby;
            Transport = transport;
            start = new MatchStart(lobby, stepSeconds);
        }

        public OnlineLobby Lobby { get; }
        public SimulatedTransport Transport { get; }
        public SimulatedMatchScene Scene { get; } = new();
        public bool OpensScenes { get; set; } = true;
        public LobbyPhase? Phase => Lobby.State?.Phase;

        public void Tick(double now)
        {
            Lobby.Tick(now);
            if (OpensScenes) Scene.Opened = Phase is LobbyPhase.Loading or LobbyPhase.Playing ? Lobby.State.MatchId : Guid.Empty;
            start.Tick(now, Scene);
        }
    }
}
