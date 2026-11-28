using System;

public sealed class PlayerMatchStatistics
{
    public long RentCollected { get; private set; }

    internal void RestoreRentCollected(long rentCollected) => RentCollected = rentCollected;

    public void RecordRentCollected(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        RentCollected = checked(RentCollected + amount);
    }
}
