using UnityEngine;

namespace GameFeedback
{
    // The time step of every movement. Opening a window or a scene can take a long frame,
    // and a short movement would be over before anyone sees it.
    internal static class FeedbackClock
    {
        private const float LongestStep = 0.034f;

        public static float Step => Mathf.Min(Time.unscaledDeltaTime, LongestStep);
    }
}
