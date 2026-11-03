using System;
using UnityEngine;

public enum TurnPhase
{
    Idle,
    WaitingForRoll,
    RollingDice,
    MovingPawn,
    ResolvingSpace
}

[RequireComponent(typeof(BoardSpaceResolver))]
public class TurnController : MonoBehaviour
{
    private const int MaximumJailTurns = 3;
    private const int JailFine = 50;

    [SerializeField] private DiceController diceController;
    [SerializeField] private DicePairView dicePairView;
    [SerializeField] private BoardView boardView;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;

    private PawnController activePawn;
    private DiceRoll currentRoll;

    public TurnPhase Phase { get; private set; }
    public event Action<PawnController, DiceRoll, BoardSpaceSO> TurnCompleted;
    public event Action<TurnPhase> OnPhaseChanged;
    public event Action<PlayerState> LeftJailByDoubles;
    public event Action<PlayerState, int> JailRollFailed;
    public event Action<PlayerState, int, bool> JailFineResolved;

    private void Awake()
    {
        if (boardSpaceResolver == null)
        {
            boardSpaceResolver = GetComponent<BoardSpaceResolver>();
        }

        if (dicePairView == null)
        {
            throw new InvalidOperationException($"{name} has no DicePairView assigned.");
        }

        if (diceController == null)
        {
            throw new InvalidOperationException($"{name} has no DiceController assigned.");
        }

        if (boardView == null)
        {
            throw new InvalidOperationException($"{name} has no BoardView assigned.");
        }

        if (boardSpaceResolver == null)
        {
            throw new InvalidOperationException($"{name} has no BoardSpaceResolver assigned.");
        }
    }

    private void OnEnable()
    {
        dicePairView.RollAnimationFinished += HandleRollFinished;
        boardSpaceResolver.HandleBoardSpaceResolved += CompleteTurn;
    }
    private void OnDisable()
    {
        if (dicePairView != null)
        {
            dicePairView.RollAnimationFinished -= HandleRollFinished;
        }

        if (activePawn)
        {
            activePawn.MovementEnded -= HandleMovementFinished;
        }

        if (boardSpaceResolver != null)
        {
            boardSpaceResolver.HandleBoardSpaceResolved -= CompleteTurn;
        }
    }

    public void BeginTurn(PawnController pawn)
    {
        if (Phase != TurnPhase.Idle)
        {
            throw new InvalidOperationException(
                "A new turn cannot begin while another turn is running.");
        }

        activePawn = pawn != null ? pawn : throw new ArgumentNullException(nameof(pawn));

        if (activePawn.PlayerState.IsBankrupt)
        {
            activePawn = null;
            throw new InvalidOperationException("A bankrupt player cannot begin a turn.");
        }

        activePawn.MovementEnded += HandleMovementFinished;

        Phase = TurnPhase.WaitingForRoll;
        OnPhaseChanged?.Invoke(Phase);

        dicePairView.ShowWaitingForRoll();
    }

    public void RollDice()
    {
        if (Phase != TurnPhase.WaitingForRoll)
        {
            Debug.LogWarning("The dice cannot be rolled during this turn phase.");
            return;
        }

        Phase = TurnPhase.RollingDice;
        OnPhaseChanged?.Invoke(Phase);

        currentRoll = diceController.RollDice();
        dicePairView.PlayRoll(currentRoll);
    }

    private void HandleRollFinished(DiceRoll roll)
    {
        if (Phase != TurnPhase.RollingDice)
        {
            return;
        }

        if (activePawn.PlayerState.IsInJail)
        {
            HandleJailRoll(roll);
            return;
        }

        BeginPawnMovement(roll.Total);
    }

    private void HandleJailRoll(DiceRoll roll)
    {
        PlayerState state = activePawn.PlayerState;
        if (roll.DieA == roll.DieB)
        {
            state.LeaveJail();
            LeftJailByDoubles?.Invoke(state);
            BeginPawnMovement(roll.Total);
            return;
        }

        state.RecordJailTurn();
        if (state.JailTurnCount < MaximumJailTurns)
        {
            JailRollFailed?.Invoke(state, MaximumJailTurns - state.JailTurnCount);
            Phase = TurnPhase.ResolvingSpace;
            OnPhaseChanged?.Invoke(Phase);

            CompleteTurn(boardView.GetSpaceDefinitionAt(activePawn.CurrentSpaceIndex));
            return;
        }

        if (!state.TrySpendMoney(JailFine))
        {
            state.DeclareBankrupt();
            JailFineResolved?.Invoke(state, JailFine, false);
            Phase = TurnPhase.ResolvingSpace;
            OnPhaseChanged?.Invoke(Phase);

            CompleteTurn(boardView.GetSpaceDefinitionAt(activePawn.CurrentSpaceIndex));
            return;
        }

        state.LeaveJail();
        JailFineResolved?.Invoke(state, JailFine, true);
        BeginPawnMovement(roll.Total);
    }

    private void BeginPawnMovement(int spacesToMove)
    {
        Phase = TurnPhase.MovingPawn;
        OnPhaseChanged?.Invoke(Phase);

        activePawn.MoveSpaces(spacesToMove);
    }

    private void HandleMovementFinished()
    {
        if (Phase != TurnPhase.MovingPawn)
        {
            return;
        }

        Phase = TurnPhase.ResolvingSpace;
        OnPhaseChanged?.Invoke(Phase);

        BoardSpaceSO landedSpace = 
            boardView.GetSpaceDefinitionAt(activePawn.CurrentSpaceIndex);

        Debug.Log($"Landed on: {landedSpace.SpaceType}");

        boardSpaceResolver.ResolveBoardSpace(activePawn, landedSpace, currentRoll.Total);

    }

    public void CompleteTurn(BoardSpaceSO landedSpace)
    {
        if (activePawn == null)
        {
            Debug.LogWarning("There is no active turn to complete.");
            return;
        }

        PawnController completedPawn = activePawn;

        activePawn.MovementEnded -= HandleMovementFinished;
        activePawn = null;
        Phase = TurnPhase.Idle;
        OnPhaseChanged?.Invoke(Phase);

        TurnCompleted?.Invoke(completedPawn, currentRoll, landedSpace);
    }
    
}
