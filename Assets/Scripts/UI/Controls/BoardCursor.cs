using System;
using System.Collections.Generic;
using System.Linq;
using GameAudio;
using GameControls;
using UnityEngine;
using UnityEngine.InputSystem;

// Lets a controller point at the properties on the board, as the mouse does.
[DisallowMultipleComponent]
public sealed class BoardCursor : MonoBehaviour
{
    [Header("Controller")]
    [SerializeField] private ControlStateSO state;
    [SerializeField] private ControlInput input;
    [Tooltip("Goes to the board and leaves it again.")]
    [SerializeField] private InputActionReference look;
    [Tooltip("The player can go to the board from here.")]
    [SerializeField] private ControlArea controls;
    [Tooltip("Only on while the player is on the board. It has no buttons.")]
    [SerializeField] private ControlArea area;
    [SerializeField, Min(0.05f)] private float firstRepeat = 0.4f;
    [SerializeField, Min(0.02f)] private float nextRepeat = 0.14f;

    [Header("Match")]
    [SerializeField] private LocalGameSession game;
    [SerializeField] private BoardView board;
    [SerializeField] private BoardSpaceInteractionRouter spaces;
    [SerializeField] private Camera view;

    [Header("Feedback")]
    [SerializeField] private BoardMarker marker;
    [SerializeField] private UiSounds sounds;

    private readonly List<BoardSpaceView> properties = new();
    private StepRepeater steps;
    private int current;
    private bool wasOnTop;

    private PropertyDefinitionSO Property => (PropertyDefinitionSO)properties[current].Definition;

    private void Awake()
    {
        if (state == null || input == null || look == null || controls == null || area == null || game == null || board == null ||
            spaces == null || view == null || marker == null || sounds == null)
            throw new InvalidOperationException($"{name}'s board cursor is incomplete.");

        steps = new StepRepeater(firstRepeat, nextRepeat);
        area.WentBack += Leave;
    }

    private void Start()
    {
        for (int index = 0; index < board.SpaceCount; index++)
            if (board.GetSpaceDefinitionAt(index) is PropertyDefinitionSO) properties.Add(board.GetSpaceViewAt(index));
    }

    private void OnDisable() => Leave();

    private void OnDestroy()
    {
        if (area != null) area.WentBack -= Leave;
    }

    private void Update()
    {
        bool isOnTop = area.enabled && area.IsOnTop;
        if (!state.UsesController) Leave();
        else if (isOnTop && wasOnTop) Use();
        // The card of the property has just been closed, or the player has just come here.
        else if (isOnTop) spaces.Enter(Property);
        else if (controls.IsOnTop && look.action.WasPerformedThisFrame()) GoToBoard();
        wasOnTop = isOnTop;
    }

    private void GoToBoard()
    {
        if (properties.Count == 0) return;

        current = FindNearPlayer();
        area.enabled = true;
        marker.Show(properties[current]);
    }

    private void Use()
    {
        if (look.action.WasPerformedThisFrame()) Leave();
        else if (input.Submitted) spaces.Click(Property);
        else if (steps.Advance(input.Direction, Time.unscaledDeltaTime)) Step();
        // While the camera moves, spaces do not react yet.
        else spaces.Move(Property);
    }

    private void Step()
    {
        int next = BoardWalk.Find(properties.Select(space => space.Area).ToArray(), current, TurnToBoard(input.Direction));
        if (next == BoardWalk.Nothing) return;

        spaces.Exit(Property);
        current = next;
        spaces.Enter(Property);
        marker.Show(properties[current]);
        sounds.PlayHover();
    }

    private void Leave()
    {
        if (!area.enabled) return;

        area.enabled = false;
        wasOnTop = false;
        marker.Hide();
        spaces.Exit(Property);
    }

    private int FindNearPlayer()
    {
        PlayerState player = game.LocalPlayer ?? game.CurrentPlayer;
        int place = player == null ? 0 : player.CurrentSpaceIndex;
        return Mathf.Max(0, properties.FindIndex(space => space.BoardIndex >= place));
    }

    // Up on the stick is away from the camera.
    private Vector2 TurnToBoard(Vector2 direction)
    {
        Vector3 right = view.transform.right;
        Vector3 way = right * direction.x + Vector3.Cross(right, Vector3.up) * direction.y;
        return new Vector2(way.x, way.z);
    }
}
