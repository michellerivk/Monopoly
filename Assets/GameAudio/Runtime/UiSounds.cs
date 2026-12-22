using UnityEngine;

namespace GameAudio
{
    // The sounds of every button below this object. A sound that is left empty is not played.
    [DisallowMultipleComponent]
    public sealed class UiSounds : MonoBehaviour
    {
        [SerializeField] private AudioPlayer player;
        [SerializeField] private SoundEffectSO hover;
        [SerializeField] private SoundEffectSO click;
        [Tooltip("For a button that cannot be used right now.")]
        [SerializeField] private SoundEffectSO disabled;

        public void PlayHover() => Play(hover);

        public void PlayClick() => Play(click);

        public void PlayDisabled() => Play(disabled);

        private void Play(SoundEffectSO sound)
        {
            if (player != null && sound != null) player.Play(sound);
        }
    }
}
