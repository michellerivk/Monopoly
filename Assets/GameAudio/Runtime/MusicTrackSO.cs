using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace GameAudio
{
    // How one piece of background music is played. It holds no state.
    [CreateAssetMenu(fileName = "Music Track", menuName = "Game Audio/Music Track")]
    public sealed class MusicTrackSO : ScriptableObject
    {
        [SerializeField] private AudioClip clip;
        [Tooltip("The mixer group that controls the volume of the music.")]
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField] private bool loop = true;

        [Header("Seconds")]
        [SerializeField, Min(0f)] private float fadeIn = 1.5f;
        [SerializeField, Min(0f)] private float fadeOut = 0.5f;

        public AudioClip Clip => clip;
        public AudioMixerGroup Output => output;
        public float Volume => volume;
        public bool Loop => loop;
        public float FadeIn => fadeIn;
        public float FadeOut => fadeOut;

        // What is wrong or missing, for the Inspector.
        public IEnumerable<string> FindProblems()
        {
            if (clip == null) yield return "Add a clip.";
            if (output == null) yield return "Choose a mixer group, or the volume settings will not affect this music.";
            if (volume <= 0f) yield return "The volume is 0, so this music cannot be heard.";
        }
    }
}
