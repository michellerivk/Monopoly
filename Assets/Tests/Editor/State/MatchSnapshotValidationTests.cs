using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    public sealed class MatchSnapshotValidationTests : PlayModeFlowFixture
    {
        [UnityTest]
        public IEnumerator InvalidSnapshotsAreRejectedBeforeChangingTheRunningMatch()
        {
            yield return Load(2);
            MatchSnapshot original = Game.CaptureSnapshot();
            Assert.That(Game.PrepareSnapshotRestore(Copy(original, schema: original.SchemaVersion + 1)),
                Does.Contain("schema"));
            Assert.That(Game.PrepareSnapshotRestore(Copy(original, content: "different-content")),
                Does.Contain("content"));

            DeckSnapshot chance = original.Decks.Single(deck => deck.Deck == CardDeckType.Chance);
            var duplicate = new DeckSnapshot(chance.Deck, chance.Cards.Skip(1).Append(chance.Cards.Last()));
            Assert.That(Game.PrepareSnapshotRestore(Copy(original,
                decks: original.Decks.Select(deck => deck == chance ? duplicate : deck))), Does.Contain("cards"));

            PropertySnapshot property = original.Properties[0];
            var unknownOwner = new PropertySnapshot(property.SpaceId, original.Players.Count, 0, 0, false);
            Assert.That(Game.PrepareSnapshotRestore(Copy(original,
                properties: original.Properties.Skip(1).Append(unknownOwner))), Does.Contain("ownership"));
            Assert.That(Game.PrepareSnapshotRestore(Copy(original, revision: original.Revision + 1)),
                Does.Contain("receipt"));
            LogAssert.Expect(UnityEngine.LogType.Log, "Landed on: Property");
            ExpectPurchaseOffer(Game.CurrentPlayer, 3);
            Turns.RollDice(new DiceRoll(1, 2));
            yield return WaitFor(() => Turns.Phase == TurnPhase.ResolvingSpace);
            MatchSnapshot pending = Game.CaptureSnapshot();
            Assert.That(Game.PrepareSnapshotRestore(Copy(pending, removePurchase: true)), Does.Contain("pending"));

            Assert.That(Game.MatchId, Is.EqualTo(original.MatchId));
            Assert.That(Game.CaptureSnapshot().Purchase.DecisionId, Is.EqualTo(pending.Purchase.DecisionId));
            Assert.That(Game.CaptureSnapshot().Revision, Is.EqualTo(original.Revision + 1));
            Buy(Game.CurrentPlayer, 3);
            yield return GameplayFlowScene.Load(2);
            Assert.That(Game.MatchId, Is.Not.EqualTo(original.MatchId));
        }

        private static MatchSnapshot Copy(MatchSnapshot snapshot, int? schema = null, string content = null,
            IEnumerable<DeckSnapshot> decks = null, IEnumerable<PropertySnapshot> properties = null,
            long? revision = null, bool removePurchase = false) =>
            new(schema ?? snapshot.SchemaVersion, content ?? snapshot.ContentVersion, snapshot.MatchId,
                revision ?? snapshot.Revision, snapshot.ActiveSeatId, snapshot.IsGameOver, snapshot.WinnerId,
                snapshot.BankruptcyPending, snapshot.Players, properties ?? snapshot.Properties, snapshot.Turn,
                decks ?? snapshot.Decks, snapshot.HeldCards, snapshot.Landing, removePurchase ? null : snapshot.Purchase,
                snapshot.Card, snapshot.Auction, snapshot.Trade, snapshot.Debt, snapshot.Receipts);
    }
}
