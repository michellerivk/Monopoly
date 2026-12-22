using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

internal sealed class LocalMatchContentCatalog : IMatchContentCatalog
{
    private readonly Dictionary<string, ScriptableObject> assets = new(StringComparer.Ordinal);
    private readonly Dictionary<ScriptableObject, string> ids = new();
    private readonly HashSet<string> pawns;
    private readonly HashSet<string> holdableCards = new(StringComparer.Ordinal);
    private readonly Dictionary<CardDeckType, IReadOnlyList<string>> decks = new();
    private readonly BoardDefinitionSO board;

    public LocalMatchContentCatalog(BoardDefinitionSO board, CardDeckSO chance, CardDeckSO chest,
        IEnumerable<string> pawnIds)
    {
        this.board = board;
        MatchContentIdsSO authored = board.SnapshotContent;
        if (authored == null || string.IsNullOrWhiteSpace(authored.Version))
            throw new InvalidOperationException("The board requires a versioned match content catalog.");
        Version = authored.Version;
        pawns = new HashSet<string>(pawnIds, StringComparer.OrdinalIgnoreCase);
        foreach (MatchContentIdEntry entry in authored.Entries)
        {
            if (entry == null || entry.Asset == null || !Guid.TryParseExact(entry.Id, "N", out _) ||
                !assets.TryAdd(entry.Id, entry.Asset) || !ids.TryAdd(entry.Asset, entry.Id))
                throw new InvalidOperationException("Duplicate or invalid match content identity.");
        }

        foreach (BoardSpaceSO space in board.Spaces) IdOf(space);
        PropertyIds = Array.AsReadOnly(board.Spaces.OfType<PropertyDefinitionSO>().Select(IdOf).ToArray());
        RegisterDeck(chance, CardDeckType.Chance);
        RegisterDeck(chest, CardDeckType.CommunityChest);
        if (assets.Count != board.SpaceCount + decks.Values.Sum(deck => deck.Count))
            throw new InvalidOperationException("The match content catalog does not match the authored board and decks.");
    }

    public string Version { get; }
    public IReadOnlyList<string> PropertyIds { get; }
    public bool HasPawn(string pawnId) => pawnId != null && pawns.Contains(pawnId);
    public bool HasSpace(string spaceId) => spaceId != null && assets.TryGetValue(spaceId, out ScriptableObject asset)
        && asset is BoardSpaceSO;
    public IReadOnlyList<string> Cards(CardDeckType deck) => decks[deck];
    public bool CanHoldCard(string cardId) => holdableCards.Contains(cardId);
    public string IdOf(ScriptableObject asset) => asset != null && ids.TryGetValue(asset, out string id)
        ? id : throw new InvalidOperationException("An authored match asset is missing its stable ID.");
    public T Find<T>(string id) where T : ScriptableObject => (T)assets[id];
    public int SpaceIndex(string id) => board.FindSpaceIndex(Find<BoardSpaceSO>(id));
    public BoardSpaceSO SpaceAt(int index) => board.GetSpaceAt(index);

    private void RegisterDeck(CardDeckSO deck, CardDeckType kind)
    {
        if (deck == null || deck.DeckType != kind || deck.Cards.Any(card => card == null ||
                card.DeckType != kind || card.Effect == null))
            throw new InvalidOperationException($"Invalid {kind} deck.");
        string[] entries = deck.Cards.Select(IdOf).ToArray();
        if (entries.Distinct().Count() != entries.Length)
            throw new InvalidOperationException($"Duplicate card identity in {kind}.");
        foreach (CardDefinitionSO card in deck.Cards)
            if (card.Effect.RetainCardAfterResolution) holdableCards.Add(IdOf(card));
        decks.Add(kind, Array.AsReadOnly(entries));
    }
}
