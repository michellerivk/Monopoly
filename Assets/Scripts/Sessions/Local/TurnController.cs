using System;
using UnityEngine;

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
    private IDoublesRule doublesRule;
    private DoublesRollOutcome doublesOutcome;
    private BoardSpaceSO pendingResolvedSpace;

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

        doublesRule = new MonopolyDoublesRule();
    }

    private void OnEnable()
    {
        dicePairView.RollAnimationFinished += HandleRollFinished;
        boardSpaceResolver.HandleBoardSpaceResolved += HandleBoardSpaceResolved;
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
            boardSpaceResolver.HandleBoardSpaceResolved -= HandleBoardSpaceResolved;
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

        doublesRule.BeginTurn();
        doublesOutcome = DoublesRollOutcome.EndTurnAfterResolution;
        pendingResolvedSpace = null;

        activePawn.MovementEnded += HandleMovementFinished;

        SetPhase(TurnPhase.WaitingForRoll);
        dicePairView.ShowWaitingForRoll();
    }

    public void RollDice()
    {
        if (!CanRollDice())
        {
            return;
        }

        StartDiceRoll(diceController.RollDice());
    }

    public void RollDice(DiceRoll roll)
    {
        if (!CanRollDice())
        {
            return;
        }

        StartDiceRoll(roll);
    }

    private void HandleRollFinished(DiceRoll roll)
    {
        if (Phase != TurnPhase.RollingDice)
        {
            return;
        }

        if (activePawn.PlayerState.IsInJail)
        {
            doublesOutcome = DoublesRollOutcome.EndTurnAfterResolution;
            HandleJailRoll(roll);
            return;
        }
        
        doublesOutcome = doublesRule.Evaluate(roll);

        if (doublesOutcome == DoublesRollOutcome.GoDirectlyToJail)
        {
            SendActivePawnToJailForThreeDoubles();
            return;
        }

        BeginPawnMovement(roll.Total);
    }

    private void SendActivePawnToJailForThreeDoubles()
    {
        doublesOutcome = DoublesRollOutcome.EndTurnAfterResolution;

        PawnController pawnBeingJailed = activePawn;

        SetPhase(TurnPhase.MovingPawn);

        boardSpaceResolver.SendToJail(pawnBeingJailed, () =>
        {
            SetPhase(TurnPhase.ResolvingSpace);

            BoardSpaceSO jailSpace =
                boardView.GetSpaceDefinitionAt(
                    pawnBeingJailed.CurrentSpaceIndex);

            HandleBoardSpaceResolved(jailSpace);
        });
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
            SetPhase(TurnPhase.ResolvingSpace);

            HandleBoardSpaceResolved(
                boardView.GetSpaceDefinitionAt(activePawn.CurrentSpaceIndex));
            return;
        }

        if (!state.TrySpendMoney(JailFine))
        {
            state.DeclareBankrupt();
            JailFineResolved?.Invoke(state, JailFine, false);
            SetPhase(TurnPhase.ResolvingSpace);

            HandleBoardSpaceResolved(
                boardView.GetSpaceDefinitionAt(activePawn.CurrentSpaceIndex));
            return;
        }

        state.LeaveJail();
        JailFineResolved?.Invoke(state, JailFine, true);
        BeginPawnMovement(roll.Total);
    }

    private void BeginPawnMovement(int spacesToMove)
    {
        SetPhase(TurnPhase.MovingPawn);

        activePawn.MoveSpaces(spacesToMove);
    }

    private void HandleMovementFinished()
    {
        if (Phase != TurnPhase.MovingPawn)
        {
            return;
        }

        SetPhase(TurnPhase.ResolvingSpace);

        BoardSpaceSO landedSpace = 
            boardView.GetSpaceDefinitionAt(activePawn.CurrentSpaceIndex);

        Debug.Log($"Landed on: {landedSpace.SpaceType}");

        boardSpaceResolver.ResolveBoardSpace(activePawn, landedSpace, currentRoll.Total);

    }

    private void HandleBoardSpaceResolved(BoardSpaceSO landedSpace)
    {
        if (activePawn == null)
        {
            Debug.LogWarning("There is no active turn to complete.");
            return;
        }

        if (Phase != TurnPhase.ResolvingSpace)
        {
            Debug.LogWarning(
                $"A board space cannot complete during the {Phase} phase.");
            return;
        }

        bool canRollAgain =
            doublesOutcome == DoublesRollOutcome.ExtraRollAfterResolution &&
            !activePawn.PlayerState.IsInJail &&
            !activePawn.PlayerState.IsBankrupt;

        if (canRollAgain)
        {
            doublesOutcome = DoublesRollOutcome.EndTurnAfterResolution;
            pendingResolvedSpace = null;

            SetPhase(TurnPhase.WaitingForRoll);

            dicePairView.ShowWaitingForRoll();
            return;
        }

        pendingResolvedSpace = landedSpace;
        SetPhase(TurnPhase.WaitingForEndTurn);
    }

    public void EndTurn()
    {
        if (Phase != TurnPhase.WaitingForEndTurn)
        {
            Debug.LogWarning("The turn cannot end before board-space resolution is complete.");
            return;
        }

        PawnController completedPawn = activePawn;
        BoardSpaceSO completedSpace = pendingResolvedSpace;

        activePawn.MovementEnded -= HandleMovementFinished;
        activePawn = null;
        pendingResolvedSpace = null;
        doublesOutcome = DoublesRollOutcome.EndTurnAfterResolution;

        SetPhase(TurnPhase.Idle);

        TurnCompleted?.Invoke(completedPawn, currentRoll, completedSpace);
    }

    public void FinishGame()
    {
        if (activePawn != null)
        {
            activePawn.MovementEnded -= HandleMovementFinished;
        }

        activePawn = null;
        pendingResolvedSpace = null;
        doublesOutcome = DoublesRollOutcome.EndTurnAfterResolution;
        SetPhase(TurnPhase.GameOver);
    }

    private void SetPhase(TurnPhase phase)
    {
        if (Phase == phase)
        {
            return;
        }

        Phase = phase;
        OnPhaseChanged?.Invoke(phase);
    }

    private bool CanRollDice()
    {
        if (Phase == TurnPhase.WaitingForRoll)
        {
            return true;
        }

        Debug.LogWarning("The dice cannot be rolled during this turn phase.");
        return false;
    }

    private void StartDiceRoll(DiceRoll roll)
    {
        SetPhase(TurnPhase.RollingDice);
        currentRoll = roll;
        dicePairView.PlayRoll(currentRoll);
    }
    
}
