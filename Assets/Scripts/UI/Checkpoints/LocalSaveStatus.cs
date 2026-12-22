using TMPro;
using UnityEngine;

public sealed class LocalSaveStatus : MonoBehaviour
{
    [SerializeField] private TMP_Text status;

    internal void Show(string message) => status.text = message ?? string.Empty;
}
