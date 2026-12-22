using UnityEngine;

namespace GameFeedback
{
    // Something that leaves on one side comes back on the other.
    internal static class DriftPath
    {
        public static float Wrap(float position, float start, float end) =>
            end > start ? start + Mathf.Repeat(position - start, end - start) : position;
    }
}
