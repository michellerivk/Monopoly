using System;
using UnityEngine;

public sealed class PawnPlayerColorProvider : IPlayerColorProvider
{
    private readonly LocalGameSession gameSession;

    public PawnPlayerColorProvider(LocalGameSession gameSession)
    {
        this.gameSession = gameSession ?? throw new ArgumentNullException(nameof(gameSession));
    }

    public Color GetColor(PlayerState player)
    {
        Renderer pawnRenderer = gameSession.GetPawnForPlayer(player)
            .GetComponentInChildren<Renderer>(true);
        if (pawnRenderer == null)
        {
            return Color.gray;
        }

        Color color = pawnRenderer.sharedMaterial.color;
        color.a = 1f;
        return color;
    }
}
