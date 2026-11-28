using System.Collections.Generic;
using System.Linq;

internal sealed class LocalCommandCatalog
{
    private readonly BoardDefinitionSO board;
    private readonly Dictionary<int, PlayerState> players;

    public LocalCommandCatalog(BoardDefinitionSO board, IReadOnlyList<PawnController> pawns)
    {
        this.board = board;
        players = pawns.Select(pawn => pawn.PlayerState).ToDictionary(player => player.PlayerId);
    }

    public bool ContainsSeat(int seat) => players.ContainsKey(seat);
    public PlayerState FindPlayer(int seat) => players.TryGetValue(seat, out PlayerState player) ? player : null;
    public int IndexOf(PropertyDefinitionSO property) => board.FindSpaceIndex(property);

    public PropertyDefinitionSO FindProperty(int index) =>
        index >= 0 && index < board.SpaceCount ? board.GetSpaceAt(index) as PropertyDefinitionSO : null;
}
