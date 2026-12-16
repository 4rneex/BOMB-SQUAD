using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class RoomArtBuild
{
    const string Folder = "Assets/Game/Art/Room/";
    const string Assets = Folder + "Resources/";

    [Serializable]
    class Part
    {
        public Vector3[] vertices;
        public Vector3[] normals;
        public Vector2[] uv;
        public int[] triangles;
    }

    [Serializable]
    class Parts
    {
        public Part cord;
        public Part wall;
    }

    [MenuItem("Bomb Squad/Build Room Art")]
    public static void Make()
    {
        var data = JsonUtility.FromJson<Parts>(File.ReadAllText(Folder + "RoomKit.json"));
        MeshAsset("LinkCord", data.cord);
        var wall = MeshAsset("WallShell", data.wall);
        var coat = AssetDatabase.LoadAssetAtPath<Material>(Assets + "RoomCoat.mat");
        if (!coat)
        {
            coat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(coat, Assets + "RoomCoat.mat");
        }
        coat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "RoomSkin.png");
        coat.SetFloat("_Smoothness", 0.38f);
        EditorUtility.SetDirty(coat);
        var node = new GameObject("Wall Node", typeof(MeshFilter), typeof(MeshRenderer));
        try
        {
            node.GetComponent<MeshFilter>().sharedMesh = wall;
            node.GetComponent<MeshRenderer>().sharedMaterial = coat;
            PrefabUtility.SaveAsPrefabAsset(node, Assets + "WallNode.prefab");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(node);
        }
        AssetDatabase.SaveAssets();
    }

    static Mesh MeshAsset(string name, Part data)
    {
        string path = Assets + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();
        mesh.vertices = data.vertices;
        mesh.normals = data.normals;
        mesh.uv = data.uv;
        mesh.triangles = data.triangles;
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }
}
