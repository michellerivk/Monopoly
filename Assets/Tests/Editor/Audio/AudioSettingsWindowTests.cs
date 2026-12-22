using System.Collections;
using System.Linq;
using GameAudio;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Monopoly.Tests.SerializedFields;

namespace Monopoly.Tests
{
    public sealed class AudioSettingsWindowTests : PlayModeFlowFixture
    {
        private AudioVolumeControl volumes;
        private AudioSettingsWindow window;

        [UnitySetUp]
        public IEnumerator OpenTheWindow()
        {
            TestVolumes.Clear();
            var saved = new AudioPreferences(TestVolumes.Name);
            saved.SetLevel(AudioChannel.Music, 0.25f);
            saved.SetMuted(AudioChannel.Sfx, true);
            volumes = TestVolumes.CreateControl();

            // The prefab is closed, so nothing runs before its reference is set.
            window = Object.Instantiate(AssetDatabase.LoadAssetAtPath<AudioSettingsWindow>("Assets/Prefabs/UI/Settings Window.prefab"));
            Change(window, "volumes", value => value.objectReferenceValue = volumes);
            window.Open();
            yield return null;
        }

        [TearDown]
        public void RemoveEverything()
        {
            Object.DestroyImmediate(window.gameObject);
            Object.DestroyImmediate(volumes.gameObject);
            TestVolumes.ResetMixer();
            TestVolumes.Clear();
        }

        [UnityTest]
        public IEnumerator EachChannelHasOneRowWithItsSavedVolume()
        {
            VolumeRow[] rows = References<VolumeRow>(window, "rows");
            Assert.That(rows.Select(ChannelOf), Is.EquivalentTo(System.Enum.GetValues(typeof(AudioChannel))));

            Assert.That(Level(AudioChannel.Music).value, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(Percent(AudioChannel.Music), Is.EqualTo("25%"));
            Assert.That(IsOn(AudioChannel.Music).isOn, Is.True);
            Assert.That(Percent(AudioChannel.Master), Is.EqualTo("100%"));
            Assert.That(IsOn(AudioChannel.Sfx).isOn, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AChangeWorksAtOnceAndIsStillThereNextTime()
        {
            Level(AudioChannel.Ui).value = 0.1f;
            IsOn(AudioChannel.Music).isOn = false;

            Assert.That(Percent(AudioChannel.Ui), Is.EqualTo("10%"));
            Assert.That(volumes.GetLevel(AudioChannel.Ui), Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(volumes.IsMuted(AudioChannel.Music), Is.True);
            Assert.That(volumes.GetLevel(AudioChannel.Master), Is.EqualTo(1f));
            Assert.That(TestVolumes.Mixer.GetFloat("UiVolume", out float inMixer), Is.True);
            Assert.That(inMixer, Is.EqualTo(-20f).Within(0.01f));

            Reference<Button>(window, "closeButton").onClick.Invoke();
            Assert.That(window.gameObject.activeSelf, Is.False);
            window.Open();
            yield return null;

            Assert.That(Level(AudioChannel.Ui).value, Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(IsOn(AudioChannel.Music).isOn, Is.False);
        }

        private Slider Level(AudioChannel channel) => Reference<Slider>(Row(channel), "level");

        private Toggle IsOn(AudioChannel channel) => Reference<Toggle>(Row(channel), "isOn");

        private string Percent(AudioChannel channel) => Reference<TMP_Text>(Row(channel), "percent").text;

        private VolumeRow Row(AudioChannel channel) =>
            References<VolumeRow>(window, "rows").Single(row => ChannelOf(row) == channel);

        private static AudioChannel ChannelOf(VolumeRow row)
        {
            using var serialized = new SerializedObject(row);
            return (AudioChannel)serialized.FindProperty("channel").intValue;
        }
    }
}
