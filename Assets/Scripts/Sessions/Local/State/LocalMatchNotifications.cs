using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class LocalMatchNotifications : IMatchNotifications
{
    private List<Action> pending;

    public bool IsBuffering => pending != null;

    public void Begin()
    {
        if (IsBuffering) throw new InvalidOperationException("Match notifications are already buffered.");
        pending = new List<Action>();
    }

    public void Post(Action notification) => Schedule(() => Invoke(notification));

    public void Schedule(Action operation)
    {
        if (IsBuffering) pending.Add(operation);
        else operation();
    }

    public void Discard() => pending = null;

    public void Publish()
    {
        List<Action> notifications = pending;
        pending = null;
        foreach (Action notification in notifications) Invoke(notification);
    }

    private static void Invoke(Action notification)
    {
        try { notification(); }
        catch (Exception error) { Debug.LogException(error); }
    }
}
