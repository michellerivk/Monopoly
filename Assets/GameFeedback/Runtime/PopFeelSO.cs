using UnityEngine;

namespace GameFeedback
{
    [CreateAssetMenu(menuName = "Game Feedback/Pop Feel", fileName = "Pop Feel")]
    public sealed class PopFeelSO : ScriptableObject
    {
        [SerializeField] private PopFeel feel = new();

        public PopFeel Feel => feel;
    }
}
