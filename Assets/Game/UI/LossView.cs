using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class LossView : MonoBehaviour
{
    public Image black;
    public Image front;
    public CanvasGroup panel;
    public RectTransform badge;
    public RectTransform heading;
    public CanvasGroup controls;
    public CanvasGroup[] contact;
    public TMP_Text[] keys;
    public TMP_Text count;
    public Image[] marks;
    public ParticleSystem blast;

    ParticleSystem impact;
    Light glow;
    Material fire;
    Vector2 headingHome;
    float time;
    float exit;
    bool leaving;
    bool paused;
    bool fitted;
    bool left;
    bool right;
    bool drawn;
    const float FlashTime = .32f;

    public bool Ready => gameObject.activeSelf && !leaving && !paused && time >= 1.24f;

    void Awake()
    {
        Prepare();
    }

    void Prepare()
    {
        if (fire)
            return;
        fire = new Material(front.material);
        front.material = fire;
        impact = Instantiate(blast, transform, false);
        glow = impact.GetComponentInChildren<Light>(true);
        impact.gameObject.SetActive(false);
    }

    public void Begin(Vector3 point, int solved, int total = 4)
    {
        Prepare();
        gameObject.SetActive(true);
        solved = Mathf.Clamp(solved, 0, total);
        count.text = solved.ToString("00") + " / " + total.ToString("00");
        for (int i = 0; i < marks.Length; i++)
            marks[i].enabled = (i + 1) * total <= solved * marks.Length;
        if (!fitted)
        {
            headingHome = heading.anchoredPosition;
            fitted = true;
        }
        time = exit = 0f;
        drawn = false;
        RenderPipelineManager.endCameraRendering -= AfterEye;
        RenderPipelineManager.endCameraRendering += AfterEye;
        fire.SetVector("_Origin", point);
        paused = leaving = left = right = false;
        contact[0].alpha = contact[1].alpha = 0f;
        keys[0].color = keys[1].color = Color.white;
        impact.transform.SetParent(null, true);
        impact.transform.SetPositionAndRotation(point + Vector3.up * .065f, Quaternion.identity);
        impact.gameObject.SetActive(true);
        impact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        impact.Play(true);
        Draw();
    }

    void AfterEye(ScriptableRenderContext context, Camera eye)
    {
        if (!front)
        {
            RenderPipelineManager.endCameraRendering -= AfterEye;
            return;
        }
        if (paused || !front.enabled || eye.cameraType != CameraType.Game)
            return;
        if (eye.stereoEnabled || eye.transform.IsChildOf(transform.parent))
            drawn = true;
    }

    public void Hover(bool a, bool b)
    {
        left = a;
        right = b;
    }

    public void Pause(bool value)
    {
        if (paused == value)
            return;
        paused = value;
        if (!impact || !impact.gameObject.activeSelf)
            return;
        if (paused)
            impact.Pause(true);
        else
            impact.Play(true);
    }

    public void Dismiss()
    {
        if (!gameObject.activeSelf || leaving)
            return;
        leaving = true;
        exit = 0f;
        front.enabled = false;
    }

    public void Hide()
    {
        RenderPipelineManager.endCameraRendering -= AfterEye;
        if (impact)
        {
            impact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            impact.gameObject.SetActive(false);
            impact.transform.SetParent(transform, true);
        }
        leaving = paused = false;
        gameObject.SetActive(false);
    }

    void Update()
    {
        Step(Time.unscaledDeltaTime);
    }

    void Step(float dt)
    {
        if (paused)
            return;
        if (leaving)
        {
            exit += dt;
            black.color = new Color(0, 0, 0, 1f - Fade(0f, .24f, exit));
            panel.alpha = 1f - Fade(0f, .16f, exit);
            if (exit >= .24f)
                Hide();
            return;
        }
        if (time < 1.4f)
        {
            if (front.enabled)
            {
                if (!drawn)
                    return;
                drawn = false;
                dt = Mathf.Min(dt, 1f / 30f);
            }
            time += dt;
            Draw();
        }
        for (int i = 0; i < contact.Length; i++)
        {
            float goal = (i == 0 ? left : right) && Ready ? 1f : 0f;
            float old = contact[i].alpha;
            if (old == goal)
                continue;
            float light = Mathf.MoveTowards(old, goal, dt * 10f);
            contact[i].alpha = light;
            keys[i].color = Color.Lerp(Color.white, new Color(.035f, .04f, .05f), light);
        }
    }

    static float Fade(float start, float end, float at)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, at));
    }

    void Draw()
    {
        front.enabled = time < FlashTime;
        black.color = front.enabled ? Color.clear : Color.black;
        if (front.enabled)
            fire.SetFloat("_Age", time / FlashTime);
        if (glow)
            glow.intensity = front.enabled ? 3.2f : 0f;
        if (!front.enabled && impact && impact.gameObject.activeSelf)
        {
            RenderPipelineManager.endCameraRendering -= AfterEye;
            impact.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            impact.gameObject.SetActive(false);
        }
        float reveal = Fade(.62f, .98f, time);
        panel.alpha = Fade(.62f, .88f, time);
        badge.localRotation = Quaternion.Euler(0, 0, -12f * (1f - reveal));
        heading.anchoredPosition = headingHome + Vector2.left * (15f * (1f - reveal));
        controls.alpha = Fade(.91f, 1.24f, time);
    }

    void OnDestroy()
    {
        RenderPipelineManager.endCameraRendering -= AfterEye;
        if (fire)
        {
            if (Application.isPlaying)
                Destroy(fire);
            else
                DestroyImmediate(fire);
        }
        if (!impact || impact.transform.parent)
            return;
        if (Application.isPlaying)
            Destroy(impact.gameObject);
        else
            DestroyImmediate(impact.gameObject);
    }
}
