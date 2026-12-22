using System;
using UnityEngine;

public sealed class LocalCheckpointContentSO : ScriptableObject
{
    [SerializeField] private BoardDefinitionSO board;
    [SerializeField] private CardDeckSO chance;
    [SerializeField] private CardDeckSO communityChest;
    [SerializeField] private PawnCatalogSO pawns;

    internal IMatchContentCatalog CreateCatalog()
    {
        if (board == null || chance == null || communityChest == null || pawns == null)
            throw new InvalidOperationException("The local checkpoint content is incomplete.");

        return new LocalMatchContentCatalog(board, chance, communityChest, pawns.PawnIds);
    }
}
