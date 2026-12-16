using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class AreaGuide : MonoBehaviour
{
    LineRenderer edge;
    LineRenderer outline;
    LineRenderer trace;
    LineRenderer target;
    Mesh surface;
    Mesh pins;
    Material shade;
    MaterialPropertyBlock tint;
    Transform layout;
    static readonly Color Warning = new Color(1f, 0.45f, 0.2f);

    public void Prepare()
    {
        tint = new MaterialPropertyBlock();
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localScale = Vector3.one;
        edge = transform.Find("Edge").GetComponent<LineRenderer>();
        outline = transform.Find("Outline").GetComponent<LineRenderer>();
        edge.useWorldSpace = true;
        outline.useWorldSpace = true;
        trace = Extra("Next", 0.0045f);
        target = Extra("Aim", 0.0035f);
        target.loop = true;
        shade = new Material(Shader.Find("BombSquad/Focus"));
        shade.SetFloat("_Strength", 0.55f);
        surface = MakeMesh("Surface", shade);
        pins = MakeMesh("Points", outline.sharedMaterial);
        layout = Instantiate(Resources.Load<GameObject>("AreaLayout"), transform, false).transform;
        layout.gameObject.SetActive(false);
    }

    public void ShowLayout(bool visible, Pose pose)
    {
        if (visible)
            layout.SetPositionAndRotation(pose.position, pose.rotation);
        if (layout.gameObject.activeSelf != visible)
            layout.gameObject.SetActive(visible);
    }

    LineRenderer Extra(string label, float width)
    {
        var obj = new GameObject(label);
        obj.transform.SetParent(transform, false);
        var line = obj.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.sharedMaterial = outline.sharedMaterial;
        line.widthMultiplier = width;
        line.positionCount = 0;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    Mesh MakeMesh(string label, Material material)
    {
        var obj = new GameObject(label);
        obj.transform.SetParent(transform, false);
        Mesh mesh = new Mesh { name = label, indexFormat = IndexFormat.UInt32 };
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return mesh;
    }

    static Vector3 World(Vector2 point, float y)
    {
        return new Vector3(point.x, y, point.y);
    }

    public void SetPoints(List<Vector2> points, float height, bool loop)
    {
        edge.loop = loop;
        outline.loop = loop;
        outline.positionCount = edge.positionCount = points.Count;
        var vertices = new List<Vector3>(points.Count * 4);
        var faces = new List<int>(points.Count * 6);
        var flat = new List<Vector3>(points.Count);
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 center = World(points[i], height + 0.006f);
            outline.SetPosition(i, center);
            edge.SetPosition(i, center - Vector3.up * 0.0015f);
            flat.Add(center - Vector3.up * 0.003f);
            float radius = i == 0 ? 0.018f : 0.011f;
            int start = vertices.Count;
            vertices.Add(center + Vector3.forward * radius);
            vertices.Add(center + Vector3.right * radius);
            vertices.Add(center - Vector3.forward * radius);
            vertices.Add(center - Vector3.right * radius);
            faces.Add(start);
            faces.Add(start + 1);
            faces.Add(start + 2);
            faces.Add(start);
            faces.Add(start + 2);
            faces.Add(start + 3);
        }
        pins.Clear();
        pins.SetVertices(vertices);
        pins.SetTriangles(faces, 0);
        surface.Clear();
        surface.SetVertices(flat);
        surface.SetTriangles(WorkArea.Triangles(points), 0);
        surface.RecalculateNormals();
    }

    public void Cut(List<Vector2> points, List<Rect> holes, float height)
    {
        if (holes.Count > 0)
            AreaCut.Draw(surface, points, holes, height + .003f);
    }

    public void ShowAim(Vector3? tip, Vector3? last, bool allowed, bool snap, bool wide)
    {
        trace.enabled = tip.HasValue && last.HasValue;
        target.enabled = tip.HasValue;
        if (!tip.HasValue)
        {
            ShowLayout(false, default);
            return;
        }
        var p = tip.Value;
        if (!wide) p.y += 0.007f;
        if (trace.enabled)
        {
            trace.positionCount = 2;
            trace.SetPosition(0, last.Value + Vector3.up * 0.007f);
            trace.SetPosition(1, p);
        }
        tint.SetColor("_BaseColor", allowed ? Color.white : Warning);
        trace.SetPropertyBlock(tint);
        target.SetPropertyBlock(tint);
        float r = 0.017f;
        if (snap)
            r = 0.029f + Mathf.Sin(Time.unscaledTime * 9f) * 0.003f;
        float x = wide ? 0.12f : r;
        float z = wide ? 0.08f : r;
        target.positionCount = 4;
        target.SetPosition(0, p + new Vector3(-x, 0, z));
        target.SetPosition(1, p + new Vector3(x, 0, z));
        target.SetPosition(2, p + new Vector3(x, 0, -z));
        target.SetPosition(3, p + new Vector3(-x, 0, -z));
    }

    void OnDestroy()
    {
        Release(surface);
        Release(pins);
        Release(shade);
    }

    static void Release(Object asset)
    {
        if (!asset)
            return;
        if (Application.isPlaying)
            Destroy(asset);
        else
            DestroyImmediate(asset);
    }
}
