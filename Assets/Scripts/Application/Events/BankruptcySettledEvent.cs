public sealed class BankruptcySettledEvent : MatchEvent
{
    public BankruptcySettledEvent(int debtorId, int? creditorId)
    {
        DebtorId = debtorId;
        CreditorId = creditorId;
    }

    public int DebtorId { get; }

    // Empty when the assets went to the bank.
    public int? CreditorId { get; }
}
