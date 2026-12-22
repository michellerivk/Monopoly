using System;
using GameControls;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class OnlineLobbyView : MonoBehaviour
{
    [SerializeField] private OnlineLobbySettingsSO settings;
    [SerializeField] private GameObject roomForm;
    [SerializeField] private GameObject connectedRoom;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private OnlineRegionPicker region;
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_Text roomInfo;
    [SerializeField] private TMP_InputField roomCode;
    [SerializeField] private TMP_InputField roomNameInput;
    [SerializeField] private OnlineLobbyPlayerRow[] rosterRows;
    [SerializeField] private PawnChoiceDialog pawnDialog;
    [SerializeField] private Button submitButton;
    [SerializeField] private TMP_Text submitLabel;
    [SerializeField] private Button leaveButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private ControlArea controls;

    internal event Action PrimaryRequested;
    internal event Action LeaveRequested;
    internal event Action PawnRequested;
    internal event Action<string> KickRequested;
    internal event Action<string> NameChanged;

    internal OnlineLobbySettingsSO Settings => settings;
    internal string PlayerName => nameInput.text;
    internal string EnteredCode => codeInput.text;
    internal PhotonRegion SelectedRegion => region.SelectedRegion;
    internal PawnChoiceDialog PawnDialog => pawnDialog;

    private void Awake()
    {
        submitButton.onClick.AddListener(() => PrimaryRequested?.Invoke());
        leaveButton.onClick.AddListener(() => LeaveRequested?.Invoke());
        closeButton.onClick.AddListener(() => LeaveRequested?.Invoke());
        roomNameInput.onEndEdit.AddListener(value => NameChanged?.Invoke(value));
        foreach (OnlineLobbyPlayerRow row in rosterRows)
        {
            row.PawnRequested += () => PawnRequested?.Invoke();
            row.KickRequested += key => KickRequested?.Invoke(key);
        }
    }

    internal void Open(string code, PhotonRegion lastRegion)
    {
        codeInput.SetTextWithoutNotify(code ?? string.Empty);
        region.Select(lastRegion);
        gameObject.SetActive(true);
    }

    internal void Close()
    {
        pawnDialog.Hide();
        gameObject.SetActive(false);
    }

    internal void Render(OnlineLobbyModel model)
    {
        heading.text = model.Heading;
        status.text = model.Status;
        submitLabel.text = model.PrimaryText;
        submitButton.interactable = model.CanUsePrimary;
        closeButton.interactable = !model.Busy;
        leaveButton.interactable = !model.Busy;
        leaveButton.gameObject.SetActive(model.InRoom);
        roomForm.SetActive(!model.InRoom);
        connectedRoom.SetActive(model.InRoom);
        // Leaving a room is only possible with its button, not by pressing Back once too often.
        controls.CanGoBack = !model.InRoom;

        if (model.InRoom) RenderRoom(model);
        else RenderForm(model);
    }

    private void RenderForm(OnlineLobbyModel model)
    {
        pawnDialog.Hide();
        codeInput.gameObject.SetActive(model.Joining);
        region.SetInteractable(!model.Busy);
        nameInput.interactable = !model.Busy;
        codeInput.interactable = !model.Busy;
    }

    private void RenderRoom(OnlineLobbyModel model)
    {
        roomInfo.text = $"Room code · {model.RegionName}";
        if (roomCode.text != model.Code) roomCode.SetTextWithoutNotify(model.Code);
        for (int index = 0; index < rosterRows.Length; index++)
            rosterRows[index].Render(index < model.Rows.Count ? model.Rows[index] : null);

        if (!model.CanEditName) pawnDialog.Hide();
        roomNameInput.interactable = model.CanEditName;
        // Never overwrite a name while its owner is typing.
        if (!roomNameInput.isFocused) roomNameInput.SetTextWithoutNotify(model.LocalName);
    }
}
