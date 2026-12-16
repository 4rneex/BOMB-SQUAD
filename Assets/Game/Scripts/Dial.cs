using UnityEngine;

public class Dial : MonoBehaviour
{
    public float tolerance = 13f;
    public bool Solved
    {
        get; private set;
    }
    public float Angle
    {
        get; private set;
    }

    float lastHandAngle;
    float snapStart;
    float snapTime;
    bool snapping;
    int step;
    Vector3 lastDirection;

    public void ResetDial()
    {
        Solved = false;
        snapping = false;
        SetAngle(120f);
        step = Mathf.RoundToInt(Angle / 30f);
    }

    void SetAngle(float value)
    {
        Angle = Mathf.Repeat(value, 360f);
        transform.localRotation = Quaternion.AngleAxis(Angle, Vector3.up);
    }

    float HandAngle(Transform hand)
    {
        Vector3 offset = transform.parent.InverseTransformPoint(hand.position) - transform.localPosition;
        return Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
    }

    public void Take(Transform hand)
    {
        lastHandAngle = HandAngle(hand);
        lastDirection = hand.forward;
    }

    public bool Follow(Transform hand)
    {
        Vector3 offset = hand.position - transform.position;
        float radius = Vector3.ProjectOnPlane(offset, transform.up).magnitude;
        float next = HandAngle(hand);
        float delta = Mathf.DeltaAngle(lastHandAngle, next);
        if (radius < 0.027f)
        {
            Vector3 before = Vector3.ProjectOnPlane(lastDirection, transform.up);
            Vector3 after = Vector3.ProjectOnPlane(hand.forward, transform.up);
            delta = 0f;
            if (before.sqrMagnitude > 0.015f && after.sqrMagnitude > 0.015f)
                delta = Vector3.SignedAngle(before, after, transform.up);
        }
        lastDirection = hand.forward;
        lastHandAngle = next;
        SetAngle(Angle + delta);
        int now = Mathf.RoundToInt(Angle / 30f) % 12;
        if (now == step)
            return false;
        step = now;
        return true;
    }

    public bool Release()
    {
        if (Solved || Mathf.Abs(Mathf.DeltaAngle(Angle, 0f)) > tolerance)
            return false;

        Solved = true;
        snapping = true;
        snapTime = 0f;
        snapStart = Angle;
        return true;
    }

    void Update()
    {
        if (!snapping)
            return;

        snapTime += Time.deltaTime;
        float t = Mathf.Clamp01(snapTime / 0.12f);
        SetAngle(Mathf.LerpAngle(snapStart, 0f, Mathf.SmoothStep(0f, 1f, t)));
        if (t >= 1f)
            snapping = false;
    }
}
