using System;
using System.Globalization;
using UnityEngine;

public sealed class PropertyAuctionController : MonoBehaviour
{
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private LocalGameSession gameSession;
    [SerializeField] private PropertyAuctionView view;
    [Tooltip("Seconds until the result closes by itself in an online match.")]
    [SerializeField, Min(1f)] private float onlineResultSeconds = 4f;

    private readonly PropertyAuctionPresenter presenter = new();
    private IPropertyAuctionView auctionView;
    private IAuctionDecisionView auction;
    private ILocalMatchView match;
    private IGameplayPresentationQueue presentation;
    private IGameCommandBinding binding;
    private IPropertyAuctionReader presented;
    private IPropertyAuctionReader dismissed;
    private Action releaseResult;
    private ResultCountdown resultCountdown;

    private void Awake()
    {
        if (boardSpaceResolver == null || gameSession == null || view == null)
            throw new InvalidOperationException($"{name}'s auction dependencies are incomplete.");

        auction = boardSpaceResolver.AuctionView;
        match = gameSession;
        presentation = boardSpaceResolver.Presentation;
        auction.Changed += QueueBidding;
        auction.Ended += QueueResult;
        resultCountdown = new ResultCountdown(onlineResultSeconds);
        auctionView = view;
        auctionView.SetVisible(false);
    }

    private void OnEnable()
    {
        match.GameEnded += HandleGameEnded;
        auctionView.BidRequested += Bid;
        auctionView.WithdrawRequested += Withdraw;
        auctionView.ContinueRequested += Continue;
        auctionView.BidAmountChanged += Render;

        if (match.IsGameOver) HandleGameEnded(match.Winner);
        else if (presented != null && presented == auction.Current) Show(presented);
    }

    private void OnDisable()
    {
        if (match != null) match.GameEnded -= HandleGameEnded;
        if (auctionView == null) return;

        auctionView.BidRequested -= Bid;
        auctionView.WithdrawRequested -= Withdraw;
        auctionView.ContinueRequested -= Continue;
        auctionView.BidAmountChanged -= Render;
        if (view != null) auctionView.SetVisible(false);
    }

    private void OnDestroy()
    {
        if (auction == null) return;
        auction.Changed -= QueueBidding;
        auction.Ended -= QueueResult;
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

    private void QueueBidding()
    {
        IPropertyAuctionReader current = auction.Current;
        presentation.Show(() =>
        {
            if (current == null || auction.Result != null)
            {
                Close();
                return;
            }

            // The result of an earlier auction must not hold back this one.
            ReleaseResult();
            Show(current);
        });
    }

    private void QueueResult()
    {
        IPropertyAuctionReader current = auction.Current;
        Action release = null;
        bool isShown = false;
        presentation.Show(() =>
        {
            Show(current);
            isShown = true;
            // Older updates that are still waiting must not release a result nobody has seen yet.
            releaseResult = release;
            if (gameSession.IsOnline) resultCountdown.Start(Time.unscaledTime);
        });
        release = presentation.HoldAfterQueuedCues();
        if (isShown) releaseResult = release;
    }

    private void Update()
    {
        if (resultCountdown.HasEnded(Time.unscaledTime)) Continue();
    }

    private void Show(IPropertyAuctionReader current)
    {
        if (current == null || current != auction.Current || current == dismissed || match.IsGameOver) return;

        presented = current;
        IGameCommandBinding nextBinding = auction.BindBidder();
        bool newBidder = binding?.DecisionId != nextBinding?.DecisionId;
        binding = nextBinding;
        if (!isActiveAndEnabled) return;

        if (binding != null && newBidder)
            auctionView.SetBidText(current.MinimumBid.ToString(CultureInfo.InvariantCulture));

        Render();
        auctionView.SetVisible(true);
    }

    private void Render()
    {
        if (presented == null || presented != auction.Current || presented == dismissed || !isActiveAndEnabled)
            return;

        auctionView.Render(presenter.Present(auction.Property, presented, auctionView.BidText, auction.Result, binding != null));
    }

    private void Continue()
    {
        resultCountdown.Stop();
        // The next auction may already be running while an online player still sees the last result.
        if (releaseResult == null || match.IsGameOver) return;
        dismissed = presented;
        binding = null;
        auctionView.SetVisible(false);
        ReleaseResult();
    }

    private void HandleGameEnded(PlayerState winner) => Close();

    private void Close()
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
