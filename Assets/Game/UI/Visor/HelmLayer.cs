using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public struct HelmTile
{
    public int page;
    public Rect uv;
    public Vector2 size;
    public Vector2 center;
}

public class HelmLayer : MonoBehaviour
{
    public enum Part
    {
        Detail, Shell, Shift, Training, Scan
    }

    public RawImage art;
    public Graphic touchMark;
    public HelmTile[] tiles;
    public int[] frames;
    public float depth = 1.35f;
    public float drift;
    public int button;
    public Part part;
    public bool fieldMark;
    public Vector2 retreat;
    public float fadeIn;
    public float fadeLength;
    public float fadeOut;

    int last = -2;
    float glow;

    public void Show(int frame, float time, float exit, bool touch, Texture2D[] pages, float opacity = 1f, float pulse = 0f)
    {
        int index = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
        if (index != last)
        {
            art.enabled = index >= 0;
            if (index >= 0)
            {
                HelmTile tile = tiles[index];
                art.texture = pages[tile.page];
                art.uvRect = tile.uv;
                art.rectTransform.sizeDelta = tile.size;
                art.rectTransform.anchoredPosition = tile.center;
            }
            last = index;
        }
        if (index < 0)
        {
            glow = 0f;
            if (touchMark != null)
                touchMark.enabled = false;
            return;
        }
        float travel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 6.7f, time));
        float depart = Mathf.SmoothStep(0f, 1f, exit);
        float z = depth + drift * travel + depart * 0.065f;
        transform.localPosition = new Vector3(retreat.x * depart, retreat.y * depart, (z - 1.35f) / 0.00167f);
        transform.localScale = Vector3.one * (depth / 1.35f);
        float alpha = (1f - depart) * opacity;
        if (fadeLength > 0f)
            alpha *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fadeIn, fadeIn + fadeLength, time));
        if (fadeOut > 0f)
            alpha *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fadeOut, fadeOut + 0.65f, time));
        art.color = new Color(1f, 1f, 1f, alpha);
        if (button == 0)
        {
            if (part == Part.Shift || part == Part.Training)
                art.rectTransform.localScale = Vector3.one * (1f + pulse * 0.045f);
            return;
        }
        glow = Mathf.MoveTowards(glow, touch ? 1f : 0f, Time.unscaledDeltaTime * 9f);
        art.rectTransform.localScale = Vector3.one * (1f + Mathf.Max(glow, pulse) * 0.16f);
        if (touchMark != null)
        {
            touchMark.enabled = glow > 0f;
            touchMark.color = new Color(1f, 1f, 1f, glow * alpha);
        }
    }
}
