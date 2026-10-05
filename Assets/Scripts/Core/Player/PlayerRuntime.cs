using System;
using UnityEngine;

[RequireComponent(typeof(PawnController))]
public sealed class PlayerRuntime : MonoBehaviour
{
    [SerializeField] private string displayName;
    [SerializeField, Min(0)] private int startingMoney = 1500;
    [SerializeField, Min(0)] private int startingSpaceIndex;
    [SerializeField] private PawnController pawnController;

    public PlayerState State { get; private set; }
    public PawnController PawnController => pawnController;

    private void Awake()
    {
        EnsurePawnController();
    }

    public void Initialize(int playerId)
    {
        if (State != null)
        {
            throw new InvalidOperationException($"{name} has already been initialized.");
        }

        EnsurePawnController();

        string resolvedDisplayName = string.IsNullOrWhiteSpace(displayName)
            ? name
            : displayName;

        State = new PlayerState(playerId, resolvedDisplayName,
                                startingMoney, startingSpaceIndex);

        pawnController.Initialize(State);
    }

    private void EnsurePawnController()
    {
        if (pawnController == null)
        {
            pawnController = GetComponent<PawnController>();
        }

        if (pawnController == null)
        {
            throw new InvalidOperationException($"{name} has no PawnController assigned.");
        }
    }
}
