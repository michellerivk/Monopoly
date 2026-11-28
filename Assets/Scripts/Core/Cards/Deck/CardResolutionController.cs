using System;
using System.Collections.Generic;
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

    private CyclingCardDeck chanceCards;
    private CyclingCardDeck communityChestCards;
    private readonly GetOutOfJailCardStore getOutOfJailCards = new();
    private readonly List<PlayerState> players = new();

    private PawnController activePawn;
    private CardDefinitionSO activeCard;
    private CyclingCardDeck activeDeck;
    private int activeDiceTotal;
    private bool waitingForContinue;
    private bool cardPresented;
    private LocalCommandBinding cardBinding;

    public event Action<CardDefinitionSO> CardPresentationRequested;
    public event Action CardDismissalRequested;
    public void SettleCards(PlayerState debtor, PlayerState creditor) =>
        getOutOfJailCards.SettleCards(debtor, creditor);

    private void Awake()
    {
        ValidateReferences();
        CreateRuntimeDecks();
        CollectPlayers();
    }

    private void OnEnable()
    {
        boardSpaceResolver.PickedUpCard += HandleCardSpace;
        resolutionView.ContinueRequested += HandleContinueRequested;

        CardPresentationRequested += resolutionView.Show;
        CardDismissalRequested += resolutionView.Hide;
        if (waitingForContinue) QueueCardPresentation(activeCard);
    }

    private void OnDisable()
    {
        if (boardSpaceResolver != null)
        {
            boardSpaceResolver.PickedUpCard -= HandleCardSpace;
        }

        if (resolutionView != null)
        {
            resolutionView.ContinueRequested -= HandleContinueRequested;
            CardPresentationRequested -= resolutionView.Show;
            CardDismissalRequested -= resolutionView.Hide;
        }
        cardPresented = false;
    }

    private void HandleCardSpace(PawnController pawn, BoardSpaceType spaceType, int diceTotal)
    {
        if (activeCard != null)
        {
            throw new InvalidOperationException(
                "A card is already waiting to be resolved.");
        }

        activePawn = pawn ?? throw new ArgumentNullException(nameof(pawn));
        activeDiceTotal = diceTotal;
        activeDeck = GetDeck(spaceType);
        activeCard = activeDeck.DrawNext();
        waitingForContinue = true;
        Guid id = boardSpaceResolver.LandingCommands.RegisterCard(pawn.PlayerState, ApplyContinue);
        cardBinding = boardSpaceResolver.CommandInput.Bind(pawn.PlayerState, id);

        QueueCardPresentation(activeCard);
    }

    private void QueueCardPresentation(CardDefinitionSO card) => boardSpaceResolver.Presentation.Show(() =>
    {
        if (!isActiveAndEnabled || boardSpaceResolver.Presentation.IsMatchOver || cardPresented ||
            !waitingForContinue || activeCard != card) return;

        cardPresented = true;
        CardPresentationRequested?.Invoke(card);
    });

    private void HandleContinueRequested()
    {
        if (!waitingForContinue || !cardPresented || activeCard == null || boardSpaceResolver.Presentation.IsMatchOver)
        {
            return;
        }

        cardBinding.Submit(GameCommandKind.AcknowledgeCard);
    }

    private void ApplyContinue()
    {
        waitingForContinue = false;
        boardSpaceResolver.Presentation.Show(() =>
        {
            resolutionView.SetContinueInteractable(false);
            CardDismissalRequested?.Invoke();
        });

        CardEffectSO effect = activeCard.Effect;
        CardDefinitionSO cardBeingResolved = activeCard;
        CyclingCardDeck sourceDeck = activeDeck;

        var context = new CardEffectContext(
            activePawn,
            boardSpaceResolver,
            boardDefinition,
            players,
            activeDiceTotal);

        boardSpaceResolver.Presentation.Run(() => ResolveEffect(context, effect, cardBeingResolved, sourceDeck));
    }

    private void ResolveEffect(CardEffectContext context, CardEffectSO effect, CardDefinitionSO card,
        CyclingCardDeck sourceDeck)
    {
        bool effectCompleted = false;

        try
        {
            effect.Resolve(context, () =>
            {
                if (effectCompleted)
                {
                    return;
                }

                effectCompleted = true;
                FinishCardEffect(
                    context,
                    effect,
                    card,
                    sourceDeck);
            });
        }
        catch
        {
            if (!effectCompleted)
            {
                sourceDeck.ReturnToBottom(card);
                ClearActiveCard();
            }

            throw;
        }
    }

    public bool TryUseGetOutOfJailCard(PlayerState player)
    {
        if (player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        if (!player.IsInJail || player.IsBankrupt)
        {
            return false;
        }

        return getOutOfJailCards.TryUse(player);
    }

    private void FinishCardEffect(
        CardEffectContext context,
        CardEffectSO effect,
        CardDefinitionSO card,
        CyclingCardDeck sourceDeck)
    {
        if (effect.RetainCardAfterResolution)
        {
            getOutOfJailCards.Hold(
                context.Player,
                card,
                sourceDeck);
        }
        else
        {
            sourceDeck.ReturnToBottom(card);
        }

        ClearActiveCard();
        context.CompleteCardResolution(effect);
    }

    private CyclingCardDeck GetDeck(BoardSpaceType spaceType)
    {
        return spaceType switch
        {
            BoardSpaceType.Chance => chanceCards,
            BoardSpaceType.CommunityChest => communityChestCards,
            _ => throw new ArgumentOutOfRangeException(
                nameof(spaceType),
                spaceType,
                "Only Chance and Community Chest spaces draw cards.")
        };
    }

    private void CreateRuntimeDecks()
    {
        var random = useFixedShuffleSeed ? new System.Random(fixedShuffleSeed) : new System.Random();

        chanceCards = new CyclingCardDeck(chanceDeck, CardDeckType.Chance, random);

        communityChestCards = new CyclingCardDeck(communityChestDeck, CardDeckType.CommunityChest, random);
    }

    private void CollectPlayers()
    {
        players.Clear();

        foreach (PawnController pawn in gameSession.PawnControllers)
        {
            if (pawn == null || pawn.PlayerState == null)
            {
                throw new InvalidOperationException(
                    "The local game session contains an uninitialized pawn.");
            }

            players.Add(pawn.PlayerState);
        }
    }

    private void ClearActiveCard()
    {
        activePawn = null;
        activeCard = null;
        activeDeck = null;
        activeDiceTotal = 0;
        waitingForContinue = false;
        cardPresented = false;
        cardBinding = null;
    }

    private void ValidateReferences()
    {
        if (boardSpaceResolver == null || gameSession == null ||
            boardDefinition == null || chanceDeck == null ||
            communityChestDeck == null || resolutionView == null)
        {
            throw new InvalidOperationException(
                $"{name} is missing one or more CardResolutionController references.");
        }
    }
}
