using System;

internal sealed class LocalCommandTransaction : ICommandTransaction
{
    private readonly Func<LocalMatchMemento> capture;
    private readonly Action<LocalMatchMemento> restore;
    private readonly LocalTurnPresentation presentation;
    private LocalMatchMemento prior;

    public LocalCommandTransaction(Func<LocalMatchMemento> capture, Action<LocalMatchMemento> restore,
        LocalTurnPresentation presentation)
    {
        this.capture = capture;
        this.restore = restore;
        this.presentation = presentation;
    }

    public void Begin()
    {
        prior = capture();
        presentation.Notifications.Begin();
    }

    public void Rollback()
    {
        presentation.Notifications.Discard();
        if (prior == null) return;

        LocalMatchMemento memento = prior;
        prior = null;
        UnityEngine.Random.state = memento.RandomState;
        restore(memento);
    }

    public void Publish()
    {
        prior = null;
        presentation.Run(presentation.Notifications.Publish);
    }
}
