using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class ClockBuild
{
    [MenuItem("Bomb Squad/Make Clock")]
    public static void Make()
    {
        var root = new GameObject("CaseClock", typeof(RectTransform), typeof(Canvas), typeof(CaseClock));
        try
        {
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(146, 50);
            rect.localPosition = new Vector3(0, .185f, -.071f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * .00060f;
            var clock = root.GetComponent<CaseClock>();
            clock.bars = new Segment[28];
            var rim = Piece(rect, "Rim", 0, 0, 146, 50, 0);
            rim.color = new Color32(64, 70, 71, 255);
            var glass = Piece(rect, "Lens", 0, 0, 140, 45, 0);
            glass.color = new Color32(25, 26, 27, 255);
            float[] centers = { -45, -18, 18, 45 };
            float[] x = { 0, 9, 9, 0, -9, -9, 0 };
            float[] y = { 16, 8, -8, -16, -8, 8, 0 };
            for (int digit = 0; digit < 4; digit++)
            {
                var group = new GameObject("Digit" + (digit + 1), typeof(RectTransform)).GetComponent<RectTransform>();
                group.SetParent(rect, false);
                group.anchoredPosition = new Vector2(centers[digit], 0);
                for (int i = 0; i < 7; i++)
                {
                    bool vertical = x[i] != 0;
                    clock.bars[digit * 7 + i] = Piece(group, "Bar" + (i + 1), x[i], y[i], vertical ? 15 : 18, 3.6f, vertical ? 90 : 0);
                }
            }
            Piece(rect, "Dot", 0, 6, 4, 4, 0).color = clock.lit;
            Piece(rect, "Dot", 0, -6, 4, 4, 0).color = clock.lit;
            clock.sound = Source(root, "Pulse", 1f, .55f, .58f);
            clock.alarm = Source(root, "Alarm", 1f, .55f, .64f);
            clock.shutdown = Source(root, "Shutdown", .85f, .85f, .78f);
            clock.impact = Source(root, "Blast", .55f, 1.4f, .88f);
            clock.impact.spread = 90f;
            clock.Set(90, false);
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Game/UI/Resources/CaseClock.prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static AudioSource Source(GameObject root, string name, float spatial, float distance, float volume)
    {
        var source = root.AddComponent<AudioSource>();
        source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/UI/Audio/" + name + ".wav");
        source.playOnAwake = false;
        source.spatialBlend = spatial;
        source.dopplerLevel = 0f;
        source.minDistance = distance;
        source.maxDistance = 8f;
        source.volume = volume;
        return source;
    }

    static Segment Piece(Transform parent, string name, float x, float y, float width, float height, float angle)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        rect.localRotation = Quaternion.Euler(0, 0, angle);
        var shape = rect.gameObject.AddComponent<Segment>();
        shape.raycastTarget = false;
        return shape;
    }
}
