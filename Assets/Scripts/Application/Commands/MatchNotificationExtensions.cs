using System;

public static class MatchNotificationExtensions
{
    public static void Notify(this IMatchNotifications target, Action handlers) =>
        target.Notify(handlers, handler => handler());

    public static void Notify<T>(this IMatchNotifications target, T handlers, Action<T> invoke) where T : Delegate
    {
        if (handlers == null) return;
        if (target == null)
        {
            invoke(handlers);
            return;
        }

        foreach (Delegate subscriber in handlers.GetInvocationList())
            target.Post(() => invoke((T)subscriber));
    }
}
