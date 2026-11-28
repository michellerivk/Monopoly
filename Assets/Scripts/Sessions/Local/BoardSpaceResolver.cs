using System;
using UnityEngine;

public class BoardSpaceResolver : MonoBehaviour
{
    public event Action<PawnController, BoardSpaceType, int> PickedUpCard;
    public event Action<BoardSpaceSO> HandleBoardSpaceResolved;
    public event Action<PlayerState, int, bool> TaxResolved;
    public event Action<PlayerState> SentToJail;

    public event Action<PlayerState, PropertyDefinitionSO, Action<bool>> PurchaseOffered
    {
        add => PropertyResolver.PurchaseOffered += value;
        remove => PropertyResolver.PurchaseOffered -= value;
    }

    public event Action<PlayerState, PropertyDefinitionSO, Action> AuctionRequested
    {
        add => PropertyResolver.AuctionRequested += value;
        remove => PropertyResolver.AuctionRequested -= value;
    }

    public event Action<PlayerState, PropertyDefinitionSO> PropertyPurchased
    {
        add => PropertyResolver.PropertyPurchased += value;
        remove => PropertyResolver.PropertyPurchased -= value;
    }

    public event Action<PlayerState, PlayerState, PropertyDefinitionSO, int, bool> RentResolved
    {
        add => PropertyResolver.RentResolved += value;
        remove => PropertyResolver.RentResolved -= value;
    }

    private readonly BoardState boardState = new();
    private PropertySpaceResolver propertyResolver;
    private BoardSpaceSO currentLandedSpace;
    private bool isResolving;
    private RequiredPaymentService payments;
    private BoardDefinitionSO boardDefinition;
    private LocalPawnMovement movement;

    public BoardState BoardState => boardState;
    internal LocalTurnPresentation Presentation { get; } = new();
    internal LocalCommandInput CommandInput { get; private set; }
    internal LocalLandingCommandHandler LandingCommands { get; private set; }
    internal LocalAuctionCommandHandler AuctionCommands { get; private set; }
    public RequiredPaymentService Payments => payments ??=
        new RequiredPaymentService(new BankruptcySettlementService(boardState));
    public void InitializePayments(RequiredPaymentService service)
    {
        if (payments != null || propertyResolver != null)
            throw new InvalidOperationException("Payments must be configured before board resolution is used.");
        payments = service ?? throw new ArgumentNullException(nameof(service));
    }
    private PropertySpaceResolver PropertyResolver =>
        propertyResolver ??= new PropertySpaceResolver(boardState, payments: Payments);

    internal void InitializeCommands(LocalCommandInput input, LocalLandingCommandHandler landing,
        LocalAuctionCommandHandler auction)
    {
        CommandInput = input;
        LandingCommands = landing;
        AuctionCommands = auction;
    }

    internal void InitializeMovement(BoardDefinitionSO definition)
    {
        boardDefinition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
        movement = new LocalPawnMovement(definition.SpaceCount, Presentation);
    }

    internal void MovePawnForward(PawnController pawn, int spaces) => movement.MoveForward(pawn, spaces);
    internal void MovePawnDirect(PawnController pawn, int destination) => movement.MoveDirect(pawn, destination);
    internal void MovePawnBackward(PawnController pawn, int spaces) => movement.MoveBackward(pawn, spaces);

    public void ResolveBoardSpace(
        PawnController pawnController,
        BoardSpaceSO landedSpace,
        int diceTotal = 0,
        int rentMultiplier = 1,
        int utilityDiceMultiplier = 0)
    {
        if (pawnController == null)
        {
            throw new ArgumentNullException(nameof(pawnController));
        }

        if (landedSpace == null)
        {
            throw new ArgumentNullException(nameof(landedSpace));
        }

        if (isResolving)
        {
            throw new InvalidOperationException("A board space is already being resolved.");
        }

        PlayerState state = pawnController.PlayerState;
        currentLandedSpace = landedSpace;
        isResolving = true;

        switch (landedSpace.SpaceType)
        {
            case BoardSpaceType.Go:
                AnnounceBoardResolved();
                break;

            case BoardSpaceType.Chance:
                ResolveCardSpace(
                    pawnController,
                    BoardSpaceType.Chance,
                    diceTotal);
                break;

            case BoardSpaceType.CommunityChest:
                ResolveCardSpace(
                    pawnController,
                    BoardSpaceType.CommunityChest,
                    diceTotal);
                break;

            case BoardSpaceType.FreeParking:
            //TODO: Add something more interesting
                AnnounceBoardResolved();
                break;

            case BoardSpaceType.Property:
            case BoardSpaceType.Railroad:
            case BoardSpaceType.Utility:
                if (landedSpace is not PropertyDefinitionSO property)
                {
                    currentLandedSpace = null;
                    isResolving = false;
                    throw new InvalidOperationException(
                        $"{landedSpace.name} is ownable but is not a PropertyDefinitionSO.");
                }

                PropertyResolver.Resolve(
                    state,
                    property,
                    diceTotal,
                    AnnounceBoardResolved,
                    rentMultiplier,
                    utilityDiceMultiplier);
                break;

            case BoardSpaceType.Jail:
            // TODO: Add something more interesting
                AnnounceBoardResolved();
                break;

            case BoardSpaceType.Tax:
                if (landedSpace is not TaxSpaceDefinitionSO taxSpace)
                {
                    currentLandedSpace = null;
                    isResolving = false;

                    throw new InvalidOperationException(
                        $"{landedSpace.name} is a tax space but is not a TaxSpaceDefinitionSO.");
                }

                int taxAmount = taxSpace.TaxAmount;
                Payments.Request(new PaymentRequest(state, null, taxAmount, PaymentReason.Tax), result =>
                {
                    TaxResolved?.Invoke(state, taxAmount, result.PaidInFull);
                    AnnounceBoardResolved();
                });
                break;

            case BoardSpaceType.GoToJail:
                SendToJail(pawnController, AnnounceBoardResolved);
                break;

            default:
                currentLandedSpace = null;
                isResolving = false;
                throw new ArgumentOutOfRangeException(
                    nameof(landedSpace), landedSpace.SpaceType, "Unsupported board-space type.");
        }
    }

    public void CompleteCardResolution()
    {
        ValidatePendingCardResolution();

        AnnounceBoardResolved();
    }

    public void ResolveCardDestination(
        PawnController pawnController,
        BoardSpaceSO destination,
        int diceTotal = 0,
        int rentMultiplier = 1,
        int utilityDiceMultiplier = 0)
    {
        ValidatePendingCardResolution();

        if (pawnController == null)
        {
            throw new ArgumentNullException(nameof(pawnController));
        }

        if (destination == null)
        {
            throw new ArgumentNullException(nameof(destination));
        }

        currentLandedSpace = null;
        isResolving = false;
        ResolveBoardSpace(
            pawnController,
            destination,
            diceTotal,
            rentMultiplier,
            utilityDiceMultiplier);
    }

    private void ValidatePendingCardResolution()
    {
        if (!isResolving || currentLandedSpace == null ||
            (currentLandedSpace.SpaceType != BoardSpaceType.Chance &&
             currentLandedSpace.SpaceType != BoardSpaceType.CommunityChest))
        {
            throw new InvalidOperationException(
                "There is no card space waiting to be resolved.");
        }
    }

    private void ResolveCardSpace(
        PawnController pawnController,
        BoardSpaceType spaceType,
        int diceTotal)
    {
        Action<PawnController, BoardSpaceType, int> handlers = PickedUpCard;
        if (handlers == null)
        {
            AnnounceBoardResolved();
            return;
        }

        handlers.Invoke(pawnController, spaceType, diceTotal);
    }

    private void AnnounceBoardResolved()
    {
        BoardSpaceSO resolvedSpace = currentLandedSpace;
        currentLandedSpace = null;
        isResolving = false;
        HandleBoardSpaceResolved?.Invoke(resolvedSpace);
    }
    public void SendToJail(PawnController pawnController, Action completed)
    {
        if (pawnController == null)
        {
            throw new ArgumentNullException(nameof(pawnController));
        }

        if (completed == null)
        {
            throw new ArgumentNullException(nameof(completed));
        }

        PlayerState state = pawnController.PlayerState;
        if (state == null)
        {
            throw new InvalidOperationException(
                $"{pawnController.name} has no initialized PlayerState.");
        }

        Presentation.Run(() =>
        {
            MovePawnDirect(pawnController, boardDefinition.FindSpaceIndex(BoardSpaceType.Jail));
            state.EnterJail();
            SentToJail?.Invoke(state);
            completed.Invoke();
        });
    }
}
