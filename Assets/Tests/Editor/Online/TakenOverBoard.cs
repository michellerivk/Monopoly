using System;

namespace Monopoly.Tests
{
    // The Gameplay board in the hands of a guest who became the host.
    internal sealed class TakenOverBoard : IMatchScene
    {
        private readonly LocalGameSession game;

        public TakenOverBoard(LocalGameSession game, NetworkGameSession session, MatchSnapshot last)
        {
            this.game = game;
            game.ContinueWith(session.Match);
            game.ApplySnapshot(last);
            game.Updated += update => session.Match?.Share(Pack(update));
        }

        public bool IsReady(Guid matchId) => game != null && game.MatchId == matchId;
        public SharedMatchState Capture() => Pack(null);
        public bool TryShow(SharedMatchState state) => throw new NotSupportedException("This board decides the match itself.");

        public GameCommandResult Execute(int seat, GameCommand move) =>
            LocalCommandFlowTests.DispatcherFor(game).Dispatch(new GameCommandActor(seat), move);

        public GameCommand ChooseMoveFor(int seat) =>
            SimpleMoves.Choose(game.CaptureSnapshot(), seat, game.PawnControllers[seat].CurrentSpaceIndex);

        private SharedMatchState Pack(MatchUpdate update)
        {
            MatchSnapshot snapshot = game.CaptureSnapshot();
            return new SharedMatchState(snapshot.Revision, JsonMatchStateCodec.Write(snapshot, update));
        }
    }
}
