using System;

namespace Monopoly.Tests
{
    // Another player of a connection check. It reads the real messages but draws nothing.
    internal sealed class RemoteMatchScene : IMatchScene
    {
        private readonly NetworkGameSession session;

        public RemoteMatchScene(NetworkGameSession session) => this.session = session;

        public MatchSnapshot Snapshot { get; private set; }
        public int EventsPlayed { get; private set; }
        public int LargestState { get; private set; }

        // A guest who becomes the host needs a board that knows the rules.
        public bool IsReady(Guid matchId) => session.Lobby is { IsHost: false, State: not null } && session.Lobby.State.MatchId == matchId;

        public bool TryShow(SharedMatchState state)
        {
            if (!JsonMatchStateCodec.TryRead(state.Content, out MatchSnapshot snapshot, out MatchUpdate update)) return false;

            Snapshot = snapshot;
            EventsPlayed += update?.Events.Count ?? 0;
            LargestState = Math.Max(LargestState, state.Content.Length);
            return true;
        }

        public SharedMatchState Capture() => throw new NotSupportedException("This player never hosts a match.");

        public GameCommand ChooseMoveFor(int seat) => null;

        public GameCommandResult Execute(int seat, GameCommand move) =>
            throw new NotSupportedException("This player never decides a move.");
    }
}
