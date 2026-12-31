using UnityEngine;
using UnityEngine.UI;

namespace Hpny
{
    // Local points in the diagram's 120 x 120 coordinate system.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WandStroke : MaskableGraphic
    {
        public Vector2[] points;
        [Min(.1f)] public float width = 6;
        [Range(0,1)] public float progress = 1;
        public bool arrow;

        public void SetPath(Vector2[] path)
        {
            points = path;
            SetVerticesDirty();
        }

        public Vector2 Trace(float fraction)
        {
            progress = fraction;
            SetVerticesDirty();
            if (points == null || points.Length < 2) return Vector2.zero;
            float pos = Mathf.Clamp01(fraction) * (points.Length - 1);
            int i = Mathf.Min((int)pos, points.Length - 2);
            return Vector2.Lerp(points[i], points[i+1], pos-i);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (points == null || points.Length < 2) return;
            if (arrow)
            {
                Vector2 tip = points[points.Length-1];
                var dir = (tip - points[points.Length-2]).normalized;
                var cross = new Vector2(-dir.y, dir.x) * 9;
                vh.AddVert(tip + dir*7, color, Vector2.zero);
                vh.AddVert(tip - dir*11 + cross, color, Vector2.zero);
                vh.AddVert(tip - dir*11 - cross, color, Vector2.zero);
                vh.AddTriangle(0,1,2);
                return;
            }
            float end = progress * (points.Length - 1);
            for (int i = 0; i < end && i+1 < points.Length; i++)
            {
                var a = points[i];
                var b = Vector2.Lerp(a, points[i+1], end-i);
                var dir = (b-a).normalized;
                var n = new Vector2(-dir.y, dir.x) * width * .5f;
                a -= dir * .6f;
                b += dir * .6f;
                int v = vh.currentVertCount;
                vh.AddVert(a+n,color,Vector2.zero);
                vh.AddVert(b+n,color,Vector2.zero);
                vh.AddVert(b-n,color,Vector2.zero);
                vh.AddVert(a-n,color,Vector2.zero);
                vh.AddTriangle(v,v+1,v+2);
                vh.AddTriangle(v,v+2,v+3);
            }
        }
    }
}
