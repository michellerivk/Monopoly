using System;
using UnityEngine;

public sealed class CardResolutionController : MonoBehaviour, IJailCardUser, IBankruptcyCardSettlement
{
    [Header("Game")]
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private LocalGameSession gameSession;
    [SerializeField] private BoardDefinitionSO boardDefinition;

    [Header("Decks")]
    [SerializeField] private CardDeckSO chanceDeck;
    [SerializeField] private CardDeckSO communityChestDeck;

    [Header("Presentation")]
    [SerializeField] private CardResolutionView resolutionView;

    [Header("Shuffle")]
    [SerializeField] private bool useFixedShuffleSeed;
    [SerializeField] private int fixedShuffleSeed = 12345;

    private IGameCommandBinding cardBinding;
    internal LocalCardResolution Authority { get; private set; }
    internal CardDeckSO ChanceDeck => chanceDeck;
    internal CardDeckSO CommunityChestDeck => communityChestDeck;

    public event Action<CardDefinitionSO> CardPresentationRequested;
    public event Action CardDismissalRequested;

    internal void Initialize(LocalCommandCatalog catalog, LocalMatchContentCatalog content,
        MatchProgress progress, MatchSnapshot restore)
    {
        if (boardSpaceResolver == null || gameSession == null || boardDefinition == null ||
            chanceDeck == null || communityChestDeck == null || resolutionView == null)
            throw new InvalidOperationException($"{name} is missing card resolution references.");

        var random = useFixedShuffleSeed ? new System.Random(fixedShuffleSeed) : new System.Random();
        Authority = new LocalCardResolution(gameSession, boardSpaceResolver, boardDefinition, catalog, content,
            progress, chanceDeck, communityChestDeck, random, restore);
    }

    private void OnEnable()
    {
        Authority.Changed += QueueProjection;
        boardSpaceResolver.Presentation.Notifications.EventPublished += HandleEvent;
        resolutionView.ContinueRequested += HandleContinueRequested;
        CardPresentationRequested += resolutionView.Show;
        CardDismissalRequested += resolutionView.Hide;
        if (Authority.Pending != null) QueueProjection();
    }

    private void OnDisable()
    {
        if (Authority != null) Authority.Changed -= QueueProjection;
        if (boardSpaceResolver != null) boardSpaceResolver.Presentation.Notifications.EventPublished -= HandleEvent;
        if (resolutionView != null)
        {
            resolutionView.ContinueRequested -= HandleContinueRequested;
            CardPresentationRequested -= resolutionView.Show;
            CardDismissalRequested -= resolutionView.Hide;
        }
        cardBinding = null;
    }

    public void SettleCards(PlayerState debtor, PlayerState creditor) => Authority.SettleCards(debtor, creditor);
    public bool TryUseGetOutOfJailCard(PlayerState player) => Authority.TryUseGetOutOfJailCard(player);

    private void QueueProjection()
    {
        CardProgress pending = Authority.Pending;
        boardSpaceResolver.Presentation.Show(() => Project(pending));
    }

    private void HandleEvent(MatchEvent matchEvent)
    {
        if (matchEvent is CardAcknowledgedEvent) boardSpaceResolver.Presentation.Show(() => Project(null));
    }

    private void Project(CardProgress pending)
    {
        if (!isActiveAndEnabled || boardSpaceResolver.Presentation.IsMatchOver) return;
        if (pending?.Stage != CardProgressStage.AwaitingAcknowledgement)
        {
            cardBinding = null;
            CardDismissalRequested?.Invoke();
            return;
        }

        if (Authority.Pending != pending || cardBinding?.DecisionId == pending.Id) return;
        cardBinding = boardSpaceResolver.BindCardAcknowledgement(Authority.ResolvePlayer(pending.PlayerId), pending.Id);
        CardPresentationRequested?.Invoke(Authority.ResolveCard(pending.CardId));
        resolutionView.SetContinueInteractable(cardBinding != null);
    }

    private void HandleContinueRequested() => cardBinding?.Submit(GameCommandKind.AcknowledgeCard);
}
