using System.Linq;
using NUnit.Framework;

namespace Monopoly.Tests
{
    public sealed class LobbyMessagesTests
    {
        private static readonly LobbyState State = new(2, 17, true, new[]
        {
            new LobbySeat("key-1", "Dana", "red", false, true),
            new LobbySeat("key-2", "דנה 🎲", "blue", true, false)
        });

        [Test]
        public void StatesSurviveARoundTrip()
        {
            Assert.That(LobbyMessages.TryDecode(LobbyMessages.Encode(State), out LobbyState read), Is.True);
            Assert.That((read.Epoch, read.Revision, read.IsStarting), Is.EqualTo((2, 17, true)));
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
            Assert.That(LobbyMessages.TryDecode(new byte[] { 1, 3, 200 }, out LobbyResult _), Is.False);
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
            var full = new LobbyState(1, 1, false, Enumerable.Range(0, 9)
                .Select(index => new LobbySeat(new string('k', 44), name, "yellow", true, index == 0)));
            Assert.That(LobbyMessages.Encode(full).Length, Is.LessThan(LobbyMessages.MaximumSize / 2));
        }

        private static string Describe(LobbySeat seat) =>
            $"{seat.Key}|{seat.Name}|{seat.PawnId}|{seat.IsReady}|{seat.IsHost}";
    }
}
