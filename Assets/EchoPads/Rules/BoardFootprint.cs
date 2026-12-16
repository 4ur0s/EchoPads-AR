using System;
using UnityEngine;

namespace EchoPads
{
    public static class BoardFootprint
    {
        public static bool Fits(ReadOnlySpan<Vector2> boundary, Vector2 center, Vector2 halfWidth, Vector2 halfDepth)
        {
            if (boundary.Length < 3)
                return false;

            float area = 0;
            Vector2 previous = boundary[^1];
            foreach (var current in boundary)
            {
                area += Cross(previous - center, current - center);
                previous = current;
            }

            if (Mathf.Abs(area) < 0.000001f)
                return false;

            float winding = Mathf.Sign(area);
            foreach (var current in boundary)
            {
                Vector2 edge = current - previous;
                float room = winding * Cross(edge, center - previous);
                float required = Mathf.Abs(Cross(edge, halfWidth)) + Mathf.Abs(Cross(edge, halfDepth));
                if (room < required)
                    return false;

                previous = current;
            }

            return true;
        }

        private static float Cross(Vector2 left, Vector2 right) => left.x * right.y - left.y * right.x;
    }
}
