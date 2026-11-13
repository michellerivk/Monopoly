public interface IBankruptcySettlement
{
    long GetLiquidationValue(PlayerState player);
    BankruptcyResult Settle(PaymentRequest debt);
}
