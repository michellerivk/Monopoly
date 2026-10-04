using System;
using UnityEngine;
using UnityEngine.Serialization;

public class LocalGameSession : MonoBehaviour, IGameSession
{
    [SerializeField] private DicePairView dicePairView;
    [SerializeField] private DiceController diceController;
    [SerializeField] private PawnController[] pawnControllers;
    [SerializeField] private BoardView boardView;

    private bool isTurnRunning;
    private bool canRoll;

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

        if (pawnControllers == null || pawnControllers.Length == 0 || pawnControllers[0] == null)
        {
            throw new InvalidOperationException($"{name} must have at least one PawnController assigned.");
        }

        if (boardView == null)
        {
            throw new InvalidOperationException($"{name} has no BoardView assigned.");
        }
    }

    private void OnEnable()
    {
        dicePairView.RollAnimationFinished += StartPawnMovement;
        pawnControllers[0].MovementEnded += RetrieveLandedSpace;
    }

    private void Start()
    {
        BeginTurn();
    }

    private void OnDisable()
    {
        dicePairView.RollAnimationFinished -= StartPawnMovement;
        pawnControllers[0].MovementEnded -= RetrieveLandedSpace;
    }

    public void BeginTurn()
    {
        if (isTurnRunning)
        {
            Debug.LogWarning("A turn is already in progress.");
            return;
        }

        isTurnRunning = true;
        canRoll = true;
        dicePairView.ShowWaitingForRoll();
    }

    public void RollDice()
    {
        if (!isTurnRunning)
        {
            Debug.LogWarning("A turn must begin before the dice can be rolled.");
            return;
        }

        if (!canRoll)
        {
            Debug.LogWarning("The dice have already been rolled this turn.");
            return;
        }

        DiceRoll roll = diceController.RollDice();
        dicePairView.PlayRoll(roll);
        canRoll = false;
    }

    private void StartPawnMovement(DiceRoll roll)
    {
        if (!isTurnRunning)
        {
            Debug.LogWarning("Received a completed dice roll while no turn is running.");
            return;
        }

        //TODO later: Change from 0 to active pawn using state machine probably
        pawnControllers[0].MoveSpaces(roll.Total);
    }

    private void RetrieveLandedSpace()
    {
        if (!isTurnRunning)
        {
            Debug.LogWarning("Pawn movement ended while no turn is running.");
            return;
        }

        BoardSpaceView lastLandedSpace =
            boardView.GetSpaceViewAt(pawnControllers[0].CurrentSpaceIndex);

        Debug.Log($"Landed On Type: {lastLandedSpace.Definition.SpaceType}, Index: {lastLandedSpace.BoardIndex}");

        EndTurn();

        // Temporary single-pawn loop. The future turn state machine will choose
        // the next active pawn and call BeginTurn instead.
        BeginTurn();
    }

    private void EndTurn()
    {
        canRoll = false;
        isTurnRunning = false;
    }
}
