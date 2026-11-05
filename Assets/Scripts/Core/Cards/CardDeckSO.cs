using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Card Deck", menuName = "Cards/Deck")]
public sealed class CardDeckSO : ScriptableObject
{
    [SerializeField] private CardDeckType deckType;
    [SerializeField] private List<CardDefinitionSO> cards = new();

    public CardDeckType DeckType => deckType;
    public IReadOnlyList<CardDefinitionSO> Cards => cards;

    private void OnValidate()
    {
        foreach (CardDefinitionSO card in cards)
        {
            if (card != null && card.DeckType != deckType)
            {
                Debug.LogError(
                    $"{name} contains {card.name}, which belongs to {card.DeckType}.",
                    this);
            }
        }
    }
}
