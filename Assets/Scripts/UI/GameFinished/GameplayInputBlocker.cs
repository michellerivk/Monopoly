using System;
using UnityEngine;

public sealed class GameplayInputBlocker : MonoBehaviour
{
    [SerializeField] private CanvasGroup[] gameplayCanvases;
    [SerializeField] private Behaviour[] interactionControllers;

    public void Block()
    {
        foreach (CanvasGroup canvas in gameplayCanvases)
        {
            canvas.interactable = false;
            canvas.blocksRaycasts = false;
        }

        foreach (Behaviour controller in interactionControllers)
        {
            controller.enabled = false;
        }
    }

    private void Awake()
    {
        if (gameplayCanvases == null || interactionControllers == null)
        {
            throw new InvalidOperationException($"{name}'s gameplay input references are incomplete.");
        }

        foreach (CanvasGroup canvas in gameplayCanvases)
        {
            if (canvas == null)
            {
                throw new InvalidOperationException($"{name} has an unassigned gameplay canvas.");
            }
        }

        foreach (Behaviour controller in interactionControllers)
        {
            if (controller == null)
            {
                throw new InvalidOperationException($"{name} has an unassigned interaction controller.");
            }
        }
    }
}
