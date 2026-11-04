using System;
using UnityEngine;

[RequireComponent(typeof(PawnController))]
public sealed class PlayerRuntime : MonoBehaviour
{
    [SerializeField] private string pawnId;
    [SerializeField] private string displayName;
    [SerializeField, Min(0)] private int startingMoney = 1500;
    [SerializeField, Min(0)] private int startingSpaceIndex;
    [SerializeField] private PawnController pawnController;

    public PlayerState State { get; private set; }
    public PawnController PawnController => pawnController;
    public string PawnId => pawnId;
    public string DefaultDisplayName => string.IsNullOrWhiteSpace(displayName)
        ? name
        : displayName.Trim();

    private void Awake()
    {
        EnsurePawnController();
    }

    public void Initialize(int playerId, PlayerSetupEntry setupEntry)
    {
        if (State != null)
        {
            throw new InvalidOperationException($"{name} has already been initialized.");
        }

        EnsurePawnController();

        if (setupEntry == null)
        {
            throw new ArgumentNullException(nameof(setupEntry));
        }

        if (!string.Equals(PawnId, setupEntry.PawnId,
                           StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Setup pawn '{setupEntry.PawnId}' does not match {name}'s pawn ID '{PawnId}'.",
                nameof(setupEntry));
        }

        State = new PlayerState(playerId, setupEntry.DisplayName,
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
