using System;

internal sealed class LocalCommandInput
{
    private readonly GameCommandDispatcher dispatcher;
    private readonly LocalTurnPresentation presentation;

    public LocalCommandInput(GameCommandDispatcher dispatcher, LocalTurnPresentation presentation,
        LocalCommandCatalog catalog)
    {
        this.dispatcher = dispatcher;
        this.presentation = presentation;
        Catalog = catalog;
    }

    internal IGameCommandDispatcher Dispatcher => dispatcher;
    public LocalCommandCatalog Catalog { get; }
    public long Revision => dispatcher.Revision;

    public LocalCommandBinding Bind(PlayerState player, Guid decisionId) =>
        player == null || decisionId == Guid.Empty
            ? null
            : new LocalCommandBinding(this, new GameCommandActor(player.PlayerId), decisionId);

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
