using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Acts on the second click only, for something that affects every player.
[DisallowMultipleComponent]
public sealed class ConfirmButton : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text label;
    [SerializeField] private string text = "END MATCH";
    [SerializeField] private string question = "END FOR ALL?";
    [SerializeField, Min(1f)] private float secondsToConfirm = 3f;

    private float? askedAt;

    public event Action Confirmed;

    private void Awake()
    {
        if (button == null || label == null)
            throw new InvalidOperationException($"{name}'s confirm references are incomplete.");
        button.onClick.AddListener(HandleClick);
    }

    private void OnEnable() => StopAsking();

    private void Update()
    {
        if (Time.unscaledTime - askedAt > secondsToConfirm) StopAsking();
    }

    private void HandleClick()
    {
        if (askedAt == null)
        {
            askedAt = Time.unscaledTime;
            label.text = question;
            return;
        }

        StopAsking();
        Confirmed?.Invoke();
    }

    private void StopAsking()
    {
        askedAt = null;
        label.text = text;
    }
}
