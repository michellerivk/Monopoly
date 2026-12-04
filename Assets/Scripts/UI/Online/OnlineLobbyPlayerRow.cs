using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class OnlineLobbyPlayerRow : MonoBehaviour
{
    [SerializeField] private TMP_Text displayNameLabel;

    internal void Render(string displayName)
    {
        if (displayName == null)
        {
            gameObject.SetActive(false);
            return;
        }

        displayNameLabel.text = displayName;
        gameObject.SetActive(true);
    }
}
