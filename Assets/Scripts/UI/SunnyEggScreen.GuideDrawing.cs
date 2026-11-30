using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        const int GuideArcSteps = 128;
        const float GuideTileSize = 96, MaskRadius = 39;
        const float GuideColumns = 8, GuideRows = 17;

        void DrawWorkbenchRing(Vector2 center, float radius, Color ink, float fraction)
        {
            int step = Mathf.Clamp(Mathf.RoundToInt(fraction * GuideArcSteps), 1, GuideArcSteps);
            DrawGuideMask(center, Vector2.one * (radius * GuideTileSize / MaskRadius), ink, step - 1);
        }

        void DrawGuideDisc(Vector2 center, float diameter, Color color) =>
            DrawGuideMask(center, Vector2.one * (diameter * GuideTileSize / (2 * MaskRadius)), color, GuideArcSteps);

        void DrawGuideStroke(Vector2 start, Vector2 end, Color color, float thickness)
        {
            Vector2 direction = end - start;
            if (direction.sqrMagnitude < .01f) return;
            var matrix = GUI.matrix;
            float rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            GUI.matrix = matrix * Matrix4x4.TRS(start, Quaternion.AngleAxis(rotation, Vector3.forward), Vector3.one)
                * Matrix4x4.Translate(-start);
            float length = direction.magnitude;
            DrawGuideMask(start + new Vector2(length / 2, 0), new Vector2(length, thickness * (GuideTileSize / 49)),
                color, GuideArcSteps + 1);
            GUI.matrix = matrix;
            DrawGuideDisc(start, thickness, color);
            DrawGuideDisc(end, thickness, color);
        }

        void DrawGuideMask(Vector2 center, Vector2 size, Color ink, int tile)
        {
            if (Event.current.type != EventType.Repaint) return;
            var mask = Art("Assembly/guide-masks");
            if (mask == null) return;
            var old = GUI.color;
            GUI.color *= ink;
            GUI.DrawTextureWithTexCoords(new Rect(center - size / 2, size), mask, GuideMaskCoordinates(tile), true);
            GUI.color = old;
        }

        static Rect GuideMaskCoordinates(int tile) =>
            new Rect(tile % (int)GuideColumns / GuideColumns, 1 - (tile / (int)GuideColumns + 1) / GuideRows,
                1 / GuideColumns, 1 / GuideRows);

        void DrawBenchArrow(Vector2 from, Vector2 to, Color color)
        {
            Vector2 direction = (to - from).normalized;
            Vector2 cross = new Vector2(-direction.y, direction.x);
            DrawGuideStroke(from, to, color, 3);
            DrawGuideStroke(to, to - direction * 10 + cross * 6, color, 3);
            DrawGuideStroke(to, to - direction * 10 - cross * 6, color, 3);
        }
    }
}

