using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hpny
{
    // Only the transparent top layer is mutable. The photograph is a separate Image.
    [RequireComponent(typeof(RawImage))]
    public sealed class InkCanvas : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const int W = 1200, H = 600;
        public int[] radii = { 4, 10, 21 };
        public Color32 color;
        public int size;
        public bool eraser;
        public bool Writable { get; set; }
        public bool Dirty { get; private set; }
        public bool CanUndo => undo.Count > 0;
        readonly List<Color32[]> undo = new List<Color32[]>();
        Texture2D layer;
        Color32[] pixels;
        bool dragging, inside;
        int pointer;
        Vector2Int previous;
        Color32 paint;

        public void Load(string png)
        {
            dragging = Dirty = false;
            undo.Clear();
            if (!layer)
            {
                layer = new Texture2D(W, H, TextureFormat.RGBA32, false);
                layer.wrapMode = TextureWrapMode.Clamp;
                GetComponent<RawImage>().texture = layer;
            }
            if (!string.IsNullOrEmpty(png))
            {
                layer.LoadImage(Convert.FromBase64String(png));
                pixels = layer.GetPixels32();
            }
            else
            {
                pixels = new Color32[W * H];
                Flush();
            }
        }

        void Flush()
        {
            layer.SetPixels32(pixels);
            layer.Apply(false);
        }

        public string Encode()
        {
            Dirty = false;
            return Convert.ToBase64String(layer.EncodeToPNG());
        }

        void Remember()
        {
            if (undo.Count >= 12) undo.RemoveAt(0);
            undo.Add((Color32[])pixels.Clone());
        }

        public void Undo()
        {
            if (!Writable || !CanUndo || dragging) return;
            pixels = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            Dirty = true;
            Flush();
        }

        public void Clear()
        {
            if (!Writable || dragging) return;
            Remember();
            Array.Clear(pixels, 0, pixels.Length);
            Dirty = true;
            Flush();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!Writable || dragging || e.button == PointerEventData.InputButton.Middle) return;
            pointer = e.pointerId;
            dragging = true;
            inside = false;
            e.useDragThreshold = false;
            paint = eraser || e.button == PointerEventData.InputButton.Right ? default : color;
            Remember();
            OnDrag(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId == pointer) dragging = false;
        }

        void OnDisable() => dragging = false;

        public void OnDrag(PointerEventData e)
        {
            if (!Writable || !dragging || e.pointerId != pointer) return;
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local)
                || !rt.rect.Contains(local))
            {
                inside = false;
                return;
            }
            var uv = Rect.PointToNormalized(rt.rect, local);
            var point = new Vector2Int((int)(uv.x * W), (int)(uv.y * H));
            if (!inside) previous = point;
            int radius = Mathf.Clamp(radii[size], 1, 80);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2Int.Distance(previous, point) * 2 / radius));
            for (int i = 0; i <= steps; i++)
            {
                var p = Vector2Int.RoundToInt(Vector2.Lerp(previous, point, (float)i / steps));
                for (int y = Mathf.Max(0, p.y-radius); y <= Mathf.Min(H-1, p.y+radius); y++)
                {
                    int span = (int)Mathf.Sqrt(radius*radius - (y-p.y)*(y-p.y));
                    int end = Mathf.Min(W-1, p.x+span);
                    for (int x = Mathf.Max(0, p.x-span); x <= end; x++)
                        pixels[y*W+x] = paint;
                }
            }
            previous = point;
            inside = Dirty = true;
            Flush();
        }

        void OnDestroy()
        {
            if (layer) Destroy(layer);
        }
    }
}
