using System;
using GameAudio;
using UnityEngine;

// Plays the music of its scene and lets it fade out as soon as another scene starts to load.
[DisallowMultipleComponent]
public sealed class SceneMusic : MonoBehaviour
{
    [SerializeField] private MusicPlayer player;
    [SerializeField] private SceneSwitcher scenes;
    [Tooltip("Leave this empty for a scene without music.")]
    [SerializeField] private MusicTrackSO track;

    private void Awake()
    {
        if (player == null || scenes == null)
            throw new InvalidOperationException($"{name}'s music references are incomplete.");
    }

    private void OnEnable() => scenes.LoadingStarted += player.Stop;

    private void OnDisable() => scenes.LoadingStarted -= player.Stop;

    private void Start() => player.Play(track);
}
