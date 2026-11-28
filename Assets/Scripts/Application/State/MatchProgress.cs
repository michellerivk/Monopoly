public sealed class MatchProgress
{
    public LandingProgress Landing { get; set; }
    public PurchaseDecision Purchase { get; set; }
    public CardProgress Card { get; set; }
    public bool BankruptcyPending { get; set; }
}
