using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TradePropertyRowView : MonoBehaviour
{
    private Toggle toggle;
    private TMP_Text label;
    private Image stripe;
    public PropertyDefinitionSO Property { get; private set; }
    public event Action<PropertyDefinitionSO, bool> Changed;
    public void Initialize(Toggle toggle, TMP_Text label, Image stripe)
    {
        this.toggle = toggle;
        this.label = label;
        this.stripe = stripe;
        toggle.onValueChanged.AddListener(HandleChange);
    }
    public void Render(TradePropertyOptionModel model)
    {
        Property = model.Property;
        gameObject.name = "Trade Property " + model.Property.name;
        label.text = model.Label;
        label.color = model.Interactable || model.Selected ? Color.white : new Color(0.60f, 0.63f, 0.68f);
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
