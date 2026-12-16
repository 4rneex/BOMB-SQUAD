using System.Collections.Generic;
using Meta.XR;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TableScan
{
    public readonly List<Rect> holes = new List<Rect>();
    public readonly List<float> tops = new List<float>();
    public bool Running => next < nx * nz;
    List<Vector2> polygon;
    RoomRig room;
    PhysicsScene physics;
    Vector2 origin;
    float step;
    float level;
    float[] grid;
    int nx, nz, next;
    bool live;
    readonly Collider[] test = new Collider[1];

    public void Clear()
    {
        holes.Clear();
        tops.Clear();
        nx = nz = next = 0;
    }

    public void Begin(RoomRig rig, List<Vector2> points, float height)
    {
        Clear();
        if (!rig || points.Count < 3)
            return;
        room = rig;
        polygon = points;
        physics = rig.gameObject.scene.GetPhysicsScene();
        origin = points[0];
        var end = origin;
        foreach (var p in points)
        {
            origin = Vector2.Min(origin, p);
            end = Vector2.Max(end, p);
        }
        level = height;
        live = Application.platform == RuntimePlatform.Android && room.SceneAccess && room.depth && EnvironmentRaycastManager.IsSupported;
        var center = (origin + end) * .5f;
        var size = (end - origin) * .5f;
        if (!live && physics.OverlapBox(new Vector3(center.x, height + .36f, center.y), new Vector3(size.x, .33f, size.y),
            test, Quaternion.identity, RoomSurface.Mask, QueryTriggerInteraction.Ignore) == 0)
            return;
        step = Mathf.Max(.035f, Mathf.Max(size.x, size.y) / 34);
        nx = Mathf.CeilToInt(2 * size.x / step);
        nz = Mathf.CeilToInt(2 * size.y / step);
        grid = new float[nx * nz];
        if (!live)
            Advance(grid.Length);
    }

    public bool Advance(int count)
    {
        if (!Running)
            return false;
        int end = Mathf.Min(next + count, grid.Length);
        while (next < end)
        {
            int i = next++;
            var p = origin + new Vector2(i % nx + .5f, i / nx + .5f) * step;
            if (!WorkArea.Contains(polygon, p, 0f))
                continue;
            var ray = new Ray(new Vector3(p.x, level + .70f, p.y), Vector3.down);
            float rise = 0;
            if (physics.Raycast(ray.origin, ray.direction, out var hit, .68f, RoomSurface.Mask, QueryTriggerInteraction.Ignore))
                rise = hit.point.y - level;
            if (live && room.depth.Raycast(ray, out var seen, .68f) && !AtHand(room.Left, seen.point) && !AtHand(room.Right, seen.point))
                rise = Mathf.Max(rise, seen.point.y - level);
            if (rise < .025f && physics.OverlapBox(new Vector3(p.x, level + .09f, p.y),
                new Vector3(step * .44f, .064f, step * .44f), test, Quaternion.identity, RoomSurface.Mask, QueryTriggerInteraction.Ignore) > 0)
                rise = .12f;
            if (rise >= .025f)
                grid[i] = rise;
        }
        if (Running)
            return false;
        Merge();
        return true;
    }

    static bool AtHand(Transform hand, Vector3 point)
    {
        return hand && (hand.position - point).sqrMagnitude < .012f;
    }

    void Merge()
    {
        for (int z = 0; z < nz; z++)
        {
            for (int x = 0; x < nx; x++)
            {
                float rise = grid[z * nx + x];
                if (rise <= 0f)
                    continue;
                int right = x + 1;
                while (right < nx && Mathf.Abs(grid[z * nx + right] - rise) < .023f && grid[z * nx + right] > 0)
                    right++;
                int back = z + 1;
                while (back < nz)
                {
                    bool full = true;
                    for (int i = x; i < right; i++)
                        if (grid[back * nx + i] <= 0 || Mathf.Abs(grid[back * nx + i] - rise) >= .023f)
                            full = false;
                    if (!full)
                        break;
                    back++;
                }
                for (int j = z; j < back; j++)
                    for (int i = x; i < right; i++)
                        grid[j * nx + i] = 0;
                holes.Add(new Rect(origin.x + x * step, origin.y + z * step, (right - x) * step, (back - z) * step));
                tops.Add(rise);
            }
        }
    }

    public bool ClearPoint(Vector2 p, float margin)
    {
        foreach (Rect box in holes)
        {
            if (p.x >= box.xMin - margin && p.x <= box.xMax + margin && p.y >= box.yMin - margin && p.y <= box.yMax + margin)
                return false;
        }
        return true;
    }

    public bool ClearBox(Vector2 center, Vector2 right, Vector2 forward, Vector2 half)
    {
        Vector2 absX = new Vector2(Mathf.Abs(right.x), Mathf.Abs(right.y));
        Vector2 absY = new Vector2(Mathf.Abs(forward.x), Mathf.Abs(forward.y));
        Vector2 span = absX * half.x + absY * half.y;
        foreach (Rect box in holes)
        {
            Vector2 r = box.size * .5f;
            Vector2 delta = box.center - center;
            if (Mathf.Abs(delta.x) >= span.x + r.x || Mathf.Abs(delta.y) >= span.y + r.y)
                continue;
            if (Mathf.Abs(Vector2.Dot(delta, right)) >= half.x + Vector2.Dot(absX, r))
                continue;
            if (Mathf.Abs(Vector2.Dot(delta, forward)) >= half.y + Vector2.Dot(absY, r))
                continue;
            return false;
        }
        return true;
    }
}
