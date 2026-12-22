using System;
using UnityEngine;

namespace GameFeedback
{
    // Counts an amount to its new value and remembers the last change. It knows nothing about the scene.
    public sealed class AmountCounter
    {
        private readonly CountFeel feel;
        private int start;
        private int target;
        private float time;
        private bool isFreshChange;

        public AmountCounter(CountFeel feel) => this.feel = feel;

        // The amount it counts to.
        public int Target => target;
        public int Shown { get; private set; }
        public int Change { get; private set; }
        public bool IsMoving => Shown != target || ChangeVisibility > 0f;

        // 1 while the change is shown, then falling to 0.
        public float ChangeVisibility =>
            Change == 0 ? 0f : Mathf.Clamp01((feel.ChangeSeconds - time) / feel.FadeSeconds);

        public void Set(int amount)
        {
            start = target = Shown = amount;
            Change = 0;
            isFreshChange = false;
        }

        // Several changes in the same moment are shown as one.
        public void CountTo(int amount)
        {
            if (amount == target) return;

            Change = amount - target + (isFreshChange ? Change : 0);
            start = Shown;
            target = amount;
            time = 0f;
            isFreshChange = true;
        }

        public void Advance(float seconds)
        {
            isFreshChange = false;
            time += seconds;
            float left = 1f - Mathf.Clamp01(time / feel.CountSeconds);
            Shown = left <= 0f ? target : target + (int)Math.Round((start - target) * (double)(left * left * left));
        }
    }
}
