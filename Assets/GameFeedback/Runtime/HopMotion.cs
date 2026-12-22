using UnityEngine;

namespace GameFeedback
{
    // Works out one hop from one place to the next, for a progress from 0 to 1.
    // The touch-down comes a little before the hop ends, so that the landing can be seen before the next hop.
    public static class HopMotion
    {
        public const float TouchDown = 0.84f;

        private const float Stretch = 0.06f;
        private const float Squash = 0.14f;

        // How much of the way is done.
        public static float DistanceAt(float progress)
        {
            float inAir = InAir(progress);
            return inAir * inAir * (3f - 2f * inAir);
        }

        // 1 is the highest point.
        public static float HeightAt(float progress) => IsOnGround(progress) ? 0f : Mathf.Sin(InAir(progress) * Mathf.PI);

        // Taller in the air and flatter right after the landing. 1 is the normal height.
        public static float TallnessAt(float progress) => IsOnGround(progress)
            ? 1f - Squash * Mathf.Sin((Mathf.Min(progress, 1f) - TouchDown) / (1f - TouchDown) * Mathf.PI)
            : 1f + Stretch * Mathf.Sin(InAir(progress) * Mathf.PI);

        private static bool IsOnGround(float progress) => progress >= TouchDown;

        private static float InAir(float progress) => Mathf.Clamp01(progress / TouchDown);
    }
}
