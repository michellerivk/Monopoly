using System;

// The turn phase the screen shows. It trails the rules while animations play.
internal sealed class PresentedTurn
{
    private LocalTurnPresentation queue;
    private DicePairView dice;
    private TurnPhase phaseBeforeDebt;

    public TurnPhase Phase { get; private set; }
    public LocalCommandBinding Binding { get; private set; }

    public event Action<TurnPhase> PhaseChanged;

    public void Initialize(LocalTurnPresentation presentation, DicePairView dicePair)
    {
        queue = presentation;
        dice = dicePair;
    }

    public void Queue(TurnPhase phase, LocalCommandBinding binding = null) =>
        queue.Show(() => Show(phase, binding, false));

    public void QueueRoll(DiceRoll roll)
    {
        Queue(TurnPhase.RollingDice);
        queue.Play(dice.Play(roll));
    }

    public void QueueLandingResumed() => queue.Show(() =>
        Show(phaseBeforeDebt == TurnPhase.RollingDice ? TurnPhase.RollingDice : TurnPhase.ResolvingSpace, null, false));

    // Announces the phase even if it is the same, because everything around it may have changed.
    public void QueueRestored(TurnPhase phase, LocalCommandBinding binding) => queue.Show(() =>
    {
        Show(phase, binding, true);
        phaseBeforeDebt = TurnPhase.ResolvingSpace;
    });

    private void Show(TurnPhase phase, LocalCommandBinding binding, bool announceAlways)
    {
        if (queue.IsMatchOver && phase is not (TurnPhase.RollingDice or TurnPhase.MovingPawn or TurnPhase.GameOver))
            return;

        Binding = binding;
        if (Phase == phase && !announceAlways) return;
        if (phase == TurnPhase.ResolvingDebt) phaseBeforeDebt = Phase;
        Phase = phase;
        if (phase is TurnPhase.WaitingForRoll or TurnPhase.WaitingForJailChoice) dice.ShowWaitingForRoll();

        queue.Notifications.Notify(PhaseChanged, handler => handler(phase));
    }
}
