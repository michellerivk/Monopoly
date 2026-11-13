using UnityEngine;

public sealed class GameFinishedModel
{
    public string Heading { get; }
    public string WinnerName { get; }
    public string PawnLabel { get; }
    public Color PawnColor { get; }
    public string FinalMoney { get; }
    public string Properties { get; }
    public string RailroadsAndUtilities { get; }
    public string Buildings { get; }
    public string RentCollected { get; }

    public GameFinishedModel(
        string heading,
        string winnerName,
        string pawnLabel,
        Color pawnColor,
        string finalMoney,
        string properties,
        string railroadsAndUtilities,
        string buildings,
        string rentCollected)
    {
        Heading = heading;
        WinnerName = winnerName;
        PawnLabel = pawnLabel;
        PawnColor = pawnColor;
        FinalMoney = finalMoney;
        Properties = properties;
        RailroadsAndUtilities = railroadsAndUtilities;
        Buildings = buildings;
        RentCollected = rentCollected;
    }
}
