using UnityEngine;
using UnityEngine.UIElements;

namespace GameControls.Editor
{
    internal static class Shapes
    {
        public static void Place(VisualElement element, Rect place, float corner, Color color)
        {
            IStyle style = element.style;
            style.position = Position.Absolute;
            style.left = place.x;
            style.top = place.y;
            style.width = place.width;
            style.height = place.height;
            style.backgroundColor = color;
            style.borderTopLeftRadius = style.borderTopRightRadius = corner;
            style.borderBottomLeftRadius = style.borderBottomRightRadius = corner;
        }
    }
}
