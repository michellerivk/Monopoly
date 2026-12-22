using UnityEngine;

namespace GameFeedback
{
    [CreateAssetMenu(menuName = "Game Feedback/Count Feel", fileName = "Count Feel")]
    public sealed class CountFeelSO : ScriptableObject
    {
        [SerializeField] private CountFeel feel = new();

        public CountFeel Feel => feel;
    }
}
