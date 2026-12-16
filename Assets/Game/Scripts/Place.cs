using UnityEngine.SceneManagement;
using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;

public class Place : MonoBehaviour
{
    public Transform footprint;
    public Vector2 minimum = new Vector2(0.86f, 0.69f);
    public bool Manual => true;
    public bool Valid { get; private set; }
    public Pose Chosen { get; private set; }
    public Vector3? Tip { get; private set; }
    public bool PickingHeight => mode == Mode.Height;
    public bool IsVirtual => mode != Mode.Real;
    public bool CanTrim => mode == Mode.Table;
    public bool CanUndo => points.Count > 0 || mode == Mode.Trim || mode == Mode.Corners;
    public bool Rejected { get; private set; }

    public bool TooSmall { get; private set; }

    enum Mode { Real, Height, Corners, Table, Trim }
    Mode mode;
    AreaGuide guide;
    MetalTable table;
    MeshCollider support;
    Mesh supportMesh;
    readonly List<Vector2> points = new List<Vector2>();
    readonly List<Vector2> top = new List<Vector2>(4);
    readonly List<Vector2> localArea = new List<Vector2>();
    RoomRig room;
    float height;
    float floor;
    float reach;
    bool snap;
    bool badHeight;
    bool fitDirty;
    bool queued;
    bool wasMapReady;
    float scannedAt;
    readonly TableScan scan = new TableScan();
    Transform solids;
    readonly List<BoxCollider> pads = new List<BoxCollider>();
    public bool ConfirmReady => queued && !scan.Running;
    public float FloorY => RoomSurface.Floor(room, Chosen.position);

    bool fits;
    Pose fitPose;
    string error;
    float errorUntil;
    Words words;

    [System.Serializable]
    class Words
    {
        public string controller, higher, lower;
        public string first, next, close, height, corner, last, ready, same, cross, small, apart, aim, scan;
    }


    void Awake()
    {
        words = JsonUtility.FromJson<Words>(Resources.Load<TextAsset>("AreaWords").text);
    }

    public string Prompt
    {
        get
        {
            if (queued && scan.Running) return words.scan;
            if (Time.unscaledTime < errorUntil) return error;
            if (PickingHeight)
            {
                if (!Tip.HasValue) return words.controller;
                return words.height + " " + Mathf.RoundToInt((height - floor) * 100f);
            }
            if (mode == Mode.Table) return words.ready;
            if (badHeight) return words.same;
            if (snap && (mode == Mode.Real || mode == Mode.Trim) && !fitDirty && !fits) return words.small;
            if (mode == Mode.Corners)
            {
                if (points.Count == 3) return words.last;
                return words.corner + " " + (points.Count + 1) + " / 4";
            }
            if (points.Count == 0) return words.first;
            if (points.Count >= 3) return words.close;
            return words.next;
        }
    }

    public string Detail
    {
        get
        {
            if (!PickingHeight || !badHeight) return "";
            return height < floor + 0.43f ? words.higher : words.lower;
        }
    }
    public int Count => points.Count;

    public void Begin()
    {
        if (words == null) Awake();
        ResetTable();
        mode = Mode.Real;
        if (!guide)
        {
            guide = footprint.gameObject.AddComponent<AreaGuide>();
            guide.Prepare();
        }
        footprint.gameObject.SetActive(true);
        ClearPoints();
    }

    void ClearPoints()
    {
        points.Clear();
        Valid = false;
        Tip = null;
        Rejected = false;
        badHeight = false;
        snap = false;
        errorUntil = 0f;
        Refresh();
        guide.ShowAim(null, null, false, false, false);
    }

    public void UseRay()
    {
        Begin();
    }

    public void Virtual(RoomRig rig)
    {
        if (IsVirtual)
        {
            Begin();
            return;
        }
        room = rig;
        floor = RoomSurface.Floor(rig, rig.Head.position);
        reach = 0.65f;
        mode = Mode.Height;
        ClearPoints();
    }

    void AimHeight(Ray ray, float stick)
    {
        float speed = Mathf.InverseLerp(0.18f, 1f, Mathf.Abs(stick));
        float step = speed * 0.85f * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        reach = Mathf.Clamp(reach + Mathf.Sign(stick) * step, 0.2f, 2.5f);

        Tip = ray.GetPoint(reach);
        height = Tip.Value.y;
        badHeight = height < floor + 0.43f || height > floor + 1.20f;
        guide.ShowAim(Tip, null, !badHeight, false, true);
    }

    public void Undo()
    {
        if (mode == Mode.Table)
        {
            ClearBench();
            mode = Mode.Corners;
        }
        else if (mode == Mode.Trim && points.Count == 0)
        {
            mode = Mode.Table;
            points.AddRange(top);
            Refresh();
            return;
        }
        else if (mode == Mode.Corners && points.Count == 0)
        {
            mode = Mode.Height;
        }
        if (points.Count > 0)
            points.RemoveAt(points.Count - 1);
        Tip = null;
        snap = false;
        Valid = false;
        errorUntil = 0f;
        Refresh();
    }

    public void Trim()
    {
        if (mode != Mode.Table) return;
        mode = Mode.Trim;
        ClearPoints();
    }

    static Vector2 Flat(Vector3 p)
    {
        return new Vector2(p.x, p.z);
    }

    Vector3 World(Vector2 p)
    {
        return new Vector3(p.x, height, p.y);
    }

    void Refresh()
    {
        fitDirty = true;
        queued = false;
        scan.Clear();
        scannedAt = Time.unscaledTime;
        if (!IsVirtual && room) scan.Begin(room, points, height);
        wasMapReady = room && room.HasRoomMap;
        guide.SetPoints(points, height, mode == Mode.Table);
        guide.ShowAim(null, null, false, false, false);
        guide.Cut(points, scan.holes, height);
        guide.ShowLayout(mode == Mode.Table && CheckFit(), fitPose);
    }

    bool CheckFit()
    {
        if (scan.Running) return false;
        if (fitDirty)
        {
            fits = WorkArea.TryFit(points, minimum, Flat(room.Head.position), height, out fitPose, scan);
            fitDirty = false;
        }
        return fits;
    }

    public void UpdatePose(RoomRig rig, InputMode.Hand hand)
    {
        room = rig;
        if (!IsVirtual && !wasMapReady && rig.HasRoomMap && points.Count > 2 && !queued) Refresh();
        if (scan.Advance(18))
        {
            scannedAt = Time.unscaledTime;
            guide.Cut(points, scan.holes, height);
            fitDirty = true;
        }
        Tip = null;
        badHeight = false;
        snap = false;
        if (mode == Mode.Table) return;
        if (!hand.tracked || hand.key)
        {
            guide.ShowAim(null, null, false, false, false);
            return;
        }
        Ray ray = hand.Ray;
        if (PickingHeight)
        {
            AimHeight(ray, hand.axis.y);
            return;
        }

        Vector3 hit;
        if (mode == Mode.Real)
        {
            if (!RealPoint(rig, ray, out hit))
            {
                guide.ShowAim(null, null, false, false, false);
                return;
            }
            if (points.Count > 0 && Mathf.Abs(hit.y - height) > 0.04f)
                badHeight = true;
            if (points.Count == 0) height = hit.y;
        }
        else
        {
            var plane = new Plane(Vector3.up, Vector3.up * height);
            if (!plane.Raycast(ray, out float along) || along > 4f)
            {
                guide.ShowAim(null, null, false, false, false);
                return;
            }
            hit = ray.GetPoint(along);
            if (mode == Mode.Trim && !OnTable(hit))
            {
                guide.ShowAim(null, null, false, false, false);
                return;
            }
        }
        Vector2 p = Flat(hit);
        if (mode == Mode.Corners && points.Count == 2)
        {
            Vector2 edge = (points[1] - points[0]).normalized;
            Vector2 side = new Vector2(-edge.y, edge.x);
            p = points[1] + side * Vector2.Dot(p - points[1], side);
        }
        Vector3? fourth = null;
        if (mode == Mode.Corners && points.Count == 3)
        {
            Vector2 last = points[0] + points[2] - points[1];
            snap = Vector2.Distance(p, last) <= 0.14f;
            fourth = World(last);
            if (snap) p = last;
        }
        if ((mode == Mode.Real || mode == Mode.Trim) && points.Count >= 3 && Vector2.Distance(points[0], p) <= 0.065f)
        {
            p = points[0];
            snap = true;
        }
        Tip = World(p);
        bool good = !badHeight;
        if (mode == Mode.Corners && points.Count == 3)
            good = snap;
        else if (points.Count > 0)
            good &= WorkArea.CanJoin(points, p, snap);
        bool preview = snap && good && (mode == Mode.Real || mode == Mode.Trim);
        if (preview)
            good = CheckFit();
        guide.ShowLayout(preview && good, fitPose);
        Vector3? lastPoint = null;
        if (points.Count > 0) lastPoint = World(points[points.Count - 1]);
        guide.ShowAim(fourth ?? Tip, lastPoint, good, snap, false);
    }

    bool RealPoint(RoomRig rig, Ray ray, out Vector3 p)
    {
        if (rig.TryPoint(ray, out Pose hit))
        {
            p = hit.position;
            return true;
        }
        var physics = gameObject.scene.GetPhysicsScene();
        if (physics.Raycast(ray.origin,ray.direction,out var face,4f,RoomSurface.Mask,QueryTriggerInteraction.Ignore))
        {
            p = face.point;
            return face.normal.y >= .94f;
        }
        p = Vector3.zero;
        if (!rig.SceneAccess || !rig.roomData || rig.roomData.Rooms.Count == 0)
            return false;
        var current = rig.roomData.GetCurrentRoom();
        if (!current) return false;
        float nearest = 4f;
        bool found = false;
        foreach (var anchor in current.Anchors)
        {
            if ((anchor.Label & MRUKAnchor.SceneLabels.TABLE) == 0) continue;
            if (!anchor.Raycast(ray, nearest, out var surface) || surface.normal.y < 0.94f)
                continue;
            nearest = surface.distance;
            p = surface.point;
            found = true;
        }
        return found;
    }

    bool OnTable(Vector3 world)
    {
        Vector3 local = table.transform.InverseTransformPoint(world);
        return Mathf.Abs(local.x) <= Vector2.Distance(top[0], top[1]) * 0.5f &&
               Mathf.Abs(local.z) <= Vector2.Distance(top[1], top[2]) * 0.5f;
    }

    bool Reject(string reason, bool tooSmall = false)
    {
        TooSmall = tooSmall;
        Rejected = true;
        error = reason;
        errorUntil = Time.unscaledTime + 1.35f;
        return false;
    }

    public bool Press()
    {
        errorUntil = 0f;
        Rejected = false;
        TooSmall = false;
        if (queued)
        {
            if (scan.Running) return false;
            queued = false;
            return Finish();
        }
        if (PickingHeight)
        {
            if (!Tip.HasValue || badHeight)
            {
                Rejected = true;
                return false;
            }
            mode = Mode.Corners;
            ClearPoints();
            return false;
        }
        if (mode == Mode.Table)
            return Finish();
        if (!Tip.HasValue) return Reject(words.aim);
        if (badHeight) return Reject(words.same);
        Vector2 p = Flat(Tip.Value);
        if (mode == Mode.Corners && points.Count == 3 && !snap)
            return Reject(words.last);
        if (points.Count > 0 && Vector2.Distance(p, points[points.Count-1]) < 0.04f)
            return Reject(words.apart);
        bool closing = snap && mode != Mode.Corners;
        if (!WorkArea.CanJoin(points, p, closing))
            return Reject(words.cross);
        if (closing)
        {
            if (!IsVirtual && !scan.Running && Time.unscaledTime - scannedAt > 2f) Refresh();
            if (scan.Running)
            {
                queued = true;
                return false;
            }
            return Finish();
        }
        if (mode == Mode.Corners && points.Count == 1 && Vector2.Distance(p, points[0]) < Mathf.Min(minimum.x, minimum.y))
            return Reject(words.small, true);
        if (mode == Mode.Corners && points.Count == 2)
        {
            float width = Vector2.Distance(points[0], points[1]);
            float depth = Vector2.Distance(points[1], p);
            if (Mathf.Min(width, depth) < Mathf.Min(minimum.x, minimum.y) || Mathf.Max(width, depth) < Mathf.Max(minimum.x, minimum.y))
                return Reject(words.small, true);
        }
        points.Add(p);
        if (mode == Mode.Corners && points.Count == 4)
            BuildTable();
        Refresh();
        return false;
    }

    bool Finish()
    {
        if (!CheckFit())
            return Reject(words.small, true);
        Chosen = fitPose;
        Valid = true;
        if (!IsVirtual)
            MakeSupport();
        return true;
    }

    public bool Contains(Vector3 worldPoint, float margin)
    {
        return Valid && WorkArea.Contains(points, Flat(worldPoint), margin) && scan.ClearPoint(Flat(worldPoint),margin);
    }

    public bool ContainsRect(Transform item, Vector2 half)
    {
        if (!Valid) return false;
        localArea.Clear();
        foreach (var p in points)
        {
            var delta = World(p) - item.position;
            localArea.Add(new Vector2(Vector3.Dot(delta, item.right), Vector3.Dot(delta, item.forward)));
        }
        return WorkArea.Fits(localArea, Vector2.zero, half) && scan.ClearBox(Flat(item.position),Flat(item.right),Flat(item.forward),half);
    }

    public void CatchDrop(Vector3 hand)
    {
        if (!Valid || !room || !room.depth || Application.platform != RuntimePlatform.Android) return;
        MeasuredRest(hand,room.TryPoint);
    }

    public delegate bool Probe(Ray ray, out Pose pose);

    void MeasuredRest(Vector3 hand, Probe read)
    {
        var origin = hand + Vector3.up * .08f;
        if (!read(new Ray(origin,Vector3.down), out var found)) return;
        var point = found.position;
        if (Mathf.Abs(point.y - height) < .025f && WorkArea.Contains(points, Flat(point), 0f)) return;
        var physics = gameObject.scene.GetPhysicsScene();
        if (physics.Raycast(origin, Vector3.down, out var hit, 4f, RoomSurface.Mask, QueryTriggerInteraction.Ignore) &&
            Mathf.Abs(hit.point.y - point.y) < .026f) return;
        foreach (var pad in pads)
            if (pad && pad.bounds.Contains(point - Vector3.up*.008f)) return;
        float left = Edge(read,point,Vector3.left), right = Edge(read,point,Vector3.right);
        float back = Edge(read,point,Vector3.back), front = Edge(read,point,Vector3.forward);
        if (left+right < .04f || back+front < .04f) return;
        var box = new GameObject("Measured Rest").AddComponent<BoxCollider>();
        box.transform.SetParent(transform,true);
        box.transform.position = point + new Vector3((right-left)*.5f,-.013f,(front-back)*.5f);
        box.size = new Vector3(left+right,.026f,front+back);
        pads.Add(box);
        Physics.SyncTransforms();
    }

    static float Edge(Probe read, Vector3 start, Vector3 side)
    {
        float length = .012f;
        for (int i = 1; i <= 4; i++)
        {
            var above = start + side * (.045f*i) + Vector3.up * .12f;
            if (!read(new Ray(above,Vector3.down),out var next) || Mathf.Abs(next.position.y-start.y) > .018f)
                break;
            length = .045f*i;
        }
        return length;
    }

    void MakeSupport()
    {
        var triangles = WorkArea.Triangles(points);
        if (triangles.Count == 0) return;
        var verts = new List<Vector3>(points.Count);
        foreach (Vector2 point in points)
            verts.Add(transform.InverseTransformPoint(World(point)));
        if (!support)
        {
            supportMesh = new Mesh { name = "Work Area", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var obj = new GameObject("Work Surface");
            obj.transform.SetParent(transform, false);
            support = obj.AddComponent<MeshCollider>();
        }
        int count = verts.Count;
        for (int i = 0; i < count; i++)
            verts.Add(transform.InverseTransformPoint(World(points[i]) - Vector3.up * .042f));
        int topCount = triangles.Count;
        for (int i = 0; i < topCount; i += 3)
        {
            triangles.Add(count + triangles[i]);
            triangles.Add(count + triangles[i+2]);
            triangles.Add(count + triangles[i+1]);
        }
        float signed = 0;
        for (int i = 0; i < count; i++)
        {
            Vector2 a = points[i], b = points[(i+1)%count];
            signed += a.x*b.y - b.x*a.y;
        }
        for (int i = 0; i < count; i++)
        {
            int j = (i+1)%count;
            int a = signed > 0 ? i : j;
            int b = signed > 0 ? j : i;
            triangles.Add(a); triangles.Add(b); triangles.Add(b+count);
            triangles.Add(a); triangles.Add(b+count); triangles.Add(a+count);
        }
        support.sharedMesh = null;
        supportMesh.Clear();
        supportMesh.SetVertices(verts);
        supportMesh.SetTriangles(triangles, 0);
        support.sharedMesh = supportMesh;
        support.enabled = true;
        solids = new GameObject("Table Objects").transform;
        solids.SetParent(transform,false);
        for (int i = 0; i < scan.holes.Count; i++)
        {
            Rect r = scan.holes[i];
            float rise = scan.tops[i];
            var box = new GameObject("Surface").AddComponent<BoxCollider>();
            box.transform.SetParent(solids,true);
            box.transform.position = World(r.center) + Vector3.up * (rise*.5f);
            box.size = new Vector3(r.width,rise,r.height);
        }
        Physics.SyncTransforms();
    }

    void BuildTable()
    {
        top.Clear();
        top.AddRange(points);
        Vector2 width = top[1] - top[0];
        Vector2 depth = top[2] - top[1];
        Vector3 center = World((top[0] + top[2]) * 0.5f);
        var rotation = Quaternion.LookRotation(new Vector3(-width.y, 0f, width.x));
        if (!table) table = MetalTable.Create(transform);
        table.gameObject.SetActive(true);
        table.transform.SetPositionAndRotation(new Vector3(center.x, floor, center.z), rotation);
        table.Resize(width.magnitude, depth.magnitude, height - floor);
        mode = Mode.Table;
        Tip = null;
        guide.ShowAim(null, null, false, false, false);
    }

    void ClearBench()
    {
        if (!table) return;
        table.gameObject.SetActive(false);
    }

    public void ResetTable()
    {
        Valid = false;
        ClearBench();
        top.Clear();
        if (support) support.enabled = false;
        scan.Clear();
        queued = false;
        if (solids)
        {
            solids.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(solids.gameObject);
            else DestroyImmediate(solids.gameObject);
        }
        foreach (var pad in pads)
        {
            if (!pad) continue;
            pad.enabled = false;
            if (Application.isPlaying) Destroy(pad.gameObject);
            else DestroyImmediate(pad.gameObject);
        }
        pads.Clear();
    }

    void OnDestroy()
    {
        if (!supportMesh) return;
        if (Application.isPlaying) Destroy(supportMesh);
        else DestroyImmediate(supportMesh);
    }

    public void Hide()
    {
        if (footprint) footprint.gameObject.SetActive(false);
    }
}
