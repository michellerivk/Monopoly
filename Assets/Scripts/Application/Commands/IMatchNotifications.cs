using System;

public interface IMatchNotifications
{
    void Post(Action notification);
}
