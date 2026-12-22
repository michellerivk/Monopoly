using System;
using GameAudio;
using UnityEngine;

// Plays the sounds of the match on this computer, in step with what the screen shows.
// It has to listen before the windows do: an auction or trade result holds back everything that is queued after it.
[DefaultExecutionOrder(-95)]
[DisallowMultipleComponent]
public sealed class GameplayAudioPresenter : MonoBehaviour
{
    [SerializeField] private AudioPlayer player;
    [SerializeField] private MatchSoundsSO sounds;
    [SerializeField] private BoardSpaceResolver resolver;
    [SerializeField] private LocalGameSession game;
    [SerializeField] private DicePairView dice;

    private void Awake()
    {
        if (player == null || sounds == null || resolver == null || game == null || dice == null)
            throw new InvalidOperationException($"{name}'s match sound references are incomplete.");
    }

    private void OnEnable()
    {
        resolver.Presentation.Notifications.EventPublished += Present;
        dice.DieHitTable += PlayDieHit;
        foreach (PawnController pawn in game.PawnControllers) pawn.LandingSoundDue += PlayStep;
    }

    private void OnDisable()
    {
        if (resolver != null) resolver.Presentation.Notifications.EventPublished -= Present;
        if (dice != null) dice.DieHitTable -= PlayDieHit;
        if (game == null) return;
        foreach (PawnController pawn in game.PawnControllers)
            if (pawn != null) pawn.LandingSoundDue -= PlayStep;
    }

    // The rules are often ahead of the animations, so a sound waits for its turn like everything else on screen.
    private void Present(MatchEvent matchEvent)
    {
        SoundEffectSO sound = sounds.For(matchEvent);
        if (sound != null) resolver.Presentation.Show(() => Play(sound));
    }

    private void PlayStep() => Play(sounds.PawnStep);

    private void PlayDieHit(Vector3 _) => Play(sounds.DieHit);

    private void Play(SoundEffectSO sound)
    {
        if (this != null && isActiveAndEnabled && player != null && sound != null) player.Play(sound);
    }
}
