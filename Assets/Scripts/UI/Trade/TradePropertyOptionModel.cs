using UnityEngine;

public sealed class TradePropertyOptionModel
{
    public PropertyDefinitionSO Property { get; }
    public string Name => Property.DisplayName;
    public Color Color => Property.PropertyColor;
    public string Note { get; set; }
    public bool HasWarning { get; set; }
    public bool Selected { get; set; }
    public bool Interactable { get; set; }
    public bool IsUnavailable { get; set; }

    public TradePropertyOptionModel(PropertyDefinitionSO property) => Property = property;
}
