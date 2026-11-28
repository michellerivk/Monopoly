using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LocalCheckpointControls : MonoBehaviour
{
    private LocalCheckpointCoordinator checkpoints;
    private Func<MatchSnapshot> captureSnapshot;
    private TMP_Text status;

    internal static void Create(Transform parent, Func<MatchSnapshot> captureSnapshot, string restoreNotice,
        LocalCheckpointCoordinator checkpoints)
    {
        GameObject root = GameplayUIFactory.CreateObject("Local Save Canvas", parent,
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<LocalCheckpointControls>().Initialize(captureSnapshot, restoreNotice, checkpoints);
    }

    private void Initialize(Func<MatchSnapshot> capture, string restoreNotice, LocalCheckpointCoordinator coordinator)
    {
        captureSnapshot = capture;
        checkpoints = coordinator;
        Vector2 topRight = new(1f, 1f);
        Button saveButton = GameplayUIFactory.CreateButton("Save Local Game", transform, new Color(0.14f, 0.38f, 0.53f));
        GameplayUIFactory.SetRect(saveButton.GetComponent<RectTransform>(), topRight, topRight, topRight,
            new Vector2(-24f, -24f), new Vector2(210f, 48f));
        TMP_Text label = GameplayUIFactory.CreateText("Label", saveButton.transform, "SAVE LOCAL GAME", 19f, Color.white);
        GameplayUIFactory.SetRect(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-12f, 0f));
        label.raycastTarget = false;
        saveButton.onClick.AddListener(Save);

        status = GameplayUIFactory.CreateText("Checkpoint Status", transform, restoreNotice ?? string.Empty,
            17f, Color.white);
        status.alignment = TextAlignmentOptions.TopRight;
        status.richText = false;
        status.raycastTarget = false;
        GameplayUIFactory.SetRect(status.rectTransform, topRight, topRight, topRight,
            new Vector2(-24f, -80f), new Vector2(420f, 58f));
    }

    private void Save()
    {
        CheckpointSaveResult result = checkpoints.Save(captureSnapshot);
        status.text = result.Message;
    }
}
