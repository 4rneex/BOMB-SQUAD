using System.Collections.Generic;
using UnityEngine;

public class CordPath
{
    const int Width = 23;
    const float Step = .16f;
    readonly PhysicsScene world;
    readonly int mask;
    readonly Collider[] nearby = new Collider[1];
    readonly List<Vector3> back = new List<Vector3>();

    public CordPath(PhysicsScene scene, int layers)
    {
        world = scene;
        mask = layers;
    }

    public bool Clear(Vector3 a, Vector3 b)
    {
        const float margin = .043f;
        a.y += .064f;
        b.y += .064f;
        if (world.OverlapSphere(b, margin, nearby, mask, QueryTriggerInteraction.Ignore) != 0)
            return false;
        Vector3 delta = b - a;
        return delta.sqrMagnitude < .000001f ||
            !world.SphereCast(a, margin, delta.normalized, out _, delta.magnitude, mask, QueryTriggerInteraction.Ignore);
    }

    public bool Find(Vector3 start, Vector3 end, List<Vector3> points)
    {
        points.Clear();
        if (Clear(start, end))
        {
            points.Add(end);
            return true;
        }

        Vector3 forward = end - start;
        forward.y = 0;
        float length = forward.magnitude;
        if (length < .04f)
            return false;
        forward /= length;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        int depth = Mathf.CeilToInt(length / Step) + 7;
        int count = Width * depth;
        int[] parent = new int[count];
        int[] queue = new int[count];
        for (int i = 0; i < count; i++)
            parent[i] = -1;
        int first = Width * 3 + Width / 2;
        parent[first] = first;
        queue[0] = first;
        int used = 1;
        int last = -1;
        Vector3 Point(int id)
        {
            return start + side * ((id % Width - Width / 2) * Step) + forward * ((id / Width - 3) * Step);
        }

        for (int n = 0; n < used; n++)
        {
            int id = queue[n];
            Vector3 p = Point(id);
            if ((p - end).sqrMagnitude < .12f && Clear(p, end))
            {
                last = id;
                break;
            }
            for (int direction = 0; direction < 4; direction++)
            {
                int next = id;
                switch (direction)
                {
                    case 0:
                        next += Width;
                        break;
                    case 1:
                        if (id % Width == 0)
                            continue;
                        next--;
                        break;
                    case 2:
                        if (id % Width == Width - 1)
                            continue;
                        next++;
                        break;
                    case 3:
                        next -= Width;
                        break;
                }
                if (next < 0 || next >= count || parent[next] != -1)
                    continue;
                if (!Clear(p, Point(next)))
                    continue;
                parent[next] = id;
                queue[used++] = next;
            }
        }
        if (last < 0)
            return false;

        back.Clear();
        back.Add(end);
        while (last != first)
        {
            back.Add(Point(last));
            last = parent[last];
        }
        Vector3 cursor = start;
        for (int i = back.Count - 1; i >= 0; i--)
        {
            while (i > 0 && Clear(cursor, back[i - 1]))
                i--;
            cursor = back[i];
            points.Add(cursor);
        }
        return true;
    }
}
