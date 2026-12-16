using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class GuideBuild
{
    const string Folder = "Assets/Game/UI/";
    static TMP_FontAsset font;
    static Material textInk;
    static Material lineInk;

    [MenuItem("Bomb Squad/Make Guide")]
    public static void Make()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Folder + "Fonts/BoardType.asset");
        textInk = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Art/Guide/GuideType.mat");
        lineInk = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Art/ConsoleLine.mat");
        var root = new GameObject("Guide", typeof(RectTransform), typeof(Canvas), typeof(Guide));
        try
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 120;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            var rect = (RectTransform)root.transform;
            rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(520, 425);
            rect.localScale = Vector3.one * .000534f;
            rect.localPosition = new Vector3(-.211f, .107f, .62f);
            var guide = root.GetComponent<Guide>();
            guide.touchType = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Art/ConsoleType.mat");
            var scope = Picture(rect, "Sight", 0, 4, 56, 56);
            guide.lens = Picture(scope, "Lens", 11.5f, 11.5f, 33, 33);
            guide.symbol = guide.lens.GetComponent<Image>();
            guide.sight = guide.symbol.sprite;
            guide.buttons = SpriteFor("Buttons");
            guide.press = SpriteFor("Press");
            guide.grip = SpriteFor("Grip");
            guide.stick = SpriteFor("Stick");
            guide.lens.pivot = Vector2.one * .5f;
            guide.lens.anchoredPosition = new Vector2(28, -28);
            guide.range = Picture(rect, "Range", 64, 0, 150, 10);
            guide.meter = Box(rect, "Meter", 65, 0, 108, 10);
            guide.cells = new Image[4];
            for (int i = 0; i < guide.cells.Length; i++)
            {
                var cell = Picture(guide.meter, "Cell", i * 26, 0, 24, 9);
                guide.cells[i] = Picture(cell, "Lit", 0, 0, 24, 9).GetComponent<Image>();
                guide.cells[i].enabled = false;
            }
            guide.meter.gameObject.SetActive(false);
            guide.title = Word(rect, "Title", 64, 12, 450, 100, 36, TextAlignmentOptions.TopLeft);
            var words = FieldWords.Text;
            guide.title.text = words.trim;
            guide.detail = Word(rect, "Detail", 64, 55, 450, 80, 30, TextAlignmentOptions.TopLeft);
            guide.detail.gameObject.SetActive(false);
            guide.edge = Picture(rect, "Edge", 5, 61, 138, 9);
            guide.binds = new Guide.Bind[6];
            string[] keys = { "RT", "Y", "X", "B", "A", "R" };
            string[] actions = { words.select, words.virtualTable, words.undo, words.menu, words.scan, words.distance };
            for (int i = 0; i < guide.binds.Length; i++)
            {
                var row = Box(rect, "Bind" + (i + 1), 5, 80 + i * 44, 456, 43);
                var ink = row.gameObject.AddComponent<CanvasGroup>();
                Picture(row, "Key", 0, 3, 68, 38);
                var touch = Picture(row, "Touch", 0, 3, 77, 38).gameObject.AddComponent<CanvasGroup>();
                touch.alpha = 0f;
                var key = Word(row, "Button", 1, 3, 62, 36, 28, TextAlignmentOptions.Midline);
                key.text = keys[i];
                var label = Word(row, "Action", 78, 0, 375, 43, 31, TextAlignmentOptions.MidlineLeft);
                label.text = actions[i];
                guide.binds[i] = new Guide.Bind { row = row.gameObject, key = key, label = label, light = touch, ink = ink };
            }
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "Resources/Guide.prefab");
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

    static RectTransform Picture(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = Box(parent, name, x, y, w, h);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = SpriteFor(name);
        image.material = lineInk;
        image.raycastTarget = false;
        return rect;
    }

    static Sprite SpriteFor(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "Art/Guide/" + name + ".png");
        if (!sprite)
            throw new System.InvalidOperationException(name);
        return sprite;
    }

    static TMP_Text Word(Transform parent, string name, float x, float y, float w, float h, int size, TextAlignmentOptions align)
    {
        var rect = Box(parent, name, x, y, w, h);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSharedMaterial = textInk;
        text.fontSize = size;
        text.enableAutoSizing = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.alignment = align;
        text.raycastTarget = false;
        return text;
    }
}
