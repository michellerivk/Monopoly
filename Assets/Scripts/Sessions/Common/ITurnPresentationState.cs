using System;

internal interface ITurnPresentationState
{
    TurnPhase Phase { get; }
    IGameCommandBinding DisplayedTurnBinding { get; }
    event Action<TurnPhase> OnPhaseChanged;
}
