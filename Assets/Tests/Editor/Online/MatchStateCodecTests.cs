using System;
using System.Collections;
using System.Linq;
using System.Text;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class MatchStateCodecTests
    {
        private static readonly MatchEvent[] Samples =
        {
            new TurnPhaseChangedEvent(TurnPhase.WaitingForRoll, 1, Guid.NewGuid()),
            new TurnPhaseChangedEvent(TurnPhase.MovingPawn),
            new LandingResumedEvent(),
            new TurnStartedEvent(2),
            new DiceRolledEvent(1, new DiceRoll(3, 6)),
            new PawnMovedEvent(1, new[] { 38, 39, 0 }),
            new GoPassedEvent(1, 200),
            new SentToJailEvent(3),
            new LeftJailEvent(3, JailExit.Fine, 50),
            new JailRollFailedEvent(3, 2),
            new CardDrawnEvent(1, "card"),
            new CardAcknowledgedEvent(1, "card"),
            new PropertyBoughtEvent(1, "space", 60),
            new RentPaidEvent(1, 2, "space", 25),
            new TaxPaidEvent(1, 200),
            new DevelopmentChangedEvent(1, "space", true),
            new MortgageChangedEvent(1, "space", false),
            new AuctionStartedEvent("space"),
            new AuctionBidEvent(4, 90),
            new AuctionEndedEvent(4, 90),
            new AuctionEndedEvent(null, 0),
            new TradeOfferedEvent(1, 2),
            new TradeAnsweredEvent(1, 2, true),
            new PlayerEliminatedEvent(5),
            new BankruptcySettledEvent(5, null),
            new BankruptcySettledEvent(5, 1),
            new MatchEndedEvent(1),
            new MatchEndedEvent(null)
        };

        [Test]
        public void EveryEventTypeSurvivesARoundTrip()
        {
            Type[] known = typeof(MatchEvent).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(MatchEvent))).ToArray();
            Assert.That(Samples.Select(sample => sample.GetType()).Distinct(), Is.EquivalentTo(known),
                "A new event needs a sample here and support in MatchEventJson.");

            MatchSnapshot snapshot = CheckpointTestSnapshots.Purchase(Guid.NewGuid(), 1);
            byte[] content = JsonMatchStateCodec.Write(snapshot, new MatchUpdate(1, Samples));
            Assert.That(JsonMatchStateCodec.TryRead(content, out MatchSnapshot read, out MatchUpdate update), Is.True);
            Assert.That(update.Revision, Is.EqualTo(1));
            Assert.That(update.Events.Select(Describe), Is.EqualTo(Samples.Select(Describe)));
            Assert.That(RecordedMatch.Encode(read), Is.EqualTo(RecordedMatch.Encode(snapshot)));
        }

        [Test]
        public void AStateWithoutAMoveIsNotMistakenForAMoveWithoutEvents()
        {
            MatchSnapshot snapshot = CheckpointTestSnapshots.Purchase(Guid.NewGuid(), 1);
            Assert.That(JsonMatchStateCodec.TryRead(JsonMatchStateCodec.Write(snapshot), out _, out MatchUpdate none), Is.True);
            Assert.That(none, Is.Null, "It has to be shown at once, because there is nothing to play.");

            var silentMove = new MatchUpdate(1, Array.Empty<MatchEvent>());
            Assert.That(JsonMatchStateCodec.TryRead(JsonMatchStateCodec.Write(snapshot, silentMove), out _, out MatchUpdate move), Is.True);
            Assert.That(move.Events, Is.Empty);
        }

        [Test]
        public void DamagedStatesAreRefused()
        {
            string valid = Encoding.UTF8.GetString(JsonMatchStateCodec.Write(CheckpointTestSnapshots.Purchase(Guid.NewGuid(), 1),
                new MatchUpdate(1, new MatchEvent[] { new TurnStartedEvent(1) })));
            foreach (string damaged in new[]
            {
                string.Empty, "{}", "[]", "not json", valid.Substring(0, valid.Length / 2),
                valid.Replace(nameof(TurnStartedEvent), "UnknownEvent"), valid.Replace("\"events\"", "\"other\"")
            })
                Assert.That(JsonMatchStateCodec.TryRead(Encoding.UTF8.GetBytes(damaged), out _, out _), Is.False, damaged);
        }

        private static string Describe(MatchEvent matchEvent) => matchEvent.GetType().Name + "|" + string.Join("|",
            matchEvent.GetType().GetProperties().OrderBy(property => property.Name)
                .Select(property => $"{property.Name}={Text(property.GetValue(matchEvent))}"));

        private static string Text(object value) => value switch
        {
            string text => text,
            DiceRoll roll => $"{roll.DieA}+{roll.DieB}",
            IEnumerable list => string.Join(",", list.Cast<object>()),
            _ => value?.ToString() ?? "none"
        };
    }
}
