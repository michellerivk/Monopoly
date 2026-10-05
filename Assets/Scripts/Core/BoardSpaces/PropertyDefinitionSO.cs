using UnityEngine;

public enum PropertyGroup
{
    Brown,
    LightBlue,
    Pink,
    Orange,
    Red,
    Yellow,
    Green,
    DarkBlue,
    Railroad,
    Utility
}

public enum RentCalculation
{
    FixedByDevelopment,
    RailroadOwnedCount,
    UtilityDiceMultiplier
}

[CreateAssetMenu(fileName = "Property", menuName = "Board/Board Space/Property")]
public sealed class PropertyDefinitionSO : BoardSpaceSO
{
    [SerializeField] private string displayName;
    [SerializeField] private PropertyGroup group;
    [SerializeField, Min(0)] private int purchasePrice;
    [SerializeField, Min(0)] private int mortgageValue;
    [SerializeField] private RentCalculation rentCalculation;
    [SerializeField] private int[] rentByDevelopmentLevel = new int[6];

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public PropertyGroup Group => group;
    public int PurchasePrice => purchasePrice;
    public int MortgageValue => mortgageValue;
    public RentCalculation RentCalculation => rentCalculation;

    public int GetRent(int rentTier)
    {
        if (rentByDevelopmentLevel == null ||
            rentTier < 0 || rentTier >= rentByDevelopmentLevel.Length)
        {
            throw new System.ArgumentOutOfRangeException(nameof(rentTier));
        }

        return rentByDevelopmentLevel[rentTier];
    }
}
