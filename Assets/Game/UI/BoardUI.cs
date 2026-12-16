using TMPro;
using UnityEngine;

public class BoardUI : MonoBehaviour
{
    public GameObject menu;
    public GameObject place;
    public GameObject status;
    public GameObject result;
    public GameObject tip;
    public TMP_Text placeTitle;
    public TMP_Text score;
    public TMP_Text clock;
    public TMP_Text total;
    public TMP_Text outcome;
    public TMP_Text hint;
    public UIKey accept;
    public UIKey manualKey;
    public UIKey accessKey;
    public string noAccess;
    public RectTransform tipCard;
    public LineRenderer wire;
    [System.NonSerialized] public Transform viewer;
    public AudioSource speaker;
    public AudioClip click;
    public AudioClip hover;
    public AudioClip snap;
    public AudioClip turn;
    public AudioClip win;
    public AudioClip end;
    public string checkPlace;
    public string findTable;
    public string winText;
    public string endText;
    public string trainedText;
    public string scoreWord;
    public int targetCount = 4;
    public string partHint;
    public string dialHint;

    GameObject page;
    UIKey key;
    Transform point;
    float hintHalfWidth = 0.064f;
    bool placeValid;
    bool manualMode;
    bool needsAccess;
    float nextTick;
    int lastScore = -1;
    int lastTime = -1;

    public void Standby()
    {
        Hover(null);
        Hint(null, "");
        page = null;
        menu.SetActive(false);
        place.SetActive(false);
        status.SetActive(false);
        result.SetActive(false);
    }

    public void Menu()
    {
        Show(menu);
    }

    public void Place(bool valid, bool manual)
    {
        if (page == place && placeValid == valid && manualMode == manual)
            return;
        Show(place);
        placeValid = valid;
        manualMode = manual;
        UpdatePlace();
    }

    public void Access(bool needed)
    {
        if (needed == needsAccess)
            return;
        needsAccess = needed;
        if (page == place)
            UpdatePlace();
    }

    void UpdatePlace()
    {
        if (needsAccess)
            placeTitle.text = noAccess;
        else
            placeTitle.text = placeValid ? checkPlace : findTable;
        accept.gameObject.SetActive(!needsAccess);
        accept.Allow(placeValid);
        manualKey.gameObject.SetActive(!needsAccess && !manualMode);
        accessKey.gameObject.SetActive(needsAccess);
        float x = manualMode ? 0f : -130f;
        ((RectTransform)accept.transform).anchoredPosition = new Vector2(x, -1f);
    }

    public void Status(int done, float seconds, bool timed)
    {
        Show(status);
        if (lastScore != done)
        {
            lastScore = done;
            score.text = Count(done);
        }
        if (clock.gameObject.activeSelf != timed)
        {
            clock.gameObject.SetActive(timed);
            float x = timed ? -72f : 0f;
            score.rectTransform.anchoredPosition = new Vector2(x, 0f);
        }
        int remaining = Mathf.Max(0, Mathf.CeilToInt(seconds));
        if (timed && remaining != lastTime)
        {
            lastTime = remaining;
            int minutes = remaining / 60;
            int rest = remaining % 60;
            clock.text = minutes.ToString("00") + ":" + rest.ToString("00");
        }
    }

    public void Result(int done, bool timed, bool won)
    {
        Show(result);
        total.text = Count(done);
        outcome.text = trainedText;
        if (timed)
            outcome.text = won ? winText : endText;
    }

    string Count(int done)
    {
        return done + " " + scoreWord + " " + targetCount;
    }

    [System.NonSerialized] public bool consoleHints;
    public string currentHint
    {
        get; private set;
    }

    public void Hint(Transform target, string caption)
    {
        currentHint = target ? caption : "";
        if (consoleHints)
        {
            if (tip.activeSelf)
                tip.SetActive(false);
            return;
        }
        point = target;
        bool visible = target && page == status;
        if (tip.activeSelf != visible)
            tip.SetActive(visible);
        if (visible && hint.text != caption)
        {
            hint.text = caption;
            hintHalfWidth = Mathf.Max(0.064f, hint.GetPreferredValues(caption).x * tipCard.lossyScale.x * 0.5f + 0.004f);
        }
    }

    void LateUpdate()
    {
        if (!tip.activeSelf)
            return;
        if (!point)
        {
            tip.SetActive(false);
            return;
        }
        Vector3 start = point.position + Vector3.up * 0.012f;
        Quaternion angle = viewer ? Quaternion.LookRotation(start - viewer.position, viewer.up) : transform.rotation;
        Vector3 right = angle * Vector3.right;
        float side = Vector3.Dot(start - transform.position, right) >= 0 ? 1f : -1f;
        Vector3 bend = start + Vector3.up * 0.044f + right * (side * 0.014f);
        Vector3 edge = bend + right * (side * 0.015f);
        tipCard.SetPositionAndRotation(edge + right * (side * hintHalfWidth), angle);
        wire.SetPosition(0, start);
        wire.SetPosition(1, bend);
        wire.SetPosition(2, edge + right * (side * 0.004f));
    }

    public void Hover(UIKey next)
    {
        if (next && (!next.hit.enabled || !next.gameObject.activeInHierarchy))
            next = null;
        if (next == key)
            return;
        if (key)
            key.Mark(false);
        key = next;
        if (key)
        {
            key.Mark(true);
            Sound("hover");
        }
    }

    public void Sound(string id)
    {
        AudioClip clip = null;
        switch (id)
        {
            case "hover":
                clip = hover;
                break;
            case "click":
                clip = click;
                break;
            case "snap":
                clip = snap;
                break;
            case "win":
                clip = win;
                break;
            case "end":
                clip = end;
                break;
            case "turn":
                if (Time.unscaledTime < nextTick)
                    return;
                nextTick = Time.unscaledTime + 0.055f;
                clip = turn;
                break;
        }
        if (clip)
            speaker.PlayOneShot(clip);
    }

    void Show(GameObject next)
    {
        if (page == next)
            return;
        Hover(null);
        Hint(null, "");
        lastScore = -1;
        lastTime = -1;
        page = next;
        menu.SetActive(page == menu);
        place.SetActive(page == place);
        status.SetActive(page == status);
        result.SetActive(page == result);
        Animation motion = next.GetComponent<Animation>();
        if (motion)
            motion.Play();
    }
}
