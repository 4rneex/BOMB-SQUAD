using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class CaseBuild
{
    const string Root = "Assets/Game/";
    static Material ink;
    static readonly Color paper = new Color(.86f, .95f, .98f);
    static readonly Color amber = new Color(1f, .65f, .23f);

    [MenuItem("Bomb Squad/Make Case")]
    public static void Make()
    {
        var root = new GameObject("CaseWork");
        try
        {
            string path = Root + "UI/Art/Thread.mat";
            ink = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!ink)
            {
                ink = new Material(Shader.Find("BombSquad/WireColor"));
                AssetDatabase.CreateAsset(ink, path);
            }
            var work = root.AddComponent<CaseWork>();
            work.cells = new Transform[11];
            int cell = 0;
            for (int side = 0; side < 2; side++)
            {
                for (int row = 0; row < 2; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        var normal = side == 0 ? Vector3.back : Vector3.forward;
                        var point = new Vector3((col - 1) * .108f, row == 0 ? .185f : .077f, normal.z * .064f);
                        var pad = Node(root.transform, "Bay" + side + row + col, point);
                        pad.localRotation = Quaternion.LookRotation(Vector3.up, normal);
                        var plate = Model(pad, "Blank", Vector3.zero);
                        plate.localScale = new Vector3(.79f, .34f, .79f);
                        if (side == 0 && row == 0 && col == 1)
                            continue;
                        work.cells[cell++] = pad;
                    }
                }
            }
            work.modules = new Transform[12];
            work.modules[0] = Node(root.transform, "Token", Vector3.zero);
            work.modules[1] = Node(root.transform, "Wheel", Vector3.zero);
            work.modules[2] = Node(root.transform, "Threads", Vector3.zero);
            work.cover = Model(work.modules[0], "Cover", new Vector3(0, .019f, -.025f));
            work.cover.localScale = new Vector3(.61f, .80f, .58f);
            work.screw = Node(work.cover, "Fastener", new Vector3(0, .009f, 0));
            Line(work.screw, "Slot", .0018f, paper, new Vector3(-.004f, 0, 0), new Vector3(.004f, 0, 0));
            work.grip = Node(root.transform, "Handle", new Vector3(0, .285f, 0));
            work.fibers = work.modules[2];
            work.strands = new LineRenderer[6];
            for (int i = 0; i < 6; i++)
            {
                float x = -.0375f + i * .015f;
                work.strands[i] = Line(work.fibers, "Fiber" + (i + 1), .0036f, paper,
                    new Vector3(x, .018f, -.043f), new Vector3(x, .029f, -.031f), new Vector3(x, .033f, -.013f),
                    new Vector3(x, .033f, .013f), new Vector3(x, .029f, .031f), new Vector3(x, .018f, .043f));
            }
            work.faces = new PatternFace[3];
            for (int i = 0; i < work.faces.Length; i++)
            {
                work.faces[i] = Face(root.transform, i);
                work.modules[i + 3] = work.faces[i].transform;
            }
            work.labs = new LabFace[6];
            for (int i = 0; i < work.labs.Length; i++)
            {
                work.labs[i] = Lab(root.transform, i);
                work.modules[i + 6] = work.labs[i].transform;
            }
            for (int i = 0; i < work.modules.Length; i++)
            {
                var unit = work.modules[i];
                unit.localScale = Vector3.one * .79f;
                Model(unit, "Pod", Vector3.zero);
                unit.SetPositionAndRotation(work.cells[i % work.cells.Length].position, work.cells[i % work.cells.Length].rotation);
                work.cells[i % work.cells.Length].GetChild(0).gameObject.SetActive(false);
            }
            Line(work.modules[1], "Index", .0024f, amber,
                new Vector3(-.004f, .02f, .049f), new Vector3(0, .02f, .043f), new Vector3(.004f, .02f, .049f));
            Line(work.modules[0], "Socket", .0019f, amber,
                new Vector3(-.022f, .0185f, -.046f), new Vector3(.022f, .0185f, -.046f), new Vector3(.022f, .0185f, -.004f), new Vector3(-.022f, .0185f, -.004f), new Vector3(-.022f, .0185f, -.046f));
            PrefabUtility.SaveAsPrefabAsset(root, Root + "UI/Resources/CaseWork.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static PatternFace Face(Transform owner, int kind)
    {
        string[] names = { "Echo", "Stencil", "Phase" };
        var node = Node(owner, names[kind], Vector3.zero);
        var face = node.gameObject.AddComponent<PatternFace>();
        face.kind = kind;
        int count = 3 - kind;
        face.handles = new Transform[count];
        face.lights = new Renderer[count];
        for (int i = 0; i < count; i++)
        {
            float x = kind == 0 ? (i - 1) * .033f : 0;
            float z = kind == 0 ? 0 : (i == 0 ? -.018f : .018f);
            var handle = Node(node, "Key" + (i + 1), new Vector3(x, .025f, z));
            face.handles[i] = handle;
            string cap = kind == 0 ? "Key" : kind == 1 ? "Slide" : "Knob";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Models/" + cap + ".fbx");
            var key = (GameObject)PrefabUtility.InstantiatePrefab(source, handle);
            key.name = "Cap";
            var surface = handle.GetComponentInChildren<MeshFilter>();
            var light = Node(surface.transform, "Light", Vector3.zero);
            light.gameObject.AddComponent<MeshFilter>().sharedMesh = surface.sharedMesh;
            var highlight = light.gameObject.AddComponent<MeshRenderer>();
            highlight.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "Prefabs/Focus.mat");
            highlight.shadowCastingMode = ShadowCastingMode.Off;
            highlight.receiveShadows = false;
            highlight.enabled = false;
            face.lights[i] = highlight;
            Color markColor = kind == 0 ? new Color(.035f, .043f, .046f) : paper;
            for (int j = 0; j <= i; j++)
            {
                float offset = (j - i * .5f) * .004f;
                Line(handle, "Mark", .0016f, markColor, new Vector3(offset - .002f, .004f, -.006f), new Vector3(offset + .002f, .004f, .006f));
            }
            if (kind == 1)
            {
                Line(node, "Track", .0013f, paper, new Vector3(-.032f, .019f, z), new Vector3(.032f, .019f, z));
                float target = i == 0 ? .012f : -.012f;
                float sign = i == 0 ? 1f : -1f;
                Line(handle, "Glyph", .0016f, paper, new Vector3(-target - .010f, .005f, sign * .018f),
                    new Vector3(-target, .005f, sign * .008f), new Vector3(-target + .010f, .005f, sign * .018f));
                Line(node, "Notch", .0019f, amber, new Vector3(target - .004f, .019f, z + .018f), new Vector3(target, .019f, z + .011f), new Vector3(target + .004f, .019f, z + .018f));
            }
        }
        if (kind == 0)
        {
            var label = Node(node, "Action", new Vector3(-.013f, .021f, .034f));
            label.localRotation = Quaternion.Euler(90f, 0, 0);
            face.label = label.gameObject.AddComponent<TMPro.TextMeshPro>();
            face.label.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(Root + "UI/Fonts/BoardType.asset");
            face.label.alignment = TMPro.TextAlignmentOptions.Center;
            face.label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            face.label.fontSize = 3.2f;
            face.label.rectTransform.sizeDelta = new Vector2(4.2f, .78f);
            face.label.transform.localScale = Vector3.one * .015f;
            face.label.text = FieldWords.Text.seeKeys;
            Line(node, "Replay", .0018f, paper,
                new Vector3(.042f, .021f, .036f), new Vector3(.038f, .021f, .042f), new Vector3(.029f, .021f, .042f),
                new Vector3(.025f, .021f, .036f), new Vector3(.028f, .021f, .030f), new Vector3(.037f, .021f, .030f),
                new Vector3(.033f, .021f, .026f));
            face.hover = Line(node, "Focus", .0018f, paper,
                new Vector3(-.014f, 0, -.016f), new Vector3(-.018f, 0, -.011f), new Vector3(-.018f, 0, .011f), new Vector3(-.014f, 0, .016f));
            face.hover.enabled = false;
            face.steps = new LineRenderer[4];
            for (int i = 0; i < face.steps.Length; i++)
            {
                float x = (i - 1.5f) * .014f;
                face.steps[i] = Line(node, "Step" + (i + 1), .0025f, paper,
                    new Vector3(x - .004f, .020f, -.034f), new Vector3(x + .004f, .020f, -.034f));
            }
            face.tone = node.gameObject.AddComponent<AudioSource>();
            face.tone.playOnAwake = false;
            face.tone.spatialBlend = 1f;
            face.tone.dopplerLevel = 0f;
            face.tone.minDistance = .65f;
            face.tone.volume = .28f;
            face.tone.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "UI/Audio/Tick.wav");
            face.first = Line(node, "Signal", .0026f, amber, new Vector3(-.011f, 0, -.015f), new Vector3(.011f, 0, -.015f));
        }
        if (kind == 2)
        {
            face.first = Line(node, "Reference", .0016f, paper, new Vector3[32]);
            face.second = Line(node, "Signal", .0021f, amber, new Vector3[32]);
        }
        return face;
    }

    static Transform Model(Transform parent, string name, Vector3 position)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Resources/Tools/" + name + ".fbx");
        if (!source)
            throw new System.IO.FileNotFoundException(name);
        var holder = Node(parent, name, position);
        PrefabUtility.InstantiatePrefab(source, holder);
        return holder;
    }

    static Transform Node(Transform parent, string name, Vector3 position)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }

    static LineRenderer Line(Transform parent, string name, float width, Color color, params Vector3[] points)
    {
        var line = Node(parent, name, Vector3.zero).gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.widthMultiplier = width;
        line.sharedMaterial = ink;
        line.startColor = line.endColor = color;
        line.numCornerVertices = 2;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.positionCount = points.Length;
        line.SetPositions(points);
        return line;
    }
}
