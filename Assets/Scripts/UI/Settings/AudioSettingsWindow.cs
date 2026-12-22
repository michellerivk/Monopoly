using System;
using GameAudio;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class AudioSettingsWindow : MonoBehaviour
{
    [Tooltip("Belongs to the audio prefab of the scene.")]
    [SerializeField] private AudioVolumeControl volumes;
    [SerializeField] private VolumeRow[] rows;
    [SerializeField] private Button closeButton;

    private void Awake()
    {
        if (volumes == null || closeButton == null || rows == null || rows.Length == 0)
            throw new InvalidOperationException($"{name}'s settings references are incomplete.");
    }

    private void OnEnable()
    {
        closeButton.onClick.AddListener(Close);
        foreach (VolumeRow row in rows) row.Show(volumes);
    }

    private void OnDisable() => closeButton.onClick.RemoveListener(Close);

    public void Open() => gameObject.SetActive(true);

    public void Close() => gameObject.SetActive(false);
}
