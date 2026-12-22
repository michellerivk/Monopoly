using System;
using System.Collections.Generic;
using System.Linq;
using GameAudio;
using UnityEngine;
using static Monopoly.Tests.SerializedFields;
using Object = UnityEngine.Object;

namespace Monopoly.Tests
{
    // Silent sounds that are long enough to still be playing when a test looks at them.
    internal sealed class TestSounds : IDisposable
    {
        // A low rate keeps two dozen of these small.
        private const int SampleRate = 8000;
        private const int Seconds = 30;

        private readonly List<Object> created = new();

        public SoundEffectSO Create(string name)
        {
            AudioClip clip = AudioClip.Create(name, Seconds * SampleRate, 1, SampleRate, false);
            var sound = ScriptableObject.CreateInstance<SoundEffectSO>();
            created.Add(clip);
            created.Add(sound);
            Change(sound, "clips", list => list.arraySize = 1);
            Change(sound, "clips", list => list.GetArrayElementAtIndex(0).objectReferenceValue = clip);
            return sound;
        }

        // Every sound that was played, in alphabetical order. A sound that was played twice is there twice.
        public string[] Heard(IEnumerable<AudioSource> sources) => sources
            .Where(source => source.isPlaying && created.Contains(source.clip))
            .Select(source => source.clip.name).OrderBy(name => name, StringComparer.Ordinal).ToArray();

        public void Dispose()
        {
            foreach (Object item in created.Where(item => item != null)) Object.DestroyImmediate(item);
            created.Clear();
        }
    }
}
