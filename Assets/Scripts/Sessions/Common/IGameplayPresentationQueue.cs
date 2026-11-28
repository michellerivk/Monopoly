using System;

internal interface IGameplayPresentationQueue
{
    void Show(Action cue);
    Action HoldAfterQueuedCues();
}
