using UnityEngine;

namespace GameFeedback
{
    [CreateAssetMenu(menuName = "Game Feedback/Appear Feel", fileName = "Appear Feel")]
    public sealed class AppearFeelSO : ScriptableObject
    {
        [SerializeField] private AppearFeel feel = new();

        public AppearFeel Feel => feel;
    }
}
