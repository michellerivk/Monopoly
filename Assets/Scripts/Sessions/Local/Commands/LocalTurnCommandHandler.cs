using System.Collections.Generic;

internal sealed class LocalTurnCommandHandler : IGameCommandHandler
{
    private readonly TurnController turns;
    private GameCommand forcedCommand;
    private DiceRoll forcedRoll;

    public LocalTurnCommandHandler(TurnController turns) => this.turns = turns;

    public IReadOnlyList<GameCommandKind> Kinds { get; } = new[]
    {
        GameCommandKind.RollDice, GameCommandKind.EndTurn, GameCommandKind.JailRoll,
        GameCommandKind.PayJailFine, GameCommandKind.UseJailCard
    };

    public GameCommandStatus Execute(GameCommandActor actor, GameCommand command)
    {
        PlayerState player = turns.ActivePlayer;
        LogicalTurnPhase requiredPhase = command.Kind switch
        {
            GameCommandKind.RollDice => LogicalTurnPhase.WaitingForRoll,
            GameCommandKind.EndTurn => LogicalTurnPhase.WaitingForEndTurn,
            _ => LogicalTurnPhase.WaitingForJailChoice
        };
        if (turns.LogicalPhase != requiredPhase) return GameCommandStatus.WrongPhase;
        if (command.DecisionId != turns.CommandWindow) return GameCommandStatus.InvalidDecision;
        if (player == null || player.PlayerId != actor.SeatId || player.IsBankrupt) return GameCommandStatus.WrongActor;

        DiceRoll? roll = ReferenceEquals(command, forcedCommand) ? forcedRoll : null;
        bool accepted = command.Kind switch
        {
            GameCommandKind.RollDice => turns.ApplyRoll(false, roll),
            GameCommandKind.EndTurn => turns.ApplyEndTurn(),
            GameCommandKind.JailRoll => turns.ApplyRoll(true, roll),
            GameCommandKind.PayJailFine => turns.ApplyJailFine(),
            GameCommandKind.UseJailCard => turns.ApplyJailCard(),
            _ => false
        };
        return accepted ? GameCommandStatus.Accepted : GameCommandStatus.RuleRejected;
    }

    public bool SubmitForcedRoll(LocalCommandBinding binding, GameCommandKind kind, DiceRoll roll)
    {
        if (forcedCommand != null) return false;

        forcedCommand = binding.Create(kind);
        forcedRoll = roll;
        bool accepted = false;
        try { binding.Send(forcedCommand, result => accepted = result.IsAccepted); }
        finally { forcedCommand = null; }
        return accepted;
    }
}
