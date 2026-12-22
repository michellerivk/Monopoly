using System.Collections.Generic;
using System.Linq;
using GameAudio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Monopoly.Tests
{
    public sealed class AudioInPrefabsTests
    {
        [Test]
        public void EveryButtonAndToggleInAPrefabHasSounds()
        {
            Selectable[] controls = Load<GameObject>("t:Prefab", "Assets/Prefabs")
                .SelectMany(prefab => prefab.GetComponentsInChildren<Selectable>(true))
                .Where(control => control is Button or Toggle).ToArray();

            Assert.That(controls, Is.Not.Empty);
            Assert.That(controls.Where(control => !HearsItsClickFirst(control)).Select(PathOf), Is.Empty);
        }

        [Test]
        public void EverySoundOfTheGameUsesTheRightVolume()
        {
            SoundEffectSO[] buttons = Load<SoundEffectSO>("t:SoundEffectSO Button", "Assets/Data/Audio").ToArray();
            MusicTrackSO[] music = Load<MusicTrackSO>("t:MusicTrackSO", "Assets/Data/Audio").ToArray();

            Assert.That(buttons, Has.Length.EqualTo(3));
            Assert.That(buttons.Select(sound => sound.Output.name), Has.All.EqualTo("UI"));
            Assert.That(music, Has.Length.EqualTo(2));
            Assert.That(music.Select(track => track.Output.name), Has.All.EqualTo("Music"));
        }

        // The click can close the window, so the sound has to come before the button in the list of components.
        private static bool HearsItsClickFirst(Selectable control) =>
            control.GetComponents<MonoBehaviour>().TakeWhile(component => component != control).Any(component => component is UiSoundTrigger);

        private static string PathOf(Selectable control) => $"{control.transform.root.name}: {control.name}";

        private static IEnumerable<T> Load<T>(string filter, string folder) where T : Object => AssetDatabase
            .FindAssets(filter, new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct().Select(AssetDatabase.LoadAssetAtPath<T>);
    }
}
