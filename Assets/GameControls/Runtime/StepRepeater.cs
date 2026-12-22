using UnityEngine;

namespace GameControls
{
    // Turns a stick that is held into single steps: one at once, and more after a short wait.
    public sealed class StepRepeater
    {
        // A stick has to be pushed about halfway.
        private const float Push = 0.4f;

        private readonly float firstWait;
        private readonly float nextWait;
        private Vector2 last;
        private float wait;

        public StepRepeater(float firstWait, float nextWait)
        {
            this.firstWait = firstWait;
            this.nextWait = nextWait;
        }

        // True when it is time for a step.
        public bool Advance(Vector2 stick, float seconds)
        {
            Vector2 way = stick.magnitude < Push ? Vector2.zero : DirectionSearch.Straighten(stick);
            bool isNew = way != last;
            last = way;
            if (way == Vector2.zero) return false;

            wait = isNew ? firstWait : wait - seconds;
            if (isNew) return true;
            if (wait > 0f) return false;

            wait += nextWait;
            return true;
        }
    }
}
