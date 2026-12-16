using System.Collections.Generic;
using UnityEngine;

public class CableRun : MonoBehaviour
{
    Mesh mesh;
    Vector3[] source;
    Vector3[] sourceNormals;
    Vector3[] vertices;
    Vector3[] normals;
    int repeats;

    public void Init(Mesh unit, Material coat, int count)
    {
        repeats = count;
        source = unit.vertices;
        sourceNormals = unit.normals;
        var sourceUv = unit.uv;
        var sourceFaces = unit.triangles;
        vertices = new Vector3[count * source.Length];
        normals = new Vector3[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var faces = new int[count * sourceFaces.Length];
        for (int i = 0; i < count; i++)
        {
            int offset = i * source.Length;
            System.Array.Copy(sourceUv, 0, uv, offset, sourceUv.Length);
            for (int f = 0; f < sourceFaces.Length; f++)
                faces[i * sourceFaces.Length + f] = sourceFaces[f] + offset;
        }
        mesh = new Mesh { name = "Cable" };
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = faces;
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var render = gameObject.AddComponent<MeshRenderer>();
        render.sharedMaterial = coat;
        render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void Fit(List<Vector3> path, Vector3 side)
    {
        float length = 0f;
        for (int i = 1; i < path.Count; i++)
            length += Vector3.Distance(path[i - 1], path[i]);
        if (length < 0.001f)
            return;
        int line = 1;
        float before = 0f;
        float span = Vector3.Distance(path[0], path[1]);
        Vector3 start = path[0];
        for (int k = 0; k < repeats; k++)
        {
            float distance = length * (k + 1) / repeats;
            while (line < path.Count - 1 && before + span < distance)
            {
                before += span;
                line++;
                span = Vector3.Distance(path[line - 1], path[line]);
            }
            Vector3 end = Vector3.Lerp(path[line - 1], path[line], (distance - before) / Mathf.Max(span, 0.00001f));
            Vector3 front = (end - start).normalized;
            Vector3 axis = side - Vector3.Dot(side, front) * front;
            if (axis.sqrMagnitude < .025f)
                axis = Vector3.Cross(Vector3.up, front);
            Vector3 up = Vector3.Cross(front, axis).normalized;
            Vector3 across = Vector3.Cross(up, front);
            for (int v = 0; v < source.Length; v++)
            {
                int index = k * source.Length + v;
                Vector3 p = source[v];
                Vector3 n = sourceNormals[v];
                vertices[index] = Vector3.Lerp(start, end, p.z / 0.135f) + across * p.x + up * p.y;
                normals[index] = across * n.x + up * n.y + front * n.z;
            }
            start = end;
        }
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.RecalculateBounds();
    }

    void OnDestroy()
    {
        if (!mesh)
            return;
        if (Application.isPlaying)
            Destroy(mesh);
        else
            DestroyImmediate(mesh);
    }
}
