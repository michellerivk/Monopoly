using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    internal static class MatchSnapshotTestDriver
    {
        public static LocalGameSession Game => Object.FindAnyObjectByType<LocalGameSession>();
        public static TurnController Turns => Game.GetComponent<TurnController>();
        public static BoardSpaceResolver Board => Object.FindAnyObjectByType<BoardSpaceResolver>();
        public static PlayerState Player(int seat) => Game.PawnControllers[seat].PlayerState;

        public static IEnumerator Load(int count)
        {
            var entries = new[]
            {
                new PlayerSetupEntry("First", "red"),
                new PlayerSetupEntry("Second", "blue"),
                new PlayerSetupEntry("Third", "green")
            };
            PlayerSetupDataStore.Set(new PlayerSetupData(entries.Take(count)));
            yield return GameplayFlowScene.Load(count);
            GameplayTestPlayers.Arrange(Game);
        }

        public static IEnumerator Restore(MatchSnapshot snapshot, TurnPhase phase)
        {
            using var json = new MemoryStream();
            JsonCheckpointCodec.Write(json, snapshot);
            json.Position = 0;
            CheckpointLoadResult decoded = JsonCheckpointCodec.Read(json);
            Assert.That(decoded.Succeeded, Is.True, decoded.Message);

            LocalGameSession source = Game;
            Assert.That(source.PrepareSnapshotRestore(decoded.Snapshot), Is.Null);
            yield return GameplayFlowScene.ReplaceScene();
            yield return GameplayFlowScene.WaitUntilReady(snapshot.Players.Count, phase);
            Assert.That(Game, Is.Not.SameAs(source));
            Assert.That(Game.MatchId, Is.EqualTo(snapshot.MatchId));
            Assert.That(Game.CaptureSnapshot().Revision, Is.EqualTo(snapshot.Revision));
        }

        public static IEnumerator WaitFor(Func<bool> ready)
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(ready(), Is.True, $"Gameplay did not reach the expected state. Phase is {Turns.Phase}.");
        }

        public static PropertyDefinitionSO PropertyAt(int index) =>
            (PropertyDefinitionSO)Object.FindAnyObjectByType<BoardView>().Definition.GetSpaceAt(index);

        public static void ExpectPurchaseOffer(PlayerState buyer, int index)
        {
            PropertyDefinitionSO property = PropertyAt(index);
            LogAssert.Expect(LogType.Log,
                $"[Property] {buyer.DisplayName} landed on unowned {property.DisplayName} (${property.PurchasePrice}).");
        }

        public static void Buy(PlayerState buyer, int index)
        {
            PropertyDefinitionSO property = PropertyAt(index);
            LogAssert.Expect(LogType.Log,
                $"[Property] {buyer.DisplayName} purchased {property.DisplayName} for ${property.PurchasePrice} and now has {buyer.Money - property.PurchasePrice}.");
            Object.FindAnyObjectByType<PropertyUIController>().Buy();
        }

        // Opens the match of another computer. It shows nothing until the first state arrives.
        public static IEnumerator OpenAsAGuest(MatchSnapshot match, int seat = 0)
        {
            var players = new PlayerSetupData(match.Players.Select(player => new PlayerSetupEntry(player.DisplayName, player.PawnId)));
            MatchLaunchInput.Stage(MatchLaunch.Online(match.MatchId, players, new RecordingMatchLink { LocalSeat = seat }));
            yield return GameplayFlowScene.ReplaceScene();
            yield return null;
        }

        // Shows a state the way it arrives from the host.
        public static void Receive(MatchSnapshot state, MatchUpdate change = null)
        {
            byte[] message = JsonMatchStateCodec.Write(state, change);
            Assert.That(JsonMatchStateCodec.TryRead(message, out MatchSnapshot snapshot, out MatchUpdate update), Is.True);
            Game.ApplySnapshot(snapshot, update);
        }

        // A move of the active player that concerns one property.
        public static void Manage(GameCommandKind kind, int space)
        {
            IGameCommandDispatcher dispatcher = LocalCommandFlowTests.DispatcherFor(Game);
            int seat = Game.ActivePlayerIndex;
            var command = new GameCommand(kind, Guid.NewGuid(), dispatcher.Revision, ViewFor(seat).DecisionId.Value, space);
            Assert.That(dispatcher.Dispatch(new GameCommandActor(seat), command).Status,
                Is.EqualTo(GameCommandStatus.Accepted), kind.ToString());
        }

        public static GameStateView ViewFor(int seat) => Game.StateReader.Read(new GameCommandActor(seat));
    }
}
