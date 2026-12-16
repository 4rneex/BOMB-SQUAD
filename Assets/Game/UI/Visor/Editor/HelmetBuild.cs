using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class HelmetBuild
{
    const string Folder = "Assets/Game/UI/Visor/";
    const string Prefab = Folder + "Resources/Helmet.prefab";

    [Serializable]
    class Data
    {
        public int pages;
        public Row[] layers;
    }

    [Serializable]
    class Row
    {
        public string name;
        public float depth;
        public float drift;
        public float fadeIn;
        public float fadeLength;
        public float fadeOut;
        public int button;
        public int[] frames;
        public HelmTile[] tiles;
    }

    [MenuItem("Bomb Squad/Build Helmet")]
    public static void Make()
    {
        var data = JsonUtility.FromJson<Data>(File.ReadAllText(Folder + "Art/Layers.json"));
        var pages = new Texture2D[data.pages];
        for (int i = 0; i < data.pages; i++)
            pages[i] = Atlas(i);
        var root = new GameObject("Helmet");
        try
        {
            var helmet = root.AddComponent<Helmet>();
            helmet.pages = pages;
            helmet.pick = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "Art/Pick.wav");
            helmet.speaker = root.AddComponent<AudioSource>();
            helmet.speaker.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + "Art/BootRadio.wav");
            helmet.speaker.playOnAwake = false;
            helmet.speaker.spatialBlend = 0f;
            var screen = Child("Screen", root.transform);
            screen.localPosition = new Vector3(0f, 0f, 1.35f);
            screen.localScale = Vector3.one * 0.00167f;
            screen.sizeDelta = new Vector2(1200f, 660f);
            var canvas = screen.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 60;
            helmet.screen = screen.gameObject;
            helmet.layers = new HelmLayer[data.layers.Length];
            for (int i = 0; i < data.layers.Length; i++)
                helmet.layers[i] = Layer(screen, data.layers[i]);
            VisorInk.Apply(root);
            if (!helmet.pick || !helmet.speaker.clip || !PrefabUtility.SaveAsPrefabAsset(root, Prefab))
                throw new InvalidOperationException("Helmet prefab could not be saved.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
    }

    static Texture2D Atlas(int index)
    {
        string path = Folder + "Art/Sheet" + index + ".png";
        var settings = (TextureImporter)AssetImporter.GetAtPath(path);
        settings.textureType = TextureImporterType.Default;
        settings.mipmapEnabled = false;
        settings.alphaIsTransparency = true;
        settings.sRGBTexture = true;
        settings.filterMode = FilterMode.Bilinear;
        settings.wrapMode = TextureWrapMode.Clamp;
        settings.maxTextureSize = 2048;
        var android = settings.GetPlatformTextureSettings("Android");
        android.name = "Android";
        android.overridden = true;
        android.maxTextureSize = 2048;
        android.format = TextureImporterFormat.ASTC_4x4;
        settings.SetPlatformTextureSettings(android);
        if (AssetDatabase.WriteImportSettingsIfDirty(path))
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static HelmLayer Layer(RectTransform parent, Row row)
    {
        var holder = Child(row.name, parent);
        var layer = holder.gameObject.AddComponent<HelmLayer>();
        layer.frames = row.frames;
        layer.tiles = row.tiles;
        layer.depth = row.depth;
        layer.drift = row.drift;
        layer.fadeIn = row.fadeIn;
        layer.fadeLength = row.fadeLength;
        layer.fadeOut = row.fadeOut;
        layer.button = row.button;
        switch (row.name)
        {
            case "Top left":
            case "Top right":
                layer.part = HelmLayer.Part.Shell;
                break;
            case "Top rail":
            case "Left ticks":
            case "Right ticks":
            case "Lower left":
            case "Lower right":
                layer.part = HelmLayer.Part.Shell;
                layer.fieldMark = true;
                break;
            case "Shift":
            case "Key B":
            case "Guide":
                layer.part = HelmLayer.Part.Shift;
                break;
            case "Training":
            case "Training line":
            case "Key A":
                layer.part = HelmLayer.Part.Training;
                break;
            case "Lens":
            case "Lens center":
            case "Signals":
            case "Meter":
                layer.part = HelmLayer.Part.Scan;
                break;
        }
        if (row.tiles.Length == 0 || row.tiles[0].uv.width <= 0f)
            throw new InvalidOperationException("Missing visor art for " + row.name);
        var tile = row.tiles[row.tiles.Length - 1];
        layer.retreat = new Vector2(-tile.center.x * 0.12f, -tile.center.y * 0.12f);
        var art = Child("Art", holder);
        if (layer.part == HelmLayer.Part.Shell)
        {
            layer.depth *= .84f;
            layer.drift *= .84f;
            layer.art = art.gameObject.AddComponent<RimStrip>();
        }
        else
            layer.art = art.gameObject.AddComponent<RawImage>();
        layer.art.raycastTarget = false;
        layer.art.enabled = false;
        if (layer.button != 0)
        {
            var line = Child("Touch", art);
            line.anchoredPosition = new Vector2(0f, -14f);
            line.sizeDelta = new Vector2(21f, 2.1f);
            var mark = line.gameObject.AddComponent<Image>();
            mark.raycastTarget = false;
            mark.enabled = false;
            layer.touchMark = mark;
        }
        return layer;
    }

    static RectTransform Child(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        return rect;
    }
}
