using System;
using UnityEngine;

namespace GameFeedback
{
    // How an amount counts to its new value, and how its change is shown.
    [Serializable]
    public sealed class CountFeel
    {
        [SerializeField, Range(0.1f, 2f)] private float countSeconds = 0.6f;
        [SerializeField, Range(0.5f, 5f)] private float changeSeconds = 1.8f;

        [Tooltip("The last part of that time, in which the change fades away.")]
        [SerializeField, Range(0.1f, 2f)] private float fadeSeconds = 0.4f;
        [SerializeField] private Color gain = new(0.1f, 0.46f, 0.29f);
        [SerializeField] private Color loss = new(0.63f, 0.06f, 0.03f);

        public float CountSeconds => countSeconds;
        public float ChangeSeconds => changeSeconds;
        public float FadeSeconds => fadeSeconds;
        public Color ColorOf(int change) => change < 0 ? loss : gain;
    }
}
