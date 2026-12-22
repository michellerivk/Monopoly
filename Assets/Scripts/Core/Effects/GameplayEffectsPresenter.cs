using System;
using GameFeedback;
using UnityEngine;

// Plays the particles of the match on this computer, in step with what the screen shows.
// Like the sounds, it has to listen before the windows do, because some of them hold back everything that is queued.
[DefaultExecutionOrder(-94)]
[DisallowMultipleComponent]
public sealed class GameplayEffectsPresenter : MonoBehaviour
{
    [Header("Match")]
    [SerializeField] private BoardSpaceResolver resolver;
    [SerializeField] private LocalGameSession game;
    [SerializeField] private DicePairView dice;
    [SerializeField] private BoardView board;

    [Header("Effects")]
    [SerializeField] private ParticleBurst pawnStep;
    [SerializeField] private ParticleBurst dieHit;
    [SerializeField] private ParticleBurst propertyBought;
    [SerializeField] private ParticleBurst building;
    [SerializeField] private ParticleBurst goPassed;
    [SerializeField] private ParticleBurst sentToJail;
    [SerializeField] private ParticleBurst playerEliminated;

    private BoardSpacePlaces places;
    private BoardSpacePlaces Places => places ??= new BoardSpacePlaces(board);

    private void Awake()
    {
        if (resolver == null || game == null || dice == null || board == null || pawnStep == null || dieHit == null ||
            propertyBought == null || building == null || goPassed == null || sentToJail == null || playerEliminated == null)
            throw new InvalidOperationException($"{name}'s match effect references are incomplete.");
    }

    private void OnEnable()
    {
        resolver.Presentation.Notifications.EventPublished += Present;
        dice.DieHitTable += ShowDieHit;
        foreach (PawnController pawn in game.PawnControllers) pawn.TouchedDown += pawnStep.PlayAt;
    }

    private void OnDisable()
    {
        if (resolver != null) resolver.Presentation.Notifications.EventPublished -= Present;
        if (dice != null) dice.DieHitTable -= ShowDieHit;
        if (game == null || pawnStep is null) return;
        foreach (PawnController pawn in game.PawnControllers)
            if (pawn != null) pawn.TouchedDown -= pawnStep.PlayAt;
    }

    private void Present(MatchEvent matchEvent)
    {
        switch (matchEvent)
        {
            case PropertyBoughtEvent bought:
                QueueAtPawn(propertyBought, bought.PlayerId);
                break;
            case DevelopmentChangedEvent changed:
                Queue(building, () => Places.PositionOf(changed.SpaceId));
                break;
            case GoPassedEvent passed:
                QueueAtPawn(goPassed, passed.PlayerId);
                break;
            case SentToJailEvent sent:
                QueueAtPawn(sentToJail, sent.PlayerId);
                break;
            case PlayerEliminatedEvent eliminated:
                QueueAtPawn(playerEliminated, eliminated.PlayerId);
                break;
        }
    }

    private void QueueAtPawn(ParticleBurst effect, int playerId) =>
        Queue(effect, () => game.PawnControllers[playerId].ShownPosition);

    // The rules are often ahead of the animations, so an effect waits for its turn, and only then looks for its place.
    private void Queue(ParticleBurst effect, Func<Vector3> findPlace) => resolver.Presentation.Show(() =>
    {
        if (this != null && isActiveAndEnabled) effect.PlayAt(findPlace());
    });

    private void ShowDieHit(Vector3 position) => dieHit.PlayAt(Places.OnBoard(position));
}
