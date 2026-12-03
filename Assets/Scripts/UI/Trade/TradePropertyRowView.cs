using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TradePropertyRowView : MonoBehaviour
{
    [SerializeField] private Toggle toggle;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Image stripe;
    [SerializeField] private Color availableLabelColor = Color.white;
    [SerializeField] private Color unavailableLabelColor = new(0.60f, 0.63f, 0.68f);

    public PropertyDefinitionSO Property { get; private set; }
    public event Action<PropertyDefinitionSO, bool> Changed;

    private void Awake() => toggle.onValueChanged.AddListener(HandleChange);

    public void Render(TradePropertyOptionModel model)
    {
        Property = model.Property;
        gameObject.name = "Trade Property " + model.Property.name;
        label.text = model.Label;
        label.color = model.Interactable || model.Selected ? availableLabelColor : unavailableLabelColor;
        stripe.color = model.Color;
        toggle.SetIsOnWithoutNotify(model.Selected);
        toggle.interactable = model.Interactable;
    }
    private void HandleChange(bool selected) => Changed?.Invoke(Property, selected);
    private void OnDestroy()
    {
        if (toggle != null) toggle.onValueChanged.RemoveListener(HandleChange);
    }
}
