using System;

public interface IGameFinishedView
{
    event Action PlayAgainRequested;
    event Action MainMenuRequested;

    void Render(GameFinishedModel model);
    void SetVisible(bool visible);
    void SetNavigationInteractable(bool interactable);
    void SetPlayAgain(string label, bool available);
}
