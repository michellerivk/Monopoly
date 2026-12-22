using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PropertyFinanceView : MonoBehaviour
{
    [Serializable]
    private struct ActionButton
    {
        public FinanceAction action;
        public Button button;
    }

    [SerializeField] private TextMeshProUGUI heading;
    [SerializeField] private TextMeshProUGUI summary;
    [SerializeField] private TextMeshProUGUI property;
    [SerializeField] private TextMeshProUGUI status;
    [SerializeField] private ActionButton[] actionButtons;

    public event Action<FinanceAction> ActionRequested;

    private void Awake()
    {
        foreach (ActionButton entry in actionButtons)
        {
            FinanceAction action = entry.action;
            entry.button.onClick.AddListener(() => ActionRequested?.Invoke(action));
        }
    }

    public void Render(PropertyFinanceModel model)
    {
        heading.text = model.Heading;
        summary.text = model.Summary;
        property.text = model.Property;
        status.text = model.Status;
        foreach (ActionButton entry in actionButtons)
        {
            entry.button.interactable = model.Enabled[entry.action];
            bool debtOnly = entry.action == FinanceAction.PayDebt || entry.action == FinanceAction.DeclareBankruptcy;
            entry.button.gameObject.SetActive(debtOnly ? model.IsDebt : entry.action != FinanceAction.Close || !model.IsDebt);
        }
    }

    public void SetVisible(bool visible) => gameObject.SetActive(visible);
}
