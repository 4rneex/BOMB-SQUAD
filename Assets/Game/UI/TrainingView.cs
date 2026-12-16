using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TrainingView : MonoBehaviour
{
    [System.Serializable]
    public class Line
    {
        public string id, title, line;
    }

    [System.Serializable]
    class Book
    {
        public Line[] lines;
    }

    public GameObject picker, questions;
    public RectTransform cursor, rowMark;
    public CanvasGroup[] tiles;
    public GameObject[] checks;
    public TMP_Text count, section, subtitle;
    public Guide.Bind mark, back, finish, ask, closeLeft, closeRight, menu, vertical, horizontal;
    public GameObject finishFocus;
    public Material idleKey, hotKey;
    public TMP_Text[] rows;
    public CanvasGroup panel;

    readonly bool[] chosen = new bool[12];
    readonly string[] groups = { "Модули", "Инструменты", "Обучение" };
    readonly int[] first = { 9, 21, 0 };
    readonly int[] length = { 12, 6, 9 };
    Line[] lines;
    int focus, total, tab, item, lesson;
    bool centered, answering;
    Vector2 target;
    float captionTime;

    public bool Asking => questions.activeSelf;
    public bool Speaking => captionTime > 0f;
    public bool Picking => picker.activeSelf;

    void Awake()
    {
        lines = JsonUtility.FromJson<Book>(Resources.Load<TextAsset>("Lessons").text).lines;
    }

    public int[] Jobs()
    {
        var jobs = new List<int>();
        for (int i = 0; i < chosen.Length; i++)
            if (chosen[i])
                jobs.Add(i);
        return jobs.ToArray();
    }

    public void Hide()
    {
        picker.SetActive(false);
        questions.SetActive(false);
        ClearCaption();
    }

    public void Pick(bool reset)
    {
        Hide();
        if (reset)
        {
            System.Array.Clear(chosen, 0, chosen.Length);
            total = 0;
            tab = item = 0;
        }
        focus = 0;
        centered = false;
        panel.alpha = 0f;
        picker.SetActive(true);
        PaintTiles();
        cursor.anchoredPosition = target;
    }

    Vector2Int Direction(Vector2 axis)
    {
        if (axis.sqrMagnitude < .10f)
            centered = true;
        if (!centered || Mathf.Max(Mathf.Abs(axis.x), Mathf.Abs(axis.y)) < .60f)
            return Vector2Int.zero;
        centered = false;
        if (Mathf.Abs(axis.x) > Mathf.Abs(axis.y))
            return new Vector2Int(axis.x > 0 ? 1 : -1, 0);
        return new Vector2Int(0, axis.y > 0 ? -1 : 1);
    }

    public int ReadPick(InputMode.Hand hand, BoardUI ui)
    {
        if (!hand.tracked)
            return 0;
        if (hand.secondaryDown)
            return -1;
        var move = Direction(hand.axis);
        if (move != Vector2Int.zero)
        {
            if (focus == 12 && move.y < 0)
                focus = 9;
            else if (focus < 12)
            {
                int col = Mathf.Clamp(focus % 4 + move.x, 0, 3);
                int row = Mathf.Clamp(focus / 4 + move.y, 0, 3);
                focus = Mathf.Min(row * 4 + col, 12);
            }
            ui.Sound("hover");
            PaintTiles();
        }
        if (hand.primaryDown || (hand.stickDown && focus == 12))
        {
            if (total > 0)
                return 1;
            count.text = "Выберите хотя бы один модуль";
            ui.Sound("turn");
        }
        else if (hand.stickDown)
        {
            if (!chosen[focus] && total == 11)
            {
                count.text = "Все 11 мест заняты";
                ui.Sound("turn");
                return 0;
            }
            chosen[focus] = !chosen[focus];
            total += chosen[focus] ? 1 : -1;
            ui.Sound("click");
            PaintTiles();
        }
        return 0;
    }

    void PaintTiles()
    {
        for (int i = 0; i < tiles.Length; i++)
        {
            tiles[i].alpha = i == focus || chosen[i] ? 1f : .65f;
            checks[i].SetActive(chosen[i]);
        }
        count.text = total + " / 11";
        bool onFinish = focus == 12;
        finish.ink.alpha = total == 0 ? .45f : 1f;
        finish.key.text = onFinish ? "R" : "A";
        finishFocus.SetActive(onFinish);
        mark.row.SetActive(!onFinish);
        if (!onFinish)
        {
            mark.label.text = chosen[focus] ? "Снять" : "Отметить";
            mark.ink.alpha = total == 11 && !chosen[focus] ? .45f : 1f;
        }
        cursor.gameObject.SetActive(focus < 12);
        if (focus < 12)
            target = ((RectTransform)tiles[focus].transform).anchoredPosition;

    }

    public void Hover(InputMode.Hand left, InputMode.Hand right, float dt)
    {
        if (Picking)
        {
            bool stick = right.tracked && right.stickTouch;
            mark.DrawTouch(mark.row.activeSelf && mark.ink.alpha == 1f && stick, dt, idleKey, hotKey);
            back.DrawTouch(right.tracked && right.secondaryTouch, dt, idleKey, hotKey);
            bool confirm = focus == 12 ? stick : right.tracked && right.primaryTouch;
            finish.DrawTouch(total > 0 && confirm, dt, idleKey, hotKey);
        }
        else if (Asking)
        {
            ask.DrawTouch(right.tracked && right.stickTouch, dt, idleKey, hotKey);
            closeLeft.DrawTouch(left.tracked && left.secondaryTouch, dt, idleKey, hotKey);
            closeRight.DrawTouch(right.tracked && right.secondaryTouch, dt, idleKey, hotKey);
            menu.DrawTouch(left.tracked && left.primaryTouch, dt, idleKey, hotKey);
            float x = Mathf.Abs(right.axis.x);
            float y = Mathf.Abs(right.axis.y);
            vertical.DrawTouch(right.tracked && y >= x && y >= .60f, dt, idleKey, hotKey);
            horizontal.DrawTouch(right.tracked && x > y && x >= .60f, dt, idleKey, hotKey);
        }
    }

    public void OpenQuestions()
    {
        ClearCaption();
        panel.alpha = 0f;
        questions.SetActive(true);
        centered = false;
        PaintRows();
    }

    void PaintRows()
    {
        section.text = groups[tab];
        int start = Mathf.Clamp(item - 2, 0, length[tab] - rows.Length);
        rowMark.anchoredPosition = new Vector2(-208f, 77f - (item - start) * 36f);
        for (int i = 0; i < rows.Length; i++)
        {
            int index = start + i;
            rows[i].text = lines[first[tab] + index].title.Replace("«", "").Replace("»", "");
            rows[i].alpha = index == item ? 1f : .58f;
        }
    }

    public void ReadQuestion(InputMode.Hand hand, Radio radio, BoardUI ui)
    {
        if (!hand.tracked)
            return;
        var move = Direction(hand.axis);
        if (move.x != 0)
        {
            tab = (tab + move.x + groups.Length) % groups.Length;
            item = 0;
        }
        if (move.y != 0)
            item = (item + move.y + length[tab]) % length[tab];
        if (move != Vector2Int.zero)
        {
            PaintRows();
            ui.Sound("hover");
        }
        if (!hand.stickDown)
            return;
        questions.SetActive(false);
        Speak(first[tab] + item, radio);
        answering = true;
        ui.Sound("click");
    }

    public void ClearCaption()
    {
        answering = false;
        captionTime = 0;
        subtitle.gameObject.SetActive(false);
    }

    public void Speak(int index, Radio radio)
    {
        Line entry = lines[index];
        float duration = radio.Lesson(entry.id);
        subtitle.text = entry.line;
        subtitle.gameObject.SetActive(true);
        captionTime = Mathf.Max(duration + .35f, 1f + entry.line.Length / 15f);
    }

    public void Step(float dt)
    {
        if (Asking || Picking)
            panel.alpha = Mathf.MoveTowards(panel.alpha, 1, dt * 9f);
        if (Picking)
            cursor.anchoredPosition = Vector2.Lerp(cursor.anchoredPosition, target, 1f - Mathf.Exp(-26f * dt));
        if (!Speaking)
            return;
        captionTime -= dt;
        if (captionTime <= 0)
            ClearCaption();
    }

    public void StartCase(Radio radio)
    {
        lesson = 3;
        Speak(lesson, radio);
    }

    public void Coach(ToolKit kit, CaseWork work, Radio radio)
    {
        if (answering)
            return;
        int next = lesson;
        if (kit.InventoryOpen)
            next = 4;
        if (kit.Tool(0) == ToolKind.Platform || kit.Tool(1) == ToolKind.Platform)
            next = 5;
        if (kit.Deployed)
            next = 6;
        if (work.Mounted)
            next = 7;
        if (work.Mounted && work.Twist > .035f)
            next = 8;
        if (next <= lesson || next > 8)
            return;
        lesson = next;
        Speak(lesson, radio);
    }
}
