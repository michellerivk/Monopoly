using UnityEngine;

namespace GameFeedback
{
    [CreateAssetMenu(menuName = "Game Feedback/Wobble Feel", fileName = "Wobble Feel")]
    public sealed class WobbleFeelSO : ScriptableObject
    {
        [SerializeField] private WobbleFeel feel = new();

        public WobbleFeel Feel => feel;
    }
}
