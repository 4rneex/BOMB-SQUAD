using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class VisorInk
{
    public static void Apply(GameObject root)
    {
        var image = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/UI/Art/ConsoleLine.mat");
        var type = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/UI/Art/ConsoleType.mat");
        foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
        {
            if (graphic is TMP_Text label)
                label.fontSharedMaterial = type;
            else
                graphic.material = image;
        }
    }
}
