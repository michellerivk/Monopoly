public static class BankruptcyMessageFormatter
{
    public static string Format(PlayerState debtor, PlayerState creditor) =>
        $"{debtor.DisplayName} is bankrupt. Remaining assets went to {creditor?.DisplayName ?? "the bank"}.";
}
