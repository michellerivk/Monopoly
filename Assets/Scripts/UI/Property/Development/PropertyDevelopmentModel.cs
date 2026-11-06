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
    public int DevelopmentLevel { get; }
    public bool CanBuyDevelopment { get; }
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
        int developmentLevel,
        bool canBuyDevelopment,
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
        DevelopmentLevel = developmentLevel;
        CanBuyDevelopment = canBuyDevelopment;
        PropertyColor = propertyColor;
    }
}
