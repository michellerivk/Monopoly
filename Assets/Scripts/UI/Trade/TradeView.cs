using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TradeView : MonoBehaviour, ITradeView
{
    private TMP_Text heading;
    private TMP_Text partner;
    private TMP_Text status;
    private TradeSideView offered;
    private TradeSideView requested;
    private Button entry;
    private readonly Dictionary<TradeAction, Button> buttons = new();
    public event Action<TradeAction> ActionRequested;
    public event Action<bool, string> CashChanged;
    public event Action<PropertyDefinitionSO, bool, bool> PropertySelected;

    public void Initialize(TMP_Text heading, TMP_Text partner, TMP_Text status,
        TradeSideView offered, TradeSideView requested, Button entry)
    {
        this.heading = heading;
        this.partner = partner;
        this.status = status;
        this.offered = offered;
        this.requested = requested;
        this.entry = entry;
        entry.onClick.AddListener(Open);
        offered.CashChanged += HandleOfferedCash;
        requested.CashChanged += HandleRequestedCash;
        offered.PropertySelected += HandleOfferedProperty;
        requested.PropertySelected += HandleRequestedProperty;
    }
    public void AddButton(TradeAction action, Button button)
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
                TradeAction.Accept or TradeAction.Decline or TradeAction.Edit => review,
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
        Button close = buttons[TradeAction.Close];
        close.GetComponentInChildren<TMP_Text>().text = draft ? "CANCEL" : "CONTINUE";
    }
    private void Open()
    {
        if (entry.IsInteractable()) ActionRequested?.Invoke(TradeAction.Open);
    }
    private void HandleOfferedCash(string text) => CashChanged?.Invoke(true, text);
    private void HandleRequestedCash(string text) => CashChanged?.Invoke(false, text);
    private void HandleOfferedProperty(PropertyDefinitionSO property, bool selected) => PropertySelected?.Invoke(property, true, selected);
    private void HandleRequestedProperty(PropertyDefinitionSO property, bool selected) => PropertySelected?.Invoke(property, false, selected);
    private void OnDestroy()
    {
        if (entry != null) entry.onClick.RemoveListener(Open);
        if (offered != null) { offered.CashChanged -= HandleOfferedCash; offered.PropertySelected -= HandleOfferedProperty; }
        if (requested != null) { requested.CashChanged -= HandleRequestedCash; requested.PropertySelected -= HandleRequestedProperty; }
    }
}
