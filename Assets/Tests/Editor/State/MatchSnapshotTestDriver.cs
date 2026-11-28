using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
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
            yield return SceneManager.LoadSceneAsync("Gameplay");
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

        public static GameStateView ViewFor(int seat) => Game.StateReader.Read(new GameCommandActor(seat));
    }
}
