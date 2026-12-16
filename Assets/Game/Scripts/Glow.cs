using UnityEngine;

public class Glow : MonoBehaviour
{
    public Renderer[] surfaces;
    MaterialPropertyBlock block;
    float level;
    float target;
    static readonly int amount = Shader.PropertyToID("_Strength");

    public void Show(bool on)
    {
        target = on ? 1f : 0f;
    }

    void Awake()
    {
        block = new MaterialPropertyBlock();
        foreach (Renderer face in surfaces)
            face.enabled = false;
    }

    void LateUpdate()
    {
        if (level == target)
            return;

        level = Mathf.MoveTowards(level, target, Time.deltaTime * 10f);
        block.SetFloat(amount, level);
        foreach (Renderer face in surfaces)
        {
            face.enabled = level > 0f;
            face.SetPropertyBlock(block);
        }
    }
}
