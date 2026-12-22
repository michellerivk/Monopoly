using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TradeSideView : MonoBehaviour
{
    [SerializeField] private TMP_Text title;
    [Tooltip("Takes the colour of the player's pawn.")]
    [SerializeField] private Graphic pawn;
    [SerializeField] private TMP_InputField cashInput;
    [Tooltip("Shows the cash once the offer has been sent.")]
    [SerializeField] private TMP_Text cashAmount;
    [SerializeField] private TMP_Text balance;
    [SerializeField] private TMP_Text chosen;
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
        title.text = model.Title;
        pawn.color = model.PlayerColor;
        balance.text = model.BalanceText;
        chosen.text = model.ChosenText;
        cashAmount.text = model.CashAmount;
        cashAmount.gameObject.SetActive(!editing);
        cashInput.SetTextWithoutNotify(model.CashText);
        cashInput.interactable = editing;
        cashInput.gameObject.SetActive(editing);
        properties.Render(model.Properties, model.EmptyText);
    }

    private void HandleCash(string text) => CashChanged?.Invoke(text);
    private void HandleProperty(PropertyDefinitionSO property, bool selected) => PropertySelected?.Invoke(property, selected);

    private void OnDestroy()
    {
        if (cashInput != null) cashInput.onValueChanged.RemoveListener(HandleCash);
        if (properties != null) properties.Changed -= HandleProperty;
    }
}
