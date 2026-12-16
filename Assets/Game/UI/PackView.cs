using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PackView : MonoBehaviour
{
    public CanvasGroup panel;
    public RectTransform body;
    public TMP_Text heading;
    public TMP_Text count;
    public TMP_Text[] names;
    public Image[] tools;
    public Image[] marks;
    public RectTransform scan;
    public TMP_Text state;
    public TMP_Text action;
    public TMP_Text key;
    public GameObject stick;
    public CanvasGroup contact;
    public RectTransform command;
    bool open;
    bool touch;
    int selected;
    float goal;
    float wheel;
    float reveal;
    float sweep;

    public void Setup(string title, string[] labels)
    {
        heading.text = title;
        for (int i = 0; i < names.Length; i++)
            names[i].text = labels[i];
    }

    public void Open(int index)
    {
        selected = index;
        goal = wheel = index;
        reveal = Application.isPlaying ? 0f : 1f;
        sweep = reveal;
        open = true;
        touch = false;
        contact.alpha = 0;
        count.text = (index + 1).ToString("00") + " / " + names.Length.ToString("00");
        gameObject.SetActive(true);
        Draw();
    }

    public void Close()
    {
        open = false;
        touch = false;
    }

    public void Select(int index, string note, string verb, bool recall, bool touched)
    {
        if (selected != index)
        {
            goal += index == (selected + 1) % names.Length ? 1f : -1f;
            selected = index;
            sweep = 0;
            count.text = (index + 1).ToString("00") + " / " + names.Length.ToString("00");
        }
        if (state.text != note)
            state.text = note;
        if (action.text != verb)
            action.text = verb;
        if (command.gameObject.activeSelf != (verb.Length > 0))
            command.gameObject.SetActive(verb.Length > 0);
        string button = recall ? "X" : "R";
        if (key.text != button)
            key.text = button;
        if (stick.activeSelf == recall)
            stick.SetActive(!recall);
        touch = touched && verb.Length > 0;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float end = open ? 1f : 0f;
        float light = touch ? 1f : 0f;
        if (contact.alpha != light)
            contact.alpha = Mathf.MoveTowards(contact.alpha, light, dt * 10f);
        if (!open && reveal == 0f)
        {
            gameObject.SetActive(false);
            return;
        }
        if (reveal == end && wheel == goal && sweep == 1f)
            return;
        reveal = Mathf.MoveTowards(reveal, end, dt * (open ? 5f : 8f));
        wheel = Mathf.MoveTowards(wheel, goal, dt * 5.5f);
        sweep = Mathf.MoveTowards(sweep, 1f, dt * 3.8f);
        Draw();
        if (!open && reveal == 0f)
            gameObject.SetActive(false);
    }

    void Draw()
    {
        float ease = Mathf.SmoothStep(0, 1, reveal);
        panel.alpha = ease;
        body.anchoredPosition3D = new Vector3(-14f * (1 - ease), -8f * (1 - ease), 24f * (1 - ease));
        for (int i = 0; i < names.Length; i++)
        {
            float offset = Mathf.Repeat(i - wheel + names.Length * .5f, names.Length) - names.Length * .5f;
            float distance = Mathf.Abs(offset);
            float weight = 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01(distance));
            float rim = 1f - Mathf.InverseLerp(1.04f, 1.46f, distance);
            var label = names[i];
            label.alpha = rim * Mathf.Lerp(0.57f, 1f, weight);
            label.rectTransform.anchoredPosition3D = new Vector3(12f + (1f - weight) * 10f, -offset * 37f, -5f * weight);
            label.rectTransform.localScale = Vector3.one * Mathf.Lerp(.60f, 1f, weight);
            var art = tools[i];
            float ink = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .67f, distance));
            art.color = new Color(1, 1, 1, ink);
            art.enabled = ink > .001f;
            art.rectTransform.anchoredPosition3D = new Vector3(-131f + offset * 23f, 1f - offset * 12f, -22f * weight);
            art.rectTransform.localRotation = Quaternion.Euler(0, -offset * 12f, offset * 4f);
            marks[i].color = new Color(1, 1, 1, Mathf.Lerp(.28f, 1f, weight));
        }
        scan.gameObject.SetActive(sweep > 0f && sweep < 1f);
        scan.anchoredPosition = new Vector2(Mathf.Lerp(-228f, -38f, sweep), 0);
    }
}
