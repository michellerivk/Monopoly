using UnityEngine;

public sealed class PropertyDevelopmentModel
{
    public string PropertyName { get; }
    public string GroupName { get; }
    public string CashText { get; }
    public string CurrentLevelText { get; }
    public string DevelopmentCostText { get; }
    public string CurrentRentText { get; }
    public string NextRentText { get; }
    public string StatusText { get; }
    public string ActionText { get; }
    public string SellActionText { get; }
    public int DevelopmentLevel { get; }
    public bool CanBuyDevelopment { get; }
    public bool CanSellDevelopment { get; }
    public Color PropertyColor { get; }

    public PropertyDevelopmentModel(
        string propertyName,
        string groupName,
        string cashText,
        string currentLevelText,
        string developmentCostText,
        string currentRentText,
        string nextRentText,
        string statusText,
        string actionText,
        string sellActionText,
        int developmentLevel,
        bool canBuyDevelopment,
        bool canSellDevelopment,
        Color propertyColor)
    {
        PropertyName = propertyName;
        GroupName = groupName;
        CashText = cashText;
        CurrentLevelText = currentLevelText;
        DevelopmentCostText = developmentCostText;
        CurrentRentText = currentRentText;
        NextRentText = nextRentText;
        StatusText = statusText;
        ActionText = actionText;
        SellActionText = sellActionText;
        DevelopmentLevel = developmentLevel;
        CanBuyDevelopment = canBuyDevelopment;
        CanSellDevelopment = canSellDevelopment;
        PropertyColor = propertyColor;
    }
}
