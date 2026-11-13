using System;

public sealed class PlayerMatchStatistics
{
    public long RentCollected { get; private set; }

    public void RecordRentCollected(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        RentCollected = checked(RentCollected + amount);
    }
}
