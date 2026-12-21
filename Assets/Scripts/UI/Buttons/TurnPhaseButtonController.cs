using System;
using UnityEngine;
using UnityEngine.UI;

public abstract class TurnPhaseButtonController : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TurnController turnController;

    protected TurnController TurnController => turnController;
    protected abstract TurnPhase InteractablePhase { get; }

    protected virtual void Awake()
    {
        if (button == null)
        {
            throw new InvalidOperationException(
                $"{name}'s {GetType().Name} has no Button assigned.");
        }

        if (turnController == null)
        {
            throw new InvalidOperationException(
                $"{name}'s {GetType().Name} has no TurnController assigned.");
        }
    }

    protected virtual void OnEnable()
    {
        turnController.OnPhaseChanged += HandlePhaseChanged;
        button.onClick.AddListener(ExecuteCommand);
        HandlePhaseChanged(turnController.Phase);
    }

    protected virtual void OnDisable()
    {
        if (turnController != null)
        {
            turnController.OnPhaseChanged -= HandlePhaseChanged;
        }

        if (button != null)
        {
            button.onClick.RemoveListener(ExecuteCommand);
        }
    }

    protected abstract void ExecuteCommand();

    private void HandlePhaseChanged(TurnPhase phase)
    {
        button.interactable = phase == InteractablePhase && turnController.CanAct;
    }
}
