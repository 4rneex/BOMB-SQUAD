using System.Collections.Generic;
using UnityEngine;

public static class WorkArea
{
    const float Epsilon = 0.0001f;

    static float Turn(Vector2 a, Vector2 b, Vector2 c)
    {
        return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }

    static bool OnEdge(Vector2 a, Vector2 b, Vector2 p)
    {
        if (Mathf.Abs(Turn(a, b, p)) > Epsilon * (b - a).magnitude)
            return false;
        return Vector2.Dot(p - a, p - b) <= Epsilon * Epsilon;
    }

    static bool Crosses(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        if (OnEdge(a, b, c) || OnEdge(a, b, d) || OnEdge(c, d, a) || OnEdge(c, d, b))
            return true;
        bool left = Turn(a, b, c) > 0f;
        bool right = Turn(a, b, d) > 0f;
        return left != right && (Turn(c, d, a) > 0f) != (Turn(c, d, b) > 0f);
    }

    public static bool CanJoin(List<Vector2> points, Vector2 next, bool close)
    {
        int count = points.Count;
        if (count == 0)
            return true;
        Vector2 last = points[count - 1];
        if ((last - next).sqrMagnitude < 0.0016f)
            return false;
        if (count > 1)
        {
            Vector2 back = points[count - 2];
            if (OnEdge(back, last, next) || OnEdge(last, next, back))
                return false;
        }
        if (close && (OnEdge(last, next, points[1]) || OnEdge(next, points[1], last)))
            return false;
        int start = close ? 1 : 0;
        for (int i = start; i < count - 2; i++)
        {
            if (Crosses(last, next, points[i], points[i + 1]))
                return false;
        }
        return true;
    }

    static bool Inside(List<Vector2> polygon, Vector2 p)
    {
        bool inside = false;
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % polygon.Count];
            if (OnEdge(a, b, p))
                return true;
            if ((a.y > p.y) == (b.y > p.y))
                continue;
            float x = a.x + (p.y - a.y) * (b.x - a.x) / (b.y - a.y);
            if (x > p.x)
                inside = !inside;
        }
        return inside;
    }

    public static bool Contains(List<Vector2> points, Vector2 p, float margin)
    {
        if (!Inside(points, p))
            return false;
        if (margin <= 0f)
            return true;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 start = points[i];
            Vector2 step = points[(i + 1) % points.Count] - start;
            float along = Mathf.Clamp01(Vector2.Dot(p - start, step) / step.sqrMagnitude);
            if ((p - start - step * along).sqrMagnitude < margin * margin)
                return false;
        }
        return true;
    }

    static bool ClipAxis(float start, float step, float half, ref float lo, ref float hi)
    {
        if (Mathf.Abs(step) < Epsilon)
            return Mathf.Abs(start) < half;
        float a = (-half - start) / step;
        float b = (half - start) / step;
        lo = Mathf.Max(lo, Mathf.Min(a, b));
        hi = Mathf.Min(hi, Mathf.Max(a, b));
        return hi > lo;
    }

    public static bool Fits(List<Vector2> polygon, Vector2 center, Vector2 half)
    {
        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                if (!Inside(polygon, center + new Vector2(x * half.x, y * half.y)))
                    return false;
            }
        }
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i] - center;
            Vector2 delta = polygon[(i + 1) % polygon.Count] - polygon[i];
            float lo = 0f;
            float hi = 1f;
            if (!ClipAxis(a.x, delta.x, half.x - Epsilon, ref lo, ref hi))
                continue;
            if (ClipAxis(a.y, delta.y, half.y - Epsilon, ref lo, ref hi))
                return false;
        }
        return true;
    }

    static void AddDirection(List<Vector2> directions, Vector2 right)
    {
        if (right.sqrMagnitude < Epsilon * Epsilon)
            return;
        right.Normalize();
        foreach (var value in directions)
        {
            if (Mathf.Abs(Vector2.Dot(right, value)) > 0.99998f)
                return;
        }
        directions.Add(right);
    }

    static bool ClearLayout(TableScan scan, Vector2 center, Vector2 right, Vector2 forward, Vector2 player)
    {
        if (scan == null || scan.holes.Count == 0)
            return true;
        if (Vector2.Dot(forward, center - player) < 0f)
        {
            forward = -forward;
            right = -right;
        }
        var caseCenter = center - right * .145f + forward * .158f;
        var trayCenter = center + right * .145f - forward * .175f;
        return scan.ClearBox(caseCenter, right, forward, new Vector2(.188f, .103f)) &&
               scan.ClearBox(trayCenter, right, forward, new Vector2(.246f, .165f));
    }

    public static bool TryFit(List<Vector2> polygon, Vector2 size, Vector2 player, float height, out Pose pose, TableScan scan = null)
    {
        pose = Pose.identity;
        if (polygon.Count < 3)
            return false;
        Vector2 average = Vector2.zero;
        foreach (var p in polygon)
            average += p;
        average /= polygon.Count;
        Vector2 ahead = (average - player).normalized;
        Vector2 preferred = player + ahead * 0.52f;
        var directions = new List<Vector2>();
        AddDirection(directions, new Vector2(ahead.y, -ahead.x));
        for (int i = 0; i < polygon.Count; i++)
        {
            var edge = polygon[(i + 1) % polygon.Count] - polygon[i];
            AddDirection(directions, edge);
            AddDirection(directions, new Vector2(-edge.y, edge.x));
        }
        for (int angle = 0; angle < 180; angle += 10)
        {
            float radians = angle * Mathf.Deg2Rad;
            AddDirection(directions, new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)));
        }
        Vector2 half = size * 0.5f;
        var local = new List<Vector2>(polygon.Count);
        foreach (var right in directions)
        {
            Vector2 forward = new Vector2(-right.y, right.x);
            local.Clear();
            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;
            foreach (var p in polygon)
            {
                Vector2 q = new Vector2(Vector2.Dot(p, right), Vector2.Dot(p, forward));
                local.Add(q);
                min = Vector2.Min(min, q);
                max = Vector2.Max(max, q);
            }
            min += half;
            max -= half;
            if (max.x < min.x - Epsilon || max.y < min.y - Epsilon)
                continue;
            Vector2 nearest = new Vector2(Mathf.Clamp(Vector2.Dot(preferred, right), min.x, max.x), Mathf.Clamp(Vector2.Dot(preferred, forward), min.y, max.y));
            Vector2 result = nearest;
            if (!Fits(local, result, half) || !ClearLayout(scan, right * result.x + forward * result.y, right, forward, player))
            {
                float best = float.PositiveInfinity;
                int nx = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x) / 0.04f));
                int ny = Mathf.Max(1, Mathf.CeilToInt((max.y - min.y) / 0.04f));
                for (int y = 0; y <= ny; y++)
                {
                    for (int x = 0; x <= nx; x++)
                    {
                        Vector2 p = new Vector2(Mathf.Lerp(min.x, max.x, (float)x / nx), Mathf.Lerp(min.y, max.y, (float)y / ny));
                        float gap = (p - nearest).sqrMagnitude;
                        if (gap >= best || !Fits(local, p, half))
                            continue;
                        if (!ClearLayout(scan, right * p.x + forward * p.y, right, forward, player))
                            continue;
                        best = gap;
                        result = p;
                    }
                }
                if (float.IsPositiveInfinity(best))
                    continue;
            }
            Vector2 center = right * result.x + forward * result.y;
            if (Vector2.Dot(forward, center - player) < 0f)
                forward = -forward;
            pose = new Pose(new Vector3(center.x, height, center.y), Quaternion.LookRotation(new Vector3(forward.x, 0, forward.y)));
            return true;
        }
        return false;
    }

    public static List<int> Triangles(List<Vector2> polygon)
    {
        var triangles = new List<int>();
        if (polygon.Count < 3 || !CanJoin(polygon, polygon[0], true))
            return triangles;
        float area = 0f;
        var border = new List<int>();
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % polygon.Count];
            area += a.x * b.y - b.x * a.y;
            border.Add(i);
        }
        if (area < 0f)
            border.Reverse();
        while (border.Count >= 3)
        {
            bool found = false;
            for (int i = 0; i < border.Count; i++)
            {
                int a = border[(i + border.Count - 1) % border.Count];
                int b = border[i];
                int c = border[(i + 1) % border.Count];
                float turn = Turn(polygon[a], polygon[b], polygon[c]);
                if (Mathf.Abs(turn) <= 0.000001f)
                {
                    border.RemoveAt(i);
                    found = true;
                    break;
                }
                if (turn < 0f)
                    continue;
                bool clear = true;
                foreach (int p in border)
                {
                    if (p == a || p == b || p == c)
                        continue;
                    if (Turn(polygon[a], polygon[b], polygon[p]) >= 0f && Turn(polygon[b], polygon[c], polygon[p]) >= 0f && Turn(polygon[c], polygon[a], polygon[p]) >= 0f)
                    {
                        clear = false;
                        break;
                    }
                }
                if (!clear)
                    continue;
                triangles.Add(a);
                triangles.Add(c);
                triangles.Add(b);
                border.RemoveAt(i);
                found = true;
                break;
            }
            if (!found)
                return new List<int>();
        }
        return triangles;
    }
}
