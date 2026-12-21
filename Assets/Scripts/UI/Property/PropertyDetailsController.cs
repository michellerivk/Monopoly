using System;
using UnityEngine;

public sealed class PropertyDetailsController : MonoBehaviour
{
    [SerializeField] private RectTransform canvasRoot;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private LocalGameSession localGameSession;
    [SerializeField] private TurnController turnController;
    [SerializeField] private MonoBehaviour interactionSourceBehaviour;

    private IPropertyDetailsView view;
    private IPropertyDetailsPresenter presenter;
    private IBoardSpaceInteractionSource interactionSource;
    private PropertyDefinitionSO displayedProperty;
    private bool isPinned;

    public event Action<PropertyDefinitionSO> DevelopmentRequested;
    public event Action<PropertyDefinitionSO> FinanceRequested;

    private void Awake()
    {
        if (canvasRoot == null)
        {
            throw new InvalidOperationException($"{name} has no HUD canvas assigned.");
        }

        if (boardSpaceResolver == null || localGameSession == null ||
            turnController == null || interactionSourceBehaviour == null)
        {
            throw new InvalidOperationException($"{name}'s property-details dependencies are incomplete.");
        }

        IPropertyDetailsViewFactory viewFactory = new PropertyDetailsViewFactory();
        view = viewFactory.Create(canvasRoot);
        presenter = new PropertyDetailsPresenter(
            boardSpaceResolver.BoardState,
            new PawnPlayerColorProvider(localGameSession),
            new PropertyRentFormatter(new IPropertyRentFormattingStrategy[]
            {
                new StreetRentFormattingStrategy(),
                new RailroadRentFormattingStrategy(),
                new UtilityRentFormattingStrategy()
            }), boardSpaceResolver.BoardState.Mortgages);
        interactionSource = interactionSourceBehaviour as IBoardSpaceInteractionSource ??
            throw new InvalidOperationException(
                $"{interactionSourceBehaviour.name} does not provide board-space interactions.");
        view.CloseRequested += Close;
        view.DevelopmentRequested += HandleDevelopmentRequested;
        view.FinanceRequested += HandleFinanceRequested;
    }

    private void OnEnable()
    {
        interactionSource.PropertyEntered += HandlePropertyEntered;
        interactionSource.PropertyExited += HandlePropertyExited;
        interactionSource.PropertyClicked += HandlePropertyClicked;
        boardSpaceResolver.BoardState.OwnershipChanged += HandleOwnershipChanged;
        boardSpaceResolver.BoardState.Mortgages.Changed += HandleMortgageChanged;
        localGameSession.TurnStarted += HandleTurnStarted;
        turnController.OnPhaseChanged += HandlePhaseChanged;
    }

    private void OnDisable()
    {
        if (interactionSource != null)
        {
            interactionSource.PropertyEntered -= HandlePropertyEntered;
            interactionSource.PropertyExited -= HandlePropertyExited;
            interactionSource.PropertyClicked -= HandlePropertyClicked;
        }
        if (boardSpaceResolver != null)
        {
            boardSpaceResolver.BoardState.OwnershipChanged -= HandleOwnershipChanged;
            boardSpaceResolver.BoardState.Mortgages.Changed -= HandleMortgageChanged;
        }


        if (localGameSession != null)
        {
            localGameSession.TurnStarted -= HandleTurnStarted;
        }

        if (turnController != null)
        {
            turnController.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    private void OnDestroy()
    {
        if (view != null)
        {
            view.CloseRequested -= Close;
            view.DevelopmentRequested -= HandleDevelopmentRequested;
            view.FinanceRequested -= HandleFinanceRequested;
        }
    }

    private void HandlePropertyEntered(PropertyDefinitionSO property)
    {
        if (!isPinned)
        {
            Display(property);
        }
    }

    private void HandlePropertyExited(PropertyDefinitionSO property)
    {
        if (!isPinned && displayedProperty == property)
        {
            displayedProperty = null;
            view.SetVisible(false);
        }
    }

    private void HandlePropertyClicked(PropertyDefinitionSO property)
    {
        isPinned = true;
        Display(property);
    }

    private void HandleOwnershipChanged(PropertyDefinitionSO property, PlayerState owner)
    {
        if (displayedProperty == property)
        {
            Display(property);
        }
    }

    private void Display(PropertyDefinitionSO property)
    {
        displayedProperty = property;
        view.Render(presenter.Present(property));
        RefreshDevelopmentAction();
        view.SetVisible(true);
    }

    private void HandleMortgageChanged(PropertyDefinitionSO property, bool mortgaged)
    {
        if (property == displayedProperty) Display(property);
    }

    private void HandleFinanceRequested()
    {
        if (displayedProperty != null) FinanceRequested?.Invoke(displayedProperty);
    }

    private void Close()
    {
        isPinned = false;
        displayedProperty = null;
        view.SetVisible(false);
    }

    private void HandleDevelopmentRequested()
    {
        if (displayedProperty != null)
        {
            DevelopmentRequested?.Invoke(displayedProperty);
        }
    }

    private void HandleTurnStarted(PlayerState player)
    {
        RefreshDevelopmentAction();
    }

    private void HandlePhaseChanged(TurnPhase phase)
    {
        RefreshDevelopmentAction();
    }

    private void RefreshDevelopmentAction()
    {
        if (view == null || displayedProperty == null)
        {
            return;
        }

        bool isStreet =
            displayedProperty.RentCalculation == RentCalculation.FixedByDevelopment;
        bool isOwnedByCurrentPlayer =
            boardSpaceResolver.BoardState.GetOwner(displayedProperty) == localGameSession.CurrentPlayer &&
            localGameSession.IsLocal(localGameSession.CurrentPlayer);
        bool visible = isStreet && isOwnedByCurrentPlayer;
        bool interactable = visible &&
            turnController.Phase == TurnPhase.WaitingForEndTurn;

        view.SetDevelopmentAction(visible, interactable);
        bool canManage = turnController.Phase == TurnPhase.WaitingForRoll ||
            turnController.Phase == TurnPhase.WaitingForEndTurn;
        view.SetFinanceAction(isOwnedByCurrentPlayer, isOwnedByCurrentPlayer && canManage);
    }
}
