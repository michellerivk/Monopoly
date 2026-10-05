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

public class TurnController : MonoBehaviour
{
    [SerializeField] private DiceController diceController;
    [SerializeField] private DicePairView dicePairView;
    [SerializeField] private BoardView boardView;

    private PawnController activePawn;
    private DiceRoll currentRoll;

    public TurnPhase Phase { get; private set; }
    public event Action<PawnController, DiceRoll, BoardSpaceSO> TurnCompleted;

    private void Awake()
    {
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
    }

    private void OnEnable()
    {
        dicePairView.RollAnimationFinished += HandleRollFinished;
    }
    private void OnDisable()
    {
        dicePairView.RollAnimationFinished -= HandleRollFinished;

        if (activePawn)
            activePawn.MovementEnded -= HandleMovementFinished;
    }

    public void BeginTurn(PawnController pawn)
    {
        if (Phase != TurnPhase.Idle)
        {
            throw new InvalidOperationException(
                "A new turn cannot begin while another turn is running.");
        }

        activePawn = pawn != null ? pawn : throw new ArgumentNullException(nameof(pawn));

        activePawn.MovementEnded += HandleMovementFinished;

        Phase = TurnPhase.WaitingForRoll;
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

        currentRoll = diceController.RollDice();
        dicePairView.PlayRoll(currentRoll);
    }

    private void HandleRollFinished(DiceRoll roll)
    {
        if (Phase != TurnPhase.RollingDice)
        {
            return;
        }

        Phase = TurnPhase.MovingPawn;
        activePawn.MoveSpaces(roll.Total);
    }

    private void HandleMovementFinished()
    {
        if (Phase != TurnPhase.MovingPawn)
        {
            return;
        }

        Phase = TurnPhase.ResolvingSpace;

        BoardSpaceSO landedSpace = 
            boardView.GetSpaceDefinitionAt(activePawn.CurrentSpaceIndex);

        Debug.Log($"Landed on: {landedSpace.SpaceType}");

        // TODO: In the future will wait for the space to be resolved
        CompleteTurn(landedSpace);
    }

    private void CompleteTurn(BoardSpaceSO landedSpace)
    {
        PawnController completedPawn = activePawn;

        activePawn.MovementEnded -= HandleMovementFinished;
        activePawn = null;
        Phase = TurnPhase.Idle;

        TurnCompleted?.Invoke(completedPawn, currentRoll, landedSpace);
    }
    
}
