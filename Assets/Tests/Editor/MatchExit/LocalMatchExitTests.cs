using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Monopoly.Tests.MatchSnapshotTestDriver;

namespace Monopoly.Tests
{
    public sealed class LocalMatchExitTests : PlayModeFlowFixture
    {
        private const string SaveMessage = "Save Message";

        [UnityTest]
        public IEnumerator PlayersCanStayOrGoToTheMainMenu()
        {
            yield return Load(2);
            Assert.That(IsAsking, Is.False);

            Press("Exit Match Button");
            Assert.That(IsAsking, Is.True);
            Assert.That(Exit.GetComponentsInChildren<TMP_Text>().Single(label => label.name == SaveMessage).text,
                Is.EqualTo(MatchSaveMessages.Describe(MatchSaveState.NotSaved)));

            Press("Keep Playing Button");
            Assert.That(IsAsking, Is.False);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Gameplay"));

            Press("Exit Match Button");
            Press("Leave For Menu Button");
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != "MainMenu" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
            Assert.That(PlayerSetupDataStore.HasSetup, Is.False);
        }

        [UnityTest]
        public IEnumerator AnOnlineMatchHasItsOwnWayOut()
        {
            var players = new PlayerSetupData(new[]
            {
                new PlayerSetupEntry("Dana", "white"),
                new PlayerSetupEntry("Alex", "cyan")
            });
            MatchLaunchInput.Stage(MatchLaunch.Online(Guid.NewGuid(), players, new RecordingMatchLink { IsHost = true }));
            yield return GameplayFlowScene.Load(2);

            Assert.That(Exit.gameObject.activeSelf, Is.False);
        }

        private static LocalMatchExit Exit => Object.FindAnyObjectByType<LocalMatchExit>(FindObjectsInactive.Include);

        private static bool IsAsking => Exit.GetComponentsInChildren<TMP_Text>().Any(label => label.name == SaveMessage);

        private static void Press(string button) =>
            Exit.GetComponentsInChildren<Button>().Single(candidate => candidate.name == button).onClick.Invoke();
    }
}
