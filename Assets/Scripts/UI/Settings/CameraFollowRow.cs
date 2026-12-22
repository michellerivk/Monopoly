using System;
using UnityEngine;
using UnityEngine.UI;

// The line of the settings that lets the camera follow the pawns, or keeps it still.
[DisallowMultipleComponent]
public sealed class CameraFollowRow : MonoBehaviour
{
    [SerializeField] private Toggle isOn;

    private void Awake()
    {
        if (isOn == null) throw new InvalidOperationException($"{name} has no toggle.");
    }

    private void OnEnable()
    {
        isOn.SetIsOnWithoutNotify(ViewPreferences.CameraFollowsPawns);
        isOn.onValueChanged.AddListener(Save);
    }

    private void OnDisable() => isOn.onValueChanged.RemoveListener(Save);

    private static void Save(bool on) => ViewPreferences.CameraFollowsPawns = on;
}
