using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Guide : MonoBehaviour
{
    [System.Serializable]
    public class Bind
    {
        public GameObject row;
        public TMP_Text key;
        public TMP_Text label;
        public CanvasGroup light;
        public CanvasGroup ink;
        public bool touched;
        [System.NonSerialized] public float show = 1f;
        [System.NonSerialized] public float y;

        public void DrawTouch(bool on, float dt, Material idle, Material active)
        {
            float alpha = Mathf.MoveTowards(light.alpha, on ? 1f : 0f, dt * 9f);
            if (alpha == light.alpha)
                return;
            light.alpha = alpha;
            var material = alpha > .5f ? active : idle;
            if (key.fontSharedMaterial != material)
                key.fontSharedMaterial = material;
            key.color = Color.Lerp(Color.white, new Color(.035f, .055f, .065f), alpha);
            At(label.rectTransform, 78f + 4f * alpha, 0f);
        }
    }

    public TMP_Text title;
    public TMP_Text detail;
    public Material touchType;
    public RectTransform lens;
    public Image symbol;
    public Sprite sight, buttons, press, grip, stick;
    public RectTransform edge;
    public RectTransform range;
    public RectTransform meter;
    public Image[] cells;
    public Bind[] binds;
    float reveal = 1f;
    float flash = 1f;
    float turn = 1f;
    int score = -1;
    bool dirty = true;
    bool moving = true;

    void OnEnable()
    {
        reveal = Application.isPlaying ? 0f : 1f;
        dirty = true;
        moving = true;
    }

    public void Caption(string text, string note)
    {
        if (title.text == text && detail.text == note)
            return;
        bool step = text.Length > 0 && char.IsDigit(text[text.Length - 1]);
        if (title.text != text && !step)
            reveal = Application.isPlaying ? 0f : 1f;
        title.text = text;
        detail.text = note;
        detail.gameObject.SetActive(note.Length > 0);
        dirty = true;
        moving = true;
    }

    public void Set(int index, string key, string text, bool touch)
    {
        var bind = binds[index];
        bool visible = text.Length > 0;
        if (bind.row.activeSelf != visible || bind.label.text != text || bind.key.text != key)
        {
            bind.row.SetActive(visible);
            bind.key.text = key;
            bind.label.text = text;
            bind.show = Application.isPlaying ? 0f : 1f;
            bind.DrawTouch(false, 1f, title.fontSharedMaterial, touchType);
            dirty = true;
            moving = true;
        }
        bool contact = visible && touch;
        if (bind.touched == contact)
            return;
        bind.touched = contact;
        moving = true;
    }

    public void Progress(int solved, int total = 4)
    {
        if (solved >= 0)
            solved = Mathf.FloorToInt(solved * cells.Length / (float)total);
        if (score == solved)
            return;
        flash = solved > score && score >= 0 ? 0f : 1f;
        score = solved;
        moving = true;
        meter.gameObject.SetActive(score >= 0);
        range.gameObject.SetActive(score < 0);
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].enabled = i < score;
            cells[i].rectTransform.localScale = Vector3.one;
        }
    }

    void Arrange()
    {
        dirty = false;
        float y = 12f + Height(title);
        if (detail.gameObject.activeSelf)
        {
            At(detail.rectTransform, 64f, y + 1f);
            y += 2f + Height(detail);
        }
        y = Mathf.Max(57f, y);
        At(edge, 5f, y + 4f);
        y += 20f;
        foreach (var bind in binds)
        {
            if (!bind.row.activeSelf)
                continue;
            bind.y = y;
            y += 44f;
        }
    }

    static float Height(TMP_Text text)
    {
        return Mathf.Ceil(text.GetPreferredValues(text.text, text.rectTransform.rect.width, Mathf.Infinity).y);
    }

    static void At(RectTransform rect, float x, float y)
    {
        rect.anchoredPosition = new Vector2(x, -y);
    }

    void LateUpdate()
    {
        if (moving)
            Draw(Time.unscaledDeltaTime);
    }

    void Draw(float delta)
    {
        if (dirty)
            Arrange();
        reveal = Mathf.MoveTowards(reveal, 1f, delta * 5.4f);
        flash = Mathf.MoveTowards(flash, 1f, delta * 3.8f);
        moving = reveal < 1f || flash < 1f;
        float shift = 1f - Mathf.SmoothStep(0f, 1f, reveal);
        At(title.rectTransform, 64f + shift * 9f, 12f);
        title.alpha = 1f - shift * .38f;
        if (score > 0)
            cells[score - 1].rectTransform.localScale = Vector3.one * (1f + .2f * Mathf.Sin(flash * Mathf.PI));
        Sprite picture = sight;
        foreach (var bind in binds)
        {
            if (!bind.row.activeSelf)
                continue;
            bind.show = Mathf.MoveTowards(bind.show, 1f, delta * 7f);
            float target = bind.touched ? 1f : 0f;
            bind.DrawTouch(bind.touched, delta, title.fontSharedMaterial, touchType);
            if (bind.show < 1f || bind.light.alpha != target)
                moving = true;
            bind.ink.alpha = Mathf.Lerp(.4f, 1f, bind.show);
            var row = (RectTransform)bind.row.transform;
            At(row, 5f + (1f - bind.show) * 7f, bind.y);
            if (bind.touched && picture == sight)
            {
                string key = bind.key.text;
                if (key == "LG" || key == "RG")
                    picture = grip;
                else if (key == "LT" || key == "RT")
                    picture = press;
                else if (key == "L" || key == "R")
                    picture = stick;
                else
                    picture = buttons;
            }
        }
        if (picture != symbol.sprite)
        {
            symbol.sprite = picture;
            turn = 0f;
        }
        turn = Mathf.MoveTowards(turn, 1f, delta * 8f);
        if (turn < 1f)
            moving = true;
        lens.localRotation = Quaternion.Euler(0, 0, shift * 36f + 14f * (1f - turn));
    }
}
