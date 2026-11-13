public readonly struct PaymentResult
{
    public bool PaidInFull { get; }
    public int CashPaid { get; }
    public PaymentResult(bool paidInFull, int cashPaid)
    {
        PaidInFull = paidInFull;
        CashPaid = cashPaid;
    }
}
