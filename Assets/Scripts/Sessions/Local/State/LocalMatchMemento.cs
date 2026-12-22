using System;

internal sealed class LocalMatchMemento
{
    public LocalMatchMemento(MatchSnapshot snapshot, int[] heldCardCounts, Action<PaymentResult> paymentObserver,
        PropertyAuctionSession auction)
    {
        Snapshot = snapshot;
        HeldCardCounts = heldCardCounts;
        PaymentObserver = paymentObserver;
        Auction = auction;
        RandomState = UnityEngine.Random.state;
    }

    public MatchSnapshot Snapshot { get; }
    public int[] HeldCardCounts { get; }
    public Action<PaymentResult> PaymentObserver { get; }
    public PropertyAuctionSession Auction { get; }
    public UnityEngine.Random.State RandomState { get; }
}
