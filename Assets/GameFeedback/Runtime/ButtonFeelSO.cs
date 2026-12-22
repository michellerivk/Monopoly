using UnityEngine;

namespace GameFeedback
{
    [CreateAssetMenu(menuName = "Game Feedback/Button Feel", fileName = "Button Feel")]
    public sealed class ButtonFeelSO : ScriptableObject
    {
        [SerializeField] private ButtonFeel feel = new();

        public ButtonFeel Feel => feel;
    }
}
