using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameAudio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using static Monopoly.Tests.SerializedFields;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    public sealed class MusicPlayerTests : PlayModeFlowFixture
    {
        private const float FullVolume = 0.5f;

        private readonly List<Object> created = new();
        private MusicPlayer player;
        private AudioSource source;

        [UnitySetUp]
        public IEnumerator OpenThePrefab()
        {
            GameObject audio = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameAudio/Audio.prefab"));
            created.Add(audio);
            player = audio.GetComponentInChildren<MusicPlayer>();
            source = Reference<AudioSource>(player, "source");
            yield return null;
        }

        [TearDown]
        public void RemoveEverything()
        {
            foreach (Object item in created.Where(item => item != null)) Object.DestroyImmediate(item);
            created.Clear();
        }

        [UnityTest]
        public IEnumerator MusicFadesInAndOut()
        {
            MusicTrackSO track = Track("Menu");
            player.Play(track);
            yield return Until(() => source.isPlaying);
            Assert.That(source.volume, Is.LessThan(FullVolume));
            Assert.That(source.clip, Is.SameAs(track.Clip));

            yield return Until(IsAtFullVolume);

            player.Stop();
            yield return null;
            Assert.That(source.isPlaying, Is.True, "The music was cut off.");
            yield return Until(() => !source.isPlaying);
            Assert.That(source.clip, Is.Null);
        }

        [UnityTest]
        public IEnumerator ANewTrackWaitsUntilTheOldOneHasFadedOut()
        {
            MusicTrackSO first = Track("Menu");
            MusicTrackSO second = Track("Match");
            player.Play(first);
            yield return Until(IsAtFullVolume);

            player.Play(second);
            yield return null;
            Assert.That(source.clip, Is.SameAs(first.Clip));

            yield return Until(() => source.clip == second.Clip && IsAtFullVolume());
            Assert.That(source.isPlaying, Is.True);
        }

        [UnityTest]
        public IEnumerator TheSameTrackKeepsPlaying()
        {
            MusicTrackSO track = Track("Menu");
            player.Play(track);
            yield return Until(() => IsAtFullVolume() && source.timeSamples > 0);

            int position = source.timeSamples;
            player.Play(track);
            yield return null;
            yield return null;

            Assert.That(IsAtFullVolume(), Is.True);
            Assert.That(source.timeSamples, Is.GreaterThanOrEqualTo(position));
        }

        [UnityTest]
        public IEnumerator ATrackWithoutAClipIsSilence()
        {
            player.Play(Track("Menu"));
            yield return Until(() => source.isPlaying);

            var empty = ScriptableObject.CreateInstance<MusicTrackSO>();
            empty.name = "Empty";
            created.Add(empty);
            LogAssert.Expect(LogType.Warning, new Regex("Empty has no clip"));
            player.Play(empty);
            yield return Until(() => !source.isPlaying);

            Assert.DoesNotThrow(() => player.Play(null));
            yield return null;
            Assert.That(source.isPlaying, Is.False);
        }

        private bool IsAtFullVolume() => Mathf.Abs(source.volume - FullVolume) < 0.001f;

        private MusicTrackSO Track(string name)
        {
            AudioClip clip = AudioClip.Create(name, 20 * 44100, 1, 44100, false);
            var track = ScriptableObject.CreateInstance<MusicTrackSO>();
            created.Add(clip);
            created.Add(track);
            Change(track, "clip", value => value.objectReferenceValue = clip);
            Change(track, "volume", value => value.floatValue = FullVolume);
            Change(track, "fadeIn", value => value.floatValue = 0.3f);
            Change(track, "fadeOut", value => value.floatValue = 0.3f);
            return track;
        }

        private static IEnumerator Until(Func<bool> isDone)
        {
            float end = Time.realtimeSinceStartup + 5f;
            while (!isDone() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(isDone(), Is.True, "This took longer than 5 seconds.");
        }
    }
}
