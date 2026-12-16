using UnityEngine;
using UnityEngine.XR;

public class Helmet : MonoBehaviour
{
    public AudioSource speaker;
    public AudioClip pick;
    public GameObject screen;
    public HelmLayer[] layers;
    public Texture2D[] pages;

    float time;
    float exit;
    bool shown;
    bool field;
    bool leaving;
    HelmLayer.Part choice;
    bool aTouch;
    bool bTouch;
    float touchTime;
    bool paused;
    bool focused = true;

    public bool MenuReady => shown && !field && !leaving && time >= 10.4f && !paused;
    public bool Leaving => leaving;

    Quaternion follow;

    void LateUpdate()
    {
        Transform head = transform.parent;
        if (!shown || !head)
            return;
        Quaternion pose = head.rotation;
        if (paused || Quaternion.Angle(follow, pose) > 35f)
            follow = pose;
        float blend = 1f - Mathf.Exp(-Time.unscaledDeltaTime / .032f);
        follow = Quaternion.Slerp(follow, pose, blend);
        follow = Quaternion.RotateTowards(pose, follow, 1.15f);
        transform.localRotation = Quaternion.Inverse(pose) * follow;
    }

    public void Begin()
    {
        time = 0f;
        Open();
        speaker.Play();
    }

    public void ShowMenu()
    {
        time = 11.8f;
        Open();
    }

    void Open()
    {
        Wake(false);
        foreach (var layer in layers)
            layer.gameObject.SetActive(true);
        Draw();
    }

    public void Field()
    {
        if (field && shown)
            return;
        Wake(true);
        foreach (var layer in layers)
        {
            layer.gameObject.SetActive(layer.fieldMark);
            if (layer.fieldMark)
                layer.Show(255, 11.8f, 0f, false, pages, .27f);
        }
    }

    void Wake(bool onField)
    {
        field = onField;
        speaker.Stop();
        follow = transform.parent ? transform.parent.rotation : transform.rotation;
        transform.localPosition = new Vector3(0, -.035f, 0);
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one * .47f;
        exit = 0f;
        paused = false;
        shown = true;
        leaving = false;
        Hover(false, false);
        screen.SetActive(true);
    }

    public void Hover(bool a, bool b)
    {
        if (aTouch != a || bTouch != b)
            touchTime = .16f;
        aTouch = a;
        bTouch = b;
    }

    public void LeaveMenu(bool timed)
    {
        if (!MenuReady)
            return;
        Hover(false, false);
        choice = timed ? HelmLayer.Part.Shift : HelmLayer.Part.Training;
        leaving = true;
        exit = 0f;
        speaker.Stop();
        speaker.PlayOneShot(pick);
        Draw();
    }

    public void Hide()
    {
        shown = false;
        leaving = false;
        paused = false;
        speaker.Stop();
        screen.SetActive(false);
    }

    void OnApplicationFocus(bool value)
    {
        focused = value;
        RefreshPause();
    }

    void RefreshPause()
    {
        if (!shown || field)
            return;
        bool lost = !focused;
        if (XRSettings.isDeviceActive && OVRManager.instance != null)
        {
            lost |= !OVRManager.hasInputFocus || !OVRManager.instance.isUserPresent;
            lost |= !OVRPlugin.GetNodeOrientationTracked(OVRPlugin.Node.EyeCenter);
        }
        if (lost == paused)
            return;
        paused = lost;
        if (lost)
            speaker.Pause();
        else
            speaker.UnPause();
    }

    void Update()
    {
        if (!shown || field)
            return;
        RefreshPause();
        if (paused)
            return;
        float delta = Time.unscaledDeltaTime;
        if (leaving)
        {
            exit += delta;
            if (exit >= 0.84f)
            {
                Hide();
                return;
            }
        }
        else
        {
            float previous = time;
            time = speaker.isPlaying ? speaker.time : Mathf.Min(11.8f, time + delta);
            if (previous == time && touchTime == 0f)
                return;
            touchTime = Mathf.Max(0f, touchTime - delta);
        }
        Draw();
    }

    void Draw()
    {
        int frame = Mathf.FloorToInt(time * 24f);
        foreach (HelmLayer layer in layers)
        {
            if (leaving)
                DrawPick(layer);
            else
            {
                bool touch = (layer.button == 1 && aTouch) || (layer.button == 2 && bTouch);
                layer.Show(frame, time, 0f, touch, pages);
            }
        }
    }

    void DrawPick(HelmLayer layer)
    {
        if (layer.part == HelmLayer.Part.Scan)
        {
            float progress = Mathf.InverseLerp(0.16f, 0.66f, exit);
            float scanTime = Mathf.Lerp(2.46f, 4.06f, progress);
            float appear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 0.24f, exit));
            float retreat = Mathf.InverseLerp(0.60f, 0.84f, exit);
            layer.Show(Mathf.FloorToInt(scanTime * 24f), scanTime, retreat, false, pages, appear);
            return;
        }
        bool selected = layer.part == choice;
        float fade = Mathf.InverseLerp(0f, 0.13f, exit);
        float pulse = 0f;
        if (selected)
        {
            pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01(exit / 0.18f));
            fade = Mathf.InverseLerp(0.15f, 0.28f, exit);
        }
        else if (layer.part == HelmLayer.Part.Shell)
            fade = Mathf.InverseLerp(0.54f, 0.84f, exit);
        layer.Show(255, 11.8f, fade, selected, pages, 1f, pulse);
    }
}
