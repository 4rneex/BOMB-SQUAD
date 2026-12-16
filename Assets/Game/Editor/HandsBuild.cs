using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class HandsBuild
{
    const string Art = "Assets/Game/UI/Art/";

    [MenuItem("Bomb Squad/Make Hands")]
    public static void Make()
    {
        var ink = AssetDatabase.LoadAssetAtPath<Material>(Art + "HandLines.mat");
        if (!ink)
        {
            ink = new Material(Shader.Find("BombSquad/HandLines"));
            AssetDatabase.CreateAsset(ink, Art + "HandLines.mat");
        }
        Hand("Left", ink);
        Hand("Right", ink);
        AssetDatabase.SaveAssets();
    }

    static void Hand(string side, Material ink)
    {
        var root = new GameObject(side + "Hand");
        try
        {
            var path = "Packages/com.meta.xr.sdk.core/Meshes/HandTracking/OpenXR" + side + "Hand.fbx";
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform);
            model.transform.localScale = Vector3.one * .01f;
            model.transform.localPosition = new Vector3(0, -.031f, -.09f);
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var mesh = Lines(skin.sharedMesh);
            mesh.name = side + "Mesh";
            string output = Art + mesh.name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(output);
            if (saved)
            {
                EditorUtility.CopySerialized(mesh, saved);
                Object.DestroyImmediate(mesh);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, output);
                saved = mesh;
            }
            skin.sharedMesh = saved;
            skin.sharedMaterials = new[] { ink };
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.updateWhenOffscreen = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
            var joints = new List<Transform>();
            var fingers = new List<int>();
            var rest = new List<Quaternion>();
            var axes = new List<Vector3>();
            foreach (var bone in skin.bones)
            {
                string name = bone.name;
                bool palmBone = name.EndsWith("ThumbMetacarpal") || name.EndsWith("LittleMetacarpal");
                if (!palmBone && !name.EndsWith("Proximal") && !name.EndsWith("Intermediate") && !name.EndsWith("Distal"))
                    continue;
                bool thumb = name.Contains("Thumb");
                joints.Add(bone);
                fingers.Add(palmBone ? -1 : thumb ? 0 : name.Contains("Index") ? 1 : 2);
                rest.Add(bone.localRotation);
                Vector3 axis = Vector3.right;
                if (thumb)
                    axis = new Vector3(.77f, side == "Right" ? .64f : -.64f, 0);
                axes.Add(bone.InverseTransformDirection(axis.normalized));
            }
            var hand = root.AddComponent<WireHand>();
            hand.joints = joints.ToArray();
            hand.fingers = fingers.ToArray();
            hand.axes = axes.ToArray();
            hand.rest = rest.ToArray();
            hand.poses = AssetDatabase.LoadAssetAtPath<HandPose>(Art + side + "Pose.asset");
            hand.finger = System.Array.Find(skin.bones, bone => bone.name == "XRHand_IndexTip");
            hand.Pose(new InputMode.Hand());
            hand.point = new GameObject("Index Point").transform;
            hand.point.SetParent(root.transform, false);
            hand.point.position = hand.finger.position;
            for (int i = 0; i < hand.joints.Length; i++)
                hand.joints[i].localRotation = hand.rest[i];
            hand.grip = new GameObject("Palm Grip").transform;
            hand.grip.SetParent(root.transform, false);
            float sideSign = side == "Left" ? -1f : 1f;
            hand.grip.localPosition = new Vector3(sideSign * .006f, -.065f, -.007f);
            var shaft = new Vector3(-sideSign * .95f, 0, .32f);
            hand.grip.localRotation = Quaternion.LookRotation(shaft, Vector3.forward);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
            var anim = model.GetComponentInChildren<Animator>();
            if (anim)
            {
                anim.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(anim);
            }
            root.transform.localRotation = Quaternion.Euler(0, 0, side == "Left" ? 90 : -90);
            root.transform.localPosition = new Vector3(sideSign * .078f, -.015f, -.024f);
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Game/Resources/" + root.name + ".prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static Mesh Lines(Mesh original)
    {
        int[] tri = original.triangles;
        var source = original.vertices;
        var bind = original.boneWeights;
        var points = new Vector3[tri.Length];
        var colors = new Color32[tri.Length];
        var weights = new BoneWeight[tri.Length];
        var indices = new int[tri.Length];
        for (int i = 0; i < tri.Length; i += 3)
        {
            float longest = 0;
            int across = 0;
            for (int k = 0; k < 3; k++)
            {
                int ix = i + k;
                points[ix] = source[tri[ix]];
                weights[ix] = bind[tri[ix]];
                indices[ix] = ix;
                var edge = source[tri[i + (k + 1) % 3]] - source[tri[i + (k + 2) % 3]];
                if (edge.sqrMagnitude > longest)
                {
                    longest = edge.sqrMagnitude;
                    across = k;
                }
            }
            for (int k = 0; k < 3; k++)
            {
                Color color = Color.black;
                color[k] = 1;
                color[across] = 1;
                colors[i + k] = color;
            }
        }
        var mesh = new Mesh();
        mesh.vertices = points;
        mesh.colors32 = colors;
        mesh.boneWeights = weights;
        mesh.bindposes = original.bindposes;
        mesh.triangles = indices;
        mesh.bounds = original.bounds;
        return mesh;
    }
}
