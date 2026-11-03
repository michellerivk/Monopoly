using System;
using System.Collections.Generic;
using UnityEngine;

public class LocalGameSession : MonoBehaviour
{
    [SerializeField] private PawnController[] pawnControllers;
    [SerializeField] private TurnController turnController;

    public int ActivePlayerIndex { get; private set; }
    public bool IsGameOver { get; private set; }
    public PlayerState CurrentPlayer { get; private set; }
    public IReadOnlyList<PawnController> PawnControllers => pawnControllers;

    public event Action<PlayerState> GameEnded;
    public event Action<PlayerState> TurnStarted;

    public PawnController GetPawnForPlayer(PlayerState player)
    {
        foreach (PawnController pawn in pawnControllers)
        {
            if (pawn.PlayerState == player)
            {
                return pawn;
            }
        }

        throw new ArgumentException("The player does not belong to this session.", nameof(player));
    }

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
        if (IsGameOver)
        {
            return;
        }

        if (TryEndGame())
        {
            return;
        }

        if (pawnControllers[ActivePlayerIndex].PlayerState.IsBankrupt)
        {
            ActivePlayerIndex = FindNextActivePlayerIndex(ActivePlayerIndex);
        }

        turnController.BeginTurn(pawnControllers[ActivePlayerIndex]);
        CurrentPlayer = pawnControllers[ActivePlayerIndex].PlayerState;
        TurnStarted?.Invoke(CurrentPlayer);
    }


    private void HandleTurnCompleted(PawnController pawn, DiceRoll roll, 
                                     BoardSpaceSO landedSpace)
    {
        if (TryEndGame())
        {
            return;
        }

        ActivePlayerIndex = FindNextActivePlayerIndex(ActivePlayerIndex);

        BeginNextTurn();
    }

    private int FindNextActivePlayerIndex(int currentIndex)
    {
        for (int offset = 1; offset <= pawnControllers.Length; offset++)
        {
            int candidateIndex = (currentIndex + offset) % pawnControllers.Length;
            if (!pawnControllers[candidateIndex].PlayerState.IsBankrupt)
            {
                return candidateIndex;
            }
        }

        throw new InvalidOperationException("There are no solvent players remaining.");
    }

    private bool TryEndGame()
    {
        int activePlayerCount = 0;
        PlayerState winner = null;

        foreach (PawnController pawnController in pawnControllers)
        {
            if (pawnController.PlayerState.IsBankrupt)
            {
                continue;
            }

            activePlayerCount++;
            winner = pawnController.PlayerState;

            if (activePlayerCount > 1)
            {
                return false;
            }
        }

        IsGameOver = true;
        GameEnded?.Invoke(winner);
        return true;
    }
}
