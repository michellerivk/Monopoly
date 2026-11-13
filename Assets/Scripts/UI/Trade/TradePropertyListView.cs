using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed class TradePropertyListView : MonoBehaviour
{
    private readonly Dictionary<PropertyDefinitionSO, TradePropertyRowView> rows = new();
    private readonly TradePropertyRowFactory factory = new();
    private RectTransform content;
    private TMP_Text emptyLabel;
    public event Action<PropertyDefinitionSO, bool> Changed;
    public void Initialize(RectTransform content, TMP_Text emptyLabel)
    {
        this.content = content;
        this.emptyLabel = emptyLabel;
    }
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
                row = factory.Create(content);
                row.Changed += ForwardChange;
                rows.Add(option.Property, row);
            }
            GameplayUIFactory.SetRect(row.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -i * 70f), new Vector2(-8f, 64f));
            row.Render(option);
        }
        content.sizeDelta = new Vector2(0f, options.Count * 70f);
        emptyLabel.gameObject.SetActive(options.Count == 0);
    }
    private void ForwardChange(PropertyDefinitionSO property, bool selected) => Changed?.Invoke(property, selected);
}
