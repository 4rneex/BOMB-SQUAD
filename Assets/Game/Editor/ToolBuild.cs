using UnityEditor;
using UnityEngine;

public static class ToolBuild
{
    [MenuItem("Bomb Squad/Make Tools")]
    public static void Make()
    {
        const string folder = "Assets/Game/Resources";
        if (!AssetDatabase.IsValidFolder(folder + "/Carry"))
            AssetDatabase.CreateFolder(folder, "Carry");
        Tool("Driver", new Vector3(.034f, .032f, .167f), new Vector3(0, 0, .0345f), new Vector3(0, 0, -.007f));
        Tool("Cutter", new Vector3(.071f, .024f, .170f), new Vector3(0, 0, -.009f), new Vector3(0, 0, -.025f));
        Tool("Pen", new Vector3(.016f, .016f, .115f), Vector3.forward * .010f, Vector3.zero);
        Tool("Lens", new Vector3(.047f, .016f, .113f), Vector3.zero, Vector3.back * .017f);
        Tool("Platform", new Vector3(.23f, .045f, .2f), Vector3.up * .0225f, new Vector3(0, .039f, -.137f));
    }

    static void Tool(string name, Vector3 size, Vector3 center, Vector3 grip)
    {
        var root = new GameObject(name);
        try
        {
            var model = Resources.Load<GameObject>("Tools/" + name);
            bool fieldTool = name == "Pen" || name == "Lens";
            if (fieldTool)
                model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Models/" + name + ".fbx");
            var art = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            if (fieldTool)
            {
                art.transform.localRotation = Quaternion.Euler(90, 0, 0);
                var tip = new GameObject("Tip").transform;
                tip.SetParent(root.transform, false);
                tip.localPosition = Vector3.forward * (name == "Pen" ? .067f : .034f);
            }
            var body = root.AddComponent<Rigidbody>();
            body.mass = name == "Platform" ? .7f : .12f;
            body.isKinematic = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            var hold = new GameObject("Hold").transform;
            hold.SetParent(root.transform, false);
            hold.localPosition = grip;
            if (name == "Platform")
                hold.localRotation = Quaternion.LookRotation(new Vector3(0, .95f, .32f), Vector3.forward);
            if (name == "Cutter")
            {
                var left = new GameObject("Left Grip").transform;
                left.SetParent(root.transform, false);
                left.SetLocalPositionAndRotation(grip, Quaternion.Euler(0, 0, 82));
                hold.localRotation = Quaternion.Euler(0, 0, -82);
            }
            var glow = root.AddComponent<Glow>();
            var ink = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Prefabs/Focus.mat");
            var surfaces = new System.Collections.Generic.List<Renderer>();
            foreach (var mesh in root.GetComponentsInChildren<MeshFilter>())
            {
                if (!fieldTool && mesh.name != "Handle" && !mesh.name.StartsWith("Jaw") && mesh.name != "Tray")
                    continue;
                var layer = new GameObject("Focus");
                layer.transform.SetParent(mesh.transform, false);
                layer.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                var surface = layer.AddComponent<MeshRenderer>();
                surface.sharedMaterial = ink;
                surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                surface.receiveShadows = false;
                surface.enabled = false;
                surfaces.Add(surface);
            }
            glow.surfaces = surfaces.ToArray();
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Game/Resources/Carry/" + name + ".prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }
}
