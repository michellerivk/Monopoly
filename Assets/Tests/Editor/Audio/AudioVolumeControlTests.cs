using System.Collections;
using GameAudio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;

namespace Monopoly.Tests
{
    public sealed class AudioVolumeControlTests : PlayModeFlowFixture
    {
        private AudioMixer mixer;
        private AudioVolumeControl control;

        [UnitySetUp]
        public IEnumerator StartWithSavedVolumes()
        {
            TestVolumes.Clear();
            var saved = new AudioPreferences(TestVolumes.Name);
            saved.SetLevel(AudioChannel.Music, 0.5f);
            saved.SetMuted(AudioChannel.Ui, true);

            mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/GameAudio/GameAudio.mixer");
            var owner = new GameObject("Volumes");
            owner.SetActive(false);
            control = owner.AddComponent<AudioVolumeControl>();
            using (var serialized = new SerializedObject(control))
            {
                serialized.FindProperty("mixer").objectReferenceValue = mixer;
                serialized.FindProperty("savedAs").stringValue = TestVolumes.Name;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            owner.SetActive(true);

            int start = Time.frameCount;
            while (Time.frameCount < start + 3) yield return null;
        }

        [TearDown]
        public void ForgetTestVolumes()
        {
            // The mixer keeps its values while Unity stays in Play Mode.
            foreach (AudioChannel channel in System.Enum.GetValues(typeof(AudioChannel)))
                mixer.ClearFloat($"{channel}Volume");
            TestVolumes.Clear();
        }

        [UnityTest]
        public IEnumerator SavedVolumesAreAppliedAndCanBeChanged()
        {
            Assert.That(InMixer(AudioChannel.Master), Is.EqualTo(0f).Within(0.01f));
            Assert.That(InMixer(AudioChannel.Music), Is.EqualTo(-6.02f).Within(0.01f));
            Assert.That(InMixer(AudioChannel.Ui), Is.EqualTo(Decibels.Silence));

            control.SetLevel(AudioChannel.Sfx, 0.1f);
            control.SetMuted(AudioChannel.Ui, false);
            control.SetMuted(AudioChannel.Music, true);
            yield return null;

            Assert.That(InMixer(AudioChannel.Sfx), Is.EqualTo(-20f).Within(0.01f));
            Assert.That(InMixer(AudioChannel.Ui), Is.EqualTo(0f).Within(0.01f));
            Assert.That(InMixer(AudioChannel.Music), Is.EqualTo(Decibels.Silence));
            Assert.That(control.GetLevel(AudioChannel.Music), Is.EqualTo(0.5f).Within(0.0001f));
        }

        private float InMixer(AudioChannel channel)
        {
            Assert.That(mixer.GetFloat($"{channel}Volume", out float volume), Is.True);
            return volume;
        }
    }
}
