using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class PackBuild
{
    static Guide.Bind TrainingBind(GameObject sample, Transform parent, string name, float x, float y, string key, string action)
    {
        var row = Object.Instantiate(sample, parent, false);
        row.name = name;
        var rect = (RectTransform)row.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.localScale = Vector3.one * .55f;
        var bind = new Guide.Bind
        {
            row = row,
            key = row.transform.Find("Button").GetComponent<TMP_Text>(),
            label = row.transform.Find("Action").GetComponent<TMP_Text>(),
            light = row.transform.Find("Touch").GetComponent<CanvasGroup>(),
            ink = row.GetComponent<CanvasGroup>()
        };
        bind.key.text = key;
        bind.label.text = action;
        bind.light.alpha = 0;
        bind.ink.alpha = 1;
        return bind;
    }

    static void AxisMark(Guide.Bind bind, bool vertical)
    {
        var graphic = Box(bind.row.transform, "Direction", 0, 0);
        graphic.anchorMin = graphic.anchorMax = new Vector2(0, .5f);
        graphic.anchoredPosition = new Vector2(87, 0);
        graphic.localRotation = Quaternion.Euler(0, 0, vertical ? 90 : 0);
        bind.label.margin = new Vector4(27, 0, 0, 0);
        var ink = bind.row.transform.Find("Key").GetComponent<Image>().material;
        Line(graphic, "Shaft", -10, 0, 10, 0, 2.5f, 1).material = ink;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float end = sign * 11;
            float start = sign * 5;
            Line(graphic, "Tip", start, 6, end, 0, 2.5f, 1).material = ink;
            Line(graphic, "Tip", end, 0, start, -6, 2.5f, 1).material = ink;
        }
    }

    [MenuItem("Bomb Squad/Make Training")]
    public static void MakeTraining()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Folder + "Fonts/BoardType.asset");
        var root = new GameObject("Training", typeof(RectTransform), typeof(Canvas), typeof(TrainingView));
        try
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 129;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            var t = (RectTransform)root.transform;
            t.sizeDelta = new Vector2(560, 460);
            t.localScale = Vector3.one * .00068f;
            t.localPosition = new Vector3(0, .012f, .54f);
            var view = root.GetComponent<TrainingView>();
            var body = Box(t, "Panel", 0, 0);
            view.panel = body.gameObject.AddComponent<CanvasGroup>();
            var grid = Box(body, "Modules", 0, 0);
            view.picker = grid.gameObject;
            Word(grid, "Title", -169, 148, 260, 23).text = "Модули тренировки";
            view.count = Word(grid, "Count", -167, -103, 330, 15);
            Line(grid, "Rail", -169, 126, 145, 126, 2, .75f);
            Line(grid, "Cut", 145, 126, 161, 138, 2, 1);
            view.tiles = new CanvasGroup[12];
            view.checks = new GameObject[12];
            for (int i = 0; i < 12; i++)
            {
                string name = "Module" + (i + 1).ToString("00");
                string path = Folder + "Art/Modules/" + name + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
                var tile = Box(grid, name, -123 + 82 * (i % 4), 85 - 72 * (i / 4), 64, 64);
                view.tiles[i] = tile.gameObject.AddComponent<CanvasGroup>();
                var art = Box(tile, "Photo", 0, 0, 61, 61).gameObject.AddComponent<Image>();
                art.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!art.sprite)
                    throw new System.IO.IOException(path);
                art.raycastTarget = false;
                Line(tile, "Corner", -32, 19, -32, 32, 2, .8f);
                Line(tile, "Corner", -32, 32, -14, 32, 2, .8f);
                var check = Box(tile, "Marked", 25, -24);
                Line(check, "Flag", -7, -6, 8, 8, 13, 1);
                var tick = Line(check, "Tick", -3, 0, -1, -3, 2, 1);
                tick.color = Color.black;
                tick = Line(check, "Tick", -1, -3, 5, 4, 2, 1);
                tick.color = Color.black;
                view.checks[i] = check.gameObject;
                check.gameObject.SetActive(false);
            }
            view.cursor = Box(grid, "Focus", -123, 85);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Line(view.cursor, "Rail", sign * 36, -34, sign * 36, 34, 3, 1);
                Line(view.cursor, "Cap", sign * 36, 34, sign * 22, 34, 3, 1);
                Line(view.cursor, "Cap", sign * 36, -34, sign * 22, -34, 3, 1);
            }

            var list = Box(body, "Questions", 0, 0);
            view.questions = list.gameObject;
            Word(list, "Title", -218, 135, 250, 24).text = "Задать вопрос";
            view.section = Word(list, "Section", 28, 136, 140, 17);
            view.section.alignment = TextAlignmentOptions.Center;
            Line(list, "Rail", -218, 112, 190, 112, 2, .75f);
            Line(list, "Cut", 190, 112, 204, 124, 2, .9f);
            view.rowMark = Box(list, "Focus", -208, 77);
            Line(view.rowMark, "Tip", -3, 5, 2, 0, 2, 1);
            Line(view.rowMark, "Tip", 2, 0, -3, -5, 2, 1);
            Line(list, "Previous", 23, 140, 19, 136, 2, .8f);
            Line(list, "Previous", 19, 136, 23, 132, 2, .8f);
            Line(list, "Next", 174, 140, 178, 136, 2, .8f);
            Line(list, "Next", 178, 136, 174, 132, 2, .8f);
            view.rows = new TMP_Text[5];
            for (int i = 0; i < view.rows.Length; i++)
                view.rows[i] = Word(list, "Question" + (i + 1), -191, 77 - i * 36, 425, 20);
            view.subtitle = Word(t, "Speech", -284, -216, 568, 17);
            view.subtitle.rectTransform.sizeDelta = new Vector2(568, 146);
            view.subtitle.alignment = TextAlignmentOptions.Center;
            view.subtitle.textWrappingMode = TextWrappingModes.Normal;
            view.finishFocus = Box(grid, "ConfirmFocus", 88, -126).gameObject;
            Line(view.finishFocus.transform, "Tip", -3, 5, 2, 0, 2, 1);
            Line(view.finishFocus.transform, "Tip", 2, 0, -3, -5, 2, 1);
            VisorInk.Apply(root);
            var guide = Resources.Load<Guide>("Guide");
            var sample = guide.binds[0].row;
            view.idleKey = guide.title.fontSharedMaterial;
            view.hotKey = guide.touchType;
            view.mark = TrainingBind(sample, grid, "Mark", -176, -114, "R", "Отметить");
            view.back = TrainingBind(sample, grid, "Back", -22, -114, "B", "Назад");
            view.finish = TrainingBind(sample, grid, "Done", 95, -114, "A", "Готово");
            view.ask = TrainingBind(sample, list, "Ask", -216, -84, "R", "Спросить");
            view.closeLeft = TrainingBind(sample, list, "CloseLeft", -61, -84, "Y", "");
            view.closeRight = TrainingBind(sample, list, "CloseRight", -19, -84, "B", "Закрыть");
            view.menu = TrainingBind(sample, list, "Menu", 118, -84, "X", "В меню");
            view.vertical = TrainingBind(sample, list, "Browse", -216, -116, "R", "Вопрос");
            view.horizontal = TrainingBind(sample, list, "Tabs", -61, -116, "R", "Раздел");
            AxisMark(view.vertical, true);
            AxisMark(view.horizontal, false);
            view.Hide();
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "Resources/Training.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }
}
