using UnityEngine;

namespace GameFeedback
{
    [CreateAssetMenu(menuName = "Game Feedback/Window Particles", fileName = "Window Particles")]
    public sealed class UiParticleSO : ScriptableObject
    {
        [SerializeField] private UiParticleFeel feel = new();

        public UiParticleFeel Feel => feel;
    }
}
