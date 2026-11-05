using System;
using System.Collections.Generic;

public sealed class GetOutOfJailCardStore
{
    private readonly Dictionary<PlayerState, Queue<HeldCard>> cardsByPlayer = new();

    public void Hold(
        PlayerState player,
        CardDefinitionSO card,
        CyclingCardDeck sourceDeck)
    {
        if (player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        if (card == null)
        {
            throw new ArgumentNullException(nameof(card));
        }

        if (sourceDeck == null)
        {
            throw new ArgumentNullException(nameof(sourceDeck));
        }

        if (!card.Effect.RetainCardAfterResolution)
        {
            throw new ArgumentException(
                $"{card.name} is not a retained card.",
                nameof(card));
        }

        if (!cardsByPlayer.TryGetValue(player, out Queue<HeldCard> heldCards))
        {
            heldCards = new Queue<HeldCard>();
            cardsByPlayer.Add(player, heldCards);
        }

        heldCards.Enqueue(new HeldCard(card, sourceDeck));
    }

    public bool TryUse(PlayerState player)
    {
        if (player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        if (!cardsByPlayer.TryGetValue(player, out Queue<HeldCard> heldCards) ||
            heldCards.Count == 0)
        {
            return false;
        }

        if (!player.TryUseGetOutOfJailCard())
        {
            throw new InvalidOperationException(
                $"{player.DisplayName}'s jail-card count does not match the held cards.");
        }

        HeldCard usedCard = heldCards.Dequeue();
        usedCard.SourceDeck.ReturnToBottom(usedCard.Card);

        if (heldCards.Count == 0)
        {
            cardsByPlayer.Remove(player);
        }

        return true;
    }

    private sealed class HeldCard
    {
        public HeldCard(
            CardDefinitionSO card,
            CyclingCardDeck sourceDeck)
        {
            Card = card;
            SourceDeck = sourceDeck;
        }

        public CardDefinitionSO Card { get; }
        public CyclingCardDeck SourceDeck { get; }
    }
}
