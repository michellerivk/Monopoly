using UnityEngine;

namespace GameControls
{
    // A canvas with a higher number is drawn over the others.
    internal static class CanvasLayer
    {
        public static int Of(Component part)
        {
            Canvas canvas = part.GetComponentInParent<Canvas>();
            return canvas == null ? 0 : canvas.rootCanvas.sortingOrder;
        }
    }
}
