using System;
using System.Globalization;
using System.Linq;
using UnityEngine;

public sealed class PropertyAuctionController : MonoBehaviour
{
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private LocalGameSession gameSession;
    [SerializeField] private PropertyAuctionView view;

    private readonly PropertyAuctionPresenter presenter = new();
    private IPropertyAuctionView auctionView;
    private IPropertyAuctionSettlement settlement;
    private PropertyAuctionSession auction;
    private PropertyDefinitionSO property;
    private PropertyAuctionResult result;
    private Action completed;
    private bool isSettling;

    private void Awake()
    {
        if (boardSpaceResolver == null || gameSession == null || view == null)
        {
            throw new InvalidOperationException($"{name}'s auction dependencies are incomplete.");
        }

        settlement = new PropertyAuctionSettlement(boardSpaceResolver.BoardState);
        auctionView = view;
        auctionView.SetVisible(false);
    }

    private void OnEnable()
    {
        boardSpaceResolver.AuctionRequested += BeginAuction;
        gameSession.GameEnded += HandleGameEnded;
        auctionView.BidRequested += Bid;
        auctionView.WithdrawRequested += Withdraw;
        auctionView.ContinueRequested += Continue;
        auctionView.BidAmountChanged += Render;
        SubscribeToMoney();
        if (gameSession.IsGameOver) ClearAuction();
        else Refresh(false);
    }

    private void OnDisable()
    {
        if (boardSpaceResolver != null) boardSpaceResolver.AuctionRequested -= BeginAuction;
        if (gameSession != null) gameSession.GameEnded -= HandleGameEnded;
        if (auctionView != null)
        {
            auctionView.BidRequested -= Bid;
            auctionView.WithdrawRequested -= Withdraw;
            auctionView.ContinueRequested -= Continue;
            auctionView.BidAmountChanged -= Render;
            if (view != null) auctionView.SetVisible(false);
        }

        UnsubscribeFromMoney();
    }

    private void BeginAuction(PlayerState firstBidder, PropertyDefinitionSO auctionProperty, Action onCompleted)
    {
        if (gameSession.IsGameOver) return;
        if (auction != null) throw new InvalidOperationException("Another property auction is already active.");
        if (onCompleted == null) throw new ArgumentNullException(nameof(onCompleted));
        if (boardSpaceResolver.BoardState.GetOwner(auctionProperty) != null)
        {
            onCompleted();
            return;
        }

        property = auctionProperty;
        completed = onCompleted;
        result = null;
        auction = new PropertyAuctionSession(gameSession.PawnControllers.Select(pawn => pawn.PlayerState), firstBidder);
        SubscribeToMoney();
        Refresh(true);
    }

    private void Bid()
    {
        if (auction == null || result != null || gameSession.IsGameOver) return;
        if (AuctionBidParser.TryParse(auctionView.BidText, out int amount) &&
            auction.TryBid(auction.CurrentBidder, amount)) Refresh(true);
        else Refresh(false);
    }

    private void Withdraw()
    {
        if (auction == null || result != null || gameSession.IsGameOver) return;
        if (auction.TryWithdraw(auction.CurrentBidder)) Refresh(true);
        else Refresh(false);
    }

    private void Refresh(bool resetBid)
    {
        if (auction == null)
        {
            auctionView.SetVisible(false);
            return;
        }

        if (isSettling) return;
        PlayerState previousBidder = auction.CurrentBidder;
        auction.RefreshEligibility();
        if (auction.IsComplete && result == null)
        {
            isSettling = true;
            try
            {
                PlayerState winner = auction.HighestBidder;
                bool awarded = winner != null && settlement.TryAward(property, winner, auction.HighestBid);
                result = new PropertyAuctionResult(winner, auction.HighestBid, awarded);
            }
            finally
            {
                isSettling = false;
            }
        }

        if (!auction.IsComplete && (resetBid || previousBidder != auction.CurrentBidder))
        {
            auctionView.SetBidText(auction.MinimumBid.ToString(CultureInfo.InvariantCulture));
        }

        Render();
        auctionView.SetVisible(true);
    }

    private void Render()
    {
        if (auction != null && !isSettling)
        {
            auctionView.Render(presenter.Present(property, auction, auctionView.BidText, result));
        }
    }

    private void Continue()
    {
        if (auction == null || result == null || gameSession.IsGameOver) return;
        Action callback = completed;
        ClearAuction();
        callback?.Invoke();
    }

    private void HandleGameEnded(PlayerState winner) => ClearAuction();

    private void HandleMoneyChanged() => Refresh(false);

    private void SubscribeToMoney()
    {
        if (auction == null) return;
        foreach (PlayerState player in auction.Participants) player.OnMoneyChanged += HandleMoneyChanged;
    }

    private void UnsubscribeFromMoney()
    {
        if (auction == null) return;
        foreach (PlayerState player in auction.Participants) player.OnMoneyChanged -= HandleMoneyChanged;
    }

    private void ClearAuction()
    {
        UnsubscribeFromMoney();
        auction = null;
        property = null;
        result = null;
        completed = null;
        if (view != null) auctionView.SetVisible(false);
    }
}
