using UnityEngine;
using UnityEngine.SceneManagement;

public enum ToolKind
{
    None, Platform, Driver, Cutter, Pen, Lens
}

public class ToolKit : MonoBehaviour
{
    class Item
    {
        public ToolKind kind;
        public Transform root, hold, leftGrip, tip, jawLeft, jawRight;
        public Rigidbody body;
        public BoxCollider box;
        public Glow glow;
        public bool hovered;
        public Quaternion leftRest, rightRest;
        public float rest;
        public int owner = -1;
        public bool stored = true;
        public bool gripSeen;
        public Vector3 equipPoint;
        public float equipUntil;
        public Vector3 startPoint;
        public Quaternion startTurn;
        public float snap;
    }

    [System.Serializable]
    public class Words
    {
        public string title, platform, driver, cutter, onTable, held, equip, recover;
    }

    Round round;
    PackView menu;
    Words words;
    readonly Item[] items = new Item[5];
    readonly bool[] used = new bool[2];
    Transform floor;
    LineRenderer landing;
    MaterialPropertyBlock shade;
    Transform leftWing, rightWing;
    Quaternion leftRest, rightRest;
    Quaternion trayRest;
    Quaternion knobRest;
    float opening;
    bool stickReady;
    bool platformLocked;
    int selected;
    BoxCollider caseBody;
    bool waitForGripUp;
    bool haveLanding;
    static readonly Vector2 PlatformHalf = new Vector2(.246f, .165f);
    static readonly Vector3 PlatformCenter = new Vector3(0, .0225f, -.0175f);
    public bool InventoryOpen
    {
        get; private set;
    }
    public bool Deployed
    {
        get; private set;
    }
    public Transform PlatformTray
    {
        get; private set;
    }
    public Transform PlatformKnob
    {
        get; private set;
    }
    public Transform PlatformSeat
    {
        get; private set;
    }

    public void Init(Round game)
    {
        round = game;
        words = JsonUtility.FromJson<Words>(Resources.Load<TextAsset>("KitWords").text);
        menu = Instantiate(Resources.Load<GameObject>("Inventory"), round.rig.Head, false).GetComponent<PackView>();
        menu.Setup(words.title, new[] { words.platform, words.driver, words.cutter, "Стилус", "Линза" });
        menu.gameObject.SetActive(false);
        var area = new GameObject("Tool Floor");
        floor = area.transform;
        floor.SetParent(transform, false);
        var support = area.AddComponent<BoxCollider>();
        support.size = new Vector3(12f, 0.04f, 12f);
        support.center = Vector3.down * 0.02f;
        if (game.board)
        {
            caseBody = game.board.GetComponent<BoxCollider>();
            if (!caseBody)
            {
                caseBody = game.board.gameObject.AddComponent<BoxCollider>();
                caseBody.center = new Vector3(0f, .1265f, 0f);
                caseBody.size = new Vector3(.36f, .253f, .128f);
            }
        }
        items[0] = Make(ToolKind.Platform, 0f);
        items[1] = Make(ToolKind.Driver, .016f);
        items[2] = Make(ToolKind.Cutter, .011f);
        items[3] = Make(ToolKind.Pen, .008f);
        items[4] = Make(ToolKind.Lens, .023f);
        var platform = items[0].root;
        PlatformTray = Child(platform, "Tray");
        PlatformKnob = Child(platform, "Knob");
        PlatformSeat = Child(platform, "Seat");
        if (PlatformTray)
            trayRest = PlatformTray.localRotation;
        if (PlatformKnob)
            knobRest = PlatformKnob.localRotation;
        leftWing = Child(platform, "FoldingLeft");
        rightWing = Child(platform, "FoldingRight");
        if (leftWing)
            leftRest = leftWing.localRotation;
        if (rightWing)
            rightRest = rightWing.localRotation;
        landing = Instantiate(round.place.footprint.Find("Outline").GetComponent<LineRenderer>(), transform);
        landing.name = "Platform Outline";
        landing.useWorldSpace = false;
        landing.loop = true;
        landing.widthMultiplier = 0.0035f;
        landing.positionCount = 4;
        float front = PlatformCenter.z - PlatformHalf.y;
        float back = PlatformCenter.z + PlatformHalf.y;
        landing.SetPositions(new[] {
            new Vector3(-PlatformHalf.x, 0, front), new Vector3(-PlatformHalf.x, 0, back),
            new Vector3(PlatformHalf.x, 0, back), new Vector3(PlatformHalf.x, 0, front)
        });
        shade = new MaterialPropertyBlock();
        ClearKit();
    }

    static Transform Child(Transform root, string name)
    {
        foreach (var part in root.GetComponentsInChildren<Transform>(true))
        {
            if (part.name == name)
                return part;
        }
        return null;
    }

    Item Make(ToolKind kind, float rest)
    {
        var root = Instantiate(Resources.Load<GameObject>("Carry/" + kind), transform, false).transform;
        root.name = kind.ToString();
        var item = new Item { kind = kind, root = root, hold = root.Find("Hold"), rest = rest };
        item.leftGrip = root.Find("Left Grip");
        item.body = root.GetComponent<Rigidbody>();
        item.box = root.GetComponent<BoxCollider>();
        item.glow = root.GetComponent<Glow>();
        item.tip = Child(root, "Tip");
        item.jawLeft = Child(root, "JawLeft");
        item.jawRight = Child(root, "JawRight");
        if (item.jawLeft)
            item.leftRest = item.jawLeft.localRotation;
        if (item.jawRight)
            item.rightRest = item.jawRight.localRotation;
        return item;
    }

    public void LockPlatform(bool locked)
    {
        platformLocked = locked;
    }

    public void ClearKit()
    {
        if (!menu)
            return;
        CloseMenu();
        foreach (var item in items)
        {
            if (item.owner >= 0)
                FreeHand(round.input.hands[item.owner]);
            item.root.SetParent(transform, true);
            item.glow.Show(false);
            item.stored = true;
            item.owner = -1;
            item.body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            item.body.isKinematic = true;
            item.box.enabled = false;
            item.root.gameObject.SetActive(false);
            Blades(item, 0f);
        }
        Deployed = false;
        platformLocked = false;
        landing.enabled = false;
        floor.gameObject.SetActive(false);
        waitForGripUp = false;
        haveLanding = false;
    }

    public void ResetKit()
    {
        ClearKit();
        selected = 0;
        opening = 0f;
        ApplyWings();
        if (PlatformTray)
            PlatformTray.localRotation = trayRest;
        if (PlatformKnob)
            PlatformKnob.localRotation = knobRest;
        float y = round.place.FloorY;
        floor.position = new Vector3(round.place.Chosen.position.x, y, round.place.Chosen.position.z);
        floor.gameObject.SetActive(true);
    }

    public void ReleaseHands()
    {
        CloseMenu();
        foreach (var item in items)
        {
            if (item.owner >= 0)
                Release(item, false);
        }
    }

    public void DismissPack()
    {
        waitForGripUp = true;
        CloseMenu();
    }

    void CloseMenu()
    {
        InventoryOpen = false;
        if (menu)
            menu.Close();
    }

    Item Held(int hand)
    {
        foreach (var item in items)
        {
            if (item != null && item.owner == hand)
                return item;
        }
        return null;
    }

    public bool Busy(int hand)
    {
        return used[hand] || Held(hand) != null || (hand == 1 && InventoryOpen);
    }

    public bool Carrying(int hand) => Held(hand) != null;

    public ToolKind Tool(int hand)
    {
        var held = Held(hand);
        return held == null || !round.input.hands[hand].toolArmed ? ToolKind.None : held.kind;
    }

    public Vector3 Tip(int hand)
    {
        var item = Held(hand);
        if (item == null)
            return round.input.hands[hand].pose.position;
        if (item.tip)
            return item.tip.position;
        float z = item.kind == ToolKind.Driver ? 0.118f : 0.075f;
        return item.root.TransformPoint(Vector3.forward * z);
    }

    public void Step(bool leftReserved = false, bool rightReserved = false)
    {
        used[0] = used[1] = false;
        foreach (var item in items)
            item.hovered = false;
        float target = Deployed ? 1f : 0f;
        if (opening != target)
        {
            opening = Mathf.MoveTowards(opening, target, Time.deltaTime * 3f);
            ApplyWings();
        }
        var right = round.input.hands[1];
        if (!right.grip)
            waitForGripUp = false;
        if (InventoryOpen)
        {
            if (right.tracked && (right.grip || right.stickDown))
                Browse(right);
            if (InventoryOpen && (!right.tracked || !right.grip))
            {
                CloseMenu();
                used[1] = true;
            }
        }
        else if (!rightReserved && !waitForGripUp && right.grip && right.tracked && Held(1) == null && right.pose.forward.y < -.33f &&
                 !(right.grab && (Nearest(right.Palm.position) != null || NearCase(right.Palm.position))))
        {
            waitForGripUp = true;
            InventoryOpen = true;
            menu.Open(selected);
            stickReady = true;
            round.ui.Sound("click");
            ShowMenu();
        }
        for (int i = 0; i < 2; i++)
        {
            var hand = round.input.hands[i];
            var item = Held(i);
            if (item != null)
            {
                if (!hand.tracked)
                    Release(item, false);
                else
                {
                    if (!hand.trigger)
                        hand.toolArmed = true;
                    Follow(item, hand);
                    if (hand.grip)
                        item.gripSeen = true;
                    else if (item.gripSeen)
                    {
                        item.gripSeen = false;
                        bool leavingMenu = Time.unscaledTime < item.equipUntil && Vector3.Distance(item.equipPoint, hand.pose.position) < .045f;
                        item.equipUntil = 0f;
                        if (!leavingMenu || (item.kind == ToolKind.Platform && haveLanding))
                            Release(item, true);
                    }
                }
                continue;
            }
            bool reserved = i == 0 ? leftReserved : rightReserved;
            if (reserved || !hand.tracked || Busy(i))
                continue;
            var nearby = Nearest(hand.Palm.position);
            if (nearby == null)
                continue;
            nearby.hovered = true;
            if (hand.grab)
                Take(nearby, i);
        }
        foreach (var item in items)
            item.glow.Show(item.hovered && item.owner < 0);
    }

    bool NearCase(Vector3 hand)
    {
        if (caseBody && caseBody.enabled && Vector3.Distance(caseBody.ClosestPoint(hand), hand) < .10f)
            return true;
        return Deployed && PlatformKnob && Vector3.Distance(PlatformKnob.position, hand) < .065f;
    }

    void Browse(InputMode.Hand hand)
    {
        float axis = hand.axis.y;
        if (Mathf.Abs(hand.axis.x) > Mathf.Abs(axis))
            axis = -hand.axis.x;
        if (Mathf.Abs(axis) < 0.28f)
            stickReady = true;
        if (stickReady && Mathf.Abs(axis) > 0.62f)
        {
            selected = (selected + (axis < 0f ? 1 : items.Length - 1)) % items.Length;
            stickReady = false;
            round.ui.Sound("hover");
        }
        var item = items[selected];
        if (hand.stickDown && item.stored)
        {
            Take(item, 1);
            CloseMenu();
            return;
        }
        if (round.input.hands[0].primaryDown && CanRecall(item))
        {
            Recall(item);
            CloseMenu();
            used[1] = true;
            return;
        }
        ShowMenu();
    }

    void ShowMenu()
    {
        var item = items[selected];
        string state = "";
        if (!item.stored)
            state = item.owner >= 0 ? words.held : words.onTable;
        bool recall = CanRecall(item);
        string action = item.stored ? words.equip : recall ? words.recover : "";
        bool touched = recall ? round.input.hands[0].primaryTouch : round.input.hands[1].stickTouch;
        menu.Select(selected, state, action, recall, touched);
    }

    bool CanRecall(Item item)
    {
        return !item.stored && item.owner < 0 && !(item.kind == ToolKind.Platform && Deployed);
    }

    void Recall(Item item)
    {
        var pose = round.place.Chosen;
        float radius = item.kind == ToolKind.Platform ? .13f : .09f;
        for (int row = 0; row < 7; row++)
        {
            for (int col = 0; col < 9; col++)
            {
                var dest = pose.position + pose.rotation * new Vector3((col - 4) * .073f, 0, (row - 3) * .071f);
                if (!round.place.Contains(dest, radius))
                    continue;
                if (Blocked(dest, pose.rotation, new Vector2(radius, radius), item))
                    continue;
                Park(item, dest, pose.rotation);
                round.ui.Sound("snap");
                return;
            }
        }
        Take(item, 1);
    }

    void Park(Item item, Vector3 surface, Quaternion rotation)
    {
        item.body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        item.body.isKinematic = true;
        SetPose(item, surface + Vector3.up * (item.rest + .002f), rotation);
        item.box.enabled = true;
        Physics.SyncTransforms();
    }

    static void SetPose(Item item, Vector3 position, Quaternion rotation)
    {
        item.root.SetPositionAndRotation(position, rotation);
        item.body.position = position;
        item.body.rotation = rotation;
    }

    Item Nearest(Vector3 hand)
    {
        Item target = null;
        float best = 0.065f;
        foreach (var item in items)
        {
            if (item.stored || item.owner >= 0 || !item.box.enabled)
                continue;
            if (item.kind == ToolKind.Platform && Deployed)
            {
                if (platformLocked || (PlatformKnob && Vector3.Distance(hand, PlatformKnob.position) < 0.09f))
                    continue;
            }
            float d = Vector3.Distance(hand, item.box.ClosestPoint(hand));
            if (d >= best)
                continue;
            best = d;
            target = item;
        }
        return target;
    }

    void Take(Item item, int index)
    {
        var hand = round.input.hands[index];
        var palm = hand.Palm;
        bool fromPack = item.stored || InventoryOpen;
        if (item.kind == ToolKind.Platform)
        {
            Deployed = false;
            haveLanding = false;
            item.box.size = new Vector3(.23f, .045f, .2f);
            item.box.center = Vector3.up * .0225f;
        }
        item.stored = false;
        item.owner = index;
        hand.holding = true;
        hand.tool = item.kind;
        item.gripSeen = hand.grip;
        item.equipPoint = hand.pose.position;
        item.equipUntil = index == 1 && InventoryOpen && hand.grip ? Time.unscaledTime + .32f : 0f;
        hand.toolArmed = !hand.trigger;
        used[index] = true;
        item.body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        item.body.isKinematic = true;
        item.body.interpolation = RigidbodyInterpolation.None;
        item.box.enabled = false;
        item.root.SetParent(palm, true);
        item.startPoint = item.root.localPosition;
        item.startTurn = item.root.localRotation;
        item.snap = fromPack ? 1f : 0f;
        item.root.gameObject.SetActive(true);
        Follow(item, hand);
        round.rig.Pulse(index == 0, 0.17f, 0.035f);
        round.ui.Sound("click");
    }

    void Follow(Item item, InputMode.Hand hand)
    {
        Transform hold = item.owner == 0 && item.leftGrip ? item.leftGrip : item.hold;
        Quaternion turn = Quaternion.Inverse(hold.localRotation);
        Vector3 pointInPalm = -(turn * hold.localPosition);
        item.snap = Mathf.Min(1f, item.snap + Time.unscaledDeltaTime / .10f);
        float ease = Mathf.SmoothStep(0f, 1f, item.snap);
        item.root.SetLocalPositionAndRotation(Vector3.Lerp(item.startPoint, pointInPalm, ease),
            Quaternion.Slerp(item.startTurn, turn, ease));
        var pose = hand.pose;
        if (item.kind == ToolKind.Platform)
        {
            var basePose = round.place.Chosen;
            var rot = basePose.rotation;
            Vector3 ahead = Vector3.ProjectOnPlane(pose.forward, Vector3.up);
            if (ahead.sqrMagnitude > .15f)
            {
                float yaw = Vector3.SignedAngle(rot * Vector3.forward, ahead, Vector3.up);
                rot *= Quaternion.Euler(0, 90 * Mathf.Round(yaw / 90), 0);
            }
            Vector3 carried = item.root.position;
            Vector3 point = carried;
            float gap = carried.y - basePose.position.y;
            point.y = basePose.position.y;
            bool inReach = gap >= -.14f && gap <= .30f;
            if (gap > .30f && hand.Ray.direction.y < -.32f)
            {
                var plane = new Plane(Vector3.up, basePose.position);
                if (plane.Raycast(hand.Ray, out float distance) && distance < 1.3f)
                {
                    point = hand.Ray.GetPoint(distance);
                    inReach = true;
                }
            }
            landing.enabled = inReach;
            haveLanding = false;
            if (inReach)
            {
                haveLanding = FindLanding(point, rot);
                shade.SetColor("_BaseColor", haveLanding ? Color.white : new Color(1f, .45f, .2f));
                landing.SetPropertyBlock(shade);
            }
            return;
        }
        Blades(item, hand.Close);
    }

    static void Blades(Item item, float close)
    {
        if (!item.jawLeft)
            return;
        float angle = Mathf.Lerp(-8.5f, 2.15f, close);
        item.jawLeft.localRotation = item.leftRest * Quaternion.Euler(0f, angle, 0f);
        item.jawRight.localRotation = item.rightRest * Quaternion.Euler(0f, -angle, 0f);
    }

    static void FreeHand(InputMode.Hand hand)
    {
        hand.holding = false;
        hand.tool = ToolKind.None;
        hand.toolArmed = false;
    }

    void Release(Item item, bool allowDeploy)
    {
        used[item.owner] = true;
        FreeHand(round.input.hands[item.owner]);
        Blades(item, 0f);
        item.root.SetParent(transform, true);
        item.owner = -1;
        item.gripSeen = false;
        if (item.kind == ToolKind.Platform)
            landing.enabled = false;
        if (item.kind == ToolKind.Platform && allowDeploy && haveLanding)
        {
            var surface = landing.transform.position - Vector3.up * .004f;
            item.box.size = new Vector3(PlatformHalf.x * 2f, .045f, PlatformHalf.y * 2f);
            item.box.center = PlatformCenter;
            Park(item, surface, landing.transform.rotation);
            haveLanding = false;
            Deployed = true;
            round.ui.Sound("snap");
            return;
        }
        Vector3 pos = item.root.position;
        Vector3 flat = Vector3.ProjectOnPlane(item.root.forward, Vector3.up);
        Quaternion rot = flat.sqrMagnitude > .03f ? Quaternion.LookRotation(flat) : round.place.Chosen.rotation;
        float surfaceY = round.place.Chosen.position.y;
        if (round.place.Contains(pos, 0f) && pos.y >= surfaceY - .10f && pos.y < surfaceY + .075f &&
            !Blocked(pos, rot, new Vector2(.04f, .08f), item))
        {
            Park(item, new Vector3(pos.x, surfaceY, pos.z), rot);
            return;
        }
        round.place.CatchDrop(pos);
        var scene = gameObject.scene.GetPhysicsScene();
        if (scene.Raycast(pos + Vector3.up * .04f, Vector3.down, out var hit, .13f, RoomSurface.Mask, QueryTriggerInteraction.Ignore) && hit.normal.y > .88f &&
            !Blocked(hit.point, rot, new Vector2(.04f, .08f), item))
        {
            Park(item, hit.point, rot);
            return;
        }
        if (round.place.Contains(pos, 0) && pos.y < surfaceY + .12f && NearCase(pos))
            pos.y = Mathf.Max(pos.y, caseBody ? caseBody.bounds.max.y + .12f : surfaceY + .16f);
        pos.y = Mathf.Max(pos.y, floor.position.y + .10f);
        SetPose(item, pos, item.root.rotation);
        item.box.enabled = true;
        Physics.SyncTransforms();
        item.body.isKinematic = false;
        item.body.interpolation = RigidbodyInterpolation.Interpolate;
        item.body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        item.body.linearVelocity = Vector3.zero;
        item.body.angularVelocity = Vector3.zero;
        item.body.WakeUp();
    }

    bool FindLanding(Vector3 point, Quaternion rotation)
    {
        if (FitsAt(point, rotation))
            return true;
        if (Blocked(point + rotation * PlatformCenter, rotation, PlatformHalf, items[0]))
            return false;
        var pose = round.place.Chosen;
        var home = pose.position + pose.rotation * new Vector3(.145f, 0, -.1575f);
        if (Vector3.Distance(point, home) < .14f && FitsAt(home, pose.rotation))
            return true;
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
                if (FitsAt(point + rotation * new Vector3(x * .035f, 0, z * .035f), rotation))
                    return true;
        landing.transform.SetPositionAndRotation(point + Vector3.up * .004f, rotation);
        return false;
    }

    bool FitsAt(Vector3 point, Quaternion rotation)
    {
        Vector3 center = point + rotation * new Vector3(0, 0, PlatformCenter.z);
        landing.transform.SetPositionAndRotation(center, rotation);
        bool fits = round.place.ContainsRect(landing.transform, PlatformHalf) && !Blocked(center, rotation, PlatformHalf, items[0]);
        landing.transform.SetPositionAndRotation(point + Vector3.up * .004f, rotation);
        return fits;
    }

    bool Blocked(Vector3 center, Quaternion rot, Vector2 half, Item skip)
    {
        if (caseBody && caseBody.gameObject.activeInHierarchy && Overlap(center, rot, half, caseBody))
            return true;
        foreach (var other in items)
        {
            if (other != null && other != skip && !other.stored && other.owner < 0 && other.box.enabled && Overlap(center, rot, half, other.box))
                return true;
        }
        return false;
    }

    public bool OverPlatform(Vector3 center, Quaternion rotation, Vector2 half)
    {
        if (!Deployed)
            return false;
        var platform = items[0];
        center.y = platform.root.position.y;
        return Overlap(center, rotation, half, platform.box);
    }

    static bool Overlap(Vector3 center, Quaternion rotation, Vector2 half, BoxCollider box)
    {
        if (box.bounds.max.y < center.y - .035f || box.bounds.min.y > center.y + .12f)
            return false;
        Vector3 other = box.transform.TransformPoint(box.center);
        Vector3 delta = other - center;
        delta.y = 0;
        Vector3 x = rotation * Vector3.right * half.x;
        Vector3 z = rotation * Vector3.forward * half.y;
        Vector3 bx = box.transform.right * box.size.x * .5f;
        Vector3 bz = box.transform.forward * box.size.z * .5f;
        return !Apart(delta, x.normalized, x, z, bx, bz) && !Apart(delta, z.normalized, x, z, bx, bz) &&
               !Apart(delta, bx.normalized, x, z, bx, bz) && !Apart(delta, bz.normalized, x, z, bx, bz);
    }

    static bool Apart(Vector3 delta, Vector3 axis, Vector3 x, Vector3 z, Vector3 bx, Vector3 bz)
    {
        float width = Mathf.Abs(Vector3.Dot(x, axis)) + Mathf.Abs(Vector3.Dot(z, axis));
        width += Mathf.Abs(Vector3.Dot(bx, axis)) + Mathf.Abs(Vector3.Dot(bz, axis));
        return Mathf.Abs(Vector3.Dot(delta, axis)) >= width + .002f;
    }

    void FixedUpdate()
    {
        if (!floor || !floor.gameObject.activeSelf)
            return;
        foreach (var item in items)
        {
            if (item == null || item.stored || item.owner >= 0 || item.body.isKinematic)
                continue;
            Vector3 p = item.body.position;
            if (p.y < floor.position.y - .08f)
                Park(item, new Vector3(p.x, floor.position.y, p.z), round.place.Chosen.rotation);
        }
    }

    void ApplyWings()
    {
        float angle = Mathf.SmoothStep(76f, 0f, opening);
        if (leftWing)
            leftWing.localRotation = leftRest * Quaternion.Euler(0f, 0f, -angle);
        if (rightWing)
            rightWing.localRotation = rightRest * Quaternion.Euler(0f, 0f, angle);
    }
}
