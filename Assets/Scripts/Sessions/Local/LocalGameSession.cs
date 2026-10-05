using System;
using UnityEngine;

public class LocalGameSession : MonoBehaviour
{
    [SerializeField] private PawnController[] pawnControllers;
    [SerializeField] private TurnController turnController;

    public int ActivePlayerIndex {get; private set;}

    private void Awake()
    {
        ValidateReferencesAndInitializePlayers();
        ActivePlayerIndex = ChooseStartPlayer();
    }

    private int ChooseStartPlayer()
    {
        //TODO: Add a cute choosing visual like in life balance 2
        return UnityEngine.Random.Range(0, pawnControllers.Length);
    }

    private void ValidateReferencesAndInitializePlayers()
    {
        if (turnController == null)
        {
            throw new InvalidOperationException($"{name} has no TurnController assigned.");
        }

        if (pawnControllers == null || pawnControllers.Length == 0)
        {
            throw new InvalidOperationException($"{name} has no pawn controllers assigned.");
        }

        for (int index = 0; index < pawnControllers.Length; index++)
        {
            PawnController pawnController = pawnControllers[index];
            if (pawnController == null)
            {
                throw new InvalidOperationException(
                    $"{name} has no pawn controller assigned at player index {index}.");
            }

            PlayerRuntime playerRuntime = pawnController.GetComponent<PlayerRuntime>();
            if (playerRuntime == null)
            {
                throw new InvalidOperationException(
                    $"{pawnController.name} has no PlayerRuntime component.");
            }

            playerRuntime.Initialize(index);
        }
    }

    private void OnEnable()
    {
        turnController.TurnCompleted += HandleTurnCompleted;
    }

    private void OnDisable()
    {
        turnController.TurnCompleted -= HandleTurnCompleted;
    }

    private void Start()
    {
        BeginNextTurn();
    }

    public void BeginNextTurn()
    {
        turnController.BeginTurn(pawnControllers[ActivePlayerIndex]);
    }


    private void HandleTurnCompleted(PawnController pawn, DiceRoll roll, 
                                     BoardSpaceSO landedSpace)
    {
        ActivePlayerIndex =
            (ActivePlayerIndex + 1) % pawnControllers.Length;

        BeginNextTurn();
    }
}
