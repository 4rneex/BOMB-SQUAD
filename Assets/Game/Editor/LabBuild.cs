using UnityEditor;
using UnityEngine;
using TMPro;

public static partial class CaseBuild
{
    static Transform Piece(Transform parent, string asset, float x, float z, float size = 1f)
    {
        Transform mount = Node(parent, asset, new Vector3(x, .027f, z));
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Models/" + asset + ".fbx");
        var mesh = (GameObject)PrefabUtility.InstantiatePrefab(source, mount);
        mesh.transform.localScale = Vector3.one * size;
        return mount;
    }

    static LineRenderer Ring(Transform root, string name, float radius, Color color)
    {
        var pts = new Vector3[40];
        for (int i = 0; i < pts.Length; i++)
        {
            float a = i * Mathf.PI * 2 / pts.Length;
            pts[i] = new Vector3(Mathf.Sin(a) * radius, .001f, Mathf.Cos(a) * radius);
        }
        var line = Line(root, name, .002f, color, pts);
        line.loop = true;
        return line;
    }

    static LabFace Lab(Transform owner, int kind)
    {
        string[] names = { "Rhythm", "Magnet", "Safe", "Level", "Pair", "Filter" };
        var t = Node(owner, names[kind], Vector3.zero);
        var f = t.gameObject.AddComponent<LabFace>();
        f.kind = kind;
        var title = Node(t, "Title", new Vector3(0, .026f, .042f));
        title.localRotation = Quaternion.Euler(90, 0, 0);
        f.label = title.gameObject.AddComponent<TextMeshPro>();
        f.label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "UI/Fonts/BoardType.asset");
        f.label.fontSize = 3.5f;
        f.label.alignment = TextAlignmentOptions.Center;
        f.label.textWrappingMode = TextWrappingModes.NoWrap;
        f.label.rectTransform.sizeDelta = new Vector2(6, .9f);
        f.label.transform.localScale = Vector3.one * .016f;
        if (kind == 0)
        {
            f.parts = new Transform[3];
            f.notes = new LineRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                var cap = Piece(t, "Key", (i - 1) * .032f, 0, .92f);
                f.parts[i] = cap;
                f.notes[i] = Ring(Node(cap, "Glow", Vector3.up * .003f), "Edge", .014f, amber);
                f.notes[i].enabled = false;
                for (int n = 0; n <= i; n++)
                    Line(cap, "Mark", .0017f, amber, new Vector3((n - i * .5f) * .004f, .003f, -.006f), new Vector3((n - i * .5f) * .004f, .003f, .006f));
            }
            f.tone = t.gameObject.AddComponent<AudioSource>();
            f.tone.playOnAwake = false;
            f.tone.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "UI/Audio/Tick.wav");
            f.tone.spatialBlend = 1;
            f.tone.minDistance = .2f;
        }
        if (kind == 1)
        {
            f.parts = new[] { Piece(t, "Bead", -.034f, -.028f, 1.3f) };
            var cover = Piece(t, "Window", 0, 0);
            cover.localPosition = Vector3.up * .037f;
            string glassPath = Root + "UI/Art/PanelGlass.mat";
            var glass = AssetDatabase.LoadAssetAtPath<Material>(glassPath);
            if (!glass)
            {
                glass = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                glass.SetFloat("_Surface", 1);
                glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                glass.SetFloat("_ZWrite", 0);
                glass.SetColor("_BaseColor", new Color(.72f, .89f, 1f, .12f));
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                glass.SetOverrideTag("RenderType", "Transparent");
                glass.renderQueue = 3000;
                AssetDatabase.CreateAsset(glass, glassPath);
            }
            var surface = cover.GetComponentInChildren<MeshRenderer>();
            surface.sharedMaterial = glass;
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
            Line(cover, "Edge", .0009f, paper, new Vector3(-.043f, 0, .026f), new Vector3(-.043f, 0, .034f), new Vector3(-.040f, 0, .038f), new Vector3(-.030f, 0, .038f));
            f.path = Line(t, "Track", .003f, paper, Vector3.zero, Vector3.forward * .03f);
            Ring(Node(t, "Dock", new Vector3(.033f, .028f, .030f)), "Goal", .006f, amber);
        }
        if (kind == 2)
        {
            f.parts = new[] { Piece(t, "Knob", 0, 0, 1.8f), Piece(t, "Key", .032f, -.031f, .68f) };
            Ring(f.parts[0], "Rim", .030f, paper);
            Line(f.parts[0], "Index", .003f, amber, new Vector3(0, .007f, .012f), new Vector3(0, .007f, .031f));
        }
        if (kind == 3)
        {
            f.parts = new[] { Piece(t, "Bead", 0, .01f, 1), Piece(t, "Knob", -.027f, -.031f, .64f), Piece(t, "Knob", .027f, -.031f, .64f) };
            var bed = Node(t, "Bed", new Vector3(0, .022f, .010f));
            f.bed = bed;
            Ring(bed, "Center", .006f, amber);
            Ring(bed, "Outer", .025f, paper);
            for (int i = 1; i < 3; i++)
                Line(f.parts[i], "Slot", .002f, amber, new Vector3(-.005f, .004f, 0), new Vector3(.005f, .004f, 0));
        }
        if (kind == 4)
        {
            f.parts = new[] { Piece(t, "Slide", -.030f, 0), Piece(t, "Key", 0, 0, 1.5f) };
            Ring(Node(f.parts[1], "Border", Vector3.up * .005f), "Edge", .021f, amber);
            Line(t, "Track", .002f, paper, new Vector3(-.040f, .022f, 0), new Vector3(.040f, .022f, 0));
            Line(t, "Goal", .003f, amber, new Vector3(.016f, .025f, .019f), new Vector3(.021f, .025f, .012f), new Vector3(.026f, .025f, .019f));
        }
        if (kind == 5)
        {
            f.parts = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float radius = i == 0 ? .019f : .037f;
                var band = Node(t, "Ring" + i, new Vector3(0, .027f, 0));
                Ring(band, "Rim", radius, paper);
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.PI / 6;
                    var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    Line(band, "Tick", .0014f, paper, dir * (radius - .003f), dir * radius);
                }
                Line(band, "Mark", .0032f, amber, new Vector3(-.005f, .003f, radius - .006f), new Vector3(0, .003f, radius), new Vector3(.005f, .003f, radius - .006f));
                f.parts[i] = band;
            }
            f.path = Line(t, "Sight", .0017f, amber, new Vector3(0, .030f, .007f), new Vector3(0, .030f, .043f));
        }
        return f;
    }
}

