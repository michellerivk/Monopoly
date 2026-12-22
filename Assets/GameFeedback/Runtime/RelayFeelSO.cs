using UnityEngine;

namespace GameFeedback
{
    [CreateAssetMenu(menuName = "Game Feedback/Relay Feel", fileName = "Relay Feel")]
    public sealed class RelayFeelSO : ScriptableObject
    {
        [SerializeField] private RelayFeel feel = new();

        public RelayFeel Feel => feel;
    }
}
