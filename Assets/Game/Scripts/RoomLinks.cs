using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RoomLinks : MonoBehaviour
{
    class Branch
    {
        public CableRun lead;
        public Vector3 socket;
        public Vector3 edge;
        public Vector3 side;
        public Vector3 direction;
        public Vector3 plannedAt;
        public Vector3 drop;
        public float floor;
        public GameObject far;
        public bool connected;
        public List<Vector3> top = new List<Vector3>();
    }

    Round game;
    MRUK map;
    Mesh cord;
    Material coat;
    GameObject node;
    GameObject group;
    readonly List<Branch> branches = new List<Branch>();
    readonly List<Vector3> route = new List<Vector3>(8);
    readonly List<Vector3> floorRoute = new List<Vector3>();
    readonly float[] angles = { 0f, -28f, 28f, -58f, 58f, -88f, 88f };
    PhysicsScene world;
    CordPath planner;
    MRUKRoom activeRoom;
    float retry;
    bool mapChanged;
    int retryIndex;
    Vector3 oldPosition;
    Quaternion oldRotation;
    float twist;
    float oldTwist;
    float next;

    public void Init(Round owner)
    {
        game = owner;
        world = game.gameObject.scene.GetPhysicsScene();
        planner = new CordPath(world, RoomSurface.Mask);
        if (map)
            map.SceneLoadedEvent.RemoveListener(RoomReady);
        map = owner.rig ? owner.rig.roomData : null;
        if (map)
            map.RegisterSceneLoadedCallback(RoomReady);
        cord = Resources.Load<Mesh>("LinkCord");
        coat = Resources.Load<Material>("RoomCoat");
        node = Resources.Load<GameObject>("WallNode");
    }

    void RoomReady()
    {
        if (!group)
            return;
        mapChanged = true;
    }

    public void ResetLinks()
    {
        ClearLinks();
        if (!game || !cord || !coat || !game.place.Valid)
            return;
        group = new GameObject("Room Links");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(group, game.gameObject.scene);
        var rig = game.rig;
        MRUKRoom room = null;
        if (rig && rig.roomData && rig.SceneAccess && rig.roomData.Rooms != null)
        {
            foreach (var candidate in rig.roomData.Rooms)
            {
                if (!candidate)
                    continue;
                if (rig.roomData.Rooms.Count > 1 && !TryFloor(candidate, game.place.Chosen.position, out _))
                    continue;
                room = candidate;
                break;
            }
        }
        activeRoom = room;
        retry = Time.unscaledTime + 1f;
        Add(new Vector3(-.182f, .045f, .021f), new Vector3(-1f, 0f, .4f), room);
        Add(new Vector3(.182f, .045f, .021f), new Vector3(1f, 0f, .25f), room);
        Add(new Vector3(-.182f, .052f, -.024f), new Vector3(-1f, 0f, -.5f), room);
        UpdateLeads();
    }

    void Add(Vector3 local, Vector3 heading, MRUKRoom room)
    {
        Vector3 direction = game.place.Chosen.rotation * heading.normalized;
        Vector3 start = game.board.TransformPoint(local);
        Vector3 top = start;
        top.y = game.place.Chosen.position.y + 0.008f;
        Vector3 edge = top;
        Vector3 main = direction;
        float floor = RoomSurface.Floor(game.rig, top) + .009f;
        for (int i = 0; i < angles.Length; i++)
        {
            direction = Quaternion.Euler(0, angles[i], 0) * main;
            edge = FindEdge(top, direction, room);
            var drop = edge + direction * .105f;
            if (!world.SphereCast(drop, .032f, Vector3.down, out _, Mathf.Max(.01f, drop.y - floor - .06f),
                RoomSurface.Mask, QueryTriggerInteraction.Ignore))
                break;
        }
        Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
        var branch = new Branch { socket = local, side = side, edge = edge, direction = direction, floor = floor };
        branch.drop = edge + direction * .105f;
        branch.drop.y = floor;
        branch.lead = CreateRun("Lead", Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(start, edge) / .07f) + 5, 5, 50));
        branches.Add(branch);
        PlanTop(branch, start);
        if (!Connect(branch, room))
        {
            Vector3 tail = branch.drop + direction * .54f + side * .09f;
            if (!planner.Find(branch.drop, tail, floorRoute))
            {
                floorRoute.Clear();
                floorRoute.Add(branch.drop);
            }
            SetLong(branch, false, default, default);
        }
    }

    void PlanTop(Branch branch, Vector3 start)
    {
        branch.plannedAt = start;
        start += game.board.right * (.055f * Mathf.Sign(branch.socket.x));
        start.y = branch.edge.y;
        planner.Find(start, branch.edge, branch.top);
    }

    bool Connect(Branch branch, MRUKRoom room)
    {
        if (!node)
            return false;
        var start = branch.drop;
        for (int i = 0; i < angles.Length; i++)
        {
            var dir = Quaternion.Euler(0, angles[i], 0) * branch.direction;
            if (!Wall(start, dir, room, out Vector3 end, out Vector3 normal))
                continue;
            var foot = end + normal * .093f;
            foot.y = branch.floor;
            if (!planner.Find(start, foot, floorRoute))
                continue;
            SetLong(branch, true, end, normal);
            return true;
        }
        return false;
    }

    void SetLong(Branch branch, bool fixedEnd, Vector3 end, Vector3 normal)
    {
        if (branch.far)
        {
            branch.far.SetActive(false);
            if (Application.isPlaying)
                Destroy(branch.far);
            else
                DestroyImmediate(branch.far);
        }
        var start = branch.edge;
        var dir = branch.direction;
        route.Clear();
        route.Add(start);
        route.Add(start + dir * .05f);
        route.Add(start + dir * .09f - Vector3.up * .034f);
        route.Add(branch.drop + Vector3.up * .047f);
        route.Add(branch.drop);
        route.AddRange(floorRoute);
        if (fixedEnd)
        {
            var foot = end + normal * .024f;
            foot.y = branch.floor + .028f;
            route.Add(foot);
            route.Add(end - Vector3.up * .046f);
            var wallNode = Instantiate(node, end, Quaternion.LookRotation(normal), group.transform);
            wallNode.name = "Wall Node";
        }
        float length = 0f;
        for (int i = 1; i < route.Count; i++)
            length += Vector3.Distance(route[i - 1], route[i]);
        var far = CreateRun("Room Cable", Mathf.Clamp(Mathf.CeilToInt(length / .075f), 6, 140));
        far.Fit(route, branch.side);
        branch.far = far.gameObject;
        branch.connected = fixedEnd;
    }

    bool Wall(Vector3 floor, Vector3 dir, MRUKRoom room, out Vector3 end, out Vector3 normal)
    {
        end = normal = default;
        Vector3 origin = floor + Vector3.up * 1.12f;
        float limit = 8f;
        bool known = false;
        if (room)
        {
            foreach (var wall in room.WallAnchors)
            {
                if (!wall || !wall.Raycast(new Ray(origin, dir), limit, out var hit) || hit.distance < .20f)
                    continue;
                normal = hit.normal;
                end = hit.point;
                limit = hit.distance;
                known = true;
            }
        }
        if (known && room)
        {
            var openings = MRUKAnchor.SceneLabels.DOOR_FRAME | MRUKAnchor.SceneLabels.WINDOW_FRAME;
            foreach (var item in room.Anchors)
            {
                if (!item || (item.Label & openings) == 0)
                    continue;
                if (item.Raycast(new Ray(origin, dir), limit + .14f, out var open) &&
                    Mathf.Abs(open.distance - limit) < .14f)
                    return false;
            }
        }
        if (!known)
        {
            if (!Probe(origin, dir, out end, out normal) || Mathf.Abs(normal.y) > .20f)
                return false;
            if (!Probe(origin + Vector3.up * .61f, dir, out var upper, out var upperNormal))
                return false;
            if (!Probe(floor + Vector3.up * .25f, dir, out var lower, out var lowerNormal))
                return false;
            if (Mathf.Abs(Vector3.Dot(upper - end, normal)) > .085f ||
                Mathf.Abs(Vector3.Dot(lower - end, normal)) > .085f ||
                Vector3.Dot(normal, upperNormal) < .91f || Vector3.Dot(normal, lowerNormal) < .91f)
                return false;
        }
        normal = Vector3.ProjectOnPlane(normal, Vector3.up).normalized;
        if (normal.sqrMagnitude < .5f)
            return false;
        if (Vector3.Dot(normal, dir) > 0)
            normal = -normal;
        end += normal * .014f;
        var low = end + normal * .08f;
        low.y = floor.y + .08f;
        return !world.SphereCast(low, .032f, Vector3.up, out _, end.y - low.y, RoomSurface.Mask, QueryTriggerInteraction.Ignore);
    }

    bool Probe(Vector3 origin, Vector3 dir, out Vector3 point, out Vector3 normal)
    {
        if (world.Raycast(origin, dir, out var hit, 8f, RoomSurface.Mask, QueryTriggerInteraction.Ignore))
        {
            point = hit.point;
            normal = hit.normal;
            var anchor = hit.collider.GetComponentInParent<MRUKAnchor>();
            var walls = MRUKAnchor.SceneLabels.WALL_FACE | MRUKAnchor.SceneLabels.INNER_WALL_FACE | MRUKAnchor.SceneLabels.GLOBAL_MESH;
            return hit.distance > .18f && (!anchor || (anchor.Label & walls) != 0);
        }
        var rig = game.rig;
        if (rig && rig.SceneAccess && rig.depth && rig.depth.isActiveAndEnabled &&
            rig.depth.Raycast(new Ray(origin, dir), out var seen, 6f))
        {
            point = seen.point;
            normal = seen.normal.normalized;
            return Vector3.Distance(origin, point) > .18f;
        }
        point = normal = default;
        return false;
    }

    Vector3 FindEdge(Vector3 start, Vector3 dir, MRUKRoom room)
    {
        MRUKAnchor table = null;
        BoxCollider virtualTop = null;
        if (game.place.IsVirtual)
        {
            var bench = game.place.GetComponentInChildren<MetalTable>();
            if (bench)
                virtualTop = bench.GetComponent<BoxCollider>();
        }
        if (room && !game.place.IsVirtual)
        {
            foreach (var anchor in room.Anchors)
            {
                if (!anchor || (anchor.Label & MRUKAnchor.SceneLabels.TABLE) == 0)
                    continue;
                if (OnTable(anchor, start))
                {
                    table = anchor;
                    break;
                }
            }
        }
        Vector3 edge = start;
        for (int i = 1; i <= 150; i++)
        {
            Vector3 p = start + dir * (0.025f * i);
            bool inside = game.place.Contains(p, 0.002f);
            if (!inside && virtualTop)
            {
                Vector3 local = virtualTop.transform.InverseTransformPoint(p) - virtualTop.center;
                Vector3 half = virtualTop.size * 0.5f;
                inside = Mathf.Abs(local.x) < half.x && Mathf.Abs(local.z) < half.z;
            }
            if (!inside && table)
                inside = OnTable(table, p);
            if (!inside && !game.place.IsVirtual)
            {
                Vector3 above = p + Vector3.up * .09f;
                inside = world.Raycast(above, Vector3.down, out var hit, .135f, RoomSurface.Mask, QueryTriggerInteraction.Ignore) &&
                    hit.normal.y > .85f;
                var rig = game.rig;
                if (!inside && rig && rig.SceneAccess && rig.depth && rig.depth.isActiveAndEnabled)
                    inside = rig.depth.Raycast(new Ray(above, Vector3.down), out var measured, .135f) && measured.normal.y > .85f;
            }
            if (!inside)
                break;
            edge = p;
        }
        return edge;
    }

    static bool OnTable(MRUKAnchor table, Vector3 p)
    {
        return table.Raycast(new Ray(p + Vector3.up * 0.08f, Vector3.down), 0.14f, out _);
    }

    static bool TryFloor(MRUKRoom room, Vector3 edge, out float height)
    {
        height = float.NegativeInfinity;
        var ray = new Ray(edge, Vector3.down);
        foreach (var anchor in room.FloorAnchors)
        {
            if (!anchor || !anchor.Raycast(ray, 2.5f, out var hit))
                continue;
            if (hit.distance >= 0.10f)
                height = Mathf.Max(height, hit.point.y + 0.009f);
        }
        return !float.IsNegativeInfinity(height);
    }

    CableRun CreateRun(string name, int count)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(group.transform, false);
        var run = obj.AddComponent<CableRun>();
        run.Init(cord, coat, count);
        return run;
    }

    public void SetTwist(float normalized)
    {
        twist = Mathf.Clamp01(normalized);
    }

    void LateUpdate()
    {
        if (!group)
            return;
        if (mapChanged)
        {
            float tension = twist;
            Physics.SyncTransforms();
            ResetLinks();
            SetTwist(tension);
        }
        if (branches.Count > 0 && Time.unscaledTime >= retry)
        {
            retry = Time.unscaledTime + 1.5f;
            retryIndex %= branches.Count;
            var branch = branches[retryIndex++];
            if (!branch.connected)
                Connect(branch, activeRoom);
        }
        if (Time.unscaledTime < next)
            return;
        if (Vector3.SqrMagnitude(oldPosition - game.board.position) < 0.000001f &&
            Quaternion.Angle(oldRotation, game.board.rotation) < 0.25f && Mathf.Abs(twist - oldTwist) < 0.004f)
            return;
        UpdateLeads();
    }

    void UpdateLeads()
    {
        oldPosition = game.board.position;
        oldRotation = game.board.rotation;
        oldTwist = twist;
        next = Time.unscaledTime + 0.032f;
        foreach (var branch in branches)
        {
            Vector3 start = game.board.TransformPoint(branch.socket);
            if ((start - branch.plannedAt).sqrMagnitude > .0049f)
                PlanTop(branch, start);
            Vector3 lip = start + game.board.right * (.028f * Mathf.Sign(branch.socket.x));
            Vector3 target = branch.top.Count > 1 ? branch.top[0] : branch.edge;
            Vector3 middle = Vector3.Lerp(lip, target, 0.42f) + branch.side * ((1f - twist) * 0.023f);
            middle.y = Mathf.Max(branch.edge.y, middle.y - (1f - twist) * 0.03f);
            route.Clear();
            route.Add(start);
            route.Add(lip);
            route.Add(middle);
            if (branch.top.Count > 0)
                route.AddRange(branch.top);
            else
                route.Add(branch.edge);
            branch.lead.Fit(route, branch.side);
        }
    }

    public void ClearLinks()
    {
        mapChanged = false;
        branches.Clear();
        twist = 0f;
        if (group)
        {
            group.SetActive(false);
            if (Application.isPlaying)
                Destroy(group);
            else
                DestroyImmediate(group);
            group = null;
        }
    }

    void OnDestroy()
    {
        if (map)
            map.SceneLoadedEvent.RemoveListener(RoomReady);
        ClearLinks();
    }
}
