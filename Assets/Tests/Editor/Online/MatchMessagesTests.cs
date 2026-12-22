using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class MatchMessagesTests
    {
        private static readonly Guid Match = Guid.NewGuid();

        [Test]
        public void EveryKindOfMoveSurvivesARoundTrip()
        {
            foreach (GameCommandKind kind in Enum.GetValues(typeof(GameCommandKind)))
            {
                var trade = kind == GameCommandKind.ProposeTrade
                    ? new TradeCommandTerms(8, 75, 0, new[] { 3, 39 }, Array.Empty<int>())
                    : null;
                int? property = kind == GameCommandKind.BuyProperty ? 0 : null;
                int? bid = kind == GameCommandKind.PlaceAuctionBid ? 1200 : null;
                var move = new GameCommand(kind, Guid.NewGuid(), 1L << 40, Guid.NewGuid(), property, bid, trade);

                Assert.That(MatchMessages.TryDecode(MatchMessages.Encode(Match, move), out Guid match, out GameCommand read), Is.True);
                Assert.That(match, Is.EqualTo(Match));
                Assert.That(Describe(read), Is.EqualTo(Describe(move)));
            }
        }

        [Test]
        public void StatesAndAnswersArriveWholeOrNotAtAll()
        {
            byte[] content = Enumerable.Range(0, 20000).Select(value => (byte)value).ToArray();
            byte[] state = MatchMessages.Encode(Match, new SharedMatchState(7, content));
            Assert.That(MatchMessages.TryDecode(state, out Guid match, out SharedMatchState read), Is.True);
            Assert.That((match, read.Revision), Is.EqualTo((Match, 7L)));
            Assert.That(read.Content, Is.EqualTo(content));
            foreach (int length in new[] { 0, 2, 17, 18, 26, 29, 5000, state.Length - 1 })
                Assert.That(MatchMessages.TryDecode(state.Take(length).ToArray(), out Guid _, out SharedMatchState _), Is.False, $"{length} bytes");
            Assert.That(MatchMessages.TryDecode(state.Append((byte)1).ToArray(), out Guid _, out SharedMatchState _), Is.False);

            var answer = new MoveAnswer(Guid.NewGuid(), new GameCommandResult(GameCommandStatus.StaleRevision, 9));
            byte[] data = MatchMessages.Encode(answer);
            Assert.That(MatchMessages.TryDecode(data, out MoveAnswer answered), Is.True);
            Assert.That((answered.CommandId, answered.Result.Status, answered.Result.Revision),
                Is.EqualTo((answer.CommandId, GameCommandStatus.StaleRevision, 9L)));
            data[18] = 200;
            Assert.That(MatchMessages.TryDecode(data, out MoveAnswer _), Is.False, "An unknown status is refused.");
        }

        [Test]
        public void LobbyAndMatchMessagesAreNeverMixedUp()
        {
            byte[] move = MatchMessages.Encode(Match, new GameCommand(GameCommandKind.EndTurn, Guid.NewGuid(), 0, Guid.NewGuid()));
            Assert.That(LobbyMessages.ReadType(move), Is.EqualTo(LobbyMessageType.Invalid));
            Assert.That(MatchMessages.TryDecode(LobbyMessages.Encode(LobbyResult.Accepted), out MoveAnswer _), Is.False);
        }

        private static string Describe(GameCommand move) => string.Join("|", move.Kind, move.CommandId, move.ExpectedRevision,
            move.DecisionId, move.PropertyIndex, move.Bid, move.Trade?.TargetSeat, move.Trade?.OfferedCash, move.Trade?.RequestedCash,
            string.Join(",", move.Trade?.OfferedProperties ?? Array.Empty<int>()),
            string.Join(",", move.Trade?.RequestedProperties ?? Array.Empty<int>()));
    }
}
