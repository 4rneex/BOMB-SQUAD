using UnityEngine;
using TMPro;

public class LabFace : MonoBehaviour
{
    public int kind;
    public Transform[] parts;
    public LineRenderer path;
    public LineRenderer[] notes;
    public Transform bed;
    string padSide;
    public TMP_Text label;
    public AudioSource tone;
    public bool Solved
    {
        get; private set;
    }
    public string Prompt
    {
        get; private set;
    }
    readonly Vector3[] oldTip = new Vector3[2];
    readonly bool[] tracked = new bool[2];
    readonly int[] drag = { -1, -1 };
    readonly float[] last = new float[2];
    readonly float[] tilt = new float[2];
    readonly float[] rings = new float[2];
    readonly int[] beats = { 0, 2, 1, 2 };
    int rank, step, owner, shown;
    float clock, elapsed, dial, goal, stable, flash;
    const float top = .028f;
    static Vector3 Flat(float x, float z) => new Vector3(x, top, z);
    static float Distance(Vector3 p, Vector3 c) => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c.x, c.z));
    static float Angle(Vector3 p) => Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;
    static readonly Vector3[] track = { Flat(-.034f, -.028f), Flat(-.034f, .023f), Flat(.001f, .023f), Flat(.001f, -.02f), Flat(.033f, -.02f), Flat(.033f, .03f) };

    public void StartFace(int level, Transform board)
    {
        rank = level;
        Solved = false;
        Prompt = "";
        step = 0;
        owner = shown = -1;
        elapsed = stable = flash = 0;
        clock = -1;
        dial = 0;
        goal = Random.Range(70, 270);
        tilt[0] = .019f;
        tilt[1] = -.016f;
        rings[0] = 60;
        rings[1] = -80;
        Release();
        foreach (var part in parts)
            part.gameObject.SetActive(true);
        if (kind == 0)
        {
            for (int i = 0; i < beats.Length; i++)
                beats[i] = Random.Range(0, 3);
            foreach (var note in notes)
                note.enabled = false;
            label.text = "РИТМ";
        }
        if (kind == 1)
        {
            parts[0].localPosition = track[0];
            path.positionCount = track.Length;
            path.SetPositions(track);
            label.text = "СТИЛУС";
        }
        if (kind == 2)
        {
            parts[0].localRotation = Quaternion.identity;
            label.text = "ИЩИ ЩЕЛЧОК";
        }
        if (kind == 3)
        {
            parts[0].localPosition = Flat(tilt[0], tilt[1] + .010f);
            label.text = "УРОВЕНЬ";
        }
        if (kind == 4)
        {
            float side = board.InverseTransformPoint(transform.position).x < 0 ? -1 : 1;
            parts[1].SetPositionAndRotation(board.TransformPoint(new Vector3(side * .183f, .135f, 0)), board.rotation * Quaternion.LookRotation(Vector3.up, Vector3.right * side));
            parts[0].localRotation = Quaternion.identity;
            padSide = transform.InverseTransformPoint(parts[1].position).x < 0 ? "ЗАЖМИ СЛЕВА" : "ЗАЖМИ СПРАВА";
            parts[0].localPosition = Flat(-.03f, 0);
            label.text = padSide;
        }
        if (kind == 5)
        {
            for (int i = 0; i < 2; i++)
                parts[i].localRotation = Quaternion.Euler(0, rings[i], 0);
            path.enabled = false;
            foreach (var band in parts)
                band.Find("Mark").gameObject.SetActive(false);
            label.text = "ЛИНЗА";
        }
    }

    public void Release()
    {
        for (int i = 0; i < 2; i++)
        {
            tracked[i] = false;
            drag[i] = -1;
        }
        owner = -1;
        stable = 0;
    }

    readonly Vector3[] local = new Vector3[2];
    readonly Vector3[] finger = new Vector3[2];
    readonly ToolKind[] tool = new ToolKind[2];
    readonly bool[] use = new bool[2];

    public bool Run(Round game, ToolKit kit, bool leftFree, bool rightFree, float dt)
    {
        if (Solved)
            return false;
        bool near = false;
        for (int i = 0; i < 2; i++)
        {
            var h = game.input.hands[i];
            use[i] = h.tracked && (i == 0 ? leftFree : rightFree) && !(i == 1 && kit.InventoryOpen);
            if (!use[i])
            {
                drag[i] = -1;
                tracked[i] = false;
                continue;
            }
            tool[i] = kit.Tool(i);
            finger[i] = transform.InverseTransformPoint(h.Finger.position);
            local[i] = tool[i] == ToolKind.None ? finger[i] : transform.InverseTransformPoint(kit.Tip(i));
            Vector3 p = local[i];
            near |= Mathf.Abs(p.x) < .070f && Mathf.Abs(p.z) < .070f && p.y > -.005f && p.y < .14f;
            if (kit.Carrying(i) && tool[i] == ToolKind.None)
                use[i] = false;
        }
        if (kind == 0)
            Rhythm(game, local, tool, use, dt, near);
        if (kind == 1)
            Magnet(local, tool, use, dt);
        if (kind == 2)
            Safe(game, local, tool, use, dt);
        if (kind == 3)
            Level(game, local, tool, use, dt);
        if (kind == 4)
            Pair(game, finger, tool, use, dt);
        if (kind == 5)
            Lens(game, local, tool, use, dt);
        for (int i = 0; i < 2; i++)
        {
            oldTip[i] = finger[i];
            tracked[i] = use[i] && tool[i] == ToolKind.None;
        }
        if (Solved)
        {
            if (kind == 0)
            foreach (var note in notes)
                note.enabled = false;
            label.text = "ГОТОВО";
            game.ui.Sound("snap");
            game.rig.Pulse(false, .22f, .055f);
        }
        return near;
    }

    void Note(Round game, int key)
    {
        if (tone && Application.isPlaying)
        {
            tone.pitch = .82f + key * .23f;
            tone.Play();
        }
        flash = .18f;
        for (int i = 0; i < 3; i++)
        {
            parts[i].localScale = Vector3.one * (i == key ? 1.18f : 1f);
            notes[i].enabled = i == key;
        }
    }

    float Beat(int n)
    {
        float speed = rank < 4 ? .70f : .52f;
        if (n == 3)
            return speed * 3.5f;
        return speed * n;
    }

    void Rhythm(Round game, Vector3[] p, ToolKind[] tool, bool[] use, float dt, bool near)
    {
        Prompt = "Повтори кнопки в том же ритме";
        int count = rank < 3 ? 3 : 4;
        if (clock < 0 && !near)
            return;
        if (clock < 0)
        {
            clock = 0;
            shown = -1;
            label.text = "СЛУШАЙ";
        }
        clock += dt;
        for (int n = 0; n < count; n++)
        {
            if (clock >= .25f + Beat(n) && shown < n)
            {
                Note(game, beats[n]);
                shown = n;
            }
        }
        if (flash > 0)
        {
            flash = Mathf.Max(0, flash - dt);
            if (flash == 0)
            for (int i = 0; i < 3; i++)
            {
                parts[i].localScale = Vector3.one;
                notes[i].enabled = false;
            }
        }
        if (clock < Beat(count - 1) + .72f)
            return;
        label.text = "ПОВТОРИ";
        if (step > 0)
            elapsed += dt;
        bool failed = step > 0 && elapsed > Beat(step) + (rank < 4 ? .40f : .25f);
        for (int i = 0; i < 2 && !failed; i++)
        {
            if (!use[i] || tool[i] != ToolKind.None || !tracked[i])
                continue;
            var h = game.input.hands[i];
            bool tap = oldTip[i].y > top && p[i].y <= top;
            if ((!tap && !h.click) || p[i].y < -.008f || p[i].y > .060f)
                continue;
            int k = Mathf.Clamp(Mathf.RoundToInt(p[i].x / .032f) + 1, 0, 2);
            if (Distance(p[i], parts[k].localPosition) > .015f)
                continue;
            Note(game, k);
            game.rig.Pulse(i == 0, .12f, .03f);
            failed = k != beats[step] || (step > 0 && Mathf.Abs(elapsed - Beat(step)) > (rank < 4 ? .40f : .25f));
            if (!failed)
            {
                if (step == 0)
                    elapsed = 0;
                step++;
                if (step == count)
                    Solved = true;
            }
            break;
        }
        if (failed)
        {
            clock = -1;
            step = 0;
            label.text = "ЕЩЁ РАЗ";
        }
    }

    void Magnet(Vector3[] p, ToolKind[] tool, bool[] use, float dt)
    {
        Prompt = "Веди шарик стилусом вдоль дорожки";
        for (int i = 0; i < 2; i++)
        {
            if (!use[i] || tool[i] != ToolKind.Pen || Mathf.Abs(p[i].y - top) > .025f)
                continue;
            Vector3 ball = parts[0].localPosition;
            if (Distance(p[i], ball) > .020f)
                continue;
            Vector3 a = track[step], b = track[step + 1];
            float t = Mathf.Clamp01(Vector3.Dot(p[i] - a, b - a) / (b - a).sqrMagnitude);
            Vector3 target = Vector3.Lerp(a, b, t);
            if (Distance(p[i], target) > .013f)
                continue;
            ball = Vector3.MoveTowards(ball, target, .13f * dt);
            parts[0].localPosition = ball;
            if (Vector3.Distance(ball, b) < .0045f)
            {
                step++;
                if (step == track.Length - 1)
                {
                    Solved = true;
                    return;
                }
            }
        }
    }

    float Turn(Round game, int i, Vector3 p, int control)
    {
        var h = game.input.hands[i];
        if (!h.grip && !h.trigger)
        {
            drag[i] = -1;
            return 0;
        }
        float a = Angle(p);
        if (drag[i] != control)
        {
            last[i] = a;
            drag[i] = control;
        }
        float delta = Mathf.Clamp(Mathf.DeltaAngle(last[i], a), -35, 35);
        last[i] = a;
        return delta;
    }

    void Safe(Round game, Vector3[] p, ToolKind[] tool, bool[] use, float dt)
    {
        Prompt = "Крути кольцо. На сильном отклике нажми фиксатор другой рукой";
        elapsed -= dt;
        for (int i = 0; i < 2; i++)
        {
            float radius = Distance(p[i], Vector3.zero);
            if (!use[i] || tool[i] != ToolKind.None || Mathf.Abs(p[i].y - top) > .045f || radius < .011f || radius > .046f)
            {
                drag[i] = -1;
                continue;
            }
            float d = Turn(game, i, p[i], 0);
            if (drag[i] < 0)
                continue;
            owner = i;
            dial = Mathf.Repeat(dial + d, 360);
            parts[0].localRotation = Quaternion.Euler(0, dial, 0);
            float gap = Mathf.Abs(Mathf.DeltaAngle(dial, goal));
            if (elapsed <= 0)
            {
                float power = 1f - Mathf.Clamp01(gap / 100);
                game.rig.Pulse(i == 0, .08f + .55f * power, .04f);
                elapsed = .06f + .30f * (1 - power);
                if (gap < 20)
                    game.ui.Sound("turn");
            }
            int j = 1 - i;
            if (use[j] && tool[j] == ToolKind.None && Distance(p[j], parts[1].localPosition) < .013f && Mathf.Abs(p[j].y - top) < .010f && gap < (rank < 8 ? 19 : 13))
                Solved = true;
        }
    }

    void Level(Round game, Vector3[] p, ToolKind[] tool, bool[] use, float dt)
    {
        Prompt = "Крути винты отвёрткой и сведи пузырёк в центр";
        for (int i = 0; i < 2; i++)
        {
            int k = p[i].x < 0 ? 0 : 1;
            var screw = parts[1 + k];
            if (!use[i] || tool[i] != ToolKind.Driver || Distance(p[i], screw.localPosition) > .016f || Mathf.Abs(p[i].y - top) > .022f)
            {
                drag[i] = -1;
                continue;
            }
            var h = game.input.hands[i];
            Vector3 axis = transform.InverseTransformDirection(h.Palm.up);
            float a = Angle(axis);
            if (!h.trigger)
            {
                drag[i] = -1;
                continue;
            }
            if (drag[i] == k)
                tilt[k] = Mathf.Clamp(tilt[k] + Mathf.Clamp(Mathf.DeltaAngle(last[i], a), -22, 22) * .00022f, -.026f, .026f);
            drag[i] = k;
            last[i] = a;
            screw.localRotation = Quaternion.Euler(0, tilt[k] * 6000, 0);
        }
        parts[0].localPosition = Vector3.MoveTowards(parts[0].localPosition, Flat(tilt[0], tilt[1] + .010f), dt * .07f);
        bed.localRotation = Quaternion.Euler(tilt[1] * 280, 0, -tilt[0] * 280);
        Hold(Distance(parts[0].localPosition, Flat(0, .010f)) < .004f, dt, .4f);
    }

    void Pair(Round game, Vector3[] p, ToolKind[] tool, bool[] use, float dt)
    {
        Prompt = "Удерживай боковую клавишу и доведи ползунок до метки";
        bool held = false, aligned = false;
        for (int i = 0; i < 2; i++)
        {
            if (!use[i] || tool[i] != ToolKind.None)
                continue;
            Vector3 q = parts[1].InverseTransformPoint(game.input.hands[i].Finger.position);
            if (Mathf.Abs(q.x) > .024f || Mathf.Abs(q.z) > .024f || q.y < -.01f || q.y > .018f)
                continue;
            held = true;
            int j = 1 - i;
            if (!use[j] || tool[j] != ToolKind.None || Mathf.Abs(p[j].y - top) > .035f || Mathf.Abs(p[j].z) > .025f || Mathf.Abs(p[j].x) > .052f)
                continue;
            parts[0].localPosition = Flat(Mathf.Clamp(p[j].x, -.032f, .032f), 0);
            aligned = Mathf.Abs(parts[0].localPosition.x - .021f) < .005f;
        }
        if (!held)
            parts[0].localPosition = Vector3.MoveTowards(parts[0].localPosition, Flat(-.03f, 0), dt * .09f);
        label.text = held ? "К МЕТКЕ" : padSide;
        Hold(held && aligned, dt, .60f);
    }

    void Lens(Round game, Vector3[] p, ToolKind[] tool, bool[] use, float dt)
    {
        Prompt = "Наведи линзу на знак и поворачивай оба кольца другой рукой";
        bool reveal = false;
        for (int i = 0; i < 2; i++)
        {
            if (!use[i] || tool[i] != ToolKind.Lens || Distance(p[i], Vector3.zero) > .026f || p[i].y < .030f || p[i].y > .125f)
                continue;
            Vector3 normal = transform.InverseTransformDirection(game.input.hands[i].Palm.up);
            if (Mathf.Abs(normal.y) < .45f)
                continue;
            reveal = true;
            int j = 1 - i;
            float radius = Distance(p[j], Vector3.zero);
            if (!use[j] || tool[j] != ToolKind.None || Mathf.Abs(p[j].y - top) > .036f || radius < .009f || radius > .045f)
            {
                drag[j] = -1;
                continue;
            }
            int ring = radius < .026f ? 0 : 1;
            if (drag[j] >= 0 && (game.input.hands[j].grip || game.input.hands[j].trigger))
                ring = drag[j];
            rings[ring] += Turn(game, j, p[j], ring);
            parts[ring].localRotation = Quaternion.Euler(0, rings[ring], 0);
        }
        if (!reveal)
        {
            drag[0] = drag[1] = -1;
        }
        path.enabled = reveal;
        for (int i = 0; i < 2; i++)
            parts[i].Find("Mark").gameObject.SetActive(reveal);
        label.text = reveal ? "СОВМЕСТИ" : "ЛИНЗА";
        Hold(reveal && Mathf.Abs(Mathf.DeltaAngle(0, rings[0])) < 12 && Mathf.Abs(Mathf.DeltaAngle(0, rings[1])) < 12, dt, .3f);
    }

    void Hold(bool on, float dt, float time)
    {
        stable = on ? stable + dt : 0;
        if (stable >= time)
            Solved = true;
    }
}
