using System;
using System.Collections;
using UnityEngine;

// Turns match events into animations, in the order they happened. The rules never call the screen themselves.
internal sealed class MatchEventPresenter : IDisposable
{
    // Long enough to see and hear the last step before a window covers the board.
    private const float RestAfterMoveSeconds = 0.25f;

    private readonly LocalTurnPresentation queue;
    private readonly PresentedTurn turn;
    private readonly LocalGameSession game;
    private readonly LocalCommandInput commands;
    private readonly SharedSpaces spaces;

    public MatchEventPresenter(LocalTurnPresentation queue, PresentedTurn turn, LocalGameSession game,
        LocalCommandInput commands)
    {
        this.queue = queue;
        this.turn = turn;
        this.game = game;
        this.commands = commands;
        spaces = new SharedSpaces(game.PawnControllers);
        queue.Notifications.EventPublished += Present;
    }

    // The scene places all pawns roughly on GO.
    public void ShowPawns() => spaces.ShowAll();

    // Shows the current state at once, without playing how it came about.
    public void ShowCurrentState(TurnPhaseChangedEvent phase)
    {
        queue.Restart();
        if (phase.Phase == TurnPhase.GameOver) queue.MarkMatchOver();
        turn.QueueRestored(phase.Phase, Bind(phase));

        foreach (PawnController pawn in game.PawnControllers) pawn.gameObject.SetActive(!pawn.PlayerState.IsBankrupt);
        spaces.ShowAll();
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
                QueueSteps(moved);
                break;
            case GoPassedEvent passed:
                queue.Show(PawnOf(passed.PlayerId).ShowPassGo);
                break;
            case PlayerEliminatedEvent eliminated:
                queue.Show(() => spaces.Remove(eliminated.PlayerId));
                break;
            case MatchEndedEvent:
                game.AnnounceEnd();
                break;
        }
    }

    // Each step starts from what is on screen by then, so it is prepared only when its turn comes.
    private void QueueSteps(PawnMovedEvent moved)
    {
        for (int step = 0; step < moved.Path.Count; step++)
        {
            int space = moved.Path[step];
            bool isLast = step == moved.Path.Count - 1;
            queue.Play(() => spaces.Step(moved.PlayerId, space, isLast));
        }
        queue.Play(Rest(RestAfterMoveSeconds));
    }

    private static IEnumerator Rest(float seconds)
    {
        for (float left = seconds; left > 0f; left -= Time.deltaTime) yield return null;
    }

    private LocalCommandBinding Bind(TurnPhaseChangedEvent change) =>
        change.PlayerId is int player && change.DecisionId != Guid.Empty
            ? commands.Bind(PawnOf(player).PlayerState, change.DecisionId)
            : null;

    private PawnController PawnOf(int playerId) => game.PawnControllers[playerId];

    public void Dispose() => queue.Notifications.EventPublished -= Present;
}
