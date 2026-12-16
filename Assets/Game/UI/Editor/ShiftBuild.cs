using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

public static partial class PackBuild
{
    public static void MakeShifts()
    {
        font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(Folder + "Fonts/BoardType.asset");
        var root = new GameObject("Shifts", typeof(RectTransform), typeof(Canvas), typeof(ShiftList));
        try
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 125;
            var t = (RectTransform)root.transform;
            t.sizeDelta = new Vector2(520, 260);
            t.localScale = Vector3.one * .00065f;
            t.localPosition = new Vector3(0, -.035f, .56f);
            var view = root.GetComponent<ShiftList>();
            Word(t, "Title", -172, 118, 192, 22).text = "Выбор смены";
            Word(t, "Units", 14, 115, 148, 13).text = "Время / модули";
            Line(t, "Rule", -169, 96, 156, 96, 2, .75f);
            view.pointer = Box(t, "Pointer", 0, 0);
            Line(view.pointer, "Index", -173, -6, -166, 0, 3, 1);
            Line(view.pointer, "Index", -166, 0, -173, 6, 3, 1);
            view.cards = new RectTransform[10];
            view.locks = new GameObject[10];
            view.notes = new TMPro.TMP_Text[10];
            view.shades = new CanvasGroup[10];
            for (int i = 0; i < 10; i++)
            {
                var c = Box(t, "Shift" + (i + 1), 0, 0, 330, 38);
                view.cards[i] = c;
                view.shades[i] = c.gameObject.AddComponent<CanvasGroup>();
                Line(c, "Edge", -158, -14, -147, 15, 2, .75f);
                Line(c, "Rail", -148, -15, 144, -15, 1, .50f);
                Line(c, "End", 144, -15, 153, 6, 2, .7f);
                Word(c, "Name", -134, 0, 150, 21).text = "Смена " + (i + 1).ToString("00");
                view.notes[i] = Word(c, "Load", 4, 0, 98, 15);
                var l = Box(c, "Lock", 126, 0, 20, 20);
                view.locks[i] = l.gameObject;
                Line(l, "Base", -5, -4, 5, -4, 6, 1);
                Line(l, "Left", -4, -1, -4, 5, 2, 1);
                Line(l, "Arch", -4, 5, 0, 8, 2, 1);
                Line(l, "Arch", 0, 8, 4, 5, 2, 1);
                Line(l, "Right", 4, 5, 4, -1, 2, 1);
            }
            var key = Box(t, "Command", 0, -115);
            view.glow = key.gameObject.AddComponent<CanvasGroup>();
            view.action = Word(key, "Action", -154, 0, 166, 19);
            Word(t, "Back", 65, -115, 110, 16).text = "B   Назад";
            VisorInk.Apply(root);
            PrefabUtility.SaveAsPrefabAsset(root, Folder + "Resources/Shifts.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }
}

