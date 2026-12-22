using System;
using UnityEngine;
using UnityEngine.UI;

// One button on the left of the window and the page that belongs to it.
[DisallowMultipleComponent]
public sealed class HowToPlayPage : MonoBehaviour
{
    [SerializeField] private Button tab;
    [Tooltip("Lies over the button while its page is open.")]
    [SerializeField] private GameObject selectedMark;
    [SerializeField] private GameObject content;

    public event Action<HowToPlayPage> Chosen;

    public bool IsShown => content.activeSelf;

    private void Awake()
    {
        if (tab == null || selectedMark == null || content == null)
            throw new InvalidOperationException($"{name}'s page references are incomplete.");
    }

    private void OnEnable() => tab.onClick.AddListener(Choose);

    private void OnDisable() => tab.onClick.RemoveListener(Choose);

    public void SetShown(bool shown)
    {
        selectedMark.SetActive(shown);
        content.SetActive(shown);
    }

    private void Choose() => Chosen?.Invoke(this);
}
