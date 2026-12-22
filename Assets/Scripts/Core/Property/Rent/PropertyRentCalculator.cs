using System;

// What a visitor pays on a property right now. Payments and windows both ask here, so they always agree.
public sealed class PropertyRentCalculator
{
    public const int CompleteGroupMultiplier = 2;

    private readonly BoardState board;
    private readonly CompletePropertyGroupOwnershipRule completeGroup;

    public PropertyRentCalculator(BoardState board, CompletePropertyGroupOwnershipRule completeGroup)
    {
        this.board = board ?? throw new ArgumentNullException(nameof(board));
        this.completeGroup = completeGroup ?? throw new ArgumentNullException(nameof(completeGroup));
    }

    public int Calculate(PropertyDefinitionSO property, int diceTotal, int utilityDiceMultiplier = 0)
    {
        if (property == null) throw new ArgumentNullException(nameof(property));

        PlayerState owner = board.GetOwner(property);
        if (owner == null || board.Mortgages.IsMortgaged(property)) return 0;

        return property.RentCalculation switch
        {
            RentCalculation.FixedByDevelopment => StreetRent(owner, property),
            RentCalculation.RailroadOwnedCount => property.GetRent(OwnedInGroup(owner, property) - 1),
            RentCalculation.UtilityDiceMultiplier => checked(diceTotal * (utilityDiceMultiplier > 0
                ? utilityDiceMultiplier
                : property.GetRent(OwnedInGroup(owner, property) - 1))),
            _ => throw new ArgumentOutOfRangeException(
                nameof(property), property.RentCalculation, "Unsupported rent calculation.")
        };
    }

    // A complete color group doubles the rent of its empty streets, even while another street of it is mortgaged.
    private int StreetRent(PlayerState owner, PropertyDefinitionSO street)
    {
        int level = board.GetDevelopmentLevel(street);
        int rent = street.GetRent(level);
        return level == 0 && completeGroup.IsSatisfied(owner, street) ? checked(rent * CompleteGroupMultiplier) : rent;
    }

    private int OwnedInGroup(PlayerState owner, PropertyDefinitionSO property) =>
        board.CountOwnedInGroup(owner, property.Group);
}
