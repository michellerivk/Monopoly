using System;
using UnityEngine;

public sealed class CardResolutionView : MonoBehaviour
{
    [SerializeField] private GameObject canvas;
    [SerializeField] private CardPopupView chanceCard;
    [SerializeField] private CardPopupView communityChestCard;

    public event Action ContinueRequested;

    private void Awake()
    {
        ValidateReferences();
        Hide();
    }

    private void OnEnable()
    {
        chanceCard.ContinueRequested += HandleContinueRequested;
        communityChestCard.ContinueRequested += HandleContinueRequested;
    }

    private void OnDisable()
    {
        if (chanceCard != null)
        {
            chanceCard.ContinueRequested -= HandleContinueRequested;
        }

        if (communityChestCard != null)
        {
            communityChestCard.ContinueRequested -= HandleContinueRequested;
        }
    }

    public void Show(CardDefinitionSO card)
    {
        if (card == null)
        {
            throw new ArgumentNullException(nameof(card));
        }

        CardPopupView selectedCard = GetCardView(card.DeckType);
        CardPopupView hiddenCard = selectedCard == chanceCard
            ? communityChestCard
            : chanceCard;

        hiddenCard.gameObject.SetActive(false);
        canvas.SetActive(true);
        selectedCard.gameObject.SetActive(true);
        selectedCard.Render(card);
    }

    public void Hide()
    {
        chanceCard.gameObject.SetActive(false);
        communityChestCard.gameObject.SetActive(false);
        canvas.SetActive(false);
    }

    public void SetContinueInteractable(bool isInteractable)
    {
        chanceCard.SetContinueInteractable(isInteractable);
        communityChestCard.SetContinueInteractable(isInteractable);
    }

    private CardPopupView GetCardView(CardDeckType deckType)
    {
        return deckType switch
        {
            CardDeckType.Chance => chanceCard,
            CardDeckType.CommunityChest => communityChestCard,
            _ => throw new ArgumentOutOfRangeException(nameof(deckType), deckType, null)
        };
    }

    private void HandleContinueRequested()
    {
        ContinueRequested?.Invoke();
    }

    private void ValidateReferences()
    {
        if (canvas == null || chanceCard == null || communityChestCard == null)
        {
            throw new InvalidOperationException(
                $"{name} is missing one or more CardResolutionView references.");
        }
    }
}
