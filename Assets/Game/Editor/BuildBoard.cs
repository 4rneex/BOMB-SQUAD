using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class BuildBoard
{
    const string Root = "Assets/Game/";
    const string Prefabs = Root + "Prefabs/";
    const string ScenePath = Root + "Scenes/Main.unity";
    static readonly Vector3 Home = new Vector3(-0.153f, 0.063f, -0.047f);
    static readonly Vector3 Socket = new Vector3(-0.051f, 0.063f, 0.042f);
    static readonly Vector3 Axis = new Vector3(0.113f, 0.064f, 0.006f);
    static Material ink;
    static Material coat;
    static Material glow;

    [MenuItem("Bomb Squad/Make Game")]
    public static void Make()
    {
        if (SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Save the active scene before assembling Main.");

        Load<GameObject>(Root + "XR/RoomRig.prefab");
        Load<GameObject>(Root + "UI/BoardUI.prefab");
        foreach (string model in new[] { "Case", "Part", "Dial" })
            Load<GameObject>(Root + "Art/Models/" + model + ".fbx");
        coat = Load<Material>(Root + "Art/Materials/BoardCoat.mat");
        ink = MaterialAsset("Ink", "Universal Render Pipeline/Unlit");
        glow = MaterialAsset("Focus", "BombSquad/Focus");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.76f, 0.78f, 0.82f);
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = 0.6f;
        GameObject lamp = new GameObject("Light");
        lamp.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
        Light sun = lamp.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.35f;
        sun.color = new Color(1f, 0.965f, 0.915f);
        sun.shadows = LightShadows.None;
        var rig = Spawn(Root + "XR/RoomRig.prefab", null).GetComponent<RoomRig>();
        var panel = Spawn(Root + "UI/BoardUI.prefab", null).GetComponent<BoardUI>();
        var body = MakeBoard();
        var game = new GameObject("Game");
        var round = game.AddComponent<Round>();
        round.rig = rig;
        round.ui = panel;
        round.board = body;
        round.part = body.GetComponentInChildren<Part>();
        round.dial = body.GetComponentInChildren<Dial>();
        round.partGrip = round.part.GetComponent<Collider>();
        round.dialGrip = round.dial.GetComponent<Collider>();
        round.partGlow = round.part.GetComponent<Glow>();
        round.dialGlow = round.dial.GetComponent<Glow>();
        round.socketLight = body.Find("TokenSet/SlotLight").gameObject;
        round.marks = new[] { body.Find("TokenSet/PartMark").gameObject, body.Find("DialSet/DialMark").gameObject };
        round.place = game.AddComponent<Place>();
        round.place.footprint = Footprint();
        round.input = game.AddComponent<InputMode>();
        round.input.rig = rig;
        round.input.rays = new LineRenderer[2];
        round.input.dots = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            string side = i == 0 ? "Left" : "Right";
            var ray = Line(side + "Ray", game.transform, new[] { Vector3.zero, Vector3.forward }, 0.0028f, false);
            ray.useWorldSpace = true;
            ray.enabled = false;
            round.input.rays[i] = ray;
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = side + "Dot";
            UnityEngine.Object.DestroyImmediate(dot.GetComponent<Collider>());
            dot.transform.SetParent(game.transform, false);
            dot.transform.localScale = Vector3.one * 0.008f;
            dot.GetComponent<Renderer>().sharedMaterial = ink;
            dot.SetActive(false);
            round.input.dots[i] = dot.transform;
        }
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Selection.activeObject = game;
        Debug.Log("Bomb Squad: Main ready");
    }

    static Transform MakeBoard()
    {
        Transform body = new GameObject("Board").transform;
        Visual("Case", body);
        Transform home = Node("Home", body, Home);
        Transform slot = Node("Slot", body, Socket);
        Transform partRoot = ActiveModel("Part", body);
        var part = partRoot.GetComponent<Part>();
        partRoot.localPosition = Home;
        part.home = home;
        part.slot = slot;
        PrefabUtility.RecordPrefabInstancePropertyModifications(part);
        PrefabUtility.RecordPrefabInstancePropertyModifications(partRoot);
        Transform dial = ActiveModel("Dial", body);
        dial.localPosition = Axis;
        PrefabUtility.RecordPrefabInstancePropertyModifications(dial);
        Vector3[] corners =
        {
            new Vector3(-0.032f,0,-0.031f), new Vector3(-0.021f,0,-0.036f),
            new Vector3(0.018f,0,-0.036f), new Vector3(0.032f,0,-0.022f),
            new Vector3(0.032f,0,0.023f), new Vector3(0.023f,0,0.036f),
            new Vector3(-0.013f,0,0.036f), new Vector3(-0.032f,0,0.018f)
        };
        var slotLight = Line("SlotLight", body, corners, 0.0035f, true);
        slotLight.transform.localScale = Vector3.one * 1.085f;
        slotLight.transform.localPosition = Socket + Vector3.up * 0.0025f;
        slotLight.gameObject.SetActive(false);
        Vector3[] tick = { new Vector3(-0.004f, 0, 0), new Vector3(-0.001f, 0, -0.003f), new Vector3(0.006f, 0, 0.005f) };
        var mark = Line("PartMark", body, tick, 0.0032f, false);
        mark.transform.localPosition = Socket + new Vector3(-0.047f, 0.0025f, 0);
        mark.gameObject.SetActive(false);
        mark = Line("DialMark", body, tick, 0.0032f, false);
        mark.transform.localPosition = Axis + new Vector3(0.079f, 0.003f, 0);
        mark.gameObject.SetActive(false);
        FitModules(body);
        return KeepPrefab(body.gameObject, "Board", null);
    }

    [MenuItem("Bomb Squad/Fit Case Parts")]
    public static void FitParts()
    {
        using (var edit = new PrefabUtility.EditPrefabContentsScope(Prefabs + "Board.prefab"))
            FitModules(edit.prefabContentsRoot.transform);
    }

    static void FitModules(Transform body)
    {
        if (!body.TryGetComponent<BoxCollider>(out var shell))
            shell = body.gameObject.AddComponent<BoxCollider>();
        shell.center = new Vector3(0, .1265f, 0);
        shell.size = new Vector3(.36f, .253f, .128f);
        if (body.Find("TokenSet"))
        {
            DialGuide(body.Find("DialSet"));
            return;
        }
        var token = Node("TokenSet", body, Vector3.zero);
        var wheel = Node("DialSet", body, Vector3.zero);
        Fit(body, token, "Home", new Vector3(0, .019f, .027f), 1f);
        Fit(body, token, "Slot", new Vector3(0, .019f, -.025f), 1f);
        Fit(body, token, "Part", new Vector3(0, .019f, .027f), .56f);
        Fit(body, token, "SlotLight", new Vector3(0, .02f, -.025f), .62f);
        Fit(body, token, "PartMark", new Vector3(.039f, .021f, -.024f), .84f);
        Fit(body, wheel, "Dial", new Vector3(0, .018f, 0), .68f);
        Fit(body, wheel, "DialMark", new Vector3(.043f, .022f, .036f), .8f);
        DialGuide(wheel);
    }

    static void DialGuide(Transform wheel)
    {
        ink = AssetDatabase.LoadAssetAtPath<Material>(Prefabs + "Ink.mat");
        var points = new[] { Vector3.forward * .005f, Vector3.right * .005f, Vector3.back * .005f, Vector3.left * .005f };
        var goal = wheel.Find("Goal");
        if (!goal)
            goal = Line("Goal", wheel, points, .0023f, true).transform;
        goal.localPosition = new Vector3(-.035f, .025f, .034f);
    }

    static void Fit(Transform root, Transform owner, string name, Vector3 point, float scale)
    {
        var item = root.Find(name);
        item.SetParent(owner, false);
        item.localPosition = point;
        item.localScale = Vector3.one * scale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(item);
    }

    static Transform ActiveModel(string name, Transform parent)
    {
        Transform root = new GameObject(name).transform;
        Transform art = Visual(name, root);
        var box = root.gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        if (name == "Part")
        {
            root.gameObject.AddComponent<Part>();
            box.center = Vector3.up * 0.0185f;
            box.size = new Vector3(0.063f, 0.037f, 0.072f);
        }
        else
        {
            root.gameObject.AddComponent<Dial>();
            box.center = Vector3.up * 0.0125f;
            box.size = new Vector3(0.12f, 0.025f, 0.12f);
        }
        var faces = art.GetComponentsInChildren<MeshFilter>();
        var effect = root.gameObject.AddComponent<Glow>();
        effect.surfaces = new Renderer[faces.Length];
        for (int i = 0; i < faces.Length; i++)
        {
            Transform layer = Node("Focus", faces[i].transform, Vector3.zero);
            layer.gameObject.AddComponent<MeshFilter>().sharedMesh = faces[i].sharedMesh;
            MeshRenderer surface = layer.gameObject.AddComponent<MeshRenderer>();
            Material[] layers = new Material[faces[i].sharedMesh.subMeshCount];
            for (int n = 0; n < layers.Length; n++)
                layers[n] = glow;
            surface.sharedMaterials = layers;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.enabled = false;
            effect.surfaces[i] = surface;
        }
        return KeepPrefab(root.gameObject, name, parent);
    }

    static Transform Visual(string name, Transform parent)
    {
        var mesh = Spawn(Root + "Art/Models/" + name + ".fbx", parent);
        if (name == "Case")
            return mesh.transform;
        foreach (Renderer renderer in mesh.GetComponentsInChildren<MeshRenderer>())
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = coat;
            renderer.sharedMaterials = mats;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        return mesh.transform;
    }

    static Transform Footprint()
    {
        var root = new GameObject("Footprint");
        Vector3[] loop =
        {
            new Vector3(-0.222f,0,-0.145f), new Vector3(0.222f,0,-0.145f),
            new Vector3(0.23f,0,-0.137f), new Vector3(0.23f,0,0.137f),
            new Vector3(0.222f,0,0.145f), new Vector3(-0.222f,0,0.145f),
            new Vector3(-0.23f,0,0.137f), new Vector3(-0.23f,0,-0.137f)
        };
        var back = Line("Edge", root.transform, loop, 0.0080f, true);
        back.sharedMaterial = MaterialAsset("Edge", "Universal Render Pipeline/Unlit");
        back.sharedMaterial.SetColor("_BaseColor", new Color(0.075f, 0.085f, 0.105f));
        EditorUtility.SetDirty(back.sharedMaterial);
        Line("Outline", root.transform, loop, 0.0042f, true).transform.localPosition = Vector3.up * 0.001f;
        return KeepPrefab(root, "Footprint", null);
    }

    static LineRenderer Line(string name, Transform parent, Vector3[] points, float width, bool loop)
    {
        var line = Node(name, parent, Vector3.zero).gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = loop;
        line.sharedMaterial = ink;
        line.widthMultiplier = width;
        line.numCornerVertices = 0;
        line.numCapVertices = 0;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.positionCount = points.Length;
        line.SetPositions(points);
        return line;
    }

    static Transform KeepPrefab(GameObject source, string name, Transform parent)
    {
        string path = Prefabs + name + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(source, path);
        UnityEngine.Object.DestroyImmediate(source);
        return Spawn(path, parent).transform;
    }

    static GameObject Spawn(string path, Transform parent)
    {
        return (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(path), parent);
    }

    static T Load<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset)
            throw new InvalidOperationException("Missing asset " + path);
        return asset;
    }

    static Transform Node(string name, Transform parent, Vector3 position)
    {
        Transform node = new GameObject(name).transform;
        node.SetParent(parent, false);
        node.localPosition = position;
        return node;
    }

    static Material MaterialAsset(string name, string shader)
    {
        string path = Prefabs + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat)
            return mat;
        mat = new Material(Shader.Find(shader));
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
