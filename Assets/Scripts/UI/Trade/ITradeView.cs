using System;

public interface ITradeView
{
    event Action<TradeAction> ActionRequested;
    event Action<bool, string> CashChanged;
    event Action<PropertyDefinitionSO, bool, bool> PropertySelected;
    void Render(TradeModel model);
    void SetVisible(bool visible);
    void SetEntryInteractable(bool interactable);
}
