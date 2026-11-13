public static class BankruptcyMessageFormatter
{
    public static string Format(BankruptcyResult result) =>
        $"{result.Debt.Debtor.DisplayName} is bankrupt. Remaining assets went to " +
        $"{result.Debt.Creditor?.DisplayName ?? "the bank"}.";
}
