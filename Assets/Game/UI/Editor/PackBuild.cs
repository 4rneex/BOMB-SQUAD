using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class PackBuild
{
    const string Folder = "Assets/Game/UI/";
    static TMP_FontAsset font;

    [MenuItem("Bomb Squad/Make Inventory")]
    public static void Make()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Folder + "Fonts/BoardType.asset");
        var root = new GameObject("Inventory", typeof(RectTransform), typeof(Canvas), typeof(PackView));
        try
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 125;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(520, 220);
            rect.localScale = Vector3.one * .000533f;
            rect.localPosition = new Vector3(0f, -.0415f, .65f);
            var view = root.GetComponent<PackView>();
            view.body = Box(rect, "Assembly", 0, 0, 520, 220);
            view.panel = view.body.gameObject.AddComponent<CanvasGroup>();
            var body = view.body;
            var header = Box(body, "Header", 0, 0);
            Line(header, "Cut", -242, 87, -230, 103, 4, 1);
            Line(header, "Cut", -235, 87, -223, 103, 2, .65f);
            view.heading = Word(header, "Title", -212, 95, 194, 19);
            Line(header, "Rail", -62, 94, 81, 94, 1.5f, .55f);
            Line(header, "Step", 81, 94, 90, 101, 1.5f, .55f);
            Line(header, "Rail", 90, 101, 142, 101, 1.5f, .55f);
            view.count = Word(header, "Position", 149, 96, 74, 14);
            view.marks = new Image[5];
            for (int i = 0; i < 5; i++)
                view.marks[i] = Line(header, "Page" + (i + 1), 208 + i * 6, 90, 212 + i * 6, 100, 3, .7f);

            var frame = Box(body, "Viewer", -131, 0);
            Line(frame, "Top", -107, 44, -94, 58, 3, .95f);
            Line(frame, "Top", -94, 58, -66, 58, 2, .95f);
            Line(frame, "Bottom", 79, -58, 96, -58, 2, .75f);
            Line(frame, "Bottom", 96, -58, 108, -45, 2, .75f);
            for (int i = 0; i < 5; i++)
            {
                float x = -96 + i * 9;
                float h = i % 2 == 0 ? 6f : 3f;
                Line(frame, "Scale", x, -52, x, -52 + h, 1.5f, .54f);
            }
            Line(frame, "Sight", 90, 43, 99, 43, 1.4f, .54f);
            Line(frame, "Sight", 94.5f, 39, 94.5f, 47, 1.4f, .54f);
            string[] items = { "Platform", "Driver", "Cutter", "Pen", "Lens" };
            view.tools = new Image[5];
            view.names = new TMP_Text[5];
            for (int i = 0; i < items.Length; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "Art/" + items[i] + "View.png");
                if (!sprite)
                    throw new System.IO.FileNotFoundException(items[i] + "View.png");
                var art = Box(body, items[i] + "Drawing", -131, 1, 184, 95).gameObject.AddComponent<Image>();
                art.raycastTarget = false;
                art.sprite = sprite;
                art.preserveAspect = true;
                Shadow(art);
                view.tools[i] = art;
                view.names[i] = Word(body, items[i] + "Name", 12, 0, 234, 30);
            }
            var join = Box(body, "Pointer", -15, -12);
            Line(join, "Tip", -13, -2, -5, -2, 2.5f, .95f);
            Line(join, "Bend", -5, -2, 1, 4, 2.5f, .95f);
            Line(join, "Lead", 1, 4, 14, 4, 2.5f, .95f);
            var scroll = Box(body, "Scroll", 230, 0);
            Line(scroll, "Up", -4, 28, 0, 33, 1.8f, .67f);
            Line(scroll, "Up", 0, 33, 4, 28, 1.8f, .67f);
            Line(scroll, "Rail", 0, -10, 0, 10, 1.2f, .30f);
            Line(scroll, "Down", -4, -28, 0, -33, 1.8f, .67f);
            Line(scroll, "Down", 0, -33, 4, -28, 1.8f, .67f);
            view.scan = Box(body, "Sweep", -228, 0);
            Line(view.scan, "Sweep", 0, -31, 0, 29, 1.2f, .26f);
            Line(view.scan, "Head", 0, 28, 4, 32, 2f, .6f);
            Line(view.scan, "Foot", -4, -33, 0, -29, 2f, .6f);

            var footer = Box(body, "Footer", 0, -87);
            Line(footer, "Guide", -240, 3, -224, 3, 3, .87f);
            Line(footer, "Rail", -223, 3, -208, -6, 1.6f, .56f);
            Line(footer, "Rail", -208, -6, -36, -6, 1.6f, .56f);
            view.state = Word(footer, "Location", -195, 7, 168, 13);
            view.command = Box(footer, "Command", 20, 1);
            var cmd = view.command;
            Line(cmd, "Edge", -11, -11, -17, -4, 2, 1);
            Line(cmd, "Edge", -17, -4, -13, 9, 2, 1);
            Line(cmd, "Edge", -13, 9, 8, 9, 2, 1);
            Line(cmd, "Edge", 8, 9, 15, 2, 2, 1);
            Line(cmd, "Edge", 15, 2, 12, -10, 2, 1);
            Line(cmd, "Edge", 12, -10, -3, -10, 2, 1);
            view.key = Word(cmd, "Key", -9, 0, 17, 13);
            view.key.alignment = TextAlignmentOptions.Center;
            view.stick = Box(cmd, "StickPress", 0, -14).gameObject;
            Line(view.stick.transform, "Stem", 0, 0, 0, -5, 1.6f, .8f);
            Line(view.stick.transform, "Base", -4, -5, 4, -5, 1.6f, .8f);
            view.action = Word(cmd, "Action", 26, 0, 198, 17);
            view.contact = Box(cmd, "Contact", 0, 0).gameObject.AddComponent<CanvasGroup>();
            Line(view.contact.transform, "Under", -11, -14, 12, -14, 3, 1);
            Line(view.contact.transform, "Over", -12, 13, 8, 13, 3, 1);
            view.contact.alpha = 0;
            var words = JsonUtility.FromJson<ToolKit.Words>(Resources.Load<TextAsset>("KitWords").text);
            view.Setup(words.title, new[] { words.platform, words.driver, words.cutter, "Стилус", "Линза" });
            view.Open(0);
            view.Select(0, "", words.equip, false, false);
            VisorInk.Apply(root);
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "Resources/Inventory.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static RectTransform Box(Transform parent, string name, float x, float y, float w = 1f, float h = 1f)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    static Image Line(Transform parent, string name, float x, float y, float endX, float endY, float width, float alpha)
    {
        Vector2 delta = new Vector2(endX - x, endY - y);
        var rect = Box(parent, name, (x + endX) * .5f, (y + endY) * .5f, delta.magnitude + width * .16f, width);
        rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        var ink = rect.gameObject.AddComponent<Image>();
        ink.raycastTarget = false;
        ink.color = new Color(1, 1, 1, alpha);
        return ink;
    }

    static TMP_Text Word(Transform parent, string name, float x, float y, float w, int size)
    {
        var rect = Box(parent, name, x, y, w, 42);
        rect.pivot = new Vector2(0, .5f);
        var word = rect.gameObject.AddComponent<TextMeshProUGUI>();
        word.font = font;
        word.fontSize = size;
        word.text = "";
        word.alignment = TextAlignmentOptions.MidlineLeft;
        word.textWrappingMode = TextWrappingModes.NoWrap;
        word.raycastTarget = false;
        Shadow(word);
        return word;
    }

    static void Shadow(Graphic target)
    {
        var shadow = target.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, .7f);
        shadow.effectDistance = new Vector2(.9f, -1.2f);
    }
}

