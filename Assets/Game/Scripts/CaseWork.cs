using UnityEngine;

public class CaseWork : MonoBehaviour
{
    public Transform cover;
    public Transform screw;
    public Transform grip;
    public Transform[] cells;
    public Transform[] modules;
    public Transform fibers;
    public LineRenderer[] strands;
    public PatternFace[] faces;
    public LabFace[] labs;
    public int TargetCount
    {
        get; private set;
    }
    public bool Open
    {
        get; private set;
    }
    public bool Broken
    {
        get; private set;
    }
    public int Extra
    {
        get
        {
            int count = fibers.gameObject.activeSelf && cut == strands.Length ? 1 : 0;
            foreach (var face in faces)
                if (face.gameObject.activeSelf && face.Solved)
                    count++;
            foreach (var lab in labs)
                if (lab.gameObject.activeSelf && lab.Solved)
                    count++;
            return count;
        }
    }
    public Transform Target
    {
        get; private set;
    }
    public string Prompt
    {
        get; private set;
    }
    public int HintSide { get; private set; } = -1;
    public bool HintTrigger
    {
        get; private set;
    }
    public float Twist => Mathf.Clamp01(Mathf.Abs(turn) / 315f);
    Round game;
    ToolKit kit;
    int hand = -1;
    int action;
    int cut;
    int[] order;
    public bool Mounted => mounted;
    bool mounted;
    bool loose;
    float screwAngle;
    float turn;
    float speed;
    float pulseAt;
    Vector3 lastAxis;
    Vector3 holdStart;
    Vector3 liftFrom;
    float liftTime;
    Quaternion screwHand;
    Vector3 liftGrip;
    int driving = -1;
    int lastHover = -1;
    readonly bool[] readyToPoke = new bool[2];
    readonly Vector3[] lastTip = new Vector3[2];
    Vector3 coverHome;
    Quaternion coverAngle;
    Vector3 rest;
    Quaternion facing;
    Quaternion knobHome;
    readonly Color cold = new Color(0.27f, 0.46f, 0.51f);
    readonly Color live = new Color(0.70f, 1f, 1f);

    public void Init(Round owner, ToolKit tools)
    {
        game = owner;
        kit = tools;
        coverHome = cover.localPosition;
        coverAngle = cover.localRotation;
    }

    public void ResetWork(bool mission)
    {
        facing = game.place.Chosen.rotation;
        rest = game.place.Chosen.position + facing * new Vector3(-.145f, 0, .158f);
        game.board.SetPositionAndRotation(rest, facing);
        mounted = loose = Broken = Open = false;
        hand = -1;
        turn = screwAngle = speed = 0f;
        screw.localRotation = Quaternion.identity;
        driving = lastHover = -1;
        readyToPoke[0] = readyToPoke[1] = false;
        cut = 0;
        pulseAt = 0;
        Target = null;
        HintSide = -1;
        cover.SetLocalPositionAndRotation(coverHome, coverAngle);
        cover.gameObject.SetActive(true);
        int[] kinds = mission ? ShiftBook.Jobs(game.Level) : game.PracticeJobs();
        TargetCount = kinds.Length;
        int[] places = { 0, 7, 3, 8, 1, 2, 4, 5, 6, 9, 10 };
        if (mission)
        {
            Shuffle(kinds);
            if (game.Level <= 2)
            {
                int[] frontCells = { 0, 1, 2, 3, 4 };
                Shuffle(frontCells);
                places = frontCells;
            }
            else
                Shuffle(places);
            bool front = places[0] < 5;
            bool oneSide = true;
            for (int i = 1; i < TargetCount; i++)
                if ((places[i] < 5) != front)
                    oneSide = false;
            if (oneSide && game.Level > 2)
            {
                int other = System.Array.FindIndex(places, n => (n < 5) != front);
                (places[TargetCount - 1], places[other]) = (places[other], places[TargetCount - 1]);
            }
        }
        foreach (var unit in modules)
            unit.gameObject.SetActive(false);
        foreach (var cell in cells)
            cell.GetChild(0).gameObject.SetActive(true);
        for (int i = 0; i < TargetCount; i++)
        {
            var unit = modules[kinds[i]];
            var cell = cells[places[i]];
            unit.SetPositionAndRotation(cell.position, cell.rotation);
            unit.gameObject.SetActive(true);
            cell.GetChild(0).gameObject.SetActive(false);
        }
        Fit(game.part.transform.parent, modules[0]);
        Fit(game.dial.transform.parent, modules[1]);
        foreach (var item in faces)
            if (item.gameObject.activeSelf)
                item.ResetFace(mission);
        foreach (var lab in labs)
            if (lab.gameObject.activeSelf)
                lab.StartFace(mission ? game.Level : 1, game.board);
        order = new int[strands.Length];
        for (int i = 0; i < order.Length; i++)
        {
            order[i] = i;
            strands[i].enabled = true;
        }
        Shuffle(order);
        Paint(-1);
    }

    public bool SeesBack(Transform head)
    {
        if (Vector3.Dot(head.position - transform.position, transform.forward) <= 0f)
            return false;
        for (int i = 0; i < modules.Length; i++)
        {
            Transform unit = modules[i];
            if (!unit.gameObject.activeSelf || Vector3.Dot(unit.up, transform.forward) < .8f)
                continue;
            Vector3 view = unit.position - head.position;
            if (view.sqrMagnitude > 2.25f || Vector3.Dot(view.normalized, head.forward) < .95f)
                continue;
            if (Vector3.Dot(-view.normalized, unit.up) < .25f)
                continue;
            if (i == 0 && !game.part.Solved)
                return true;
            if (i == 1 && !game.dial.Solved)
                return true;
            if (unit == fibers && cut < strands.Length)
                return true;
            foreach (var face in faces)
                if (face.transform == unit && !face.Solved)
                    return true;
            foreach (var lab in labs)
                if (lab.transform == unit && !lab.Solved)
                    return true;
        }
        return false;
    }

    static void Shuffle(int[] values)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            (values[i], values[other]) = (values[other], values[i]);
        }
    }

    static void Fit(Transform controls, Transform unit)
    {
        controls.SetPositionAndRotation(unit.position, unit.rotation);
        controls.localScale = unit.localScale;
        controls.gameObject.SetActive(unit.gameObject.activeSelf);
    }

    public bool Busy(int side) => side == hand;

    public bool AtGrip(InputMode.Hand h)
    {
        if (!h.tracked || !h.grab)
            return false;
        Vector3 p = h.Palm.position;
        if (!mounted && AtGrip(p))
            return true;
        if (mounted && Near(h.Palm, kit.PlatformKnob, .032f))
            return true;
        if (loose && !Open && modules[0].gameObject.activeSelf && Near(h.Palm, cover, .025f))
            return true;
        if (Open && game.part.gameObject.activeInHierarchy && !game.part.Solved &&
            Vector3.Distance(p, game.partGrip.ClosestPoint(p)) < .012f)
            return true;
        return game.dial.gameObject.activeInHierarchy && !game.dial.Solved &&
            Vector3.Distance(p, game.dialGrip.ClosestPoint(p)) < .012f;
    }

    void Hint(Transform obj, string text, int side = -1, bool trigger = false)
    {
        Target = obj;
        Prompt = text;
        HintSide = side;
        HintTrigger = trigger;
    }

    public void Release()
    {
        foreach (var lab in labs)
            lab.Release();
        if (hand >= 0)
            game.input.hands[hand].holding = false;
        if (hand >= 0 && action == 1)
            game.board.SetPositionAndRotation(rest, facing);
        if (hand >= 0 && action == 3 && !Open)
            cover.SetLocalPositionAndRotation(coverHome, coverAngle);
        hand = -1;
        speed = 0f;
        driving = -1;
    }

    public void Step(bool leftReserved, bool rightReserved, bool mission)
    {
        Target = null;
        HintSide = -1;
        if (lastHover >= 0)
        {
            Paint(-1);
            lastHover = -1;
        }
        if (driving >= 0)
        {
            var driver = game.input.hands[driving];
            if (!driver.tracked || !driver.trigger || kit.Tool(driving) != ToolKind.Driver ||
                Vector3.Distance(kit.Tip(driving), screw.position) > .029f)
                driving = -1;
        }
        if (hand >= 0)
        {
            readyToPoke[0] = readyToPoke[1] = false;
            Hold(mission);
            return;
        }
        foreach (var lab in labs)
        {
            if (!lab.gameObject.activeSelf || lab.Solved)
                continue;
            if (lab.Run(game, kit, !leftReserved, !rightReserved, Time.deltaTime))
                Hint(lab.transform, lab.Prompt);
        }
        foreach (var face in faces)
            if (face.gameObject.activeSelf)
                face.Step();
        float faceGap = float.PositiveInfinity;
        PatternFace hotFace = null;
        int hotSide = -1;
        bool poked = false;
        Vector3 hotPoint = Vector3.zero;
        for (int i = 0; i < 2; i++)
        {
            var fingerHand = game.input.hands[i];
            bool wasReady = readyToPoke[i];
            Vector3 prev = lastTip[i];
            readyToPoke[i] = fingerHand.tracked && !(i == 0 ? leftReserved : rightReserved) && !kit.Busy(i);
            if (readyToPoke[i])
                lastTip[i] = fingerHand.Finger.position;
            if (i == 0 ? leftReserved : rightReserved)
                continue;
            var h = game.input.hands[i];
            if (!h.tracked)
                continue;
            if (kit.Tool(i) == ToolKind.Driver && modules[0].gameObject.activeSelf && !loose && !Open)
            {
                if (Vector3.Distance(kit.Tip(i), screw.position) < 0.029f)
                {
                    Hint(screw, FieldWords.Text.loosen, i, true);
                    if (h.trigger)
                    {
                        float wrist = 0;
                        if (driving == i)
                        {
                            var change = h.Palm.rotation * Quaternion.Inverse(screwHand);
                            change.ToAngleAxis(out float angle, out Vector3 axis);
                            wrist = Mathf.Min(24f, Mathf.Abs(Mathf.DeltaAngle(0f, angle) * Vector3.Dot(axis, screw.up)));
                        }
                        driving = i;
                        screwHand = h.Palm.rotation;
                        screwAngle += Time.deltaTime * 115f + wrist;
                        screw.localRotation = Quaternion.Euler(0, screwAngle, 0);
                        game.ui.Sound("turn");
                        loose = screwAngle >= 190f;
                        if (loose)
                        {
                            game.rig.Pulse(i == 0, .24f, .045f);
                            game.ui.Sound("snap");
                        }
                    }
                }
                continue;
            }
            if (kit.Tool(i) == ToolKind.Cutter && fibers.gameObject.activeSelf && cut < strands.Length)
            {
                Cut(i, mission);
                continue;
            }
            if (kit.Busy(i))
                continue;
            if (modules[0].gameObject.activeSelf && loose && !Open && Near(h.Palm, cover, .038f))
            {
                Hint(cover, FieldWords.Text.cover, i);
                if (h.grab)
                    StartHold(i, 3);
            }
            else if (modules[0].gameObject.activeSelf && !Open && Near(h.Palm, cover, .037f))
                Hint(cover, FieldWords.Text.driver);
            else if (mounted && kit.PlatformKnob && Near(h.Palm, kit.PlatformKnob, 0.055f))
            {
                Hint(kit.PlatformKnob, FieldWords.Text.turn, i);
                if (h.grab)
                    StartHold(i, 2);
            }
            else if (!mounted && AtGrip(h.Palm.position))
            {
                Hint(grip, FieldWords.Text.lift, i);
                if (h.grab)
                    StartHold(i, 1);
            }
            else
            {
                foreach (var face in faces)
                {
                    if (!face.gameObject.activeSelf)
                        continue;
                    Vector3 point = Vector3.zero;
                    bool press = wasReady && face.Poke(prev, lastTip[i], i, out point);
                    float gap = -4f;
                    if (!press && !face.Aim(h, out point, out gap))
                        continue;
                    if (h.click)
                        gap -= 2f;
                    else if (h.trigger)
                        gap -= 1f;
                    if (gap >= faceGap)
                        continue;
                    poked = press;
                    hotFace = face;
                    hotSide = i;
                    hotPoint = point;
                    faceGap = gap;
                }
            }
            if (hand >= 0)
                return;
        }
        foreach (var face in faces)
            if (face.gameObject.activeSelf)
                face.Focus(face == hotFace, hotPoint);
        if (!hotFace)
            return;
        Hint(hotFace.transform, hotFace.Caption, hotFace.ShowingOrder ? -1 : hotSide, true);
        var active = game.input.hands[hotSide];
        if (hotFace.Act(hotPoint, active.click || poked, active.trigger))
        {
            game.rig.Pulse(hotSide == 0, .18f, .045f);
            game.ui.Sound(hotFace.Solved ? "snap" : "click");
        }
    }

    static bool Near(Transform a, Transform b, float radius) => (a.position - b.position).sqrMagnitude < radius * radius;

    public bool AtFace(InputMode.Hand h)
    {
        if (!h.tracked)
            return false;
        foreach (var face in faces)
            if (face.gameObject.activeSelf && face.Aim(h, out _, out _))
                return true;
        return false;
    }

    bool AtGrip(Vector3 point)
    {
        Vector3 local = grip.InverseTransformPoint(point);
        local.x -= Mathf.Clamp(local.x, -.051f, .051f);
        return local.sqrMagnitude < .031f * .031f;
    }

    void StartHold(int side, int mode)
    {
        hand = side;
        action = mode;
        game.input.hands[side].holding = true;
        Transform pose = game.input.hands[side].Palm;
        liftFrom = game.board.position;
        float sideGrip = Mathf.Clamp(grip.InverseTransformPoint(pose.position).x, -.05f, .05f);
        liftGrip = grip.localPosition + Vector3.right * sideGrip;
        liftTime = 0;
        holdStart = pose.position;
        lastAxis = pose.up;
        speed = 0;
        game.rig.Pulse(side == 0, .16f, .035f);
    }

    void Hold(bool mission)
    {
        var h = game.input.hands[hand];
        if (!h.tracked)
        {
            Release();
            return;
        }
        if (action == 3)
        {
            Hint(cover, FieldWords.Text.cover, hand);
            var shift = cover.parent.InverseTransformVector(h.Palm.position - holdStart);
            cover.SetPositionAndRotation(h.Palm.position, h.Palm.rotation * Quaternion.Euler(90f, 0f, 0f));
            if (!h.grip)
            {
                Open = shift.magnitude > .042f;
                cover.SetLocalPositionAndRotation(coverHome, coverAngle);
                cover.gameObject.SetActive(!Open);
                h.holding = false;
                hand = -1;
                game.ui.Sound("snap");
            }
            return;
        }
        if (action == 2)
        {
            if (!h.grip)
            {
                h.holding = false;
                hand = -1;
                return;
            }
            Hint(kit.PlatformKnob, FieldWords.Text.turn, hand);
            Transform knob = kit.PlatformKnob;
            Vector3 axis = knob.right;
            Vector3 before = Vector3.ProjectOnPlane(lastAxis, axis);
            Vector3 after = Vector3.ProjectOnPlane(h.Palm.up, axis);
            if (before.sqrMagnitude > .03f && after.sqrMagnitude > .03f)
                turn += Mathf.Clamp(Vector3.SignedAngle(before, after, axis), -24f, 24f);
            lastAxis = h.Palm.up;
            turn += h.axis.x * 95f * Time.deltaTime;
            knob.localRotation = knobHome * Quaternion.AngleAxis(turn, Vector3.right);
            kit.PlatformTray.rotation = facing * Quaternion.Euler(0, turn, 0);
            game.board.rotation = kit.PlatformTray.rotation;
            if (Twist > .72f)
            {
                Hint(knob, FieldWords.Text.strain, hand);
                game.ui.Sound("turn");
                if (mission && Twist >= 1f)
                    Broken = true;
            }
            return;
        }
        liftTime += Time.unscaledDeltaTime;
        Vector3 goal = h.Palm.position - game.board.TransformVector(liftGrip);
        Vector3 next = Vector3.Lerp(liftFrom, goal, Mathf.SmoothStep(0f, 1f, liftTime / .09f));
        Hint(grip, FieldWords.Text.lift, hand);
        float delta = Vector3.Distance(next, game.board.position);
        float dt = Mathf.Max(.001f, Time.unscaledDeltaTime);
        if (delta / dt > .75f && delta < .16f)
            speed += dt;
        else
            speed = Mathf.Max(0, speed - dt * 2);
        if (speed > .1f)
        {
            Hint(grip, FieldWords.Text.slow, hand);
            if (Time.unscaledTime >= pulseAt)
            {
                game.rig.Pulse(hand == 0, .13f, .035f);
                pulseAt = Time.unscaledTime + .2f;
            }
        }
        if (mission && speed > .65f)
            Broken = true;
        game.board.position = next;
        if (h.grip)
            return;
        Transform tray = kit.PlatformTray;
        if (kit.Deployed && Vector3.Distance(next, tray.position) < .14f)
        {
            rest = kit.PlatformSeat ? kit.PlatformSeat.position : tray.position + Vector3.up * .009f;
            facing = tray.rotation;
            knobHome = kit.PlatformKnob.localRotation;
            mounted = true;
            kit.LockPlatform(true);
            game.ui.Sound("snap");
        }
        else if (game.place.ContainsRect(game.board, new Vector2(.188f, .103f)) &&
                 !kit.OverPlatform(next, game.board.rotation, new Vector2(.188f, .103f)))
            rest = new Vector3(next.x, game.place.Chosen.position.y, next.z);
        Release();
    }

    void Cut(int side, bool mission)
    {
        Vector3 p = fibers.InverseTransformPoint(kit.Tip(side));
        int ix = NearStrand(p);
        if (ix < 0)
            return;
        lastHover = ix;
        Paint(ix);
        Hint(fibers, FieldWords.Text.cut, side, true);
        if (!game.input.hands[side].click)
            return;
        if (order[cut] == ix)
        {
            strands[ix].enabled = false;
            cut++;
            game.ui.Sound(cut == strands.Length ? "snap" : "click");
            game.rig.Pulse(side == 0, .21f, .04f);
        }
        else
        {
            if (mission)
                game.Penalty(3);
            game.rig.Pulse(side == 0, .40f, .07f);
        }
        Paint(-1);
    }

    int NearStrand(Vector3 tip)
    {
        float radius = .0048f / fibers.lossyScale.x;
        float best = radius * radius;
        int hit = -1;
        for (int i = 0; i < strands.Length; i++)
        {
            var line = strands[i];
            if (!line.enabled)
                continue;
            Vector3 start = line.GetPosition(0);
            if (Mathf.Abs(tip.x - start.x) > radius)
                continue;
            for (int n = 1; n < line.positionCount; n++)
            {
                Vector3 end = line.GetPosition(n);
                Vector3 edge = end - start;
                float t = Mathf.Clamp01(Vector3.Dot(tip - start, edge) / edge.sqrMagnitude);
                float gap = (tip - (start + edge * t)).sqrMagnitude;
                if (gap < best)
                {
                    best = gap;
                    hit = i;
                }
                start = end;
            }
        }
        return hit;
    }

    void Paint(int hover)
    {
        for (int i = 0; i < strands.Length; i++)
        {
            Color c = cut < order.Length && order[cut] == i ? live : cold;
            if (i == hover)
                c = Color.Lerp(c, Color.white, .65f);
            strands[i].startColor = strands[i].endColor = c;
            strands[i].widthMultiplier = i == hover ? .0052f : .0036f;
        }
    }
}
