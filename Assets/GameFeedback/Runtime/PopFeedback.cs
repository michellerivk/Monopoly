using System;
using UnityEngine;

namespace GameFeedback
{
    // Lets a window pop into place when it opens, or a sign bounce when something calls Play.
    [DisallowMultipleComponent]
    public sealed class PopFeedback : MonoBehaviour
    {
        [SerializeField] private PopFeelSO settings;
        [SerializeField] private bool playsWhenShown = true;

        private PopMotion motion;
        private Vector3 normalScale;

        private void Awake()
        {
            if (settings == null) throw new InvalidOperationException($"{name}'s pop feedback has no settings.");

            motion = new PopMotion(settings.Feel);
            normalScale = transform.localScale;
        }

        private void OnEnable()
        {
            if (playsWhenShown) Play();
        }

        private void OnDisable()
        {
            motion.Finish();
            ApplySize();
        }

        private void Update()
        {
            if (!motion.IsPlaying) return;

            motion.Advance(FeedbackClock.Step);
            ApplySize();
        }

        public void Play()
        {
            if (!isActiveAndEnabled) return;

            motion.Restart();
            ApplySize();
        }

        private void ApplySize() => transform.localScale = normalScale * motion.Size;
    }
}
