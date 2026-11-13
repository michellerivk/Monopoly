using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PropertyFinanceView : MonoBehaviour
{
    private TextMeshProUGUI heading;
    private TextMeshProUGUI summary;
    private TextMeshProUGUI property;
    private TextMeshProUGUI status;
    private readonly Dictionary<FinanceAction, Button> buttons = new();
    public event Action<FinanceAction> ActionRequested;

    public void Initialize(TextMeshProUGUI heading, TextMeshProUGUI summary,
        TextMeshProUGUI property, TextMeshProUGUI status)
    {
        this.heading = heading;
        this.summary = summary;
        this.property = property;
        this.status = status;
    }

    public void AddButton(FinanceAction action, Button button)
    {
        buttons.Add(action, button);
        button.onClick.AddListener(() => ActionRequested?.Invoke(action));
    }

    public void Render(PropertyFinanceModel model)
    {
        heading.text = model.Heading;
        summary.text = model.Summary;
        property.text = model.Property;
        status.text = model.Status;
        foreach (var pair in buttons)
        {
            pair.Value.interactable = model.Enabled[pair.Key];
            bool debtOnly = pair.Key == FinanceAction.PayDebt || pair.Key == FinanceAction.DeclareBankruptcy;
            pair.Value.gameObject.SetActive(debtOnly ? model.IsDebt : pair.Key != FinanceAction.Close || !model.IsDebt);
        }
    }

    public void SetVisible(bool visible) => gameObject.SetActive(visible);
}
