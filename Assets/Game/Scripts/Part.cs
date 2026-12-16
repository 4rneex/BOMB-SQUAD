using UnityEngine;

public class Part : MonoBehaviour
{
    public Transform home;
    public Transform slot;
    public float distance = 0.027f;
    public bool Solved
    {
        get; private set;
    }
    public bool Moving
    {
        get; private set;
    }

    Pose pickup;
    float reach;
    Pose start;
    Transform end;
    float elapsed;

    public void ResetPart()
    {
        Solved = false;
        Moving = false;
        transform.SetPositionAndRotation(home.position, home.rotation);
    }

    public void Take(Transform hand)
    {
        pickup = new Pose(transform.position, transform.rotation);
        reach = 0f;
    }

    public void Follow(Transform hand)
    {
        reach += Time.unscaledDeltaTime;
        float ease = Mathf.SmoothStep(0f, 1f, reach / .085f);
        Vector3 point = hand.position;
        Quaternion turn = hand.rotation * Quaternion.Euler(90f, 0f, 0f);
        float gap = Vector3.Distance(point, slot.position);
        float snap = 1f - Mathf.InverseLerp(distance * .6f, distance * 1.5f, gap);
        point = Vector3.Lerp(point, slot.position, snap);
        turn = Quaternion.Slerp(turn, slot.rotation, snap);
        transform.SetPositionAndRotation(Vector3.Lerp(pickup.position, point, ease), Quaternion.Slerp(pickup.rotation, turn, ease));
    }

    public bool NearSlot()
    {
        return Vector3.Distance(transform.position, slot.position) <= distance * 2f;
    }

    public bool Release(bool check)
    {
        if (Solved || Moving)
            return false;

        float gap = Vector3.Distance(transform.position, slot.position);
        Solved = check && gap <= distance;
        end = Solved ? slot : home;
        start = new Pose(transform.position, transform.rotation);
        elapsed = 0f;
        Moving = true;
        return Solved;
    }

    void Update()
    {
        if (!Moving)
            return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / 0.19f);
        float ease = Mathf.SmoothStep(0f, 1f, t);
        Vector3 pos = Vector3.Lerp(start.position, end.position, ease);
        if (!Solved)
            pos += transform.parent.up * (0.025f * Mathf.Sin(t * Mathf.PI));

        transform.SetPositionAndRotation(pos, Quaternion.Slerp(start.rotation, end.rotation, ease));
        if (t >= 1f)
            Moving = false;
    }
}
