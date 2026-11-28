using System;
using System.Collections.Generic;

public sealed class GetOutOfJailCardStore
{
    private readonly Dictionary<PlayerState, Queue<HeldJailCard>> cardsByPlayer = new();

    internal void ClearForRestore() => cardsByPlayer.Clear();

    internal IEnumerable<HeldCardSnapshot> Capture(IEnumerable<PlayerState> players,
        Func<CardDefinitionSO, string> getId)
    {
        foreach (PlayerState player in players)
        {
            if (!cardsByPlayer.TryGetValue(player, out Queue<HeldJailCard> heldCards)) continue;
            foreach (HeldJailCard held in heldCards)
                yield return new HeldCardSnapshot(player.PlayerId, held.Card.DeckType, getId(held.Card));
        }
    }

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

        if (!cardsByPlayer.TryGetValue(player, out Queue<HeldJailCard> heldCards))
        {
            heldCards = new Queue<HeldJailCard>();
            cardsByPlayer.Add(player, heldCards);
        }

        heldCards.Enqueue(new HeldJailCard(card, sourceDeck));
    }

    public bool TryUse(PlayerState player)
    {
        if (player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        if (!cardsByPlayer.TryGetValue(player, out Queue<HeldJailCard> heldCards) ||
            heldCards.Count == 0)
        {
            return false;
        }

        if (!player.TryUseGetOutOfJailCard())
        {
            throw new InvalidOperationException(
                $"{player.DisplayName}'s jail-card count does not match the held cards.");
        }

        HeldJailCard usedCard = heldCards.Dequeue();
        usedCard.SourceDeck.ReturnToBottom(usedCard.Card);

        if (heldCards.Count == 0)
        {
            cardsByPlayer.Remove(player);
        }

        return true;
    }

    public void SettleCards(PlayerState debtor, PlayerState creditor)
    {
        if (cardsByPlayer.TryGetValue(debtor, out Queue<HeldJailCard> held))
        {
            while (held.Count > 0)
            {
                HeldJailCard card = held.Dequeue();
                debtor.TryUseGetOutOfJailCard();
                if (creditor == null) card.SourceDeck.ReturnToBottom(card.Card);
                else
                {
                    Hold(creditor, card.Card, card.SourceDeck);
                    creditor.ReceiveGetOutOfJailCard();
                }
            }
            cardsByPlayer.Remove(debtor);
        }
        // Also clear any count assigned directly by debug tools.
        while (debtor.TryUseGetOutOfJailCard()) { }
    }
}
