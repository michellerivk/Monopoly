using System;
using TMPro;
using UnityEngine;

public sealed class TradeSideView : MonoBehaviour
{
    private TMP_Text playerName;
    private TMP_Text balance;
    private TMP_Text cashLabel;
    private TMP_InputField cashInput;
    private TradePropertyListView properties;
    public event Action<string> CashChanged;
    public event Action<PropertyDefinitionSO, bool> PropertySelected;
    public void Initialize(TMP_Text playerName, TMP_Text balance, TMP_Text cashLabel,
        TMP_InputField cashInput, TradePropertyListView properties)
    {
        this.playerName = playerName;
        this.balance = balance;
        this.cashLabel = cashLabel;
        this.cashInput = cashInput;
        this.properties = properties;
        cashInput.onValueChanged.AddListener(HandleCash);
        properties.Changed += HandleProperty;
    }
    public void Render(TradeSideModel model, bool editing)
    {
        playerName.text = model.PlayerName;
        balance.text = model.BalanceText;
        cashLabel.text = model.CashLabel;
        cashInput.SetTextWithoutNotify(model.CashText);
        cashInput.interactable = editing;
        properties.Render(model.Properties);
    }
    private void HandleCash(string text) => CashChanged?.Invoke(text);
    private void HandleProperty(PropertyDefinitionSO property, bool selected) => PropertySelected?.Invoke(property, selected);
    private void OnDestroy()
    {
        if (cashInput != null) cashInput.onValueChanged.RemoveListener(HandleCash);
        if (properties != null) properties.Changed -= HandleProperty;
    }
}
