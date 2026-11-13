using System;

public static class MortgageRepaymentCost
{
    public static int Calculate(int principal)
    {
        if (principal < 0) throw new ArgumentOutOfRangeException(nameof(principal));
        return checked((int)(principal + ((long)principal + 9) / 10));
    }
}
