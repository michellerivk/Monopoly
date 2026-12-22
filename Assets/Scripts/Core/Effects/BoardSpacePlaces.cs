using System;
using System.Collections.Generic;
using UnityEngine;

// Finds the place of a space on the board by the identity that match events carry.
internal sealed class BoardSpacePlaces
{
    private readonly BoardView board;
    private readonly Dictionary<string, int> indexes = new(StringComparer.Ordinal);

    public BoardSpacePlaces(BoardView board)
    {
        this.board = board != null ? board : throw new ArgumentNullException(nameof(board));
        foreach (MatchContentIdEntry entry in board.Definition.SnapshotContent.Entries)
            if (entry.Asset is BoardSpaceSO space) indexes.Add(entry.Id, board.Definition.FindSpaceIndex(space));
    }

    public Vector3 PositionOf(string spaceId) => board.GetSpaceViewAt(indexes[spaceId]).PawnAnchor.position;

    // The same place, but at the height of the board.
    public Vector3 OnBoard(Vector3 position) =>
        new(position.x, board.GetSpaceViewAt(0).PawnAnchor.position.y, position.z);
}
