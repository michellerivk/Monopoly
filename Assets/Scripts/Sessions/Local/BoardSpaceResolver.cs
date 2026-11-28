using System;
using UnityEngine;

public class BoardSpaceResolver : MonoBehaviour
{
    public event Action<BoardSpaceSO> HandleBoardSpaceResolved;
    internal event Action<BoardSpaceSO> LandingCompletedForRules;
    public event Action<PlayerState, int, bool> TaxResolved;
    public event Action<PlayerState> SentToJail;
    public event Action<PlayerState, PropertyDefinitionSO, Guid> PurchaseOffered;

    public event Action<PlayerState, PropertyDefinitionSO> PropertyPurchased
    {
        add => PropertyRules.PropertyPurchased += value;
        remove => PropertyRules.PropertyPurchased -= value;
    }

    public event Action<PlayerState, PlayerState, PropertyDefinitionSO, int, bool> RentResolved
    {
        add => PropertyRules.RentResolved += value;
        remove => PropertyRules.RentResolved -= value;
    }

    private readonly BoardState boardState = new();
    private PropertySpaceResolver propertyResolver;
    private RequiredPaymentService payments;
    private BoardDefinitionSO boardDefinition;
    private LocalPawnMovement movement;
    private LocalLandingResolution resolution;

    public BoardState BoardState => boardState;
    internal LocalTurnPresentation Presentation { get; } = new();
    internal LocalCommandInput CommandInput { get; private set; }
    internal LocalLandingCommandHandler LandingCommands { get; private set; }
    internal LocalAuctionCommandHandler AuctionCommands { get; private set; }
    internal bool AuctionPresentationAvailable { get; set; }
    internal bool IsPreparingRestore { get; set; }
    internal bool HasPurchasePresentation => PurchaseOffered != null;
    public RequiredPaymentService Payments => payments ??=
        new RequiredPaymentService(new BankruptcySettlementService(boardState));
    internal PropertySpaceResolver PropertyRules =>
        propertyResolver ??= new PropertySpaceResolver(boardState, payments: Payments);

    public void InitializePayments(RequiredPaymentService service)
    {
        if (payments != null || propertyResolver != null)
            throw new InvalidOperationException("Payments must be configured before board resolution is used.");
        payments = service ?? throw new ArgumentNullException(nameof(service));
    }

    internal void InitializeCommands(LocalCommandInput input, LocalLandingCommandHandler landing,
        LocalAuctionCommandHandler auction, LocalLandingResolution authority)
    {
        CommandInput = input;
        LandingCommands = landing;
        AuctionCommands = auction;
        resolution = authority;
    }

    internal void InitializeMovement(BoardDefinitionSO definition)
    {
        boardDefinition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
        movement = new LocalPawnMovement(definition.SpaceCount, Presentation);
    }

    internal void MovePawnForward(PawnController pawn, int spaces) => movement.MoveForward(pawn, spaces);
    internal void MovePawnDirect(PawnController pawn, int destination) => movement.MoveDirect(pawn, destination);
    internal void MovePawnBackward(PawnController pawn, int spaces) => movement.MoveBackward(pawn, spaces);

    public void ResolveBoardSpace(PawnController pawn, BoardSpaceSO space, int diceTotal = 0,
        int rentMultiplier = 1, int utilityDiceMultiplier = 0) =>
        resolution.Resolve(pawn, space, diceTotal, rentMultiplier, utilityDiceMultiplier);

    public void CompleteCardResolution() => resolution.CompleteCardLanding();

    public void ResolveCardDestination(PawnController pawn, BoardSpaceSO destination, int diceTotal = 0,
        int rentMultiplier = 1, int utilityDiceMultiplier = 0) =>
        resolution.RedirectCardLanding(pawn, destination, diceTotal, rentMultiplier, utilityDiceMultiplier);

    public void SendToJail(PawnController pawn)
    {
        if (pawn == null) throw new ArgumentNullException(nameof(pawn));
        MovePawnDirect(pawn, boardDefinition.FindSpaceIndex(BoardSpaceType.Jail));
        pawn.PlayerState.EnterJail();
        Presentation.Notifications.Notify(SentToJail, handler => handler(pawn.PlayerState));
    }

    internal void AnnounceLanding(BoardSpaceSO space)
    {
        LandingCompletedForRules?.Invoke(space);
        Presentation.Notifications.Notify(HandleBoardSpaceResolved, handler => handler(space));
    }

    internal void AnnounceTax(PaymentRequest payment, PaymentResult result) =>
        Presentation.Notifications.Notify(TaxResolved, handler => handler(payment.Debtor, payment.Amount, result.PaidInFull));

    internal void AnnouncePurchase(PlayerState buyer, PropertyDefinitionSO property, Guid id) =>
        Presentation.Notifications.Notify(PurchaseOffered, handler => handler(buyer, property, id));
}
