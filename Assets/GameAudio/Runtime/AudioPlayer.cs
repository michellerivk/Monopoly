using System;
using UnityEngine;

namespace GameAudio
{
    // Plays sounds on the sources that were set up in the Inspector. It never creates one.
    [DisallowMultipleComponent]
    public sealed class AudioPlayer : MonoBehaviour
    {
        [Tooltip("Each source plays one sound at a time, so this many can play at once.")]
        [SerializeField] private AudioSource[] sources = Array.Empty<AudioSource>();

        private readonly SoundVariation variation = new(new System.Random());
        private AudioSourcePool pool;

        private void Awake()
        {
            if (sources.Length == 0 || Array.Exists(sources, source => source == null))
                throw new InvalidOperationException($"{name}'s audio sources are incomplete.");
            pool = new AudioSourcePool(sources.Length);
        }

        private void Update()
        {
            // While the game's audio is paused, no source plays, but none has finished either.
            if (AudioListener.pause) return;

            for (int slot = 0; slot < sources.Length; slot++)
                if (pool.IsUsed(slot) && !sources[slot].isPlaying) Release(slot);
        }

        private void OnDisable()
        {
            for (int slot = 0; pool != null && slot < sources.Length; slot++)
                if (pool.IsUsed(slot)) Release(slot);
        }

        // Sounds the same wherever the listener is.
        public SoundHandle Play(SoundEffectSO sound) => Begin(sound, transform.position, isPlaced: false);

        // Follows the sound's position settings. The sound stays where it started.
        public SoundHandle PlayAt(SoundEffectSO sound, Vector3 position) => Begin(sound, position, isPlaced: true);

        internal bool IsPlaying(int slot, long use) => pool.IsStill(slot, use);

        internal void Stop(int slot, long use)
        {
            if (pool.IsStill(slot, use)) Release(slot);
        }

        // A sound that cannot be played is skipped, because the game has to go on without it.
        private SoundHandle Begin(SoundEffectSO sound, Vector3 position, bool isPlaced)
        {
            if (pool == null || !isActiveAndEnabled) return default;

            AudioClip clip = PickClip(sound);
            if (clip == null)
            {
                Debug.LogWarning(sound == null ? $"{name} was asked to play a missing sound." : $"{sound.name} has no clip to play.",
                    sound == null ? this : sound);
                return default;
            }

            int slot = pool.Take(sound.Priority, sound.Loop);
            if (slot == AudioSourcePool.None) return default;

            AudioSource source = sources[slot];
            source.Stop();
            Configure(source, sound, clip);
            source.spatialBlend = isPlaced ? sound.SpatialBlend : 0f;
            source.transform.position = position;
            source.Play();
            return new SoundHandle(this, slot, pool.UseOf(slot));
        }

        private AudioClip PickClip(SoundEffectSO sound) => sound == null || sound.Clips.Count == 0
            ? null
            : sound.Clips[variation.NextClip(sound, sound.Clips.Count)];

        // Sets everything a sound can change, so nothing is left over from the one before.
        private void Configure(AudioSource source, SoundEffectSO sound, AudioClip clip)
        {
            source.clip = clip;
            source.outputAudioMixerGroup = sound.Output;
            source.loop = sound.Loop;
            source.volume = variation.UpTo(sound.Volume, sound.VolumeVariation);
            source.pitch = variation.Around(sound.Pitch, sound.PitchVariation);
            source.minDistance = sound.MinimumDistance;
            source.maxDistance = sound.MaximumDistance;
            source.rolloffMode = sound.Rolloff;
        }

        private void Release(int slot)
        {
            pool.Release(slot);
            if (sources[slot] == null) return;
            sources[slot].Stop();
            sources[slot].clip = null;
        }
    }
}
