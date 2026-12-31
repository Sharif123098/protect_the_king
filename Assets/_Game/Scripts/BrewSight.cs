using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// What the seer's eye shows: an eye over every place where enemies hide, on the glass and not in the world, so that no fog and no tree hides it. Those outside of the view wait at the edge.
    sealed class BrewSight : MonoBehaviour
    {
        const int Most = 8;
        const float Look = 0.4f, FarLair = 140, FarOne = 90, Edge = 64; // seconds, metres, metres, units

        struct Place { public Vector3 at; public float far; public int many; }
        sealed class Sign { public RectTransform At; public CanvasGroup Fade; public Text Words; public Image Eye; public int Far = -1, Many = -1; }

        internal static int Shown { get; private set; }

        readonly Place[] places = new Place[Most];
        readonly Sign[] signs = new Sign[Most];
        int found;
        float next, strength;
        Canvas canvas;
        RectTransform root;
        Sprite eyeShape;
        Camera view;

        void OnDestroy() => MenuKit.Drop(eyeShape);

        void LateUpdate()
        {
            bool on = Brews.On(Brew.Seer) && !Journey.Over && !Story.Plays;
            strength = Mathf.MoveTowards(strength, on ? 1 : 0, Time.deltaTime);
            if (strength <= 0) { if (canvas != null && canvas.enabled) canvas.enabled = false; Shown = 0; return; }
            if (view == null) view = Camera.main;
            if (view == null) return;
            if (canvas == null) Build();
            if (!canvas.enabled) canvas.enabled = true;
            if (Time.time >= next) { next = Time.time + Look; Find(); }
            Draw();
        }

        void Find()
        {
            found = 0;
            Vector3 me = view.transform.position;
            if (Ambushes.Instance != null)
                foreach (var it in Ambushes.Instance.Lairs)
                {
                    if (it.Cleared || it.Passed || it.Roused) continue;
                    float far = Walker.Flat(it.Place - me).magnitude;
                    if (far < FarLair && it.Left is var left && left > 0) Add(it.Place, far, left);
                }
            foreach (var t in Threat.All)
            {
                if (!t.ScaresKing) continue;
                float far = Walker.Flat(t.Position - me).magnitude;
                if (far > FarOne || !t.Hidden && far < 7) continue; // whoever stands before him needs no sign
                bool known = false; // one sign is enough for those who are together
                for (int i = 0; i < found && !known; i++) known = (places[i].at - t.Position).sqrMagnitude < 100;
                if (!known) Add(t.Position, far, 1);
            }
            Shown = found;
        }

        /// The nearest ones have the first right to a sign.
        void Add(Vector3 at, float far, int many)
        {
            if (found == Most && places[Most - 1].far <= far) return;
            int i = found < Most ? found++ : Most - 1;
            for (; i > 0 && places[i - 1].far > far; i--) places[i] = places[i - 1];
            places[i] = new Place { at = at, far = far, many = many };
        }

        void Draw()
        {
            Vector2 size = root.rect.size, half = size * 0.5f - Vector2.one * Edge;
            for (int i = 0; i < Most; i++)
            {
                var sign = signs[i];
                bool on = i < found;
                if (sign.At.gameObject.activeSelf != on) sign.At.gameObject.SetActive(on);
                if (!on) continue;
                ref var place = ref places[i];
                Vector3 seen = view.WorldToViewportPoint(place.at + Vector3.up * 1.6f);
                var at = new Vector2((seen.x - 0.5f) * size.x, (seen.y - 0.5f) * size.y);
                bool behind = seen.z <= 0, aside = behind || Mathf.Abs(at.x) > half.x || Mathf.Abs(at.y) > half.y;
                if (behind) at = new Vector2(at.x > 0 ? -half.x : half.x, Mathf.Clamp(-at.y, -40, 40)); // mirrored behind him
                at.x = Mathf.Clamp(at.x, -half.x, half.x);
                at.y = Mathf.Clamp(at.y, -40, half.y - 90);
                sign.At.anchoredPosition = at;
                sign.At.localScale = Vector3.one * (aside ? 0.75f : Mathf.Lerp(1.15f, 0.7f, place.far / FarLair));
                sign.Fade.alpha = strength * (aside ? 0.5f : 0.92f);
                int far = Mathf.RoundToInt(place.far / 5) * 5;
                if (far == sign.Far && place.many == sign.Many) continue;
                sign.Far = far; sign.Many = place.many;
                sign.Words.text = place.many > 1 ? place.many + "  -  " + far + " m" : far + " m";
            }
        }

        void Build()
        {
            canvas = MenuKit.Layer("Seer's eye", 9, transform, out root);
            var middle = Vector2.one * 0.5f;
            eyeShape = MenuKit.Paint(64, 40, Eye);
            for (int i = 0; i < Most; i++)
            {
                var at = new GameObject("Hiding Place", typeof(RectTransform)).GetComponent<RectTransform>();
                at.SetParent(root, false);
                at.anchorMin = at.anchorMax = at.pivot = middle;
                var sign = signs[i] = new Sign { At = at, Fade = at.gameObject.AddComponent<CanvasGroup>() };
                sign.Eye = MenuKit.Box("Eye", at, middle, new Vector2(0, 12), new Vector2(54, 34), new Color(0.76f, 0.55f, 0.95f), eyeShape);
                sign.Words = MenuKit.Label("Words", at, middle, new Vector2(0, -16), new Vector2(120, 22), 17, TextAnchor.MiddleCenter, MenuKit.Bone);
                sign.Words.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.85f);
                at.gameObject.SetActive(false);
            }
        }

        /// An open eye with a slit in it. x and y from -1 to 1.
        static float Eye(float x, float y)
        {
            float lid = 0.92f * (1 - x * x) - Mathf.Abs(y), far = new Vector2(x * 1.6f, y).magnitude;
            float line = Mathf.Clamp01(lid * 7) * Mathf.Clamp01((0.34f - lid) * 7), ball = Mathf.Clamp01((0.52f - far) * 9), slit = Mathf.Clamp01((0.1f - Mathf.Abs(x)) * 14) * Mathf.Clamp01((0.44f - Mathf.Abs(y)) * 9);
            return Mathf.Max(line, ball * (1 - slit));
        }
    }
}
