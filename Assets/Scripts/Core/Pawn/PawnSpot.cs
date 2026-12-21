using System;
using UnityEngine;

// A pawn's place on a space, seen from the middle of the space. Several pawns stand side by side and are smaller.
public readonly struct PawnSpot
{
    private const int MostInTwoColumns = 4;

    private PawnSpot(Vector3 offset, float size)
    {
        Offset = offset;
        Size = size;
    }

    public static PawnSpot Alone => new(Vector3.zero, 1f);

    public Vector3 Offset { get; }
    public float Size { get; }

    public static PawnSpot Of(int place, int pawnCount)
    {
        if (place < 0 || place >= pawnCount)
            throw new ArgumentOutOfRangeException(nameof(place), place, $"There are {pawnCount} pawns on this space.");
        if (pawnCount == 1) return Alone;

        bool isSmallGroup = pawnCount <= MostInTwoColumns;
        int columns = isSmallGroup ? 2 : 3;
        Vector2 distance = isSmallGroup ? new Vector2(0.46f, 0.5f) : new Vector2(0.33f, 0.36f);
        int rows = (pawnCount + columns - 1) / columns;
        int row = place / columns;
        int pawnsInRow = Math.Min(columns, pawnCount - row * columns);

        float x = (place % columns - (pawnsInRow - 1) / 2f) * distance.x;
        float z = ((rows - 1) / 2f - row) * distance.y;
        return new PawnSpot(new Vector3(x, 0f, z), isSmallGroup ? 0.78f : 0.55f);
    }
}
