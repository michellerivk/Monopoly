using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GameAudio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Monopoly.Tests.SerializedFields;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    public sealed class AudioPlayerTests : PlayModeFlowFixture
    {
        private readonly List<Object> created = new();
        private AudioPlayer player;
        private AudioSource[] sources;

        [UnitySetUp]
        public IEnumerator OpenThePrefab()
        {
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<AudioPlayer>("Assets/GameAudio/Audio.prefab"));
            created.Add(player.gameObject);
            sources = References<AudioSource>(player, "sources");
            yield return null;
        }

        [TearDown]
        public void RemoveEverything()
        {
            AudioListener.pause = false;
            foreach (Object item in created.Where(item => item != null)) Object.DestroyImmediate(item);
            created.Clear();
        }

        [UnityTest]
        public IEnumerator AShortSoundEndsAndALoopPlaysUntilItIsStopped()
        {
            SoundHandle once = player.Play(Sound(0.1f));
            SoundHandle loop = player.Play(Sound(0.1f, isLoop: true));
            Assert.That(once.IsPlaying && loop.IsPlaying, Is.True);

            yield return Until(() => !once.IsPlaying);
            yield return Wait(0.4f);

            Assert.That(once.IsPlaying, Is.False);
            Assert.That(loop.IsPlaying, Is.True);
            Assert.That(sources.Count(source => source.clip != null), Is.EqualTo(1));

            loop.Stop();
            Assert.That(loop.IsPlaying, Is.False);
            Assert.That(sources.Any(source => source.isPlaying || source.clip != null), Is.False);
        }

        [UnityTest]
        public IEnumerator AnOldHandleLeavesTheNextSoundAlone()
        {
            SoundEffectSO sound = Sound(5f);
            SoundHandle old = player.Play(sound);
            old.Stop();
            SoundHandle next = player.Play(sound);

            old.Stop();
            yield return null;

            Assert.That(old.IsPlaying, Is.False);
            Assert.That(next.IsPlaying, Is.True);
            Assert.That(default(SoundHandle).IsPlaying, Is.False);
            Assert.DoesNotThrow(() => default(SoundHandle).Stop());
        }

        [UnityTest]
        public IEnumerator AFullPlayerKeepsWhatMattersAndCreatesNothing()
        {
            int before = player.GetComponentsInChildren<Component>(true).Length;
            SoundEffectSO normal = Sound(5f);
            SoundHandle[] playing = sources.Select(_ => player.Play(normal)).ToArray();
            Assert.That(playing.All(handle => handle.IsPlaying), Is.True);

            Assert.That(player.Play(normal).IsPlaying, Is.False);
            SoundHandle important = player.Play(Sound(5f, SoundPriority.High));
            yield return null;

            Assert.That(important.IsPlaying, Is.True);
            Assert.That(playing[0].IsPlaying, Is.False);
            Assert.That(playing.Skip(1).All(handle => handle.IsPlaying), Is.True);
            Assert.That(player.GetComponentsInChildren<Component>(true), Has.Length.EqualTo(before));
        }

        [UnityTest]
        public IEnumerator OnlyAPlacedSoundHasAPosition()
        {
            SoundEffectSO sound = Sound(5f);
            Change(sound, "spatialBlend", blend => blend.floatValue = 0.7f);
            Vector3 place = new(3f, 1f, -2f);

            player.PlayAt(sound, place);
            AudioSource placed = sources.Single(source => source.isPlaying);
            Assert.That(placed.spatialBlend, Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(Vector3.Distance(placed.transform.position, place), Is.LessThan(0.001f));

            player.Play(sound);
            yield return null;
            Assert.That(sources.Single(source => source.isPlaying && source != placed).spatialBlend, Is.EqualTo(0f));
        }

        [UnityTest]
        public IEnumerator PausingTheGameDoesNotEndASound()
        {
            SoundHandle sound = player.Play(Sound(5f));
            yield return Wait(0.2f);

            AudioListener.pause = true;
            yield return Wait(0.3f);
            Assert.That(sound.IsPlaying, Is.True);

            AudioListener.pause = false;
            yield return Wait(0.3f);
            Assert.That(sound.IsPlaying, Is.True);
            Assert.That(sources.Count(source => source.isPlaying), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ASoundWithoutAClipIsSkippedWithAWarning()
        {
            var empty = ScriptableObject.CreateInstance<SoundEffectSO>();
            empty.name = "Empty";
            created.Add(empty);

            LogAssert.Expect(LogType.Warning, new Regex("Empty has no clip"));
            Assert.That(player.Play(empty).IsPlaying, Is.False);
            LogAssert.Expect(LogType.Warning, new Regex("missing sound"));
            Assert.That(player.Play(null).IsPlaying, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SoundsNeverChangeWhatTheGameRolls()
        {
            SoundEffectSO sound = Sound(5f);
            Change(sound, "clips", list => list.arraySize = 3);
            Change(sound, "volumeVariation", value => value.floatValue = 0.2f);
            Change(sound, "pitchVariation", value => value.floatValue = 0.1f);
            UnityEngine.Random.State dice = UnityEngine.Random.state;

            for (int time = 0; time < 5; time++) Assert.That(player.Play(sound).IsPlaying, Is.True);

            Assert.That(UnityEngine.Random.state, Is.EqualTo(dice));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClosingTheSceneEndsEverySound()
        {
            Scene scene = SceneManager.CreateScene("Audio test");
            SceneManager.MoveGameObjectToScene(player.gameObject, scene);
            SoundHandle loop = player.Play(Sound(5f, isLoop: true));
            Assert.That(loop.IsPlaying, Is.True);

            AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
            yield return Until(() => unload.isDone);

            Assert.That(player == null, Is.True);
            Assert.That(loop.IsPlaying, Is.False);
            Assert.DoesNotThrow(() => loop.Stop());
        }

        private SoundEffectSO Sound(float seconds, SoundPriority priority = SoundPriority.Normal, bool isLoop = false)
        {
            AudioClip clip = AudioClip.Create("Silence", (int)(seconds * 44100), 1, 44100, false);
            var sound = ScriptableObject.CreateInstance<SoundEffectSO>();
            created.Add(clip);
            created.Add(sound);
            Change(sound, "clips", list => list.arraySize = 1);
            Change(sound, "clips", list => list.GetArrayElementAtIndex(0).objectReferenceValue = clip);
            Change(sound, "priority", value => value.enumValueIndex = (int)priority);
            Change(sound, "loop", value => value.boolValue = isLoop);
            return sound;
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator Until(Func<bool> isDone)
        {
            float end = Time.realtimeSinceStartup + 5f;
            while (!isDone() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(isDone(), Is.True, "This took longer than 5 seconds.");
        }
    }
}
