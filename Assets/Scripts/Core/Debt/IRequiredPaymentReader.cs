using System;

internal interface IRequiredPaymentReader
{
    PendingDebt CurrentDebt { get; }
    bool CanPay { get; }
    bool CanDeclareBankruptcy { get; }
    event Action DebtChanged;
}
