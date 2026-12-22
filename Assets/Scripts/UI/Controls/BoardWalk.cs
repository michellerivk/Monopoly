using System.Collections.Generic;
using System.Linq;
using GameControls;
using UnityEngine;

// Finds the next space for a marker on the board, seen from above.
public static class BoardWalk
{
    public const int Nothing = DirectionSearch.Nothing;

    // What lies straight ahead comes first, so that the marker can cross the board.
    public static int Find(IReadOnlyList<Rect> spaces, int from, Vector2 direction)
    {
        bool isSideways = DirectionSearch.Straighten(direction).x != 0f;
        int[] others = Enumerable.Range(0, spaces.Count).Where(index => index != from).ToArray();
        int straight = Pick(spaces, from, direction, others.Where(index => LiesAhead(spaces[from], spaces[index], isSideways)).ToArray());
        return straight != Nothing ? straight : Pick(spaces, from, direction, others);
    }

    private static int Pick(IReadOnlyList<Rect> spaces, int from, Vector2 direction, int[] candidates)
    {
        int found = DirectionSearch.Find(spaces[from], direction, candidates.Select(index => spaces[index]).ToArray());
        return found == DirectionSearch.Nothing ? Nothing : candidates[found];
    }

    private static bool LiesAhead(Rect from, Rect space, bool isSideways)
    {
        Vector2 apart = space.center - from.center;
        Vector2 reach = (space.size + from.size) * 0.25f;
        return isSideways ? Mathf.Abs(apart.y) < reach.y : Mathf.Abs(apart.x) < reach.x;
    }
}
