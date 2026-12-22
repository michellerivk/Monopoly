public sealed class TradeModel
{
    public string Heading { get; set; }
    public string Summary { get; set; }
    public string Status { get; set; }
    public bool HasProblem { get; set; }
    public TradeStage Stage { get; set; }
    public TradeSideModel Offered { get; set; }
    public TradeSideModel Requested { get; set; }
    public bool CanPropose { get; set; }
    public bool CanAccept { get; set; }
    public bool CanAnswer { get; set; }
    public bool CanEdit { get; set; }
    public bool CanChangePartner { get; set; }
}
