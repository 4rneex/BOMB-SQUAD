using UnityEngine;
using UnityEngine.UI;

public class Segment : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float cut = Mathf.Min(rect.height * 0.5f, rect.width * 0.25f);
        float left = rect.xMin;
        float right = rect.xMax;
        float middle = rect.center.y;
        mesh.AddVert(new Vector3(left, middle), color, Vector2.zero);
        mesh.AddVert(new Vector3(left + cut, rect.yMax), color, Vector2.zero);
        mesh.AddVert(new Vector3(right - cut, rect.yMax), color, Vector2.zero);
        mesh.AddVert(new Vector3(right, middle), color, Vector2.zero);
        mesh.AddVert(new Vector3(right - cut, rect.yMin), color, Vector2.zero);
        mesh.AddVert(new Vector3(left + cut, rect.yMin), color, Vector2.zero);
        for (int i = 1; i < 5; i++)
            mesh.AddTriangle(0, i, i + 1);
    }
}
