using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class LocalTradeCommandHandler : IGameCommandHandler
{
    private readonly TurnController turns;
    private readonly LocalCommandCatalog catalog;
    private readonly LocalMatchNotifications notifications;
    private readonly ITradeService service;
    private TradeOfferSession session;

    public LocalTradeCommandHandler(TurnController turns, LocalCommandCatalog catalog,
        ITradeService service, LocalMatchNotifications notifications)
    {
        this.turns = turns;
        this.catalog = catalog;
        this.service = service;
        this.notifications = notifications;
    }

    public IReadOnlyList<GameCommandKind> Kinds { get; } = new[]
    {
        GameCommandKind.OpenTrade, GameCommandKind.ProposeTrade, GameCommandKind.EditTrade,
        GameCommandKind.CancelTrade, GameCommandKind.AcceptTrade, GameCommandKind.DeclineTrade
    };

    public bool IsTrading => turns.LogicalPhase == LogicalTurnPhase.Trading;
    public ITradeOfferReader Current => session;
    public PlayerState Proposer { get; private set; }
    public Guid DecisionId { get; private set; }
    public event Action Changed;

    public TradeSnapshot Capture(LocalMatchContentCatalog content)
    {
        if (session == null) return null;
        TradeOffer offer = session.Offer;
        return new TradeSnapshot(Proposer.PlayerId, offer?.Recipient.PlayerId, DecisionId, session.Stage,
            offer?.OfferedCash ?? 0, offer?.RequestedCash ?? 0,
            offer?.OfferedProperties.Select(content.IdOf) ?? Array.Empty<string>(),
            offer?.RequestedProperties.Select(content.IdOf) ?? Array.Empty<string>());
    }

    public void Restore(TradeSnapshot snapshot, LocalMatchContentCatalog content)
    {
        Clear();
        if (snapshot == null) return;
        Proposer = catalog.FindPlayer(snapshot.ProposerId);
        DecisionId = snapshot.DecisionId;
        TradeOffer offer = snapshot.RecipientId is int recipient
            ? new TradeOffer(Proposer, catalog.FindPlayer(recipient), snapshot.OfferedCash, snapshot.RequestedCash,
                snapshot.OfferedProperties.Select(content.Find<PropertyDefinitionSO>),
                snapshot.RequestedProperties.Select(content.Find<PropertyDefinitionSO>))
            : null;
        session = TradeOfferSession.Restore(service, snapshot.Stage, offer);
    }

    public void AnnounceRestored() => notifications.Notify(Changed);

    // The host also carries out the moves of its guests, so every accepted move is announced.
    public GameCommandStatus Execute(GameCommandActor actor, GameCommand command)
    {
        GameCommandStatus status = Apply(actor, command);
        if (status == GameCommandStatus.Accepted) notifications.Notify(Changed);
        return status;
    }

    private GameCommandStatus Apply(GameCommandActor actor, GameCommand command)
    {
        if (command.Kind == GameCommandKind.OpenTrade) return Open(actor, command);
        if (turns.LogicalPhase != LogicalTurnPhase.Trading) return GameCommandStatus.WrongPhase;
        if (session == null || command.DecisionId != DecisionId) return GameCommandStatus.InvalidDecision;

        if (command.Kind is GameCommandKind.AcceptTrade or GameCommandKind.DeclineTrade)
            return Review(actor, command.Kind);

        if (Proposer.PlayerId != actor.SeatId || Proposer.IsBankrupt) return GameCommandStatus.WrongActor;
        return command.Kind switch
        {
            GameCommandKind.ProposeTrade => Propose(command.Trade),
            GameCommandKind.EditTrade => Edit(),
            GameCommandKind.CancelTrade => Cancel(),
            _ => GameCommandStatus.UnknownCommand
        };
    }

    private GameCommandStatus Open(GameCommandActor actor, GameCommand command)
    {
        if (turns.LogicalPhase is not (LogicalTurnPhase.WaitingForRoll or LogicalTurnPhase.WaitingForEndTurn))
            return GameCommandStatus.WrongPhase;
        if (command.DecisionId != turns.CommandWindow) return GameCommandStatus.InvalidDecision;
        PlayerState player = turns.ActivePlayer;
        if (player == null || player.PlayerId != actor.SeatId || player.IsBankrupt)
            return GameCommandStatus.WrongActor;
        if (!turns.ApplyBeginTrade()) return GameCommandStatus.RuleRejected;

        session = new TradeOfferSession(service);
        Proposer = player;
        DecisionId = Guid.NewGuid();
        return GameCommandStatus.Accepted;
    }

    private GameCommandStatus Propose(TradeCommandTerms terms)
    {
        PlayerState recipient = catalog.FindPlayer(terms.TargetSeat);
        PropertyDefinitionSO[] offered = terms.OfferedProperties.Select(catalog.FindProperty).ToArray();
        PropertyDefinitionSO[] requested = terms.RequestedProperties.Select(catalog.FindProperty).ToArray();
        if (recipient == null || offered.Any(property => property == null) || requested.Any(property => property == null))
            return GameCommandStatus.InvalidTarget;

        TradeOffer offer = new(Proposer, recipient, terms.OfferedCash, terms.RequestedCash, offered, requested);
        if (!session.Propose(offer).IsAllowed) return GameCommandStatus.RuleRejected;
        DecisionId = Guid.NewGuid();
        notifications.Record(new TradeOfferedEvent(Proposer.PlayerId, recipient.PlayerId));
        return GameCommandStatus.Accepted;
    }

    private GameCommandStatus Review(GameCommandActor actor, GameCommandKind kind)
    {
        if (session.Stage != TradeStage.Review) return GameCommandStatus.WrongPhase;
        PlayerState recipient = session.Offer.Recipient;
        if (recipient.PlayerId != actor.SeatId || recipient.IsBankrupt) return GameCommandStatus.WrongActor;

        bool accepted = kind == GameCommandKind.AcceptTrade
            ? session.Accept(recipient).IsAllowed
            : session.Decline(recipient);
        if (!accepted) return GameCommandStatus.RuleRejected;

        DecisionId = Guid.Empty;
        notifications.Record(new TradeAnsweredEvent(Proposer.PlayerId, recipient.PlayerId, kind == GameCommandKind.AcceptTrade));
        turns.EndTrade();
        return GameCommandStatus.Accepted;
    }

    private GameCommandStatus Edit()
    {
        if (!session.Edit()) return GameCommandStatus.RuleRejected;
        DecisionId = Guid.NewGuid();
        return GameCommandStatus.Accepted;
    }

    private GameCommandStatus Cancel()
    {
        Clear();
        turns.EndTrade();
        return GameCommandStatus.Accepted;
    }

    public void CancelForDebt()
    {
        if (session != null) Cancel();
    }

    private void Clear()
    {
        session = null;
        Proposer = null;
        DecisionId = Guid.Empty;
    }
}
