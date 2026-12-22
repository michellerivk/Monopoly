using UnityEngine;
using UnityEngine.UI;

namespace GameControls
{
    // Where a control lies on the screen, in pixels.
    internal static class ScreenPlace
    {
        // The area that can be clicked is not always as large as what the player sees.
        public static Rect Of(Selectable control)
        {
            var area = (RectTransform)control.transform;
            if (control.targetGraphic == null) return Find(area, area.rect);

            Rect picture = Find(control.targetGraphic.rectTransform, DrawnPart(control.targetGraphic));
            // The picture of a slider is only its knob.
            return control is Slider ? Join(picture, Find(area, area.rect)) : picture;
        }

        // A picture that keeps its proportions leaves a part of its area empty.
        private static Rect DrawnPart(Graphic graphic)
        {
            Rect area = graphic.rectTransform.rect;
            if (!(graphic is Image { preserveAspect: true, type: Image.Type.Simple } image) || image.sprite == null) return area;

            Vector2 picture = image.sprite.rect.size;
            Vector2 size = picture * Mathf.Min(area.width / picture.x, area.height / picture.y);
            return new Rect(area.position + Vector2.Scale(area.size - size, graphic.rectTransform.pivot), size);
        }

        // Works for canvases of any kind, and for something that is turned or scaled.
        private static Rect Find(RectTransform area, Rect part)
        {
            Canvas canvas = area.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.rootCanvas.worldCamera
                : null;

            Vector2 lowest = Vector2.positiveInfinity;
            Vector2 highest = Vector2.negativeInfinity;
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 share = new Vector2(corner % 2, corner / 2);
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, area.TransformPoint(Rect.NormalizedToPoint(part, share)));
                lowest = Vector2.Min(lowest, point);
                highest = Vector2.Max(highest, point);
            }
            return Rect.MinMaxRect(lowest.x, lowest.y, highest.x, highest.y);
        }

        private static Rect Join(Rect one, Rect other) =>
            Rect.MinMaxRect(Mathf.Min(one.xMin, other.xMin), Mathf.Min(one.yMin, other.yMin),
                Mathf.Max(one.xMax, other.xMax), Mathf.Max(one.yMax, other.yMax));
    }
}
