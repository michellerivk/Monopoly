using System;
using GameAudio;
using GameControls;
using UnityEngine;

// Moving to another button with a controller sounds like pointing at it with the mouse.
[DisallowMultipleComponent]
public sealed class ControlSounds : MonoBehaviour
{
    [SerializeField] private ControlSelection selection;
    [Tooltip("Belongs to the canvas of the scene.")]
    [SerializeField] private UiSounds sounds;

    private void Awake()
    {
        if (selection == null || sounds == null)
            throw new InvalidOperationException($"{name}'s control sounds are incomplete.");
    }

    private void OnEnable() => selection.Moved += sounds.PlayHover;

    private void OnDisable() => selection.Moved -= sounds.PlayHover;
}
