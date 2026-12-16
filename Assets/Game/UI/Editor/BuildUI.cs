using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class BuildUI
{
    const string Folder = "Assets/Game/UI/";
    static readonly Color Ink = new Color32(24, 34, 39, 255);
    static readonly Color Paper = new Color32(231, 237, 236, 255);
    static readonly Color Soft = new Color32(171, 189, 192, 255);
    static readonly Color KeyColor = new Color32(47, 61, 67, 255);
    static readonly Color White = Color.white;

    static TMP_FontAsset font;
    static AnimationClip appear;
    static AnimationClip focus;
    static Words words;

    [Serializable]
    class Words
    {
        public string brand, training, mission, practiceNote, missionNote;
        public string checkPlace, findTable, accept, manual;
        public string win, end, trained, retry, menu, of, partHint, dialHint, access, noAccess;
    }

    [MenuItem("Tools/Bomb Squad/Build UI")]
    public static void Make()
    {
        TextAsset copy = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "Copy.json");
        words = JsonUtility.FromJson<Words>(copy.text);
        foreach (string name in new[] { "Panel", "Slant", "Strip", "Mark", "Arrow" })
            PrepareIcon(name);
        font = PrepareFont();
        appear = Fade("Appear", 0.08f, 0.16f, WrapMode.Once);
        focus = Fade("Focus", 0f, 0.09f, WrapMode.ClampForever);
        var preview = EditorSceneManager.NewPreviewScene();
        var root = new GameObject("BoardUI");
        SceneManager.MoveGameObjectToScene(root, preview);
        try
        {
            BoardUI ui = root.AddComponent<BoardUI>();
            RectTransform menu = Page("Menu", root, 640, 300);
            RectTransform place = Page("Place", root, 640, 318);
            RectTransform status = Page("Status", root, 360, 82);
            RectTransform result = Page("Result", root, 640, 290);
            ui.menu = menu.gameObject;
            ui.place = place.gameObject;
            ui.status = status.gameObject;
            ui.result = result.gameObject;
            Menu(menu);
            Place(place, ui);
            Status(status, ui);
            Result(result, ui);
            Tip(root, ui);
            Audio(root, ui);
            ui.checkPlace = words.checkPlace;
            ui.findTable = words.findTable;
            ui.noAccess = words.noAccess;
            ui.winText = words.win;
            ui.endText = words.end;
            ui.trainedText = words.trained;
            ui.scoreWord = words.of;
            ui.partHint = words.partHint;
            ui.dialHint = words.dialHint;
            place.gameObject.SetActive(false);
            status.gameObject.SetActive(false);
            result.gameObject.SetActive(false);
            ui.tip.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "BoardUI.prefab", out bool saved);
            if (!saved)
                throw new InvalidOperationException("Could not save BoardUI");
            AssetDatabase.SaveAssets();
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    static void PrepareIcon(string name)
    {
        string path = Folder + "Art/" + name + ".png";
        var source = (TextureImporter)AssetImporter.GetAtPath(path);
        if (source.textureType == TextureImporterType.Sprite && source.spriteImportMode == SpriteImportMode.Single && !source.mipmapEnabled)
            return;
        source.textureType = TextureImporterType.Sprite;
        source.spriteImportMode = SpriteImportMode.Single;
        source.mipmapEnabled = false;
        source.alphaIsTransparency = true;
        source.textureCompression = TextureImporterCompression.Uncompressed;
        source.SaveAndReimport();
    }

    static TMP_FontAsset PrepareFont()
    {
        string path = Folder + "Fonts/BoardType.asset";
        var saved = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        Font source = AssetDatabase.LoadAssetAtPath<Font>(Folder + "Fonts/BoardSans.ttf");
        TMP_FontAsset asset = saved;
        if (asset)
        {
            asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("m_SourceFontFile").objectReferenceValue = source;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            asset.ClearFontAssetData();
            if (FontEngine.LoadFontFace(source, 64) != FontEngineError.Success)
                throw new InvalidOperationException("Could not load BoardSans");
            asset.faceInfo = FontEngine.GetFaceInfo();
        }
        else
        {
            asset = TMP_FontAsset.CreateFontAsset(source, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        }
        asset.name = "BoardType";
        asset.material.name = "BoardType";
        asset.atlasTexture.name = "Letters";
        var glyphs = new List<uint>();
        for (uint code = 32; code <= 126; code++)
            glyphs.Add(code);
        for (uint code = 1040; code <= 1103; code++)
            glyphs.Add(code);
        glyphs.Add(1025);
        glyphs.Add(1105);
        glyphs.Add(183);
        glyphs.Add(215);
        if (!asset.TryAddCharacters(glyphs.ToArray(), out uint[] missing))
            throw new InvalidOperationException("Missing UI letters: " + string.Join(", ", missing));
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        if (!saved)
        {
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
        }
        EditorUtility.SetDirty(asset.atlasTexture);
        EditorUtility.SetDirty(asset.material);
        EditorUtility.SetDirty(asset);
        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(Folder + "Resources/TMP Settings.asset");
        var data = new SerializedObject(settings);
        data.FindProperty("m_defaultFontAsset").objectReferenceValue = asset;
        data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return asset;
    }

    static AnimationClip Fade(string name, float start, float duration, WrapMode wrap)
    {
        string path = Folder + "Motion/" + name + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip)
            return clip;
        clip = new AnimationClip();
        clip.legacy = true;
        clip.name = name;
        clip.wrapMode = wrap;
        clip.SetCurve("", typeof(CanvasGroup), "m_Alpha", AnimationCurve.EaseInOut(0f, start, duration, 1f));
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static RectTransform Rect(string name, Transform owner, float x, float y, float w, float h)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = 5;
        RectTransform box = (RectTransform)obj.transform;
        box.SetParent(owner, false);
        box.sizeDelta = new Vector2(w, h);
        box.anchoredPosition = new Vector2(x, y);
        return box;
    }

    static RectTransform CanvasRoot(string name, GameObject owner, float w, float h)
    {
        RectTransform box = Rect(name, owner.transform, 0, 0, w, h);
        Canvas canvas = box.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
        box.localScale = Vector3.one * 0.0005f;
        return box;
    }

    static RectTransform Page(string name, GameObject root, int w, int h)
    {
        RectTransform box = CanvasRoot(name, root, w, h);
        box.gameObject.AddComponent<CanvasGroup>();
        Animation motion = box.gameObject.AddComponent<Animation>();
        motion.AddClip(appear, "Appear");
        motion.clip = appear;
        motion.playAutomatically = false;
        if (name == "Status")
            return box;
        string face = "Panel";
        Shape("Rim", box, 0, 0, w, h, face, Ink);
        Shape("Shell", box, 0, 0, w - 12, h - 10, face, Paper);
        return box;
    }

    static Image Shape(string name, Transform owner, float x, float y, float w, float h, string sprite, Color color)
    {
        RectTransform box = Rect(name, owner, x, y, w, h);
        Image image = box.gameObject.AddComponent<Image>();
        if (sprite != null)
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "Art/" + sprite + ".png");
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text Text(string name, Transform owner, string value, float x, float y, float w, float h, int size, Color color, TextAlignmentOptions align)
    {
        RectTransform box = Rect(name, owner, x, y, w, h);
        var label = box.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.text = value;
        label.color = color;
        label.alignment = align;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.richText = false;
        label.raycastTarget = false;
        return label;
    }

    static void Mark(Transform box, int x, int y)
    {
        Shape("Mark", box, x, y, 20, 31, "Mark", Ink);
        Shape("Mark", box, x + 14, y, 20, 31, "Mark", Ink);
    }

    static void Menu(RectTransform box)
    {
        Mark(box, -215, 73);
        Text("Title", box, words.brand, 53, 73, 440, 66, 48, Ink, TextAlignmentOptions.Left);
        Shape("Rule", box, 3, 14, 510, 6, null, KeyColor);
        Button(box, "training", words.training, words.practiceNote, -145, -61, 266, 97);
        Button(box, "mission", words.mission, words.missionNote, 120, -61, 266, 97);
    }

    static void Place(RectTransform box, BoardUI ui)
    {
        Mark(box, -217, 90);
        ui.placeTitle = Text("Title", box, words.checkPlace, 44, 90, 426, 68, 32, Ink, TextAlignmentOptions.Left);
        ui.accept = Button(box, "accept", words.accept, "", -130, -1, 259, 75);
        ui.manualKey = Button(box, "manual", words.manual, "", 130, -1, 259, 75);
        ui.accessKey = Button(box, "access", words.access, "", 0, -1, 450, 75);
        ui.accessKey.gameObject.SetActive(false);
        Button(box, "menu", words.menu, "", -25, -91, 230, 61);
    }

    static void Status(RectTransform box, BoardUI ui)
    {
        ui.score = Text("Score", box, "0 " + words.of + " 2", -72, 0, 160, 62, 31, White, TextAlignmentOptions.Center);
        Shade(ui.score);
        Shape("Slash", box, -93, -3, 13, 22, "Mark", White);
        Shape("Rail", box, 12, -23, 97, 3, null, White);
        ui.clock = Text("Time", box, "00:00", 84, 0, 155, 62, 36, Ink, TextAlignmentOptions.Center);
    }

    static void Result(RectTransform box, BoardUI ui)
    {
        ui.outcome = Text("Title", box, words.trained, -10, 70, 427, 60, 32, Ink, TextAlignmentOptions.Left);
        ui.total = Text("Score", box, "2 " + words.of + " 2", 218, 70, 116, 55, 27, Ink, TextAlignmentOptions.Right);
        Shape("Rule", box, 3, 10, 510, 6, null, KeyColor);
        Button(box, "retry", words.retry, "", -145, -60, 266, 83);
        Button(box, "menu", words.menu, "", 120, -60, 266, 83);
    }

    static UIKey Button(Transform parent, string id, string title, string note, int x, int y, int w, int h)
    {
        RectTransform box = Rect(id, parent, x, y, w, h);
        var key = box.gameObject.AddComponent<UIKey>();
        key.id = id;
        key.face = box.gameObject.AddComponent<CanvasGroup>();
        var hit = box.gameObject.AddComponent<BoxCollider>();
        hit.size = new Vector3(w - 22, h, 9);
        key.hit = hit;
        ButtonFace("Base", box, w, h, title, note, KeyColor, White, Soft);
        var overlay = ButtonFace("Focus", box, w, h, title, note, White, Ink, KeyColor);
        key.focus = overlay.gameObject.AddComponent<CanvasGroup>();
        key.focus.alpha = 0;
        key.reveal = overlay.gameObject.AddComponent<Animation>();
        key.reveal.playAutomatically = false;
        key.reveal.AddClip(focus, "Focus");
        key.reveal.clip = focus;
        return key;
    }

    static RectTransform ButtonFace(string name, Transform box, int w, int h, string title, string note, Color fill, Color ink, Color muted)
    {
        var face = Rect(name, box, 0, 0, w, h);
        string plate = w > 400 ? "Strip" : "Slant";
        Shape("Plate", face, 0, 0, w, h, plate, fill);
        if (string.IsNullOrEmpty(note))
        {
            Text("Label", face, title, 0, 0, w - 33, 48, 27, ink, TextAlignmentOptions.Center);
        }
        else
        {
            Text("Label", face, title, -1, 13, w - 62, 48, 27, ink, TextAlignmentOptions.Left);
            Text("Mode", face, note, -1, -22, w - 62, 34, 20, muted, TextAlignmentOptions.Left);
            Shape("Arrow", face, w / 2 - 32, 13, 17, 17, "Arrow", ink);
        }
        return face;
    }

    static void Tip(GameObject root, BoardUI ui)
    {
        var tip = new GameObject("Callout");
        tip.transform.SetParent(root.transform, false);
        ui.tip = tip;
        var card = CanvasRoot("Card", tip, 253, 54);
        ui.tipCard = card;
        Shape("Rail", card, -29, -20, 163, 3, null, White);
        Shape("Slash", card, 91, -16, 9, 12, "Mark", White);
        ui.hint = Text("Hint", card, words.partHint, 0, 0, 264, 48, 20, White, TextAlignmentOptions.Center);
        Shade(ui.hint);
        var line = tip.AddComponent<LineRenderer>();
        line.positionCount = 3;
        line.useWorldSpace = true;
        line.widthMultiplier = 0.0032f;
        line.numCapVertices = 0;
        line.numCornerVertices = 0;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sharedMaterial = WireMaterial();
        ui.wire = line;
    }

    static void Shade(TMP_Text label)
    {
        var shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(1.4f, -1.4f);
        shadow.effectColor = new Color(0, 0, 0, 0.82f);
    }

    static Material WireMaterial()
    {
        string path = Folder + "Art/Wire.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat)
            return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.name = "Wire";
        mat.SetColor("_BaseColor", White);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void Audio(GameObject root, BoardUI ui)
    {
        ui.speaker = root.AddComponent<AudioSource>();
        ui.speaker.playOnAwake = false;
        ui.speaker.spatialBlend = 0.65f;
        ui.speaker.minDistance = 0.45f;
        ui.speaker.maxDistance = 3f;
        ui.speaker.volume = 0.63f;
        ui.speaker.dopplerLevel = 0f;
        ui.hover = Clip("Hover");
        ui.click = Clip("Click");
        ui.snap = Clip("Snap");
        ui.turn = Clip("Turn");
        ui.win = Clip("Win");
        ui.end = Clip("End");
    }

    static AudioClip Clip(string name)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "Audio/" + name + ".wav");
    }
}
