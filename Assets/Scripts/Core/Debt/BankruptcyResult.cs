public sealed class BankruptcyResult
{
    public PaymentRequest Debt { get; }
    public int CashPaid { get; }
    public BankruptcyResult(PaymentRequest debt, int cashPaid)
    {
        Debt = debt;
        CashPaid = cashPaid;
    }
}
