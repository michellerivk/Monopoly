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
    [SerializeField] private string cityName;
    [SerializeField] private PropertyGroup group;
    [SerializeField] private Color propertyColor = Color.white;
    [SerializeField, Min(0)] private int purchasePrice;
    [SerializeField, Min(0)] private int mortgageValue;
    [SerializeField, Min(0)] private int developmentCost;
    [SerializeField] private RentCalculation rentCalculation;
    [SerializeField] private int[] rentByDevelopmentLevel = new int[6];

    public string CityName => cityName;
    public PropertyGroup Group => group;
    public Color PropertyColor => propertyColor;
    public int PurchasePrice => purchasePrice;
    public override int? PrintedAmount => purchasePrice;
    public int MortgageValue => mortgageValue;
    public int DevelopmentCost => developmentCost;
    public RentCalculation RentCalculation => rentCalculation;
    public int RentTierCount => rentByDevelopmentLevel?.Length ?? 0;

    // rentTier is the index of the rent value you want from the array, starting at 0.
    // For a regular street property:
    // 0	Base rent—no houses
    // 1	Rent with 1 house
    // 2	Rent with 2 houses
    // 3	Rent with 3 houses
    // 4	Rent with 4 houses
    // 5	Rent with a hotel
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
