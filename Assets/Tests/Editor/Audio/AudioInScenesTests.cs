using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameAudio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Monopoly.Tests.SerializedFields;

namespace Monopoly.Tests
{
    public sealed class AudioInScenesTests : PlayModeFlowFixture
    {
        [UnityTest]
        public IEnumerator TheMainMenuHasItsSoundsAndSettings()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            CheckTheOpenScene();

            AudioSettingsWindow window = Object.FindObjectsByType<AudioSettingsWindow>(FindObjectsInactive.Include).Single();
            Assert.That(window.gameObject.activeInHierarchy, Is.False);
            Buttons().Single(button => button.name == "Settings Button").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(window.gameObject.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator TheMatchHasItsSounds()
        {
            yield return SceneManager.LoadSceneAsync("Gameplay");
            yield return null;
            CheckTheOpenScene();
        }

        private static void CheckTheOpenScene()
        {
            AudioPlayer player = Object.FindObjectsByType<AudioPlayer>(FindObjectsInactive.Include).Single();
            MusicPlayer music = Object.FindObjectsByType<MusicPlayer>(FindObjectsInactive.Include).Single();
            SceneMusic scene = Object.FindObjectsByType<SceneMusic>(FindObjectsInactive.Include).Single();
            Assert.That(Reference<MusicPlayer>(scene, "player"), Is.SameAs(music));
            Assert.That(Reference<MusicTrackSO>(scene, "track"), Is.Not.Null);

            Assert.That(SilentButtons(Buttons()), Is.Empty);
            UiSounds[] sounds = Buttons().Select(button => button.GetComponentInParent<UiSounds>(true)).Distinct().ToArray();
            Assert.That(sounds, Has.None.Null, "A button has no UiSounds above it.");
            foreach (UiSounds each in sounds)
            {
                Assert.That(Reference<AudioPlayer>(each, "player"), Is.SameAs(player), each.name);
                foreach (string sound in new[] { "hover", "click", "disabled" })
                    Assert.That(Reference<SoundEffectSO>(each, sound), Is.Not.Null, $"{each.name}: {sound}");
            }
        }

        private static Selectable[] Buttons() => Object.FindObjectsByType<Selectable>(FindObjectsInactive.Include)
            .Where(control => control is Button or Toggle).ToArray();

        internal static IEnumerable<string> SilentButtons(IEnumerable<Selectable> controls) => controls
            .Where(control => !control.TryGetComponent(out UiSoundTrigger _)).Select(control => control.name);
    }
}
