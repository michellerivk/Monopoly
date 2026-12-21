using System;

// Turns match events into animations, in the order they happened. The rules never call the screen themselves.
internal sealed class MatchEventPresenter : IDisposable
{
    private readonly LocalTurnPresentation queue;
    private readonly PresentedTurn turn;
    private readonly LocalGameSession game;
    private readonly LocalCommandInput commands;

    public MatchEventPresenter(LocalTurnPresentation queue, PresentedTurn turn, LocalGameSession game,
        LocalCommandInput commands)
    {
        this.queue = queue;
        this.turn = turn;
        this.game = game;
        this.commands = commands;
        queue.Notifications.EventPublished += Present;
    }

    // Shows the current state at once, without playing how it came about.
    public void ShowCurrentState(TurnPhaseChangedEvent phase)
    {
        queue.Restart();
        if (phase.Phase == TurnPhase.GameOver) queue.MarkMatchOver();
        turn.QueueRestored(phase.Phase, Bind(phase));

        foreach (PawnController pawn in game.PawnControllers)
        {
            pawn.gameObject.SetActive(!pawn.PlayerState.IsBankrupt);
            pawn.SnapToCurrentSpace();
        }
    }

    private void Present(MatchEvent matchEvent)
    {
        switch (matchEvent)
        {
            case TurnPhaseChangedEvent change:
                if (change.Phase == TurnPhase.GameOver) queue.MarkMatchOver();
                turn.Queue(change.Phase, Bind(change));
                break;
            case LandingResumedEvent:
                turn.QueueLandingResumed();
                break;
            case TurnStartedEvent started:
                queue.Show(() => game.AnnounceTurn(started.PlayerId));
                break;
            case DiceRolledEvent rolled:
                turn.QueueRoll(rolled.Roll);
                break;
            case PawnMovedEvent moved:
                foreach (int space in moved.Path) queue.Play(PawnOf(moved.PlayerId).PlayStep(space));
                break;
            case GoPassedEvent passed:
                queue.Show(PawnOf(passed.PlayerId).ShowPassGo);
                break;
            case PlayerEliminatedEvent eliminated:
                PawnController pawn = PawnOf(eliminated.PlayerId);
                queue.Show(() =>
                {
                    if (pawn != null) pawn.gameObject.SetActive(false);
                });
                break;
            case MatchEndedEvent:
                game.AnnounceEnd();
                break;
        }
    }

    private LocalCommandBinding Bind(TurnPhaseChangedEvent change) =>
        change.PlayerId is int player && change.DecisionId != Guid.Empty
            ? commands.Bind(PawnOf(player).PlayerState, change.DecisionId)
            : null;

    private PawnController PawnOf(int playerId) => game.PawnControllers[playerId];

    public void Dispose() => queue.Notifications.EventPublished -= Present;
}
