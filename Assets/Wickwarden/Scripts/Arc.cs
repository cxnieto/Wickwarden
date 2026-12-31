using UnityEngine;
using UnityEngine.UI;

/// A curved mark at the top of a circle, thin at both ends. Turning it says where something came from.
public class Arc : MaskableGraphic
{
    const float Radius = 168f, Thick = 20f, Half = 24f;
    const int Steps = 14;

    public static Arc On(Transform parent, Color color)
    {
        var a = Kit.Rect(parent, "Arc", Kit.CC, 0f, 0f, 0f, 0f, typeof(CanvasRenderer), typeof(Arc)).GetComponent<Arc>();
        a.color = color;
        a.raycastTarget = false;
        a.enabled = false;
        return a;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        for (int i = 0; i <= Steps; i++)
        {
            float k = i / (float)Steps * 2f - 1f, a = k * Half * Mathf.Deg2Rad, body = 1f - k * k;
            var dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a));
            vh.AddVert(dir * Radius, color, Vector4.zero);
            vh.AddVert(dir * (Radius + Thick * body), color, Vector4.zero);
            if (i == 0) continue;
            int v = i * 2;
            vh.AddTriangle(v - 2, v - 1, v + 1);
            vh.AddTriangle(v - 2, v + 1, v);
        }
    }
}
