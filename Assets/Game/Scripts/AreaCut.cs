using System.Collections.Generic;
using UnityEngine;

public static class AreaCut
{
    public static void Draw(Mesh mesh, List<Vector2> points, List<Rect> holes, float height)
    {
        var indices = WorkArea.Triangles(points);
        var faces = new List<List<Vector2>>();
        for (int i = 0; i < indices.Count; i += 3)
            faces.Add(new List<Vector2> { points[indices[i]], points[indices[i + 1]], points[indices[i + 2]] });
        foreach (Rect hole in holes)
        {
            var result = new List<List<Vector2>>();
            foreach (var face in faces)
            {
                Vector2 min = face[0], max = min;
                foreach (var p in face)
                {
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
                if (min.x >= hole.xMax || max.x <= hole.xMin || min.y >= hole.yMax || max.y <= hole.yMin)
                {
                    result.Add(face);
                    continue;
                }
                var inner = face;
                for (int edge = 0; edge < 4 && inner.Count >= 3; edge++)
                {
                    var outside = new List<Vector2>();
                    var inside = new List<Vector2>();
                    Vector2 a = inner[inner.Count - 1];
                    float da = Side(a, hole, edge);
                    foreach (var b in inner)
                    {
                        float db = Side(b, hole, edge);
                        if ((da < 0) != (db < 0))
                        {
                            Vector2 cut = Vector2.LerpUnclamped(a, b, da / (da - db));
                            outside.Add(cut);
                            inside.Add(cut);
                        }
                        if (db < 0)
                            outside.Add(b);
                        else
                            inside.Add(b);
                        a = b;
                        da = db;
                    }
                    if (outside.Count >= 3)
                        result.Add(outside);
                    inner = inside;
                }
            }
            faces = result;
        }
        var verts = new List<Vector3>();
        indices.Clear();
        foreach (var face in faces)
        {
            int start = verts.Count;
            foreach (var p in face)
                verts.Add(new Vector3(p.x, height, p.y));
            for (int i = 2; i < face.Count; i++)
            {
                indices.Add(start);
                indices.Add(start + i - 1);
                indices.Add(start + i);
            }
        }
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
    }

    static float Side(Vector2 point, Rect box, int edge)
    {
        switch (edge)
        {
            case 0:
                return point.x - box.xMin;
            case 1:
                return box.xMax - point.x;
            case 2:
                return point.y - box.yMin;
            default:
                return box.yMax - point.y;
        }
    }
}
