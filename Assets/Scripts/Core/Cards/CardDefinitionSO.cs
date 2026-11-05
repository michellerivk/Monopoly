using UnityEngine;

public enum CardDeckType
{
    Chance,
    CommunityChest
}

[CreateAssetMenu(fileName = "Card", menuName = "Cards/Card")]
public sealed class CardDefinitionSO : ScriptableObject
{
    [SerializeField] private string cardTitle;

    [TextArea(2, 5)]
    [SerializeField] private string cardDescription;

    [SerializeField] private CardDeckType deckType;
    [SerializeField] private CardEffectSO effect;

    public string CardTitle => cardTitle;
    public string CardDescription => cardDescription;
    public CardDeckType DeckType => deckType;
    public CardEffectSO Effect => effect;
    public Sprite Icon => effect != null ? effect.Icon : null;
}
