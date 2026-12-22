using GameAudio;
using UnityEngine;

// Which sound belongs to what happens in a match. A sound that is left empty is not played.
[CreateAssetMenu(fileName = "Match Sounds", menuName = "Monopoly/Match Sounds")]
public sealed class MatchSoundsSO : ScriptableObject
{
    [Header("Movement")]
    [SerializeField] private SoundEffectSO pawnStep;
    [SerializeField] private SoundEffectSO dieHit;
    [SerializeField] private SoundEffectSO turnStarted;
    [SerializeField] private SoundEffectSO passedGo;

    [Header("Money")]
    [SerializeField] private SoundEffectSO propertyBought;
    [SerializeField] private SoundEffectSO rentPaid;
    [SerializeField] private SoundEffectSO taxPaid;

    [Header("Cards")]
    [SerializeField] private SoundEffectSO cardDrawn;

    [Header("Jail")]
    [SerializeField] private SoundEffectSO sentToJail;
    [SerializeField] private SoundEffectSO leftJail;
    [SerializeField] private SoundEffectSO jailRollFailed;

    [Header("Properties")]
    [SerializeField] private SoundEffectSO buildingBought;
    [SerializeField] private SoundEffectSO buildingSold;
    [SerializeField] private SoundEffectSO propertyMortgaged;
    [SerializeField] private SoundEffectSO mortgageRedeemed;

    [Header("Auctions")]
    [SerializeField] private SoundEffectSO auctionStarted;
    [SerializeField] private SoundEffectSO auctionBid;
    [SerializeField] private SoundEffectSO auctionWon;
    [Tooltip("Nobody bought the property.")]
    [SerializeField] private SoundEffectSO auctionUnsold;

    [Header("Trades")]
    [SerializeField] private SoundEffectSO tradeOffered;
    [SerializeField] private SoundEffectSO tradeAccepted;
    [SerializeField] private SoundEffectSO tradeDeclined;

    [Header("End of the match")]
    [SerializeField] private SoundEffectSO playerBankrupt;
    [SerializeField] private SoundEffectSO matchWon;

    // These two follow the animation, so they have no event of their own.
    public SoundEffectSO PawnStep => pawnStep;
    public SoundEffectSO DieHit => dieHit;

    public SoundEffectSO For(MatchEvent matchEvent) => matchEvent switch
    {
        TurnStartedEvent => turnStarted,
        GoPassedEvent => passedGo,
        PropertyBoughtEvent => propertyBought,
        RentPaidEvent => rentPaid,
        TaxPaidEvent => taxPaid,
        CardDrawnEvent => cardDrawn,
        SentToJailEvent => sentToJail,
        LeftJailEvent => leftJail,
        JailRollFailedEvent => jailRollFailed,
        DevelopmentChangedEvent development => development.Built ? buildingBought : buildingSold,
        MortgageChangedEvent mortgage => mortgage.Mortgaged ? propertyMortgaged : mortgageRedeemed,
        AuctionStartedEvent => auctionStarted,
        AuctionBidEvent => auctionBid,
        AuctionEndedEvent auction => auction.WinnerId == null ? auctionUnsold : auctionWon,
        TradeOfferedEvent => tradeOffered,
        TradeAnsweredEvent trade => trade.Accepted ? tradeAccepted : tradeDeclined,
        PlayerEliminatedEvent => playerBankrupt,
        MatchEndedEvent => matchWon,
        _ => null
    };
}
