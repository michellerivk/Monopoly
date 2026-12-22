using System;
using UnityEngine;
using UnityEngine.Audio;

namespace GameAudio
{
    // Applies the player's volumes to the mixer. The sound assets keep their own values.
    [DisallowMultipleComponent]
    public sealed class AudioVolumeControl : MonoBehaviour
    {
        [SerializeField] private AudioMixer mixer;
        [Tooltip("The volumes are saved on this computer under this name.")]
        [SerializeField] private string savedAs = "GameAudio";

        private AudioPreferences preferences;

        private void Awake()
        {
            if (mixer == null) throw new InvalidOperationException($"{name} has no audio mixer assigned.");
            preferences = new AudioPreferences(savedAs);
        }

        // Not earlier, because Unity can ignore mixer values that are set before Start.
        private void Start()
        {
            foreach (AudioChannel channel in Enum.GetValues(typeof(AudioChannel))) Apply(channel);
        }

        private void OnDisable() => preferences?.Save();

        public float GetLevel(AudioChannel channel) => preferences.GetLevel(channel);

        public void SetLevel(AudioChannel channel, float level)
        {
            preferences.SetLevel(channel, level);
            Apply(channel);
        }

        public bool IsMuted(AudioChannel channel) => preferences.IsMuted(channel);

        public void SetMuted(AudioChannel channel, bool muted)
        {
            preferences.SetMuted(channel, muted);
            Apply(channel);
        }

        private void Apply(AudioChannel channel)
        {
            float volume = preferences.IsMuted(channel) ? Decibels.Silence : Decibels.FromLevel(preferences.GetLevel(channel));
            if (!mixer.SetFloat($"{channel}Volume", volume))
                Debug.LogError($"{mixer.name} does not expose {channel}Volume.", this);
        }
    }
}
