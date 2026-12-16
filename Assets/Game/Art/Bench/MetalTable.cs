using UnityEngine;

public class MetalTable : MonoBehaviour
{
    Transform top;
    Transform[] rails = new Transform[4];
    Transform[] heads = new Transform[4];
    Transform[] sleeves = new Transform[4];
    Transform[] stems = new Transform[4];
    Transform[] locks = new Transform[4];
    Transform[] feet = new Transform[4];
    BoxCollider surface;

    public static MetalTable Create(Transform parent)
    {
        var root = new GameObject("Metal Table");
        root.transform.SetParent(parent, false);
        var table = root.AddComponent<MetalTable>();
        table.surface = root.AddComponent<BoxCollider>();
        table.top = table.Add("Top");
        for (int i = 0; i < 4; i++)
        {
            table.rails[i] = table.Add("Rail");
            table.heads[i] = table.Add("Corner");
            table.sleeves[i] = table.Add("Sleeve");
            table.stems[i] = table.Add("Stem");
            table.locks[i] = table.Add("Lock");
            table.feet[i] = table.Add("Foot");
        }
        table.Resize(1f, 0.68f, 0.76f);
        return table;
    }

    Transform Add(string part)
    {
        var model = Resources.Load<GameObject>("Bench/" + part);
        var piece = Instantiate(model, transform);
        piece.name = part;
        return piece.transform;
    }

    public void Resize(float width, float depth, float height)
    {
        width = Mathf.Max(0.24f, width);
        depth = Mathf.Max(0.24f, depth);
        height = Mathf.Max(0.24f, height);
        top.localPosition = Vector3.up * height;
        top.localScale = new Vector3(width, 1f, depth);
        surface.center = Vector3.up * (height - 0.016f);
        surface.size = new Vector3(width, 0.032f, depth);

        float x = width * 0.5f - 0.055f;
        float z = depth * 0.5f - 0.055f;
        float joint = height * 0.42f;
        for (int i = 0; i < 4; i++)
        {
            float sideX = i == 0 || i == 3 ? -x : x;
            float sideZ = i < 2 ? -z : z;
            var leg = new Vector3(sideX, 0f, sideZ);
            feet[i].localPosition = leg;
            stems[i].localPosition = leg + Vector3.up * 0.025f;
            stems[i].localScale = new Vector3(1f, joint - 0.025f, 1f);
            locks[i].localPosition = leg + Vector3.up * joint;
            sleeves[i].localPosition = locks[i].localPosition;
            sleeves[i].localScale = new Vector3(1f, height - joint - 0.065f, 1f);
            heads[i].localPosition = leg + Vector3.up * (height - 0.032f);
            heads[i].localRotation = Quaternion.Euler(0f, -90f * i, 0f);
            bool alongX = i % 2 == 0;
            float length = alongX ? 2f * x : 2f * z;
            rails[i].localPosition = new Vector3(alongX ? 0f : sideX, height - 0.036f, alongX ? sideZ : 0f);
            rails[i].localRotation = Quaternion.Euler(0f, 90f * i, 0f);
            rails[i].localScale = new Vector3(length, 1f, 1f);
        }
    }
}
