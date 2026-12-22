using UnityEngine;

namespace GameFeedback
{
    [CreateAssetMenu(menuName = "Game Feedback/Float Feel", fileName = "Float Feel")]
    public sealed class FloatFeelSO : ScriptableObject
    {
        [SerializeField] private FloatFeel feel = new();

        public FloatFeel Feel => feel;
    }
}
