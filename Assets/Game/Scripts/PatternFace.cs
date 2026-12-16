using UnityEngine;

public class PatternFace : MonoBehaviour
{
    public int kind;
    public Transform[] handles;
    public Renderer[] lights;
    public LineRenderer first;
    public LineRenderer second;
    public LineRenderer hover;
    public LineRenderer[] steps;
    public TMPro.TMP_Text label;
    public AudioSource tone;
    public bool Solved
    {
        get; private set;
    }
    public bool ShowingOrder => kind == 0 && !Solved && since < sequence.Length * .58f;
    public string Caption
    {
        get
        {
            if (kind == 0)
            {
                if (replay && !ShowingOrder)
                    return FieldWords.Text.replay;
                return ShowingOrder ? FieldWords.Text.watch : FieldWords.Text.echo;
            }
            return kind == 1 ? FieldWords.Text.stencil : FieldWords.Text.phase;
        }
    }
    readonly int[] sequence = new int[4];
    readonly float[] slides = new float[2];
    float since;
    float phase;
    float lockTime;
    int step;
    int hot;
    float pressLeft;
    float timeAway;
    bool focused;
    bool started;
    bool replay;
    int aimed = -1;

    readonly bool[] pressed = new bool[2];

    public bool Poke(Vector3 from, Vector3 tip, int side, out Vector3 hit)
    {
        hit = transform.InverseTransformPoint(tip);
        if (kind != 0 || Solved)
            return false;
        Vector3 start = transform.InverseTransformPoint(from);
        if (start.y > .038f || Mathf.Abs(start.x) > .056f || Mathf.Abs(start.z) > .052f)
            pressed[side] = false;
        if (pressed[side] || start.y <= .029f || hit.y > .029f || (tip - from).sqrMagnitude > .018f)
            return false;
        hit = Vector3.Lerp(start, hit, (start.y - .029f) / (start.y - hit.y));
        Vector3 center = handles[Key(hit)].localPosition;
        bool cap = Mathf.Abs(hit.x - center.x) < .014f && Mathf.Abs(hit.z - center.z) < .014f;
        bool repeat = Mathf.Abs(hit.x - .034f) < .011f && Mathf.Abs(hit.z - .035f) < .010f;
        pressed[side] = cap || repeat;
        return pressed[side];
    }

    public void ResetFace(bool random)
    {
        pressed[0] = pressed[1] = false;
        Solved = false;
        step = 0;
        since = -.25f;
        replay = focused = started = false;
        aimed = -1;
        foreach (var light in lights)
            light.enabled = false;
        timeAway = 0f;
        hot = -2;
        pressLeft = 0f;
        phase = random ? Random.Range(.9f, 2.4f) : 1.45f;
        slides[0] = -.021f;
        slides[1] = .021f;
        lockTime = 0;
        for (int i = 0; i < sequence.Length; i++)
            sequence[i] = random ? Random.Range(0, 3) : (i * 2 + 1) % 3;
        if (kind == 0)
        {
            Light(-1);
            Progress();
            hover.enabled = false;
            label.text = FieldWords.Text.seeKeys;
        }
        if (kind == 1)
            PositionSlides();
        if (kind == 2)
            handles[0].localRotation = Quaternion.Euler(0, phase * 45f, 0);
    }

    public void Step()
    {
        if (pressLeft > 0f)
        {
            pressLeft = Mathf.Max(0f, pressLeft - Time.deltaTime);
            if (hot >= 0)
            {
                var cap = handles[hot];
                var p = cap.localPosition;
                p.y = .025f - .003f * Mathf.Sin(Mathf.PI * pressLeft / .14f);
                cap.localPosition = p;
            }
            if (pressLeft == 0f)
                Light(-1);
        }
        if (Solved)
            return;
        if (kind == 0 && !started)
            return;
        since += Time.deltaTime;
        if (kind == 0)
        {
            string action = ShowingOrder ? FieldWords.Text.seeKeys : FieldWords.Text.tapKeys;
            if (label.text != action)
                label.text = action;
            int i = Mathf.FloorToInt(since / .58f);
            int key = -1;
            if (i >= 0 && i < sequence.Length && since - i * .58f < .33f)
                key = sequence[i];
            if (pressLeft == 0f && hot != key)
                Light(key);
            if (!focused)
                timeAway += Time.deltaTime;
        }
        if (kind != 2)
            return;
        for (int i = 0; i < first.positionCount; i++)
        {
            float f = (float)i / (first.positionCount - 1);
            float angle = f * 10f - since * 2.2f;
            var p = new Vector3((f - .5f) * .084f, .023f, .014f + Mathf.Sin(angle) * .008f);
            first.SetPosition(i, p);
            p.y += .0008f;
            p.z = .014f + Mathf.Sin(angle + phase) * .008f;
            second.SetPosition(i, p);
        }
        if (Mathf.Abs(phase) < .19f)
        {
            lockTime += Time.deltaTime;
            if (lockTime > .38f)
                Solved = true;
        }
        else
            lockTime = 0;
    }

    public bool InReach(Vector3 local)
    {
        if (Solved || local.y < -.005f || local.y > .100f)
            return false;
        return Mathf.Abs(local.x) <= .054f && Mathf.Abs(local.z) <= .054f;
    }

    public bool Aim(InputMode.Hand hand, out Vector3 point, out float gap)
    {
        point = transform.InverseTransformPoint(hand.Point);
        gap = Mathf.Abs(point.y - .029f) * transform.lossyScale.y;
        if (InReach(point))
            return true;
        var plane = new Plane(transform.up, transform.TransformPoint(new Vector3(0, .029f, 0)));
        Ray ray = hand.Ray;
        if (Vector3.Dot(ray.direction, transform.up) > -.32f)
            return false;
        if (!plane.Raycast(ray, out gap) || gap > .30f)
            return false;
        point = transform.InverseTransformPoint(ray.GetPoint(gap));
        return InReach(point);
    }

    public void Focus(bool on, Vector3 local)
    {
        int next = -1;
        if (on && !Solved)
        {
            if (kind == 0 && !ShowingOrder && Mathf.Abs(local.z) < .023f)
                next = Key(local);
            if (kind == 1)
                next = local.z > 0 ? 1 : 0;
            if (kind == 2)
                next = 0;
        }
        if (next != aimed)
        {
            aimed = next;
            Paint();
        }
        if (kind != 0)
            return;
        replay = on && local.x > .015f && local.z > .021f;
        if (on && !focused && (!started || (step == 0 && timeAway > .45f)))
        {
            started = true;
            since = -.25f;
        }
        focused = on;
        if (on)
            timeAway = 0f;
        hover.enabled = on && !ShowingOrder && !Solved && Mathf.Abs(local.z) < .023f;
        if (hover.enabled)
            hover.transform.localPosition = handles[Key(local)].localPosition + Vector3.up * .007f;
    }

    static int Key(Vector3 local)
    {
        return Mathf.Clamp(Mathf.RoundToInt((local.x + .033f) / .033f), 0, 2);
    }

    public bool Act(Vector3 local, bool click, bool held)
    {
        if (!InReach(local))
            return false;
        if (kind == 0)
        {
            if (!click || ShowingOrder)
                return false;
            if (local.x > .015f && local.z > .021f)
            {
                step = 0;
                since = -.25f;
                Progress();
                return true;
            }
            if (Mathf.Abs(local.z) > .023f)
                return false;
            int key = Key(local);
            if (key == sequence[step])
            {
                step++;
                Solved = step == sequence.Length;
                if (Solved)
                    label.text = FieldWords.Text.done;
            }
            else
            {
                step = 0;
                since = -.4f;
            }
            pressLeft = .14f;
            Light(key);
            Progress();
            return true;
        }
        if (!held)
            return false;
        if (kind == 1)
        {
            int track = local.z > 0 ? 1 : 0;
            float target = track == 0 ? .012f : -.012f;
            slides[track] = Mathf.Clamp(local.x, -.030f, .030f);
            if (Mathf.Abs(slides[track] - target) < .0035f)
                slides[track] = target;
            PositionSlides();
            Solved = Mathf.Abs(slides[0] - .012f) < .001f && Mathf.Abs(slides[1] + .012f) < .001f;
            return Solved;
        }
        phase = Mathf.Clamp(local.x / .03f, -1f, 1f) * 2.4f;
        handles[0].localRotation = Quaternion.Euler(0, phase * 45f, 0);
        return false;
    }

    void Progress()
    {
        for (int i = 0; i < steps.Length; i++)
        {
            Color color = i < step ? new Color(1f, .68f, .27f) : new Color(.26f, .37f, .40f);
            steps[i].startColor = steps[i].endColor = color;
        }
    }

    void Light(int key)
    {
        if (hot >= 0 && kind == 0)
        {
            var p = handles[hot].localPosition;
            p.y = .025f;
            handles[hot].localPosition = p;
        }
        hot = key;
        Paint();
        for (int n = 0; n < handles.Length; n++)
            handles[n].localScale = Vector3.one * (n == key ? 1.25f : 1f);
        first.enabled = key >= 0;
        if (key < 0)
            return;
        first.transform.localPosition = handles[key].localPosition + Vector3.up * .005f;
        if (tone && Application.isPlaying)
        {
            tone.pitch = .84f + key * .20f;
            tone.Play();
        }
    }

    void Paint()
    {
        for (int i = 0; i < lights.Length; i++)
            lights[i].enabled = i == aimed || (kind == 0 && i == hot);
    }

    void PositionSlides()
    {
        for (int i = 0; i < 2; i++)
        {
            Vector3 p = handles[i].localPosition;
            p.x = slides[i];
            handles[i].localPosition = p;
        }
    }
}
