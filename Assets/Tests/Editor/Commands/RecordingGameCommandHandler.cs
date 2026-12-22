using System;
using System.Collections.Generic;

namespace Monopoly.Tests
{
    internal sealed class RecordingGameCommandHandler : IGameCommandHandler
    {
        public IReadOnlyList<GameCommandKind> Kinds { get; } =
            new[] { GameCommandKind.RollDice, GameCommandKind.ProposeTrade };

        public int Executions { get; private set; }
        public Func<GameCommandActor, GameCommand, GameCommandStatus> Apply { get; set; }

        public GameCommandStatus Execute(GameCommandActor actor, GameCommand command)
        {
            Executions++;
            return Apply?.Invoke(actor, command) ?? GameCommandStatus.Accepted;
        }
    }
}
