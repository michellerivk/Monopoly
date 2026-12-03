using System;
using TMPro;
using UnityEngine;

public sealed class TradeSideView : MonoBehaviour
{
    [SerializeField] private TMP_Text playerName;
    [SerializeField] private TMP_Text balance;
    [SerializeField] private TMP_InputField cashInput;
    [SerializeField] private TradePropertyListView properties;

    public event Action<string> CashChanged;
    public event Action<PropertyDefinitionSO, bool> PropertySelected;

    private void Awake()
    {
        cashInput.onValueChanged.AddListener(HandleCash);
        properties.Changed += HandleProperty;
    }
    public void Render(TradeSideModel model, bool editing)
    {
        playerName.text = model.PlayerName;
        balance.text = model.BalanceText;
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
