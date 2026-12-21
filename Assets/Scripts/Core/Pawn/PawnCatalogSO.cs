using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The pawns players can choose, shared by local and online setup.
[CreateAssetMenu(fileName = "PawnCatalog", menuName = "Monopoly/Pawn Catalog")]
public sealed class PawnCatalogSO : ScriptableObject
{
    [SerializeField] private PawnSelectionOption[] pawns = Array.Empty<PawnSelectionOption>();

    public IReadOnlyList<PawnSelectionOption> Pawns => pawns;
    public IEnumerable<string> PawnIds => pawns.Select(pawn => pawn.PawnId);

    public PawnSelectionOption Find(string pawnId) => Array.Find(pawns, pawn => pawn.PawnId == pawnId);
}
