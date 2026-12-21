using System;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class LobbyMessagesTests
    {
        private static readonly LobbyState State = new(2, 17, LobbyPhase.Loading, Guid.NewGuid(), new[]
        {
            new LobbySeat("key-1", "Dana", "red", false, true),
            new LobbySeat("key-2", "דנה 🎲", "blue", true, false, StartStep.SceneReady)
        });

        [Test]
        public void StatesSurviveARoundTrip()
        {
            Assert.That(LobbyMessages.TryDecode(LobbyMessages.Encode(State), out LobbyState read), Is.True);
            Assert.That((read.Epoch, read.Revision, read.Phase, read.MatchId),
                Is.EqualTo((2, 17, LobbyPhase.Loading, State.MatchId)));
            Assert.That(read.Seats.Select(Describe), Is.EqualTo(State.Seats.Select(Describe)));
        }

        [Test]
        public void RequestsAndResultsSurviveARoundTrip()
        {
            Assert.That(LobbyMessages.TryDecode(LobbyMessages.Encode(LobbyRequest.ChoosePawn("red")), out LobbyRequest pawn), Is.True);
            Assert.That((pawn.Kind, pawn.Value), Is.EqualTo((LobbyRequestKind.ChoosePawn, "red")));
            Assert.That(LobbyMessages.TryDecode(LobbyMessages.Encode(LobbyRequest.SetReady(true)), out LobbyRequest ready), Is.True);
            Assert.That((ready.Kind, ready.IsReady), Is.EqualTo((LobbyRequestKind.SetReady, true)));
            Assert.That(LobbyMessages.TryDecode(LobbyMessages.Encode(LobbyResult.PawnUnavailable), out LobbyResult result), Is.True);
            Assert.That(result, Is.EqualTo(LobbyResult.PawnUnavailable));

            LobbyRequest confirmation = LobbyRequest.Confirm(State.MatchId, StartStep.MatchShown);
            Assert.That(LobbyMessages.TryDecode(LobbyMessages.Encode(confirmation), out LobbyRequest confirmed), Is.True);
            Assert.That((confirmed.Kind, confirmed.MatchId, confirmed.Step),
                Is.EqualTo((LobbyRequestKind.ConfirmStart, State.MatchId, StartStep.MatchShown)));
        }

        [Test]
        public void MatchStatesArriveWholeOrNotAtAll()
        {
            byte[] state = Enumerable.Range(0, 20000).Select(value => (byte)value).ToArray();
            byte[] data = LobbyMessages.Encode(State.MatchId, state);
            Assert.That(LobbyMessages.TryDecode(data, out Guid matchId, out byte[] read), Is.True);
            Assert.That(matchId, Is.EqualTo(State.MatchId));
            Assert.That(read, Is.EqualTo(state));

            foreach (int length in new[] { 0, 2, 17, 18, 21, 22, 5000, data.Length - 1 })
                Assert.That(LobbyMessages.TryDecode(data.Take(length).ToArray(), out Guid _, out byte[] _), Is.False, $"{length} bytes");
            Assert.That(LobbyMessages.TryDecode(data.Append((byte)1).ToArray(), out Guid _, out byte[] _), Is.False);
        }

        [Test]
        public void EveryTruncatedStateIsRejected()
        {
            byte[] data = LobbyMessages.Encode(State);
            for (int length = 0; length < data.Length; length++)
                Assert.That(LobbyMessages.TryDecode(data.Take(length).ToArray(), out LobbyState _), Is.False, $"{length} bytes");
        }

        [Test]
        public void DamagedMessagesAreRejected()
        {
            byte[] request = LobbyMessages.Encode(LobbyRequest.Rename("Dana"));
            Assert.That(LobbyMessages.TryDecode(request.Append((byte)1).ToArray(), out LobbyRequest _), Is.False);
            Assert.That(LobbyMessages.TryDecode(request, out LobbyState _), Is.False);
            Assert.That(LobbyMessages.ReadType(null), Is.EqualTo(LobbyMessageType.Invalid));
            Assert.That(LobbyMessages.ReadType(new byte[LobbyMessages.MaximumSize + 1]), Is.EqualTo(LobbyMessageType.Invalid));
            Assert.That(LobbyMessages.ReadType(new byte[] { LobbyMessages.ProtocolVersion, 99 }), Is.EqualTo(LobbyMessageType.Invalid));
            Assert.That(LobbyMessages.TryDecode(new byte[] { LobbyMessages.ProtocolVersion, 3, 200 }, out LobbyResult _), Is.False);
            request[2] = 77;
            Assert.That(LobbyMessages.TryDecode(request, out LobbyRequest _), Is.False);
        }

        [Test]
        public void OtherVersionsAreRecognised()
        {
            byte[] data = LobbyMessages.Encode(State);
            data[0]++;
            Assert.That(LobbyMessages.ReadType(data), Is.EqualTo(LobbyMessageType.OtherVersion));
            Assert.That(LobbyMessages.TryDecode(data, out LobbyState _), Is.False);
        }

        [Test]
        public void AFullLobbyFitsTheLimitWithTheLongestNames()
        {
            string name = new('字', PlayerName.MaximumLength);
            var full = new LobbyState(1, 1, LobbyPhase.Open, Guid.Empty, Enumerable.Range(0, 9)
                .Select(index => new LobbySeat(new string('k', 44), name, "yellow", true, index == 0)));
            Assert.That(LobbyMessages.Encode(full).Length, Is.LessThan(4096));
        }

        private static string Describe(LobbySeat seat) =>
            $"{seat.Key}|{seat.Name}|{seat.PawnId}|{seat.IsReady}|{seat.IsHost}|{seat.Step}";
    }
}
