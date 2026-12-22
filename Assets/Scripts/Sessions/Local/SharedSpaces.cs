using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Keeps pawns on the same space apart. It follows what is on screen, which can be behind the rules.
internal sealed class SharedSpaces
{
    private const int Nowhere = -1;

    private readonly IReadOnlyList<PawnController> pawns;
    private readonly int[] shownSpaces;

    public SharedSpaces(IReadOnlyList<PawnController> pawns)
    {
        this.pawns = pawns ?? throw new ArgumentNullException(nameof(pawns));
        shownSpaces = Enumerable.Repeat(Nowhere, pawns.Count).ToArray();
    }

    public void ShowAll()
    {
        for (int seat = 0; seat < pawns.Count; seat++)
            shownSpaces[seat] = pawns[seat].PlayerState.IsBankrupt ? Nowhere : pawns[seat].CurrentSpaceIndex;
        foreach (int space in shownSpaces.Where(space => space != Nowhere).Distinct()) PlaceEveryoneOn(space);
    }

    // On its way a pawn hops through the middle of a space. Where it stops, the others make room.
    public IEnumerator Step(int seat, int space, bool isLast)
    {
        int left = shownSpaces[seat];
        shownSpaces[seat] = isLast ? space : Nowhere;

        var moves = new List<IEnumerator>
        {
            pawns[seat].MoveTo(space, isLast ? SpotOf(seat) : PawnSpot.Alone, hops: true)
        };
        for (int other = 0; other < pawns.Count; other++)
        {
            if (other != seat && shownSpaces[other] != Nowhere && (shownSpaces[other] == left || shownSpaces[other] == shownSpaces[seat]))
                moves.Add(pawns[other].MoveTo(shownSpaces[other], SpotOf(other), hops: false));
        }
        return PlayTogether(moves);
    }

    public void Remove(int seat)
    {
        int left = shownSpaces[seat];
        shownSpaces[seat] = Nowhere;
        if (pawns[seat] != null) pawns[seat].gameObject.SetActive(false);
        if (left != Nowhere) PlaceEveryoneOn(left);
    }

    private void PlaceEveryoneOn(int space)
    {
        for (int seat = 0; seat < pawns.Count; seat++)
            if (shownSpaces[seat] == space && pawns[seat] != null) pawns[seat].PlaceAt(space, SpotOf(seat));
    }

    // Seat order decides, so everyone in an online match sees the same picture.
    private PawnSpot SpotOf(int seat)
    {
        int space = shownSpaces[seat];
        return PawnSpot.Of(shownSpaces.Take(seat).Count(other => other == space), shownSpaces.Count(other => other == space));
    }

    private static IEnumerator PlayTogether(List<IEnumerator> moves)
    {
        try
        {
            while (true)
            {
                bool isMoving = false;
                foreach (IEnumerator move in moves) isMoving |= move.MoveNext();
                if (!isMoving) yield break;
                yield return null;
            }
        }
        finally
        {
            foreach (IEnumerator move in moves) (move as IDisposable)?.Dispose();
        }
    }
}
