using System;
using UnityEngine;

public sealed class PropertySpaceResolver
{
    private readonly BoardState boardState;
    private readonly IPropertyAcquisitionResolver acquisition;
    private readonly IRequiredPaymentService payments;

    public BoardState BoardState => boardState;
    internal IPropertyAcquisitionResolver Acquisition => acquisition;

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

    public void Resolve(PlayerState currentPlayer, PropertyDefinitionSO property, int diceTotal,
        Action completed, int rentMultiplier = 1, int utilityDiceMultiplier = 0)
    {
        if (completed == null) throw new ArgumentNullException(nameof(completed));

        PropertyLandingAction action = Evaluate(currentPlayer, property, diceTotal, rentMultiplier, utilityDiceMultiplier);
        if (action.NeedsAcquisition)
        {
            acquisition.Resolve(currentPlayer, property, completed);
            return;
        }

        if (action.Payment == null)
        {
            completed();
            return;
        }

        payments.Request(action.Payment, result =>
        {
            PublishRentResult(property, action.Payment, result);
            completed();
        });
    }

    internal PropertyLandingAction Evaluate(PlayerState player, PropertyDefinitionSO property, int diceTotal,
        int rentMultiplier, int utilityDiceMultiplier)
    {
        if (player == null) throw new ArgumentNullException(nameof(player));
        if (property == null) throw new ArgumentNullException(nameof(property));
        if (diceTotal < 0) throw new ArgumentOutOfRangeException(nameof(diceTotal));
        if (rentMultiplier < 1) throw new ArgumentOutOfRangeException(nameof(rentMultiplier));
        if (utilityDiceMultiplier < 0) throw new ArgumentOutOfRangeException(nameof(utilityDiceMultiplier));

        PlayerState owner = boardState.GetOwner(property);
        if (owner == null)
        {
            Debug.Log($"[Property] {player.DisplayName} landed on unowned " +
                $"{property.DisplayName} (${property.PurchasePrice}).");
            return new PropertyLandingAction(true, null);
        }
        if (boardState.Mortgages.IsMortgaged(property)) return default;
        if (owner == player)
        {
            Debug.Log($"[Property] {player.DisplayName} landed on their own property, {property.DisplayName}.");
            return default;
        }

        int rent = CalculateRent(property, owner, diceTotal, rentMultiplier, utilityDiceMultiplier);
        return new PropertyLandingAction(false, new PaymentRequest(player, owner, rent, PaymentReason.Rent));
    }

    internal void PublishRentResult(PropertyDefinitionSO property, PaymentRequest payment, PaymentResult result)
    {
        PlayerState payer = payment.Debtor;
        PlayerState owner = payment.Creditor;
        int rent = payment.Amount;
        if (result.PaidInFull)
            Debug.Log($"[Property] {payer.DisplayName} paid ${rent} rent to {owner.DisplayName} for {property.DisplayName}.");
        else
            Debug.Log($"[Property] {payer.DisplayName} could not pay ${rent} rent for " +
                $"{property.DisplayName} and was declared bankrupt.");
        boardState.Notifications.Notify(RentResolved, handler => handler(payer, owner, property, rent, result.PaidInFull));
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
