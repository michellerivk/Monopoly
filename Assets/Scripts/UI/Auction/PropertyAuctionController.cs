using System;
using System.Globalization;
using UnityEngine;

public sealed class PropertyAuctionController : MonoBehaviour
{
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private LocalGameSession gameSession;
    [SerializeField] private PropertyAuctionView view;

    private readonly PropertyAuctionPresenter presenter = new();
    private IPropertyAuctionView auctionView;
    private LocalAuctionCommandHandler authority;
    private LocalCommandBinding binding;
    private PropertyAuctionSession presented;
    private PropertyAuctionSession dismissed;
    private Action releaseResult;

    private void Awake()
    {
        if (boardSpaceResolver == null || gameSession == null || view == null)
            throw new InvalidOperationException($"{name}'s auction dependencies are incomplete.");

        authority = boardSpaceResolver.AuctionCommands;
        authority.Changed += QueuePresentation;
        auctionView = view;
        auctionView.SetVisible(false);
    }

    private void OnEnable()
    {
        boardSpaceResolver.AuctionRequested += authority.Begin;
        gameSession.GameEnded += HandleGameEnded;
        auctionView.BidRequested += Bid;
        auctionView.WithdrawRequested += Withdraw;
        auctionView.ContinueRequested += Continue;
        auctionView.BidAmountChanged += Render;

        if (gameSession.IsGameOver) HandleGameEnded(gameSession.Winner);
        else if (presented != null && presented == authority.Auction) Show(presented);
    }

    private void OnDisable()
    {
        if (boardSpaceResolver != null && authority != null)
            boardSpaceResolver.AuctionRequested -= authority.Begin;
        if (gameSession != null) gameSession.GameEnded -= HandleGameEnded;
        if (auctionView == null) return;

        auctionView.BidRequested -= Bid;
        auctionView.WithdrawRequested -= Withdraw;
        auctionView.ContinueRequested -= Continue;
        auctionView.BidAmountChanged -= Render;
        if (view != null) auctionView.SetVisible(false);
    }

    private void OnDestroy()
    {
        if (authority != null) authority.Changed -= QueuePresentation;
    }

    private void Bid()
    {
        if (binding == null) return;
        if (AuctionBidParser.TryParse(auctionView.BidText, out int amount))
            binding.Submit(GameCommandKind.PlaceAuctionBid, bid: amount);
        Render();
    }

    private void Withdraw()
    {
        binding?.Submit(GameCommandKind.WithdrawAuction);
        Render();
    }

    private void QueuePresentation()
    {
        PropertyAuctionSession auction = authority.Auction;
        boardSpaceResolver.Presentation.Show(() => Show(auction));
        if (authority.Result != null && releaseResult == null)
            releaseResult = boardSpaceResolver.Presentation.HoldAfterQueuedCues();
    }

    private void Show(PropertyAuctionSession auction)
    {
        if (auction == null || auction != authority.Auction || auction == dismissed || gameSession.IsGameOver) return;

        presented = auction;
        Guid decision = authority.DecisionId;
        bool newBidder = (binding?.DecisionId ?? Guid.Empty) != decision;
        binding = boardSpaceResolver.CommandInput.Bind(auction.CurrentBidder, decision);
        if (!isActiveAndEnabled) return;

        if (binding != null && newBidder)
            auctionView.SetBidText(auction.MinimumBid.ToString(CultureInfo.InvariantCulture));

        Render();
        auctionView.SetVisible(true);
    }

    private void Render()
    {
        if (presented == null || presented != authority.Auction || presented == dismissed || !isActiveAndEnabled)
            return;

        auctionView.Render(presenter.Present(authority.Property, presented, auctionView.BidText, authority.Result));
    }

    private void Continue()
    {
        if (authority.Result == null || presented != authority.Auction || presented == dismissed || gameSession.IsGameOver)
            return;
        dismissed = presented;
        binding = null;
        auctionView.SetVisible(false);
        ReleaseResult();
    }

    private void HandleGameEnded(PlayerState winner)
    {
        binding = null;
        presented = null;
        auctionView.SetVisible(false);
        ReleaseResult();
    }

    private void ReleaseResult()
    {
        Action release = releaseResult;
        releaseResult = null;
        release?.Invoke();
    }
}
