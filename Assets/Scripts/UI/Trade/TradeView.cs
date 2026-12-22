using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TradeView : MonoBehaviour, ITradeView
{
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text partner;
    [SerializeField] private TMP_Text status;
    [SerializeField] private TradeSideView offered;
    [SerializeField] private TradeSideView requested;
    [SerializeField] private Button previousPartnerButton;
    [SerializeField] private Button nextPartnerButton;
    [SerializeField] private Button proposeButton;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button declineButton;
    [SerializeField] private Button editButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text closeLabel;
    [SerializeField] private string draftCloseText = "CANCEL";
    [SerializeField] private string resultCloseText = "CONTINUE";

    private Button entry;
    private readonly Dictionary<TradeAction, Button> buttons = new();
    public event Action<TradeAction> ActionRequested;
    public event Action<bool, string> CashChanged;
    public event Action<PropertyDefinitionSO, bool, bool> PropertySelected;

    internal void Initialize(Button entry)
    {
        this.entry = entry;
        entry.onClick.AddListener(Open);
        offered.CashChanged += HandleOfferedCash;
        requested.CashChanged += HandleRequestedCash;
        offered.PropertySelected += HandleOfferedProperty;
        requested.PropertySelected += HandleRequestedProperty;
        BindButton(TradeAction.PreviousPartner, previousPartnerButton);
        BindButton(TradeAction.NextPartner, nextPartnerButton);
        BindButton(TradeAction.Propose, proposeButton);
        BindButton(TradeAction.Accept, acceptButton);
        BindButton(TradeAction.Decline, declineButton);
        BindButton(TradeAction.Edit, editButton);
        BindButton(TradeAction.Close, closeButton);
    }

    private void BindButton(TradeAction action, Button button)
    {
        buttons.Add(action, button);
        button.onClick.AddListener(() => ActionRequested?.Invoke(action));
    }
    public void SetVisible(bool visible) => gameObject.SetActive(visible);
    public void SetEntryInteractable(bool interactable) => entry.interactable = interactable;
    public void Render(TradeModel model)
    {
        heading.text = model.Heading;
        partner.text = model.PartnerText;
        status.text = model.Status;
        bool draft = model.Stage == TradeStage.Draft;
        bool review = model.Stage == TradeStage.Review;
        offered.Render(model.Offered, draft);
        requested.Render(model.Requested, draft);
        foreach (var pair in buttons)
        {
            bool show = pair.Key switch
            {
                TradeAction.PreviousPartner or TradeAction.NextPartner => draft,
                TradeAction.Propose => draft,
                TradeAction.Accept or TradeAction.Decline => review && model.CanAnswer,
                TradeAction.Edit => review && model.CanEdit,
                _ => !review
            };
            pair.Value.gameObject.SetActive(show);
            pair.Value.interactable = pair.Key switch
            {
                TradeAction.PreviousPartner or TradeAction.NextPartner => model.CanChangePartner,
                TradeAction.Propose => model.CanPropose,
                TradeAction.Accept => model.CanAccept,
                _ => true
            };
        }
        closeLabel.text = draft ? draftCloseText : resultCloseText;
    }
    private void Open()
    {
        if (entry.IsInteractable()) ActionRequested?.Invoke(TradeAction.Open);
    }
    private void HandleOfferedCash(string text) => CashChanged?.Invoke(true, text);
    private void HandleRequestedCash(string text) => CashChanged?.Invoke(false, text);
    private void HandleOfferedProperty(PropertyDefinitionSO property, bool selected) => PropertySelected?.Invoke(property, true, selected);
    private void HandleRequestedProperty(PropertyDefinitionSO property, bool selected) => PropertySelected?.Invoke(property, false, selected);
    internal void UnbindEntryButton()
    {
        if (entry != null) entry.onClick.RemoveListener(Open);
        entry = null;
    }

    private void OnDestroy()
    {
        UnbindEntryButton();
        if (offered != null) { offered.CashChanged -= HandleOfferedCash; offered.PropertySelected -= HandleOfferedProperty; }
        if (requested != null) { requested.CashChanged -= HandleRequestedCash; requested.PropertySelected -= HandleRequestedProperty; }
    }
}
