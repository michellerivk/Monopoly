using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Fills the rows that are placed in the window and hides the ones it does not need.</summary>
public sealed class TradePropertyListView : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private TMP_Text emptyLabel;
    [Tooltip("One row for each property a player can own.")]
    [SerializeField] private TradePropertyRowView[] rows;

    public event Action<PropertyDefinitionSO, bool> Changed;

    private void Awake()
    {
        foreach (TradePropertyRowView row in rows) row.Changed += ForwardChange;
    }

    private void OnEnable() => scroll.content.anchoredPosition = Vector2.zero;

    public void Render(IReadOnlyList<TradePropertyOptionModel> options, string emptyText)
    {
        if (options.Count > rows.Length)
            throw new InvalidOperationException($"{name} has {rows.Length} rows for {options.Count} properties.");

        for (int i = 0; i < rows.Length; i++)
        {
            if (i < options.Count) rows[i].Show(options[i]);
            else rows[i].Hide();
        }
        emptyLabel.text = emptyText;
        emptyLabel.gameObject.SetActive(options.Count == 0);
    }

    private void ForwardChange(PropertyDefinitionSO property, bool selected) => Changed?.Invoke(property, selected);

    private void OnDestroy()
    {
        foreach (TradePropertyRowView row in rows)
            if (row != null) row.Changed -= ForwardChange;
    }
}
