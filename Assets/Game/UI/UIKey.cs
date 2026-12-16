using UnityEngine;

public class UIKey : MonoBehaviour
{
    public string id;
    public CanvasGroup focus;
    public CanvasGroup face;
    public BoxCollider hit;
    public Animation reveal;
    bool lit;

    public void Mark(bool value)
    {
        if (value == lit)
            return;
        lit = value;
        AnimationState step = reveal["Focus"];
        float time = focus.alpha * step.length;
        reveal.Play("Focus");
        step.time = time;
        step.speed = value ? 1f : -1f;
    }

    public void Allow(bool value)
    {
        hit.enabled = value;
        face.alpha = value ? 1f : 0.43f;
        if (!value)
            Mark(false);
    }

    void OnDisable()
    {
        lit = false;
        if (reveal)
            reveal.Stop();
        if (focus)
            focus.alpha = 0f;
    }
}
