using System;
using UnityEngine;

public sealed class PropertySpaceResolver
{
    private readonly BoardState boardState;
    private readonly IPropertyAcquisitionResolver acquisition;
    private readonly IRequiredPaymentService payments;

    public BoardState BoardState => boardState;

    public event Action<PlayerState, PropertyDefinitionSO, Action<bool>> PurchaseOffered
    {
        add => acquisition.PurchaseOffered += value;
        remove => acquisition.PurchaseOffered -= value;
    }

    public event Action<PlayerState, PropertyDefinitionSO> PropertyPurchased
    {
        add => acquisition.PropertyPurchased += value;
        remove => acquisition.PropertyPurchased -= value;
    }

    public event Action<PlayerState, PropertyDefinitionSO, Action> AuctionRequested
    {
        add => acquisition.AuctionRequested += value;
        remove => acquisition.AuctionRequested -= value;
    }
    public event Action<PlayerState, PlayerState, PropertyDefinitionSO, int, bool> RentResolved;

    public PropertySpaceResolver(BoardState boardState, IPropertyAcquisitionResolver acquisition = null,
        IRequiredPaymentService payments = null)
    {
        this.boardState = boardState ?? throw new ArgumentNullException(nameof(boardState));
        this.acquisition = acquisition ?? new PropertyAcquisitionResolver(this.boardState);
        this.payments = payments ?? new RequiredPaymentService(new BankruptcySettlementService(boardState));
    }

    public void Resolve(
        PlayerState currentPlayer,
        PropertyDefinitionSO property,
        int diceTotal,
        Action completed,
        int rentMultiplier = 1,
        int utilityDiceMultiplier = 0)
    {
        if (currentPlayer == null)
        {
            throw new ArgumentNullException(nameof(currentPlayer));
        }

        if (property == null)
        {
            throw new ArgumentNullException(nameof(property));
        }

        if (diceTotal < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(diceTotal));
        }

        if (completed == null)
        {
            throw new ArgumentNullException(nameof(completed));
        }

        if (rentMultiplier < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(rentMultiplier));
        }

        if (utilityDiceMultiplier < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(utilityDiceMultiplier));
        }

        PlayerState owner = boardState.GetOwner(property);
        if (owner == null)
        {
            Debug.Log(
                $"[Property] {currentPlayer.DisplayName} landed on unowned " +
                $"{property.DisplayName} (${property.PurchasePrice}).");
            acquisition.Resolve(currentPlayer, property, completed);
            return;
        }

        if (boardState.Mortgages.IsMortgaged(property))
        {
            completed.Invoke();
            return;
        }

        if (owner == currentPlayer)
        {
            Debug.Log(
                $"[Property] {currentPlayer.DisplayName} landed on their own " +
                $"property, {property.DisplayName}.");
            completed.Invoke();
            return;
        }

        int rent = CalculateRent(
            property,
            owner,
            diceTotal,
            rentMultiplier,
            utilityDiceMultiplier);
        payments.Request(new PaymentRequest(currentPlayer, owner, rent, PaymentReason.Rent), result =>
        {
            if (result.PaidInFull) Debug.Log(
                $"[Property] {currentPlayer.DisplayName} paid ${rent} rent to " +
                $"{owner.DisplayName} for {property.DisplayName}.");
            else Debug.Log(
                $"[Property] {currentPlayer.DisplayName} could not pay ${rent} rent for " +
                $"{property.DisplayName} and was declared bankrupt.");
            RentResolved?.Invoke(currentPlayer, owner, property, rent, result.PaidInFull);
            completed.Invoke();
        });
    }

    private int CalculateRent(
        PropertyDefinitionSO property,
        PlayerState owner,
        int diceTotal,
        int rentMultiplier,
        int utilityDiceMultiplier)
    {
        int baseRent;
        switch (property.RentCalculation)
        {
            case RentCalculation.FixedByDevelopment:
                int developmentLevel = boardState.GetDevelopmentLevel(property);
                baseRent = property.GetRent(developmentLevel);
                break;

            case RentCalculation.RailroadOwnedCount:
            {
                int ownedRailroads = boardState.CountOwnedInGroup(owner, PropertyGroup.Railroad);
                baseRent = checked(property.GetRent(0) * ownedRailroads);
                break;
            }

            case RentCalculation.UtilityDiceMultiplier:
            {
                int ownedUtilities = boardState.CountOwnedInGroup(owner, PropertyGroup.Utility);
                int multiplier = utilityDiceMultiplier > 0
                    ? utilityDiceMultiplier
                    : property.GetRent(ownedUtilities - 1);
                baseRent = checked(diceTotal * multiplier);
                break;
            }

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(property), property.RentCalculation, "Unsupported rent calculation.");
        }

        return checked(baseRent * rentMultiplier);
    }
}
