using System;
using System.Collections.Generic;

public sealed class CardEffectContext
{
    public CardEffectContext(
        PawnController pawn,
        BoardSpaceResolver boardSpaceResolver,
        BoardDefinitionSO boardDefinition,
        IReadOnlyList<PlayerState> players,
        int diceTotal)
    {
        Pawn = pawn ?? throw new ArgumentNullException(nameof(pawn));
        BoardSpaceResolver = boardSpaceResolver ??
            throw new ArgumentNullException(nameof(boardSpaceResolver));
        BoardDefinition = boardDefinition ??
            throw new ArgumentNullException(nameof(boardDefinition));
        Players = players ?? throw new ArgumentNullException(nameof(players));

        if (Pawn.PlayerState == null)
        {
            throw new InvalidOperationException(
                $"{Pawn.name} has no initialized PlayerState.");
        }

        bool containsCurrentPlayer = false;
        for (int index = 0; index < Players.Count; index++)
        {
            PlayerState player = Players[index];
            if (player == null)
            {
                throw new ArgumentException(
                    $"The player list contains a null entry at index {index}.",
                    nameof(players));
            }

            containsCurrentPlayer |= player == Pawn.PlayerState;
        }

        if (!containsCurrentPlayer)
        {
            throw new ArgumentException(
                "The player list does not contain the active player.",
                nameof(players));
        }

        if (diceTotal < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(diceTotal));
        }

        DiceTotal = diceTotal;
    }

    public PawnController Pawn { get; }
    public PlayerState Player => Pawn.PlayerState;
    public BoardSpaceResolver BoardSpaceResolver { get; }
    public BoardDefinitionSO BoardDefinition { get; }
    public IReadOnlyList<PlayerState> Players { get; }
    public int DiceTotal { get; }
    public IRequiredPaymentService Payments => BoardSpaceResolver.Payments;

    private int destinationRentMultiplier = 1;
    private int destinationUtilityDiceMultiplier;

    public void ConfigureDestinationRent(
        int rentMultiplier,
        int utilityDiceMultiplier = 0)
    {
        if (rentMultiplier < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(rentMultiplier));
        }

        if (utilityDiceMultiplier < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(utilityDiceMultiplier));
        }

        destinationRentMultiplier = rentMultiplier;
        destinationUtilityDiceMultiplier = utilityDiceMultiplier;
    }

    public void CompleteCardResolution(CardEffectSO effect)
    {
        if (effect == null)
        {
            throw new ArgumentNullException(nameof(effect));
        }

        if (!effect.ResolveDestinationSpace)
        {
            BoardSpaceResolver.CompleteCardResolution();
            return;
        }

        BoardSpaceSO destination =
            BoardDefinition.GetSpaceAt(Pawn.CurrentSpaceIndex);

        BoardSpaceResolver.ResolveCardDestination(
            Pawn,
            destination,
            DiceTotal,
            destinationRentMultiplier,
            destinationUtilityDiceMultiplier);
    }
}
