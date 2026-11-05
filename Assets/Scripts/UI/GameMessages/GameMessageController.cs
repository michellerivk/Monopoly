using System;
using UnityEngine;

public sealed class GameMessageController : MonoBehaviour
{
    [SerializeField] private RectTransform canvasRoot;
    [SerializeField] private BoardSpaceResolver boardSpaceResolver;
    [SerializeField] private TurnController turnController;
    [SerializeField] private LocalGameSession localGameSession;
    [SerializeField, Min(0.25f)] private float displaySeconds = 2.35f;
    [SerializeField, Min(0.05f)] private float fadeSeconds = 0.35f;

    private IGameMessageFormatter formatter;
    private IGameMessageQueue messageQueue;

    private void Awake()
    {
        if (canvasRoot == null)
        {
            throw new InvalidOperationException($"{name} has no HUD canvas assigned.");
        }

        if (boardSpaceResolver == null || turnController == null || localGameSession == null)
        {
            throw new InvalidOperationException($"{name}'s message dependencies are incomplete.");
        }

        IGameMessageViewFactory viewFactory = new GameMessageViewFactory();
        IGameMessageView view = viewFactory.Create(canvasRoot);
        GameMessageQueue queue = gameObject.AddComponent<GameMessageQueue>();
        queue.Initialize(view, displaySeconds, fadeSeconds);
        messageQueue = queue;
        formatter = new GameMessageFormatter();
    }

    private void OnEnable()
    {
        boardSpaceResolver.PropertyPurchased += HandlePropertyPurchased;
        boardSpaceResolver.RentResolved += HandleRentResolved;
        boardSpaceResolver.TaxResolved += HandleTaxResolved;
        boardSpaceResolver.SentToJail += HandleSentToJail;
        turnController.LeftJailByDoubles += HandleLeftJailByDoubles;
        turnController.JailRollFailed += HandleJailRollFailed;
        turnController.JailFineResolved += HandleJailFineResolved;

        foreach (PawnController pawn in localGameSession.PawnControllers)
        {
            pawn.PassedGo += HandlePassedGo;
        }
    }

    private void OnDisable()
    {
        if (boardSpaceResolver != null)
        {
            boardSpaceResolver.PropertyPurchased -= HandlePropertyPurchased;
            boardSpaceResolver.RentResolved -= HandleRentResolved;
            boardSpaceResolver.TaxResolved -= HandleTaxResolved;
            boardSpaceResolver.SentToJail -= HandleSentToJail;
        }

        if (turnController != null)
        {
            turnController.LeftJailByDoubles -= HandleLeftJailByDoubles;
            turnController.JailRollFailed -= HandleJailRollFailed;
            turnController.JailFineResolved -= HandleJailFineResolved;
        }

        if (localGameSession != null)
        {
            foreach (PawnController pawn in localGameSession.PawnControllers)
            {
                if (pawn != null)
                {
                    pawn.PassedGo -= HandlePassedGo;
                }
            }
        }

        messageQueue?.Clear();
    }

    private void HandlePropertyPurchased(PlayerState buyer, PropertyDefinitionSO property)
    {
        messageQueue.Enqueue(formatter.PropertyPurchased(buyer, property));
    }

    private void HandleRentResolved(
        PlayerState payer,
        PlayerState owner,
        PropertyDefinitionSO property,
        int amount,
        bool paid)
    {
        messageQueue.Enqueue(
            formatter.RentResolved(payer, owner, property, amount, paid));
    }

    private void HandleTaxResolved(PlayerState player, int amount, bool paid)
    {
        messageQueue.Enqueue(formatter.TaxResolved(player, amount, paid));
    }

    private void HandleSentToJail(PlayerState player)
    {
        messageQueue.Enqueue(formatter.SentToJail(player));
    }

    private void HandleLeftJailByDoubles(PlayerState player)
    {
        messageQueue.Enqueue(formatter.LeftJailByDoubles(player));
    }

    private void HandleJailRollFailed(PlayerState player, int turnsRemaining)
    {
        messageQueue.Enqueue(formatter.JailRollFailed(player, turnsRemaining));
    }

    private void HandleJailFineResolved(PlayerState player, int amount, bool paid)
    {
        messageQueue.Enqueue(formatter.JailFineResolved(player, amount, paid));
    }

    private void HandlePassedGo(PlayerState player, int amount)
    {
        messageQueue.Enqueue(formatter.PassedGo(player, amount));
    }
}
