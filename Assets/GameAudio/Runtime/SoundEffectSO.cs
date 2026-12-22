using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;

namespace GameAudio
{
    // How one sound is played. It holds no state, so any number of players can share it.
    [CreateAssetMenu(fileName = "Sound Effect", menuName = "Game Audio/Sound Effect")]
    public sealed class SoundEffectSO : ScriptableObject
    {
        [Tooltip("With several clips, one is picked at random each time.")]
        [SerializeField] private AudioClip[] clips = Array.Empty<AudioClip>();
        [Tooltip("The mixer group that controls the volume of this kind of sound.")]
        [SerializeField] private AudioMixerGroup output;
        [SerializeField] private SoundPriority priority = SoundPriority.Normal;
        [SerializeField] private bool loop;

        [Header("Volume and pitch")]
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [Tooltip("Each time, the sound is quieter by a random amount up to this.")]
        [SerializeField, Range(0f, 1f)] private float volumeVariation;
        [SerializeField, Range(0.5f, 2f)] private float pitch = 1f;
        [Tooltip("Each time, the pitch is higher or lower by a random amount up to this.")]
        [SerializeField, Range(0f, 0.4f)] private float pitchVariation;

        [Header("Position")]
        [Tooltip("0 sounds the same everywhere. 1 depends fully on where the sound is.")]
        [SerializeField, Range(0f, 1f)] private float spatialBlend;
        [Tooltip("Up to this distance the sound has its full volume.")]
        [SerializeField, Min(0.01f)] private float minimumDistance = 1f;
        [Tooltip("From this distance on the sound gets no quieter.")]
        [SerializeField, Min(0.01f)] private float maximumDistance = 50f;
        [Tooltip("How the volume falls between the two distances. Custom is not supported.")]
        [SerializeField] private AudioRolloffMode rolloff = AudioRolloffMode.Logarithmic;

        public IReadOnlyList<AudioClip> Clips => clips;
        public AudioMixerGroup Output => output;
        public SoundPriority Priority => priority;
        public bool Loop => loop;
        public float Volume => volume;
        public float VolumeVariation => volumeVariation;
        public float Pitch => pitch;
        public float PitchVariation => pitchVariation;
        public float SpatialBlend => spatialBlend;
        public float MinimumDistance => minimumDistance;
        public float MaximumDistance => maximumDistance;
        public AudioRolloffMode Rolloff => rolloff;

        // What is wrong or missing, for the Inspector.
        public IEnumerable<string> FindProblems()
        {
            if (clips.Length == 0) yield return "Add at least one clip.";
            else if (clips.Any(clip => clip == null)) yield return "One of the clips is empty.";
            if (output == null) yield return "Choose a mixer group, or the volume settings will not affect this sound.";
            if (volume <= 0f) yield return "The volume is 0, so this sound cannot be heard.";
            if (volumeVariation > volume) yield return "The volume variation is larger than the volume, so the sound is sometimes silent.";
            if (minimumDistance >= maximumDistance) yield return "The maximum distance has to be larger than the minimum distance.";
            if (rolloff == AudioRolloffMode.Custom) yield return "Custom rolloff is not supported. Choose Logarithmic or Linear.";
        }
    }
}
