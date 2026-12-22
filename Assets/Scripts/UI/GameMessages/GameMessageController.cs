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
        boardSpaceResolver.Presentation.Notifications.EventPublished += HandleEvent;
        foreach (PawnController pawn in localGameSession.PawnControllers) pawn.PassedGo += HandlePassedGo;
    }

    private void OnDisable()
    {
        if (boardSpaceResolver != null) boardSpaceResolver.Presentation.Notifications.EventPublished -= HandleEvent;
        if (localGameSession != null)
        {
            foreach (PawnController pawn in localGameSession.PawnControllers)
                if (pawn != null) pawn.PassedGo -= HandlePassedGo;
        }

        messageQueue?.Clear();
    }

    // For news that is not part of the match itself.
    internal void ShowNotice(string message) => QueueMessage(message);

    private void HandleEvent(MatchEvent matchEvent)
    {
        string message = Describe(matchEvent);
        if (message != null) QueueMessage(message);
    }

    private string Describe(MatchEvent matchEvent) => matchEvent switch
    {
        PropertyBoughtEvent bought => formatter.PropertyPurchased(Player(bought.PlayerId), Property(bought.SpaceId)),
        RentPaidEvent rent => formatter.RentResolved(Player(rent.PayerId), Player(rent.OwnerId), Property(rent.SpaceId),
            rent.Amount, true),
        TaxPaidEvent tax => formatter.TaxResolved(Player(tax.PlayerId), tax.Amount, true),
        SentToJailEvent jailed => formatter.SentToJail(Player(jailed.PlayerId)),
        LeftJailEvent left => left.Exit switch
        {
            JailExit.Doubles => formatter.LeftJailByDoubles(Player(left.PlayerId)),
            JailExit.Fine => formatter.JailFineResolved(Player(left.PlayerId), left.FinePaid, true),
            JailExit.Card => formatter.JailCardUsed(Player(left.PlayerId)),
            _ => null
        },
        JailRollFailedEvent failed => formatter.JailRollFailed(Player(failed.PlayerId), failed.TurnsRemaining),
        BankruptcySettledEvent bankruptcy => BankruptcyMessageFormatter.Format(Player(bankruptcy.DebtorId),
            bankruptcy.CreditorId is int creditor ? Player(creditor) : null),
        _ => null
    };

    private PlayerState Player(int playerId) => localGameSession.PawnControllers[playerId].PlayerState;

    private PropertyDefinitionSO Property(string spaceId) => boardSpaceResolver.FindProperty(spaceId);

    private void HandlePassedGo(PlayerState player, int amount) =>
        messageQueue.Enqueue(formatter.PassedGo(player, amount));

    private void QueueMessage(string message) => boardSpaceResolver.Presentation.Show(() =>
    {
        if (isActiveAndEnabled) messageQueue.Enqueue(message);
    });
}
