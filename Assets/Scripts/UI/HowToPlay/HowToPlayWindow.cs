using System;
using UnityEngine;
using UnityEngine.UI;

// The rules in short pages. The texts are in the prefab, so they can be changed in Unity without code.
[DisallowMultipleComponent]
public sealed class HowToPlayWindow : MonoBehaviour
{
    [SerializeField] private HowToPlayPage[] pages;
    [SerializeField] private Button closeButton;

    private void Awake()
    {
        if (closeButton == null || pages == null || pages.Length == 0)
            throw new InvalidOperationException($"{name}'s references are incomplete.");
    }

    private void OnEnable()
    {
        closeButton.onClick.AddListener(Close);
        foreach (HowToPlayPage page in pages) page.Chosen += Show;
        Show(pages[0]);
    }

    private void OnDisable()
    {
        closeButton.onClick.RemoveListener(Close);
        foreach (HowToPlayPage page in pages) page.Chosen -= Show;
    }

    public void Open() => gameObject.SetActive(true);

    public void Close() => gameObject.SetActive(false);

    public void Show(HowToPlayPage chosen)
    {
        foreach (HowToPlayPage page in pages) page.SetShown(page == chosen);
    }
}
