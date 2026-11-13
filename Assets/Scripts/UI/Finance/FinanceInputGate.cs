using UnityEngine;
using UnityEngine.EventSystems;

public sealed class FinanceInputGate : IGameplayModalInput
{
    private readonly CanvasGroup[] canvases;
    private readonly Behaviour boardInteraction;
    private readonly bool[] wasInteractable;
    private bool wasEnabled;
    private bool blocked;

    public FinanceInputGate(CanvasGroup[] canvases, Behaviour boardInteraction)
    {
        this.canvases = canvases;
        this.boardInteraction = boardInteraction;
        wasInteractable = new bool[canvases.Length];
    }

    public void SetBlocked(bool value, bool gameOver)
    {
        if (blocked == value) return;
        blocked = value;
        for (int i = 0; i < canvases.Length; i++)
        {
            if (value) wasInteractable[i] = canvases[i].interactable;
            canvases[i].interactable = !value && !gameOver && wasInteractable[i];
        }
        if (value) wasEnabled = boardInteraction.enabled;
        boardInteraction.enabled = !value && !gameOver && wasEnabled;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
