using UnityEngine;
using UnityEngine.UI;

public class RimStrip : RawImage
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        Vector2 center = rectTransform.anchoredPosition;
        int cols = Mathf.Max(1, Mathf.CeilToInt(rect.width / 38f));
        int rows = Mathf.Max(1, Mathf.CeilToInt(rect.height / 38f));
        for (int row = 0; row <= rows; row++)
        {
            float v = (float)row / rows;
            for (int col = 0; col <= cols; col++)
            {
                float u = (float)col / cols;
                var p = center + new Vector2(rect.xMin + rect.width * u, rect.yMin + rect.height * v);
                var lens = Bend(p);
                lens.x -= center.x;
                lens.y -= center.y;
                mesh.AddVert(lens, color, new Vector2(uvRect.x + u * uvRect.width, uvRect.y + v * uvRect.height));
                if (row == 0 || col == 0)
                    continue;
                int top = row * (cols + 1) + col;
                int bottom = top - cols - 1;
                mesh.AddTriangle(bottom - 1, top - 1, top);
                mesh.AddTriangle(top, bottom, bottom - 1);
            }
        }
    }

    static Vector3 Bend(Vector2 point)
    {
        const float radius = 1.35f / .00167f;
        float side = Mathf.Clamp01(Mathf.Abs(point.x) / 560f);
        float height = Mathf.Clamp01(Mathf.Abs(point.y) / 300f);
        float lift = (.28f - .11f * side * side) * height;
        point.y *= 1f + lift;
        float depth = radius / Mathf.Sqrt(radius * radius + point.sqrMagnitude);
        return new Vector3(point.x * depth, point.y * depth, radius * (depth - 1f));
    }
}
