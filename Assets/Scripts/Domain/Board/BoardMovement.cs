using System;
using System.Collections.Generic;

public static class BoardMovement
{
    public static IEnumerable<BoardMovementStep> Forward(int startIndex, int spaces, int spaceCount)
    {
        ValidateIndex(startIndex, spaceCount);
        if (spaces < 0) throw new ArgumentOutOfRangeException(nameof(spaces));

        int index = startIndex;
        for (int step = 0; step < spaces; step++)
        {
            index = (index + 1) % spaceCount;
            yield return new BoardMovementStep(index, index == 0);
        }
    }

    public static BoardMovementStep Direct(int destinationIndex, int spaceCount)
    {
        ValidateIndex(destinationIndex, spaceCount);
        return new BoardMovementStep(destinationIndex, false);
    }

    public static BoardMovementStep Backward(int startIndex, int spaces, int spaceCount)
    {
        ValidateIndex(startIndex, spaceCount);
        if (spaces >= 0) throw new ArgumentOutOfRangeException(nameof(spaces));
        int destination = (startIndex + spaces % spaceCount) % spaceCount;
        if (destination < 0) destination += spaceCount;
        return Direct(destination, spaceCount);
    }

    private static void ValidateIndex(int index, int spaceCount)
    {
        if (spaceCount < 1) throw new ArgumentOutOfRangeException(nameof(spaceCount));
        if (index < 0 || index >= spaceCount) throw new ArgumentOutOfRangeException(nameof(index));
    }
}
