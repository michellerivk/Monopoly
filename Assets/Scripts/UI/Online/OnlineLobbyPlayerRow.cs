using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class OnlineLobbyPlayerRow : MonoBehaviour
{
    [SerializeField] private TMP_Text displayNameLabel;
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private GameObject readyTick;
    [SerializeField] private Button pawnButton;
    [SerializeField] private Image pawnPreview;
    [SerializeField] private Button kickButton;

    private string playerKey;

    internal event Action PawnRequested;
    internal event Action<string> KickRequested;

    private void OnEnable()
    {
        pawnButton.onClick.AddListener(RequestPawn);
        kickButton.onClick.AddListener(RequestKick);
    }

    private void OnDisable()
    {
        pawnButton.onClick.RemoveListener(RequestPawn);
        kickButton.onClick.RemoveListener(RequestKick);
    }

    internal void Render(OnlineLobbyRowModel model)
    {
        gameObject.SetActive(model != null);
        if (model == null) return;

        playerKey = model.Key;
        displayNameLabel.text = model.Name;
        statusLabel.text = model.Status;
        readyTick.SetActive(model.IsReady);
        pawnButton.interactable = model.CanChoosePawn;
        pawnPreview.enabled = model.Pawn != null;
        if (model.Pawn != null)
        {
            pawnPreview.sprite = model.Pawn.PreviewSprite;
            pawnPreview.color = model.Pawn.PreviewColor;
        }

        kickButton.gameObject.SetActive(model.CanKick);
    }

    private void RequestPawn() => PawnRequested?.Invoke();
    private void RequestKick() => KickRequested?.Invoke(playerKey);
}
