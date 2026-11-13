public sealed class JailChoiceModel
{
    public string PlayerName { get; }
    public string Summary { get; }
    public string Status { get; }
    public string PayLabel { get; }
    public string CardLabel { get; }
    public bool CanPay { get; }
    public bool CanRoll { get; }
    public bool CanUseCard { get; }

    public JailChoiceModel(
        string playerName, string summary, string status, string payLabel,
        string cardLabel, bool canPay, bool canRoll, bool canUseCard)
    {
        PlayerName = playerName;
        Summary = summary;
        Status = status;
        PayLabel = payLabel;
        CardLabel = cardLabel;
        CanPay = canPay;
        CanRoll = canRoll;
        CanUseCard = canUseCard;
    }
}
