using System;
using UnityEngine;

public sealed class PropertyDevelopmentUIController : MonoBehaviour
{
    [SerializeField] private BoardView boardView;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private LocalGameSession localGameSession;
    [SerializeField] private TurnController turnController;
    [SerializeField] private PropertyDetailsController propertyDetailsController;
    [SerializeField] private PropertyDevelopmentView view;

    private PropertyDevelopmentPresenter presenter;
    private PropertyDefinitionSO displayedProperty;
    private IGameCommandBinding binding;

    private void Awake()
    {
        ValidateReferences();

        PropertyDevelopmentService developmentService = PropertyDevelopmentServiceFactory.Create(
            boardView.Definition,
            boardSpaceResolver.BoardState);
        PropertyDevelopmentSaleService saleService = PropertyDevelopmentSaleServiceFactory.Create(
            boardView.Definition,
            boardSpaceResolver.BoardState);
        presenter = new PropertyDevelopmentPresenter(
            boardSpaceResolver.BoardState,
            developmentService,
            saleService,
            PropertyRentCalculatorFactory.Create(boardView.Definition, boardSpaceResolver.BoardState));
        view.BuyRequested += BuyDevelopment;
        view.SellRequested += SellDevelopment;
        view.CloseRequested += Close;
    }

    private void OnEnable()
    {
        propertyDetailsController.DevelopmentRequested += Open;
        turnController.OnPhaseChanged += HandlePhaseChanged;
        boardSpaceResolver.BoardState.DevelopmentLevelChanged +=
            HandleDevelopmentLevelChanged;
    }

    private void OnDisable()
    {
        if (propertyDetailsController != null)
        {
            propertyDetailsController.DevelopmentRequested -= Open;
        }

        if (turnController != null)
        {
            turnController.OnPhaseChanged -= HandlePhaseChanged;
        }

        if (boardSpaceResolver != null)
        {
            boardSpaceResolver.BoardState.DevelopmentLevelChanged -=
                HandleDevelopmentLevelChanged;
        }

        Close();
    }

    private void OnDestroy()
    {
        if (view != null)
        {
            view.BuyRequested -= BuyDevelopment;
            view.SellRequested -= SellDevelopment;
            view.CloseRequested -= Close;
        }
    }

    private void Open(PropertyDefinitionSO property)
    {
        if (turnController.Phase != TurnPhase.WaitingForEndTurn)
        {
            return;
        }

        PlayerState currentPlayer = localGameSession.CurrentPlayer;
        if (currentPlayer == null ||
            boardSpaceResolver.BoardState.GetOwner(property) != currentPlayer)
        {
            return;
        }

        displayedProperty = property;
        binding = turnController.DisplayedTurnBinding;
        Refresh();
        view.SetVisible(true);
    }

    private void BuyDevelopment()
    {
        if (displayedProperty == null ||
            turnController.Phase != TurnPhase.WaitingForEndTurn)
        {
            return;
        }

        binding?.Submit(GameCommandKind.BuyDevelopment, boardSpaceResolver.GetPropertyCommandIndex(displayedProperty));
        Refresh();
    }

    private void SellDevelopment()
    {
        if (displayedProperty == null ||
            turnController.Phase != TurnPhase.WaitingForEndTurn)
        {
            return;
        }

        binding?.Submit(GameCommandKind.SellDevelopment, boardSpaceResolver.GetPropertyCommandIndex(displayedProperty));
        Refresh();
    }

    private void HandleDevelopmentLevelChanged(
        PropertyDefinitionSO property,
        int developmentLevel)
    {
        if (displayedProperty == property)
        {
            Refresh();
        }
    }

    private void HandlePhaseChanged(TurnPhase phase)
    {
        if (phase != TurnPhase.WaitingForEndTurn)
        {
            Close();
        }
    }

    private void Refresh()
    {
        if (displayedProperty == null)
        {
            return;
        }

        view.Render(
            presenter.Present(localGameSession.CurrentPlayer, displayedProperty));
    }

    private void Close()
    {
        displayedProperty = null;
        binding = null;
        view?.SetVisible(false);
    }

    private void ValidateReferences()
    {
        if (boardView == null || boardSpaceResolver == null ||
            localGameSession == null || turnController == null ||
            propertyDetailsController == null || view == null)
        {
            throw new InvalidOperationException(
                $"{name}'s property-development UI references are incomplete.");
        }
    }
}
