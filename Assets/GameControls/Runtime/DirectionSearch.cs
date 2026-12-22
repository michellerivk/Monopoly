using System.Collections.Generic;
using UnityEngine;

namespace GameControls
{
    // Finds what lies next to something on the screen. What is straight ahead wins over what is off to the side.
    public static class DirectionSearch
    {
        public const int Nothing = -1;

        private const float SideWeight = 2f;
        private const float MiddleWeight = 0.1f;

        public static int Find(Rect from, Vector2 direction, IReadOnlyList<Rect> candidates)
        {
            Vector2 way = Straighten(direction);
            if (way == Vector2.zero) return Nothing;

            Vector2 side = new Vector2(Mathf.Abs(way.y), Mathf.Abs(way.x));
            int best = Nothing;
            float shortest = float.MaxValue;
            for (int index = 0; index < candidates.Count; index++)
            {
                Vector2 path = candidates[index].center - from.center;
                Vector2 reach = (candidates[index].size + from.size) * 0.5f;
                float ahead = Vector2.Dot(way, path);
                if (ahead <= Mathf.Abs(Vector2.Dot(way, from.size)) * 0.5f) continue;

                float aside = Mathf.Abs(Vector2.Dot(side, path));
                float distance = Mathf.Max(0f, ahead - Mathf.Abs(Vector2.Dot(way, reach))) +
                    SideWeight * Mathf.Max(0f, aside - Vector2.Dot(side, reach)) + MiddleWeight * aside;
                if (distance >= shortest) continue;

                best = index;
                shortest = distance;
            }
            return best;
        }

        // Up, down, left or right.
        public static Vector2 Straighten(Vector2 direction)
        {
            if (direction == Vector2.zero) return Vector2.zero;

            return Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? new Vector2(Mathf.Sign(direction.x), 0f)
                : new Vector2(0f, Mathf.Sign(direction.y));
        }
    }
}
