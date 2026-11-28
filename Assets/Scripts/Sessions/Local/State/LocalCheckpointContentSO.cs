using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class LocalCheckpointContentSO : ScriptableObject
{
    [SerializeField] private BoardDefinitionSO board;
    [SerializeField] private CardDeckSO chance;
    [SerializeField] private CardDeckSO communityChest;

    internal IMatchContentCatalog CreateCatalog(IEnumerable<string> pawnIds)
    {
        if (board == null || chance == null || communityChest == null)
            throw new InvalidOperationException("The local checkpoint content is incomplete.");

        return new LocalMatchContentCatalog(board, chance, communityChest, pawnIds);
    }
}
