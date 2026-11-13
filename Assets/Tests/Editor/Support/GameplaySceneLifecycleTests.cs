using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Monopoly.Tests
{
    public sealed class GameplaySceneLifecycleTests : PlayModeFlowFixture
    {
        [UnityEngine.TestTools.UnityTest]
        public IEnumerator RepeatedLoadsWaitForRuntimeStartupAndFramesContinueAdvancing()
        {
            foreach (int count in new[] { 2, 3, 2 })
            {
                PlayerSetupEntry[] entries = new PlayerSetupEntry[count];
                string[] ids = { "red", "blue", "green" };
                for (int i = 0; i < count; i++) entries[i] = new PlayerSetupEntry("Player " + i, ids[i]);
                PlayerSetupDataStore.Set(new PlayerSetupData(entries));
                yield return GameplayFlowScene.Load(count);
                LocalGameSession game = Object.FindAnyObjectByType<LocalGameSession>();
                Assert.That(game.CurrentPlayer, Is.Not.Null);
                Assert.That(game.PlayerCount, Is.EqualTo(count));
                int frame = Time.frameCount;
                double deadline = EditorApplication.timeSinceStartup + 5d;
                while (Time.frameCount < frame + 3 && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(Time.frameCount, Is.GreaterThanOrEqualTo(frame + 3));
                Assert.That(Time.timeScale, Is.EqualTo(1f));
            }
        }
    }
}
