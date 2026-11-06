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

    private PropertyDevelopmentService developmentService;
    private PropertyDevelopmentSaleService saleService;
    private PropertyDevelopmentPresenter presenter;
    private PropertyDefinitionSO displayedProperty;

    private void Awake()
    {
        ValidateReferences();

        developmentService = PropertyDevelopmentServiceFactory.Create(
            boardView.Definition,
            boardSpaceResolver.BoardState);
        saleService = PropertyDevelopmentSaleServiceFactory.Create(
            boardView.Definition,
            boardSpaceResolver.BoardState);
        presenter = new PropertyDevelopmentPresenter(
            boardSpaceResolver.BoardState,
            developmentService,
            saleService);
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

        developmentService.TryBuyDevelopment(
            localGameSession.CurrentPlayer,
            displayedProperty);
        Refresh();
    }

    private void SellDevelopment()
    {
        if (displayedProperty == null ||
            turnController.Phase != TurnPhase.WaitingForEndTurn)
        {
            return;
        }

        saleService.TrySellDevelopment(
            localGameSession.CurrentPlayer,
            displayedProperty);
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
