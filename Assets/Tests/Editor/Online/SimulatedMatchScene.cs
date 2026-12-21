using System;
using System.Collections.Generic;
using System.Linq;

namespace Monopoly.Tests
{
    // Stands in for the Gameplay scene of one player. The "rules" only write down who made which move.
    internal sealed class SimulatedMatchScene : IMatchScene
    {
        private readonly OnlineMatch match;
        private List<byte> moves = new();

        public SimulatedMatchScene(OnlineMatch match) => this.match = match;

        public Guid Opened { get; set; }
        public bool IsShown { get; private set; }
        public int TimesShown { get; private set; }
        public bool RefusesStates { get; set; }
        public GameCommandKind? RefusedMove { get; set; }

        // The seat the match waits for, and what a simple move would be there.
        public int? AwaitedSeat { get; set; }
        public GameCommandKind SimpleMove { get; set; } = GameCommandKind.RollDice;
        public IReadOnlyList<(int Seat, GameCommandKind Kind)> Moves => moves
            .Select((_, index) => index).Where(index => index % 2 == 0)
            .Select(index => ((int)moves[index], (GameCommandKind)moves[index + 1])).ToArray();

        public bool IsReady(Guid matchId) => Opened == matchId;
        public SharedMatchState Capture() => new(moves.Count / 2, moves.ToArray());

        public GameCommandResult Execute(int seat, GameCommand move)
        {
            int revision = moves.Count / 2;
            if (move.Kind == RefusedMove) return new GameCommandResult(GameCommandStatus.RuleRejected, revision);
            if (move.ExpectedRevision != revision) return new GameCommandResult(GameCommandStatus.StaleRevision, revision);

            moves.Add((byte)seat);
            moves.Add((byte)move.Kind);
            match.Share(Capture());
            return new GameCommandResult(GameCommandStatus.Accepted, revision + 1);
        }

        public GameCommand ChooseMoveFor(int seat) => seat != AwaitedSeat
            ? null
            : new GameCommand(SimpleMove, Guid.NewGuid(), moves.Count / 2, Guid.NewGuid());

        public bool TryShow(SharedMatchState state)
        {
            if (RefusesStates) return false;

            moves = state.Content.ToList();
            IsShown = true;
            TimesShown++;
            return true;
        }
    }
}
