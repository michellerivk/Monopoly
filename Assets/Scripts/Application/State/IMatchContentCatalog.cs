using System.Collections.Generic;

public interface IMatchContentCatalog
{
    string Version { get; }
    bool HasPawn(string pawnId);
    bool HasSpace(string spaceId);
    IReadOnlyList<string> PropertyIds { get; }
    IReadOnlyList<string> Cards(CardDeckType deck);
    bool CanHoldCard(string cardId);
}
