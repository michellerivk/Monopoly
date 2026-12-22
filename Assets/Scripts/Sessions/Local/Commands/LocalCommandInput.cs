using System;

internal sealed class LocalCommandInput
{
    private readonly GameCommandDispatcher dispatcher;
    private readonly LocalTurnPresentation presentation;
    private readonly Func<IMatchLink> findLink;

    public LocalCommandInput(GameCommandDispatcher dispatcher, LocalTurnPresentation presentation,
        LocalCommandCatalog catalog, Func<IMatchLink> findLink)
    {
        this.dispatcher = dispatcher;
        this.presentation = presentation;
        this.findLink = findLink;
        Catalog = catalog;
    }

    public LocalCommandCatalog Catalog { get; }
    public long Revision => dispatcher.Revision;

    // In a local game everyone shares this computer. Online it can only act for its own player.
    public LocalCommandBinding Bind(PlayerState player, Guid decisionId) =>
        player == null || decisionId == Guid.Empty || (findLink() is IMatchLink link && link.LocalSeat != player.PlayerId)
            ? null
            : new LocalCommandBinding(this, new GameCommandActor(player.PlayerId), decisionId);

    // A guest only asks. The answer and the new state come from the host. A guest can become the host meanwhile.
    internal void Submit(GameCommandActor actor, GameCommand command, Action<GameCommandResult> completed)
    {
        if (findLink() is { IsHost: false } link) link.Send(command, completed);
        else
        {
            GameCommandResult result = Dispatch(actor, command);
            completed?.Invoke(result);
        }
    }

    internal GameCommandResult Dispatch(GameCommandActor actor, GameCommand command)
    {
        GameCommandResult result = default;
        Exception previousFault = dispatcher.Fault;
        Exception previousPublicationFault = dispatcher.PublicationFault;
        presentation.Run(() => result = dispatcher.Dispatch(actor, command));
        if (previousFault == null && dispatcher.Fault != null) UnityEngine.Debug.LogException(dispatcher.Fault);
        if (previousPublicationFault != dispatcher.PublicationFault && dispatcher.PublicationFault != null)
            UnityEngine.Debug.LogException(dispatcher.PublicationFault);
        return result;
    }
}
