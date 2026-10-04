using System;
using UnityEngine;

public class LocalGameSession : MonoBehaviour
{
    [SerializeField] private PawnController[] pawnControllers;
    [SerializeField] private TurnController turnController;

    public int ActivePlayerIndex {get; set;}

    private bool isTurnRunning;

    private void Awake()
    {
        ActivePlayerIndex = ChooseStartPlayer();
    }

    private int ChooseStartPlayer()
    {
        //TODO: Add a cute choosing visual like in life balance 2
        return UnityEngine.Random.Range(1, pawnControllers.Length);
    }

    private void OnEnable()
    {
        
    }

    private void OnDisable()
    {
        
    }

    private void Start()
    {
        BeginNextTurn();
    }

    public void BeginNextTurn()
    {
        if (isTurnRunning)
        {
            Debug.LogWarning("A turn is already in progress.");
            return;
        }

        isTurnRunning = true;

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
