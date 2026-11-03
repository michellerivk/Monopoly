using System;

public sealed class MonopolyDoublesRule : IDoublesRule
{
    private readonly int maximumConsecutiveDoubles;
    private int consecutiveDoubles;

    public MonopolyDoublesRule(int maximumConsecutiveDoubles = 3)
    {
        if (maximumConsecutiveDoubles <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumConsecutiveDoubles));
        }

        this.maximumConsecutiveDoubles = maximumConsecutiveDoubles;
    }

    public void BeginTurn()
    {
        consecutiveDoubles = 0;
    }

    public DoublesRollOutcome Evaluate(DiceRoll roll)
    {
        bool rolledDoubles = roll.DieA == roll.DieB;

        if (!rolledDoubles)
        {
            return DoublesRollOutcome.EndTurnAfterResolution;
        }

        consecutiveDoubles++;

        return consecutiveDoubles >= maximumConsecutiveDoubles
            ? DoublesRollOutcome.GoDirectlyToJail
            : DoublesRollOutcome.ExtraRollAfterResolution;
    }
}