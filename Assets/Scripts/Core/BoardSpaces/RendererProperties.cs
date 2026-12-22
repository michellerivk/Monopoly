using UnityEngine;

// Changes how one renderer looks without making a copy of its material. An empty renderer is skipped.
internal static class RendererProperties
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int LegacyColor = Shader.PropertyToID("_Color");
    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

    private static MaterialPropertyBlock shared;

    public static void SetColor(Renderer target, Color color)
    {
        if (target == null)
        {
            return;
        }

        MaterialPropertyBlock properties = Read(target);
        properties.SetColor(BaseColor, color);
        properties.SetColor(LegacyColor, color);
        target.SetPropertyBlock(properties);
    }

    public static void SetTexture(Renderer target, Texture texture)
    {
        if (target == null || texture == null)
        {
            return;
        }

        MaterialPropertyBlock properties = Read(target);
        properties.SetTexture(BaseMap, texture);
        target.SetPropertyBlock(properties);
    }

    private static MaterialPropertyBlock Read(Renderer target)
    {
        shared ??= new MaterialPropertyBlock();
        target.GetPropertyBlock(shared);
        return shared;
    }
}
