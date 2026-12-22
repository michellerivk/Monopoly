using System;
using UnityEngine;

// Follows the pawn that moves on this screen, and shows the whole board the rest of the time. Nothing waits for it.
// It has to listen before the pawns do, so that it sets off together with them.
[DefaultExecutionOrder(-95)]
[DisallowMultipleComponent]
public sealed class BoardCamera : MonoBehaviour
{
    [SerializeField] private BoardCameraFeelSO settings;
    [SerializeField] private BoardSpaceResolver resolver;
    [SerializeField] private LocalGameSession game;
    [SerializeField] private TurnController turns;
    [SerializeField] private BoardView board;
    [SerializeField] private BoardSpaceInteractionRouter boardInteraction;

    private BoardCameraMotion motion;
    private PawnController followed;
    private int hopsLeft;

    private void Awake()
    {
        if (settings == null || resolver == null || game == null || turns == null || board == null || boardInteraction == null)
            throw new InvalidOperationException($"{name}'s board camera references are incomplete.");

        motion = new BoardCameraMotion(settings.Feel, transform.position, transform.forward, board.transform.position);
    }

    private void OnEnable()
    {
        resolver.Presentation.Notifications.EventPublished += Present;
        turns.OnPhaseChanged += HandlePhaseChanged;
    }

    private void OnDisable()
    {
        if (resolver != null) resolver.Presentation.Notifications.EventPublished -= Present;
        if (turns != null) turns.OnPhaseChanged -= HandlePhaseChanged;
        if (boardInteraction != null) boardInteraction.IsViewMoving = false;
        StopCounting();
    }

    // After the pawn has moved in this frame.
    private void LateUpdate()
    {
        motion.Advance(followed != null ? followed.transform.position : board.transform.position, Time.deltaTime);
        Apply();
    }

    // The rules are often ahead of the animations, so the camera waits for its turn like everything else on screen.
    private void Present(MatchEvent matchEvent)
    {
        switch (matchEvent)
        {
            case DiceRolledEvent:
                resolver.Presentation.Show(motion.ShowBoard);
                break;
            case PawnMovedEvent moved:
                resolver.Presentation.Show(() => Follow(game.PawnControllers[moved.PlayerId], moved.Path.Count));
                break;
        }
    }

    private void Follow(PawnController pawn, int hops)
    {
        if (this == null || !isActiveAndEnabled || !ViewPreferences.CameraFollowsPawns) return;

        StopCounting();
        followed = pawn;
        hopsLeft = hops;
        followed.Landed += CountHop;
        motion.Follow();
    }

    private void CountHop()
    {
        if (--hopsLeft > 0) return;

        StopCounting();
        motion.Arrive();
    }

    private void StopCounting()
    {
        if (followed != null) followed.Landed -= CountHop;
    }

    // A saved or missed state is shown at once, without the moves that led to it.
    private void HandlePhaseChanged(TurnPhase phase)
    {
        if (!resolver.Presentation.IsJumping) return;

        StopCounting();
        motion.ShowBoardAtOnce();
        Apply();
    }

    private void Apply()
    {
        transform.position = motion.Position;
        boardInteraction.IsViewMoving = motion.IsMoving;
    }
}
