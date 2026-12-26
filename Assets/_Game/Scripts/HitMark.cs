using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// Four short strokes in the middle of the view for a moment when the commander's own blow or shot has struck. Longer and golden for a head, red for a kill.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HitMark : Graphic
    {
        public enum Of { Body, Head, Kill }

        static HitMark mark;
        Canvas canvas;
        Of what;
        float age = 9, tilt, strong;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => mark = null;

        public static void Show(Of what, float strong = 1)
        {
            if (mark == null)
            {
                var holder = new GameObject("Hit Mark").AddComponent<Canvas>();
                holder.renderMode = RenderMode.ScreenSpaceOverlay;
                holder.sortingOrder = 6;
                mark = new GameObject("Strokes").AddComponent<HitMark>();
                mark.transform.SetParent(holder.transform, false);
                mark.rectTransform.sizeDelta = Vector2.zero;
                mark.raycastTarget = false;
                mark.canvas = holder;
            }
            if (mark.age < 0.1f && mark.what > what) return; // the better news stays
            mark.what = what;
            mark.age = 0;
            mark.strong = strong;
            mark.tilt = Random.Range(-7f, 7f);
            mark.canvas.enabled = true;
            mark.SetVerticesDirty();
        }

        float Lasts => what == Of.Kill ? 0.42f : what == Of.Head ? 0.3f : 0.2f;

        void Update()
        {
            if (!canvas.enabled) return;
            age += Time.unscaledDeltaTime;
            if (age >= Lasts) canvas.enabled = false; else SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float t = Mathf.Clamp01(age / Lasts), unit = Screen.height / 1080f, spring = 1 + 0.7f * Mathf.Exp(-t * 9), from = (what == Of.Kill ? 11 : 9) * unit * spring, to = from + (what == Of.Kill ? 15 : what == Of.Head ? 13 : 8 + 2 * strong) * unit;
            Color tint = what == Of.Kill ? new Color(0.86f, 0.2f, 0.12f) : what == Of.Head ? new Color(1, 0.79f, 0.36f) : new Color(0.93f, 0.9f, 0.82f);
            tint.a = 0.85f * (1 - t * t);
            var clear = tint;
            clear.a *= 0.15f;
            for (int i = 0; i < 4; i++)
            {
                float a = (45 + i * 90 + tilt) * Mathf.Deg2Rad;
                Vector2 way = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), across = new Vector2(way.y, -way.x) * ((what == Of.Body ? 1.2f : 1.7f) * unit);
                int v = mesh.currentVertCount;
                mesh.AddVert(way * from - across, tint, Vector2.zero); mesh.AddVert(way * from + across, tint, Vector2.zero);
                mesh.AddVert(way * to + across * 0.4f, clear, Vector2.zero); mesh.AddVert(way * to - across * 0.4f, clear, Vector2.zero);
                mesh.AddTriangle(v, v + 1, v + 2); mesh.AddTriangle(v, v + 2, v + 3);
            }
        }
    }
}
