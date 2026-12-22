using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TradePropertyRowView : MonoBehaviour
{
    [SerializeField] private Toggle toggle;
    [SerializeField] private Graphic background;
    [SerializeField] private Graphic groupColor;
    [SerializeField] private GameObject checkbox;
    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private TMP_Text noteLabel;

    [Header("Colours")]
    [SerializeField] private Color normalRow = Color.white;
    [SerializeField] private Color chosenRow = Color.green;
    [SerializeField] private Color unavailableRow = Color.gray;
    [SerializeField] private Color normalName = Color.black;
    [SerializeField] private Color unavailableName = Color.gray;
    [SerializeField] private Color normalNote = Color.black;
    [Tooltip("For a mortgage, or for the reason why the property cannot be traded.")]
    [SerializeField] private Color warningNote = Color.red;
    [SerializeField, Range(0f, 1f)] private float unavailableGroupAlpha = 0.5f;

    // The row belongs to no property while it is hidden.
    public PropertyDefinitionSO Property { get; private set; }
    public event Action<PropertyDefinitionSO, bool> Changed;

    private void Awake() => toggle.onValueChanged.AddListener(HandleChange);

    public void Show(TradePropertyOptionModel model)
    {
        Property = model.Property;
        nameLabel.text = model.Name;
        nameLabel.color = model.IsUnavailable ? unavailableName : normalName;
        noteLabel.text = model.Note;
        noteLabel.color = model.HasWarning ? warningNote : normalNote;
        background.color = model.IsUnavailable ? unavailableRow :
            model.Selected && model.Interactable ? chosenRow : normalRow;
        Color group = model.Color;
        group.a = model.IsUnavailable ? unavailableGroupAlpha : 1f;
        groupColor.color = group;
        checkbox.SetActive(model.Interactable);
        toggle.SetIsOnWithoutNotify(model.Selected);
        toggle.interactable = model.Interactable;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        Property = null;
        gameObject.SetActive(false);
    }

    private void HandleChange(bool selected)
    {
        if (Property != null) Changed?.Invoke(Property, selected);
    }

    private void OnDestroy()
    {
        if (toggle != null) toggle.onValueChanged.RemoveListener(HandleChange);
    }
}
