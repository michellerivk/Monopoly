using UnityEngine;

namespace GameAudio
{
    // Sliders go from 0 to 1, mixers work in decibels.
    public static class Decibels
    {
        public const float Silence = -80f;

        public static float FromLevel(float level) =>
            Mathf.Max(Silence, 20f * Mathf.Log10(Mathf.Clamp01(level)));
    }
}
