using System;

public readonly struct DiceRoll
{
    public int DieA { get; }
    public int DieB { get; }
    public int Total => DieA + DieB;

    public DiceRoll(int dieA, int dieB)
    {
        if (dieA < 1 || dieA > 6)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dieA), dieA, "Die value must be between 1 and 6.");
        }

        if (dieB < 1 || dieB > 6)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dieB), dieB, "Die value must be between 1 and 6.");
        }

        DieA = dieA;
        DieB = dieB;
    }
}
