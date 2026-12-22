public sealed class CardPaymentProgress
{
    public CardPaymentProgress(
        PlayerPaymentDirection direction, int amount, int nextSeatIndex)
    {
        Direction = direction;
        Amount = amount;
        NextSeatIndex = nextSeatIndex;
    }

    public PlayerPaymentDirection Direction { get; }
    public int Amount { get; }
    public int NextSeatIndex { get; }
}
