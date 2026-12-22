using System.Linq;
using GameAudio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using static Monopoly.Tests.SerializedFields;

namespace Monopoly.Tests
{
    public sealed class AudioAssetTests
    {
        private AudioMixer mixer;
        private AudioClip clip;
        private SoundEffectSO sound;
        private MusicTrackSO music;

        [SetUp]
        public void CreateAssets()
        {
            mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/GameAudio/GameAudio.mixer");
            clip = AudioClip.Create("Test", 441, 1, 44100, false);
            sound = ScriptableObject.CreateInstance<SoundEffectSO>();
            music = ScriptableObject.CreateInstance<MusicTrackSO>();
        }

        [TearDown]
        public void DestroyAssets()
        {
            Object.DestroyImmediate(clip);
            Object.DestroyImmediate(sound);
            Object.DestroyImmediate(music);
        }

        [TestCase("Master", 4), TestCase("Master/Music", 1), TestCase("Master/SFX", 1), TestCase("Master/UI", 1)]
        public void TheMixerHasItsGroups(string path, int groups) =>
            Assert.That(mixer.FindMatchingGroups(path), Has.Length.EqualTo(groups));

        [Test]
        public void EveryChannelHasAVolumeInTheMixer([Values] AudioChannel channel) =>
            Assert.That(mixer.GetFloat($"{channel}Volume", out _), Is.True);

        [Test]
        public void TheFolderCanBeCopiedIntoAnotherProject()
        {
            string[] files = AssetDatabase.FindAssets("", new[] { "Assets/GameAudio" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(files, Does.Contain("Assets/GameAudio/Audio.prefab"));
            Assert.That(AssetDatabase.GetDependencies(files, true)
                .Where(path => !path.StartsWith("Assets/GameAudio/") && !path.StartsWith("Packages/")), Is.Empty);
        }

        [Test]
        public void TheAudioPrefabHasItsSources()
        {
            var player = AssetDatabase.LoadAssetAtPath<AudioPlayer>("Assets/GameAudio/Audio.prefab");
            AudioSource[] sources = References<AudioSource>(player, "sources");
            var music = Reference<AudioSource>(player.GetComponentInChildren<MusicPlayer>(true), "source");

            Assert.That(sources, Has.Length.EqualTo(16));
            // Music has a source of its own, so a sound can never replace it.
            Assert.That(player.GetComponentsInChildren<AudioSource>(true), Is.EquivalentTo(sources.Append(music)));
            Assert.That(music.playOnAwake, Is.False);
            Assert.That(sources.Any(source => source.playOnAwake), Is.False);
            // Sources jump to a new place for each sound, which must not bend its pitch.
            Assert.That(sources.Select(source => source.dopplerLevel), Has.All.EqualTo(0f));
            Assert.That(player.GetComponent<AudioVolumeControl>(), Is.Not.Null);
        }

        [Test]
        public void ANewSoundNeedsAClipAndAGroup() => Assert.That(sound.FindProblems().Count(), Is.EqualTo(2));

        [Test]
        public void ACompleteSoundHasNoProblems()
        {
            Complete(sound);

            Assert.That(sound.FindProblems(), Is.Empty);
        }

        [Test]
        public void AnEmptyClipIsAProblem()
        {
            Complete(sound);
            Change(sound, "clips", list => list.arraySize = 2);
            Change(sound, "clips", list => list.GetArrayElementAtIndex(1).objectReferenceValue = null);

            Assert.That(sound.FindProblems().Count(), Is.EqualTo(1));
        }

        [Test]
        public void ReversedDistancesAreAProblem()
        {
            Complete(sound);
            Change(sound, "minimumDistance", distance => distance.floatValue = 60f);

            Assert.That(sound.FindProblems().Count(), Is.EqualTo(1));
        }

        [Test]
        public void ASoundThatIsSometimesSilentIsAProblem()
        {
            Complete(sound);
            Change(sound, "volume", volume => volume.floatValue = 0.2f);
            Change(sound, "volumeVariation", variation => variation.floatValue = 0.5f);

            Assert.That(sound.FindProblems().Count(), Is.EqualTo(1));
        }

        [Test]
        public void MusicNeedsAClipAndAGroup()
        {
            Assert.That(music.FindProblems().Count(), Is.EqualTo(2));

            Change(music, "clip", value => value.objectReferenceValue = clip);
            Change(music, "output", value => value.objectReferenceValue = Group("Music"));

            Assert.That(music.FindProblems(), Is.Empty);
        }

        private void Complete(SoundEffectSO effect)
        {
            Change(effect, "clips", list => list.arraySize = 1);
            Change(effect, "clips", list => list.GetArrayElementAtIndex(0).objectReferenceValue = clip);
            Change(effect, "output", value => value.objectReferenceValue = Group("SFX"));
        }

        private AudioMixerGroup Group(string name) => mixer.FindMatchingGroups(name).Single();
    }
}
