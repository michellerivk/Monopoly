using System;
using GameAudio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One line of the settings: how loud one kind of sound is, and whether it is on.
[DisallowMultipleComponent]
public sealed class VolumeRow : MonoBehaviour
{
    [SerializeField] private AudioChannel channel;
    [SerializeField] private Slider level;
    [SerializeField] private TMP_Text percent;
    [SerializeField] private Toggle isOn;

    private AudioVolumeControl volumes;

    private void Awake()
    {
        if (level == null || percent == null || isOn == null)
            throw new InvalidOperationException($"{name}'s volume controls are incomplete.");
    }

    private void OnEnable()
    {
        level.onValueChanged.AddListener(ChangeLevel);
        isOn.onValueChanged.AddListener(TurnOn);
    }

    private void OnDisable()
    {
        level.onValueChanged.RemoveListener(ChangeLevel);
        isOn.onValueChanged.RemoveListener(TurnOn);
    }

    public void Show(AudioVolumeControl control)
    {
        volumes = control;
        level.SetValueWithoutNotify(volumes.GetLevel(channel));
        isOn.SetIsOnWithoutNotify(!volumes.IsMuted(channel));
        ShowPercent();
    }

    private void ChangeLevel(float value)
    {
        volumes.SetLevel(channel, value);
        ShowPercent();
    }

    private void TurnOn(bool on) => volumes.SetMuted(channel, !on);

    private void ShowPercent() => percent.text = $"{Mathf.RoundToInt(level.value * 100f)}%";
}
