using System;
using UnityEngine;

namespace GameAudio
{
    // The volumes this player chose, saved on this computer.
    public sealed class AudioPreferences
    {
        private readonly string name;

        public AudioPreferences(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A name is required.", nameof(name));
            this.name = name;
        }

        public float GetLevel(AudioChannel channel) => Mathf.Clamp01(PlayerPrefs.GetFloat(LevelKey(channel), 1f));

        public void SetLevel(AudioChannel channel, float level) =>
            PlayerPrefs.SetFloat(LevelKey(channel), Mathf.Clamp01(level));

        // Muting keeps the level, so the sound comes back as it was.
        public bool IsMuted(AudioChannel channel) => PlayerPrefs.GetInt(MutedKey(channel), 0) != 0;

        public void SetMuted(AudioChannel channel, bool muted) => PlayerPrefs.SetInt(MutedKey(channel), muted ? 1 : 0);

        public void Save() => PlayerPrefs.Save();

        private string LevelKey(AudioChannel channel) => $"{name}.{channel}.Level";

        private string MutedKey(AudioChannel channel) => $"{name}.{channel}.Muted";
    }
}
