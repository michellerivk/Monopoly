using UnityEngine;

namespace GameControls
{
    // Tells the keys on the screen what is special about a text field. Most fields do not need it.
    [DisallowMultipleComponent]
    public sealed class ControlTextField : MonoBehaviour
    {
        [Tooltip("Heading over the keys. Empty: the usual one.")]
        [SerializeField] private string title;
        [SerializeField] private bool onlyCapitals;

        internal string Title => title;

        internal bool OnlyCapitals => onlyCapitals;
    }
}
