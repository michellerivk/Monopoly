using System;
using UnityEngine;

namespace GameAudio
{
    // Plays one piece of music at a time. A new one starts after the old one has faded out.
    [DisallowMultipleComponent]
    public sealed class MusicPlayer : MonoBehaviour
    {
        // A slow frame, for example after loading, must not skip the whole fade.
        private const float LongestStep = 0.1f;

        [SerializeField] private AudioSource source;

        private MusicTrackSO wanted;
        private MusicTrackSO current;
        private float level;

        private void Awake()
        {
            if (source == null) throw new InvalidOperationException($"{name} has no audio source assigned.");
        }

        private void Update()
        {
            if (current == wanted)
            {
                if (current != null) Fade(1f, current.FadeIn);
                return;
            }

            if (current != null) Fade(0f, current.FadeOut);
            if (level <= 0f) Begin(wanted);
        }

        private void OnDisable()
        {
            level = 0f;
            Begin(null);
        }

        // A game can have places without music, so no track or a track without a clip is silence.
        public void Play(MusicTrackSO track) => wanted = track == null || track.Clip == null ? null : track;

        public void Stop() => wanted = null;

        private void Begin(MusicTrackSO track)
        {
            current = track;
            if (source == null) return;

            source.Stop();
            source.clip = track == null ? null : track.Clip;
            if (track == null) return;

            source.outputAudioMixerGroup = track.Output;
            source.loop = track.Loop;
            source.volume = 0f;
            source.Play();
        }

        private void Fade(float target, float seconds)
        {
            float step = seconds <= 0f ? 1f : Mathf.Min(Time.unscaledDeltaTime, LongestStep) / seconds;
            level = Mathf.MoveTowards(level, target, step);
            source.volume = level * current.Volume;
        }
    }
}
