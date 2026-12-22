using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace GameControls.Editor
{
    // A controller to click on, for trying the game without a real one. It is not part of a build.
    public sealed class OnScreenControllerWindow : EditorWindow
    {
        private static readonly Color Body = new Color(0.24f, 0.24f, 0.28f);
        private static readonly Color Dark = new Color(0.13f, 0.13f, 0.15f);
        private static readonly Color Green = new Color(0.25f, 0.6f, 0.25f);
        private static readonly Color Red = new Color(0.72f, 0.22f, 0.2f);
        private static readonly Color Blue = new Color(0.2f, 0.4f, 0.75f);
        private static readonly Color Yellow = new Color(0.75f, 0.58f, 0.12f);

        [SerializeField] private int chosenModel;

        private VirtualController controller;
        private ControllerButton south;
        private ControllerButton east;
        private ControllerButton west;
        private ControllerButton north;
        private ControllerButton start;
        private Label note;

        private ControllerModel Model => ControllerModel.All[chosenModel];

        [MenuItem("Window/Game Controls/On-Screen Controller")]
        private static void Open()
        {
            OnScreenControllerWindow window = GetWindow<OnScreenControllerWindow>("Controller");
            window.minSize = new Vector2(440f, 290f);
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += FollowPlayMode;
            if (EditorApplication.isPlaying) Connect();
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= FollowPlayMode;
            Disconnect();
        }

        private void CreateGUI()
        {
            var body = new VisualElement();
            Shapes.Place(body, new Rect(10f, 10f, 420f, 230f), 70f, Body);
            rootVisualElement.Add(body);

            body.Add(new ControllerStick("Left stick: move", new Rect(35f, 25f, 90f, 90f), way => controller?.MoveLeftStick(way)));
            body.Add(new ControllerStick("Right stick: scroll", new Rect(245f, 125f, 90f, 90f), way => controller?.MoveRightStick(way)));

            AddButton(body, "\u25B2", "D-pad: up", new Rect(125f, 115f, 32f, 32f), 6f, Dark, GamepadButton.DpadUp);
            AddButton(body, "\u25BC", "D-pad: down", new Rect(125f, 179f, 32f, 32f), 6f, Dark, GamepadButton.DpadDown);
            AddButton(body, "\u25C0", "D-pad: left", new Rect(93f, 147f, 32f, 32f), 6f, Dark, GamepadButton.DpadLeft);
            AddButton(body, "\u25B6", "D-pad: right", new Rect(157f, 147f, 32f, 32f), 6f, Dark, GamepadButton.DpadRight);

            north = AddButton(body, "", "Goes to the board in a match", new Rect(325f, 15f, 38f, 38f), 19f, Yellow, GamepadButton.North);
            south = AddButton(body, "", "", new Rect(325f, 87f, 38f, 38f), 19f, Green, GamepadButton.South);
            west = AddButton(body, "", "Deletes the last letter while typing", new Rect(289f, 51f, 38f, 38f), 19f, Blue, GamepadButton.West);
            east = AddButton(body, "", "", new Rect(361f, 51f, 38f, 38f), 19f, Red, GamepadButton.East);
            start = AddButton(body, "", "Leaves the match", new Rect(190f, 50f, 40f, 24f), 12f, Dark, GamepadButton.Start);

            AddModelChoice(body);

            note = new Label();
            Shapes.Place(note, new Rect(10f, 248f, 420f, 34f), 0f, Color.clear);
            note.style.unityTextAlign = TextAnchor.UpperCenter;
            note.style.whiteSpace = WhiteSpace.Normal;
            rootVisualElement.Add(note);
            ShowModel();
        }

        private ControllerButton AddButton(VisualElement body, string text, string tooltip, Rect place, float corner, Color color,
            GamepadButton button)
        {
            var added = new ControllerButton(text, tooltip, place, corner, color, isDown =>
            {
                if (isDown) controller?.Press(button);
                else controller?.Release(button);
            });
            body.Add(added);
            return added;
        }

        private void AddModelChoice(VisualElement body)
        {
            List<string> names = ControllerModel.All.Select(model => model.Name).ToList();
            var choice = new DropdownField(names, chosenModel) { tooltip = "The game shows the buttons of this controller" };
            Shapes.Place(choice, new Rect(150f, 12f, 120f, 22f), 0f, Color.clear);
            choice.RegisterValueChangedCallback(_ => Choose(choice.index));
            body.Add(choice);
        }

        private void Choose(int model)
        {
            bool wasConnected = controller != null;
            Disconnect();
            chosenModel = model;
            if (wasConnected) Connect();
            ShowModel();
        }

        private void ShowModel()
        {
            south.text = Model.South;
            east.text = Model.East;
            west.text = Model.West;
            north.text = Model.North;
            start.text = Model.Start;
            south.tooltip = Model.SelectsWithSouth ? "Select" : "Back";
            east.tooltip = Model.SelectsWithSouth ? "Back" : "Select";
            ShowNote();
        }

        private void FollowPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode) Connect();
            else if (change == PlayModeStateChange.ExitingPlayMode) Disconnect();
        }

        private void Connect()
        {
            controller ??= Model.Connect();
            ShowNote();
        }

        private void Disconnect()
        {
            controller?.Dispose();
            controller = null;
            ShowNote();
        }

        private void ShowNote()
        {
            if (note == null) return;

            note.text = controller == null
                ? "Press Play first. Then these buttons work like a real controller."
                : "Drag the stick or click the arrows to move. The game shows what the buttons do.";
        }
    }
}
