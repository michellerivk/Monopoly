using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed class TradePropertyListView : MonoBehaviour
{
    [SerializeField] private RectTransform content;
    [SerializeField] private TMP_Text emptyLabel;
    [SerializeField] private TradePropertyRowView rowPrefab;

    private readonly Dictionary<PropertyDefinitionSO, TradePropertyRowView> rows = new();

    public event Action<PropertyDefinitionSO, bool> Changed;

    public void Render(IReadOnlyList<TradePropertyOptionModel> options)
    {
        HashSet<PropertyDefinitionSO> desired = new(options.Select(option => option.Property));
        foreach (PropertyDefinitionSO property in rows.Keys.Where(property => !desired.Contains(property)).ToArray())
        {
            TradePropertyRowView row = rows[property];
            row.Changed -= ForwardChange;
            row.gameObject.SetActive(false);
            row.transform.SetParent(null, false);
            Destroy(row.gameObject);
            rows.Remove(property);
        }
        for (int i = 0; i < options.Count; i++)
        {
            TradePropertyOptionModel option = options[i];
            if (!rows.TryGetValue(option.Property, out TradePropertyRowView row))
            {
                row = Instantiate(rowPrefab, content);
                row.Changed += ForwardChange;
                rows.Add(option.Property, row);
            }
            row.transform.SetSiblingIndex(i);
            row.Render(option);
        }
        emptyLabel.gameObject.SetActive(options.Count == 0);
    }
    private void ForwardChange(PropertyDefinitionSO property, bool selected) => Changed?.Invoke(property, selected);
}
