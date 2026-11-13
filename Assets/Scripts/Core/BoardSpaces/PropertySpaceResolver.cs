using System;
using UnityEngine;

public sealed class PropertySpaceResolver
{
    private readonly BoardState boardState;

    public BoardState BoardState => boardState;

    public event Action<PlayerState, PropertyDefinitionSO, Action<bool>> PurchaseOffered;
    public event Action<PlayerState, PropertyDefinitionSO> PropertyPurchased;
    public event Action<PlayerState, PlayerState, PropertyDefinitionSO, int, bool> RentResolved;

    public PropertySpaceResolver(BoardState boardState)
    {
        this.boardState = boardState ?? throw new ArgumentNullException(nameof(boardState));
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
            OfferPurchase(currentPlayer, property, completed);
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
        bool paid = currentPlayer.TrySpendMoney(rent);
        if (paid)
        {
            owner.AddMoney(rent);
            owner.MatchStatistics.RecordRentCollected(rent);
            Debug.Log(
                $"[Property] {currentPlayer.DisplayName} paid ${rent} rent to " +
                $"{owner.DisplayName} for {property.DisplayName}.");
        }
        else
        {
            currentPlayer.DeclareBankrupt();
            Debug.Log(
                $"[Property] {currentPlayer.DisplayName} could not pay ${rent} rent for " +
                $"{property.DisplayName} and was declared bankrupt.");
        }

        RentResolved?.Invoke(currentPlayer, owner, property, rent, paid);
        completed.Invoke();
    }

    private void OfferPurchase(
        PlayerState currentPlayer,
        PropertyDefinitionSO property,
        Action completed)
    {
        Action<PlayerState, PropertyDefinitionSO, Action<bool>> handlers = PurchaseOffered;
        if (handlers == null)
        {
            Debug.Log(
                $"[Property] No purchase UI is listening; {currentPlayer.DisplayName} " +
                $"declined {property.DisplayName}.");
            completed.Invoke();
            return;
        }

        bool decisionHandled = false;
        handlers.Invoke(currentPlayer, property, shouldPurchase =>
        {
            if (decisionHandled)
            {
                return;
            }

            decisionHandled = true;
            if (shouldPurchase && boardState.TryPurchase(property, currentPlayer))
            {
                Debug.Log(
                    $"[Property] {currentPlayer.DisplayName} purchased " +
                    $"{property.DisplayName} for ${property.PurchasePrice} and now has {currentPlayer.Money}.");
                PropertyPurchased?.Invoke(currentPlayer, property);
            }
            else if (shouldPurchase)
            {
                Debug.Log(
                    $"[Property] {currentPlayer.DisplayName} could not purchase " +
                    $"{property.DisplayName} and still has {currentPlayer.Money}.");
            }
            else
            {
                Debug.Log(
                    $"[Property] {currentPlayer.DisplayName} declined " +
                    $"{property.DisplayName} and still has {currentPlayer.Money}.");
            }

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
