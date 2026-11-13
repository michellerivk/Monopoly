using UnityEngine;

public sealed class TradePropertyOptionModel
{
    public PropertyDefinitionSO Property { get; }
    public string Label { get; }
    public bool Selected { get; }
    public bool Interactable { get; }
    public Color Color { get; }
    public TradePropertyOptionModel(PropertyDefinitionSO property, string label, bool selected, bool interactable)
    {
        Property = property;
        Label = label;
        Selected = selected;
        Interactable = interactable;
        Color = property.PropertyColor;
    }
}
