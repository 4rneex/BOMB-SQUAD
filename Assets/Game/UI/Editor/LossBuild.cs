using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class LossBuild
{
    const string Ui = "Assets/Game/UI/";
    const string Art = Ui + "Art/Loss/";
    static Material line;
    static Material type;
    static TMP_FontAsset font;

    [MenuItem("Bomb Squad/Make Loss")]
    public static void Make()
    {
        line = AssetDatabase.LoadAssetAtPath<Material>(Ui + "Art/ConsoleLine.mat");
        type = AssetDatabase.LoadAssetAtPath<Material>(Ui + "Art/ConsoleType.mat");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Ui + "Fonts/BoardType.asset");
        var burst = MakeBurst();
        var root = new GameObject("LossView", typeof(LossView));
        try
        {
            var loss = root.GetComponent<LossView>();
            loss.blast = burst;
            var canvas = new GameObject("Glass", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(root.transform, false);
            var view = (RectTransform)canvas.transform;
            view.localPosition = new Vector3(0, -.015f, .64f);
            view.localScale = Vector3.one * .00068f;
            view.sizeDelta = new Vector2(748, 280);
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 295;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            var black = Box(view, "Black", -16000, -16000, 32768, 32768);
            loss.black = black.gameObject.AddComponent<Image>();
            loss.black.material = line;
            loss.black.color = Color.black;
            loss.black.raycastTarget = false;
            var front = Box(view, "Fire", -16000, -16000, 32768, 32768);
            loss.front = front.gameObject.AddComponent<Image>();
            loss.front.material = Fire();
            loss.front.raycastTarget = false;
            loss.front.enabled = false;
            var panel = Box(view, "Panel", 0, 0, 748, 280);
            loss.panel = panel.gameObject.AddComponent<CanvasGroup>();
            Pic(panel, "Braces", 0, 0, 748, 216);
            var badge = Pic(panel, "Seal", 18, 51, 110, 110);
            loss.badge = badge.rectTransform;
            loss.badge.pivot = Vector2.one * .5f;
            loss.badge.anchoredPosition = new Vector2(73, -106);
            Pic(panel, "Trace", 157, 14, 520, 36);
            var title = Word(panel, "Title", 153, 62, 556, 95, 68, "Вы проиграли", TextAlignmentOptions.MidlineLeft);
            loss.heading = title.rectTransform;
            Pic(panel, "FaultLine", 12, 160, 678, 33);
            loss.count = Word(panel, "Count", 600, 139, 92, 28, 21, "00 / 04", TextAlignmentOptions.MidlineRight);
            loss.count.color = new Color(.73f, .78f, .77f);
            loss.marks = new Image[4];
            for (int i = 0; i < loss.marks.Length; i++)
            {
                var cell = Pic(panel, "Cell", 440 + i * 34, 150, 29, 11, "Guide/");
                var lit = Pic(cell.transform, "Lit", 0, 0, 29, 11, "Guide/");
                lit.enabled = false;
                loss.marks[i] = lit;
            }
            var options = Box(panel, "Controls", 157, 204, 533, 54);
            loss.controls = options.gameObject.AddComponent<CanvasGroup>();
            loss.contact = new CanvasGroup[2];
            loss.keys = new TMP_Text[2];
            for (int i = 0; i < 2; i++)
            {
                var row = Box(options, i == 0 ? "Retry" : "Menu", i * 268, 0, 259, 53);
                Pic(row, "Contact", 0, 2, 68, 37);
                var light = Pic(row, "ContactOn", 0, 2, 68, 37);
                loss.contact[i] = light.gameObject.AddComponent<CanvasGroup>();
                loss.contact[i].alpha = 0f;
                loss.keys[i] = Word(row, "Key", 0, 0, 64, 40, 28, i == 0 ? "A" : "B", TextAlignmentOptions.Midline);
                Word(row, "Label", 79, 0, 176, 40, 30, i == 0 ? "Повторить" : "В меню", TextAlignmentOptions.MidlineLeft);
            }
            PrefabUtility.SaveAsPrefabAsset(root, Ui + "Resources/LossView.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, -y);
        return rect;
    }

    static Image Pic(Transform parent, string name, float x, float y, float w, float h, string folder = "Loss/")
    {
        var img = Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Ui + "Art/" + folder + name + ".png");
        if (!img.sprite)
            throw new System.InvalidOperationException(name);
        img.material = line;
        img.raycastTarget = false;
        return img;
    }

    static TMP_Text Word(Transform parent, string name, float x, float y, float w, float h, float size, string value, TextAlignmentOptions align)
    {
        var t = Box(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSharedMaterial = type;
        t.fontSize = size;
        t.text = value;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static Material Ink(string name)
    {
        string path = Art + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("BombSquad/Burst"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + ".png");
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Fire()
    {
        string path = Art + "Front.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("BombSquad/FireFront"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetTexture("_Cloud", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Front.png"));
        m.SetTexture("_Flow", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Flow.png"));
        EditorUtility.SetDirty(m);
        return m;
    }

    static ParticleSystem MakeBurst()
    {
        var root = new GameObject("Impact", typeof(ParticleSystem));
        try
        {
            var core = root.GetComponent<ParticleSystem>();
            Clouds(core, "Flame", 7, .52f, .18f, .33f, 1.3f, .045f);
            var wave = Cloud(root, "Pressure", "Wave", 1, .32f, .22f, .22f, 0f, .001f);
            var waveSize = wave.sizeOverLifetime;
            waveSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, .35f, 1, 13f));
            var ring = wave.GetComponent<ParticleSystemRenderer>();
            ring.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            ring.sortingOrder = 1;
            var smoke = Cloud(root, "Smoke", "Smoke", 11, .85f, .28f, .47f, .9f, .09f);
            var smokeMain = smoke.main;
            smokeMain.startDelay = .045f;
            var veil = smoke.GetComponent<ParticleSystemRenderer>();
            veil.sortingOrder = -1;
            var flame = Cloud(root, "Roll", "Flame", 8, .56f, .2f, .37f, 1.65f, .10f);
            var flameMain = flame.main;
            flameMain.startDelay = .018f;
            var sparks = Cloud(root, "Sparks", "Ember", 34, .65f, .018f, .033f, 4.7f, .06f);
            var sparksMain = sparks.main;
            sparksMain.gravityModifier = .48f;
            var trails = sparks.GetComponent<ParticleSystemRenderer>();
            trails.renderMode = ParticleSystemRenderMode.Stretch;
            trails.velocityScale = .035f;
            trails.lengthScale = 1.6f;
            trails.sortingOrder = 2;
            var glow = new GameObject("Light").AddComponent<Light>();
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = Vector3.up * .15f;
            glow.type = LightType.Point;
            glow.range = 2.4f;
            glow.intensity = 0f;
            glow.color = new Color(1f, .49f, .20f);
            glow.shadows = LightShadows.None;
            var source = PrefabUtility.SaveAsPrefabAsset(root, Art + "Impact.prefab");
            return source.GetComponent<ParticleSystem>();
        }
        finally { Object.DestroyImmediate(root); }
    }

    static ParticleSystem Cloud(GameObject parent, string name, string texture, int count, float life, float small, float large, float speed, float radius)
    {
        var system = new GameObject(name, typeof(ParticleSystem)).GetComponent<ParticleSystem>();
        system.transform.SetParent(parent.transform, false);
        Clouds(system, texture, count, life, small, large, speed, radius);
        return system;
    }

    static void Clouds(ParticleSystem ps, string texture, int count, float life, float small, float large, float speed, float radius)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.duration = 1f;
        main.playOnAwake = false;
        main.useUnscaledTime = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * .75f, life);
        main.startSize = new ParticleSystem.MinMaxCurve(small, large);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .38f, speed);
        main.startRotation = new ParticleSystem.MinMaxCurve(-3.14f, 3.14f);
        main.maxParticles = count;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        ps.useAutoRandomSeed = false;
        ps.randomSeed = (uint)(8317 + count * 23);
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.rotation = new Vector3(-90, 0, 0);
        shape.radius = radius;
        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, .72f, 1, 2.4f));
        var colors = ps.colorOverLifetime;
        var ramp = new Gradient();
        ramp.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(.65f, .51f, .46f), 1) },
            new[] { new GradientAlphaKey(.98f, 0), new GradientAlphaKey(.92f, .38f), new GradientAlphaKey(0, 1) });
        colors.enabled = true;
        colors.color = ramp;
        var view = ps.GetComponent<ParticleSystemRenderer>();
        view.sharedMaterial = Ink(texture);
        view.maxParticleSize = 1.5f;
        view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        view.receiveShadows = false;
    }
}
