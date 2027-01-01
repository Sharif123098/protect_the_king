using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The plan of the castle that one button opens: walls, ways, houses with their names, where the commander stands and looks, the king and the carriage. Touch a place, and the small arrow leads there.
    /// The paper is drawn once; only the few signs that move are on a canvas of their own. Also writes the name of a quarter when one comes into it.
    [DefaultExecutionOrder(500)] // after the pause menu, which would open with the same key
    sealed class CastlePlan : MonoBehaviour
    {
        const float Side = 640, Margin = 46;
        static readonly Color Paper = new Color(0.085f, 0.075f, 0.06f, 0.97f), Walls = new Color(0.55f, 0.5f, 0.42f), Way = new Color(0.4f, 0.33f, 0.22f), House = new Color(0.27f, 0.22f, 0.17f);

        static CastlePlan one;
        internal static bool Open => one != null && one.open;

        Canvas still, moving, banner;
        EventSystem events;
        RectTransform sheet, me, king, goal;
        Text title, told, called;
        CanvasGroup calledFade;
        Image calledLine;
        Rect land;
        bool open;
        float openedAt, calledUntil, movesAt, closesAt;
        PlayerMovement stopped;
        Text[] names;
        Vector2[] spots; // where each place is written: what stands close together in the castle is moved apart
        RectTransform[] signs, pictures;
        Sprite pointer, ring;

        void Awake() => one = this;
        void OnDestroy() { if (one == this) one = null; if (open) Choices.Open = false; MenuKit.Drop(pointer); MenuKit.Drop(ring); }

        internal static void Turn() { if (one == null) return; if (one.open) one.Close(); else one.Show(); }

        /// He has come into another part of the castle.
        internal static void Name(CastleWays.Quarter quarter)
        {
            if (one == null || one.open) return;
            if (one.banner == null) one.BuildBanner();
            one.called.text = quarter.Name;
            one.calledLine.color = quarter.Colour * 1.5f + new Color(0, 0, 0, 1);
            one.calledUntil = Time.time + 3;
            one.banner.enabled = true;
        }

        void Update()
        {
            if (banner != null && banner.enabled)
            {
                float left = calledUntil - Time.time;
                calledFade.alpha = Mathf.Clamp01(Mathf.Min(left / 0.8f, (3 - left) / 0.4f));
                if (left <= 0 || open) banner.enabled = false;
            }
            if (!open)
            {
                if (Controls.Down(Act.Plan) && May) Show();
                return;
            }
            float now = Time.unscaledTime;
            if (now > openedAt + 0.2f && (Controls.Down(Act.Plan) || Controls.Down(Act.Cancel)) || !CastleWays.Ready || Journey.Over || Story.Plays || Time.timeScale == 0 || closesAt > 0 && now > closesAt) { Close(); return; }
            if (now >= movesAt) { movesAt = now + 0.1f; Move(); }
        }

        static bool May => CastleWays.Ready && !Choices.Open && !Story.Plays && !Journey.Over && !Curtain.Covers && Time.timeScale > 0.5f && !(Cart.Instance != null && Cart.Instance.Seated) && !(Commander.Instance != null && Commander.Instance.WheelOpen);
        /// The button on the glass is there.
        internal static bool Usable => one != null && CastleWays.Ready && !(Cart.Instance != null && Cart.Instance.Seated);

        void Show()
        {
            if (!May) return;
            if (still == null) Build();
            open = Choices.Open = true; // whoever reads keys or fingers leaves them to this
            Choices.Count = 0;
            openedAt = Time.unscaledTime; closesAt = 0; movesAt = 0;
            still.gameObject.SetActive(true); moving.gameObject.SetActive(true); events.gameObject.SetActive(true);
            title.text = CastleWays.Here >= 0 ? "You are at: " + CastleWays.Quarters[CastleWays.Here].Name : "The castle";
            told.text = (Controls.Touch ? "Touch" : "Click") + " a place, and the arrow leads you there";
            Lay();
            Mark();
            stopped = FindFirstObjectByType<PlayerMovement>();
            if (stopped != null && !stopped.enabled) stopped = null;
            if (stopped != null) stopped.enabled = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Sounds.Play(Noise.Release, 0.35f);
        }

        void Close()
        {
            open = Choices.Open = false;
            still.gameObject.SetActive(false); moving.gameObject.SetActive(false); events.gameObject.SetActive(false);
            if (stopped != null) stopped.enabled = true;
            if (Controls.Touch) return;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        /// The place that is nearest to the finger. Beside the paper: closes.
        internal void Touched(Vector2 dot)
        {
            if (!open || closesAt > 0 || Time.unscaledTime < openedAt + 0.3f) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(sheet, dot, null, out var at);
            if (Mathf.Abs(at.x) > Side * 0.5f || Mathf.Abs(at.y) > Side * 0.5f) { Close(); return; }
            int best = -1;
            float least = 46;
            for (int i = 0; i < CastleWays.Places.Count; i++) { float far = (spots[i] + Vector2.down * 8 - at).magnitude; if (far < least) { least = far; best = i; } }
            if (best < 0) return;
            bool again = CastleWays.Wished == best;
            CastleWays.Wish(again ? -1 : best); // the same one once more: no longer there
            told.text = again ? "The arrow rests" : "The arrow leads you: " + CastleWays.Places[best].Name;
            Mark();
            Sounds.Play(Noise.Chime, 0.3f);
            if (!again) closesAt = Time.unscaledTime + 0.9f;
        }

        internal static void TestTouch(string place) { int i = CastleWays.Places.FindIndex(p => p.Name.Replace(" ", "") == place); if (Open && i >= 0) { one.openedAt = 0; one.Touched(RectTransformUtility.WorldToScreenPoint(null, one.sheet.TransformPoint(one.spots[i]))); } }

        void Mark() { for (int i = 0; i < names.Length; i++) { var look = i == CastleWays.Wished ? MenuKit.Gold : MenuKit.Bone; if (names[i].color != look) names[i].color = look; } }

        Vector2 On(Vector3 place) => new Vector2((place.x - land.center.x) / land.width, (place.z - land.center.y) / land.height) * (Side - Margin * 2);

        void Move()
        {
            var eye = Ambushes.Eye;
            if (eye != null) { me.anchoredPosition = On(eye.position); me.localRotation = Quaternion.Euler(0, 0, -eye.eulerAngles.y); }
            bool there = King.Instance != null;
            king.gameObject.SetActive(there);
            if (there) king.anchoredPosition = On(King.Instance.Position);
            bool leads = CastleWays.Goal(out var to, out _);
            goal.gameObject.SetActive(leads);
            if (leads) goal.anchoredPosition = CastleWays.Wished >= 0 ? spots[CastleWays.Wished] : On(to);
        }

        /// Puts the pictures and names where they belong, no name over another. Anew each time: the carriage moves.
        void Lay()
        {
            for (int i = 0; i < spots.Length; i++) spots[i] = On(CastleWays.At(i));
            for (int turn = 0; turn < 40; turn++)
                for (int i = 0; i < spots.Length; i++)
                    for (int k = 0; k < i; k++)
                    {
                        Vector2 off = spots[i] - spots[k];
                        float x = (names[i].preferredWidth + names[k].preferredWidth) * 0.5f + 6 - Mathf.Abs(off.x), y = 52 - Mathf.Abs(off.y);
                        if (x <= 0 || y <= 0) continue;
                        Vector2 by = x < y ? new Vector2(off.x < 0 ? -x : x, 0) : new Vector2(0, off.y < 0 ? -y : y);
                        spots[i] += by * 0.3f; spots[k] -= by * 0.3f;
                    }
            for (int i = 0; i < spots.Length; i++) { signs[i].anchoredPosition = pictures[i].anchoredPosition = spots[i]; names[i].rectTransform.anchoredPosition = spots[i] + Vector2.down * 24; }
        }

        // ---- Building it, the first time it is opened

        void Build()
        {
            var outline = CastleGlow.Outline;
            Vector2 low = outline[0], high = low;
            foreach (var p in outline) { low = Vector2.Min(low, p); high = Vector2.Max(high, p); }
            float size = Mathf.Max(high.x - low.x, high.y - low.y);
            land = new Rect((low + high) * 0.5f - Vector2.one * size * 0.5f, Vector2.one * size);

            still = MenuKit.Layer("Plan", 42, transform, out var root);
            events = MenuKit.Events(transform);
            var dark = MenuKit.Sheet("Dark", still.transform, new Color(0.008f, 0.01f, 0.014f, 0.5f));
            dark.raycastTarget = true;
            dark.transform.SetAsFirstSibling();
            dark.gameObject.AddComponent<Finger>().Owner = this;
            Vector2 middle = Vector2.one * 0.5f;
            var board = MenuKit.Plate("Paper", root, middle, new Vector2(0, -8), new Vector2(Side, Side), Paper, out var frame);
            frame.color = new Color(0.62f, 0.59f, 0.54f);
            sheet = board.rectTransform;
            title = MenuKit.Label("Here", sheet, new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(Side, 30), 24, TextAnchor.MiddleCenter, MenuKit.Gold, "", true);
            told = MenuKit.Label("Told", sheet, new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(Side, 24), 17, TextAnchor.MiddleCenter, MenuKit.Bone);

            var drawing = new GameObject("Drawing").AddComponent<Drawing>();
            drawing.raycastTarget = false;
            drawing.rectTransform.SetParent(sheet, false);
            drawing.rectTransform.sizeDelta = Vector2.zero;
            drawing.Plan = this;
            drawing.SetVerticesDirty();

            int many = CastleWays.Places.Count;
            names = new Text[many]; spots = new Vector2[many]; signs = new RectTransform[many]; pictures = new RectTransform[many];
            for (int i = 0; i < names.Length; i++)
            {
                var place = CastleWays.Places[i];
                var spot = MenuKit.Box("Spot", sheet, middle, Vector2.zero, Vector2.one * 30, CastleWays.Quarters[place.Quarter].Colour * 0.9f + new Color(0, 0, 0, 1), MenuArt.Fill);
                spot.type = Image.Type.Simple;
                signs[i] = spot.rectTransform;
                pictures[i] = MenuKit.Box("Picture", sheet, middle, Vector2.zero, Vector2.one * 27, MenuKit.Bone, WayLetters.Of(place.Picture)).rectTransform;
                names[i] = MenuKit.Label(place.Name, sheet, middle, Vector2.zero, new Vector2(120, 20), 17, TextAnchor.MiddleCenter, MenuKit.Bone, place.Name);
                names[i].gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            }

            moving = MenuKit.Layer("Plan Signs", 43, transform, out var above);
            Destroy(moving.GetComponent<GraphicRaycaster>());
            var over = new GameObject("Sheet", typeof(RectTransform)).GetComponent<RectTransform>();
            over.SetParent(above, false);
            over.anchorMin = over.anchorMax = middle; over.anchoredPosition = new Vector2(0, -8); over.sizeDelta = Vector2.zero;
            pointer = MenuKit.Paint(48, 48, (x, y) => (Mathf.Min((0.9f - y) * 0.45f - Mathf.Abs(x), y + 0.9f - Mathf.Max(0, 0.5f - Mathf.Abs(x))) * 24 + 0.5f));
            ring = MenuKit.Paint(64, 64, (x, y) => (0.09f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.86f)) * 32 + 0.5f);
            goal = MenuKit.Box("Goal", over, middle, Vector2.zero, Vector2.one * 46, MenuKit.Gold, ring).rectTransform;
            king = MenuKit.Box("King", over, middle, Vector2.zero, Vector2.one * 24, new Color(1, 0.8f, 0.35f), WayLetters.Of(WayPicture.Crown)).rectTransform;
            me = MenuKit.Box("Me", over, middle, Vector2.zero, Vector2.one * 26, new Color(0.98f, 0.97f, 0.92f), pointer).rectTransform;
        }

        void BuildBanner()
        {
            banner = MenuKit.Layer("Quarter", 15, transform, out var root);
            Destroy(banner.GetComponent<GraphicRaycaster>());
            calledFade = banner.gameObject.AddComponent<CanvasGroup>();
            var top = new Vector2(0.5f, 1);
            called = MenuKit.Label("Name", root, top, new Vector2(0, -142), new Vector2(500, 44), 34, TextAnchor.MiddleCenter, MenuKit.Bone, "", true);
            called.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            calledLine = MenuKit.Box("Line", root, top, new Vector2(0, -188), new Vector2(120, 3), Color.white);
        }

        sealed class Finger : MonoBehaviour, IPointerDownHandler
        {
            internal CastlePlan Owner;
            public void OnPointerDown(PointerEventData touch) => Owner.Touched(touch.position);
        }

        /// Walls, ways and houses: one mesh.
        [RequireComponent(typeof(CanvasRenderer))]
        sealed class Drawing : MaskableGraphic
        {
            internal CastlePlan Plan;

            protected override void OnPopulateMesh(VertexHelper mesh)
            {
                mesh.Clear();
                if (Plan == null) return;
                foreach (var way in CastleWays.Ways) for (int i = 2; i < way.Count + 1; i += 2) Line(mesh, Plan.On(way[i - 2]), Plan.On(way[Mathf.Min(i, way.Count - 1)]), way[0].w * 3.6f, Way);
                foreach (var house in CastleWays.Houses) { Vector2 at = Plan.On(house.at), x = (Vector2)(Quaternion.Euler(0, 0, -house.yaw) * Vector3.right), y = new Vector2(-x.y, x.x); float by = (Side - Margin * 2) / Plan.land.width; Line(mesh, at - x * (house.size.x * 0.5f * by), at + x * (house.size.x * 0.5f * by), house.size.y * by, House); }
                Round(mesh, CastleGlow.Outline, true, 7);
                Round(mesh, CastleWays.InnerWall, false, 4);
            }

            void Round(VertexHelper mesh, Vector2[] line, bool closed, float thick)
            {
                for (int i = closed ? 0 : 1; i < line.Length; i++)
                {
                    Vector2 a = line[(i + line.Length - 1) % line.Length], b = line[i], gate = new Vector2(CastleGate.Place.x, CastleGate.Place.z);
                    Vector2 p = Plan.On(new Vector3(a.x, 0, a.y)), q = Plan.On(new Vector3(b.x, 0, b.y)), way = (q - p).normalized;
                    bool gates = closed ? ((a + b) * 0.5f - gate).magnitude < 12 : i == 2; // the gates are in the middle of their piece of wall
                    Vector2 m = (p + q) * 0.5f;
                    if (gates) { Line(mesh, p - way * thick * 0.5f, m - way * 8, thick, Walls); Line(mesh, m + way * 8, q + way * thick * 0.5f, thick, Walls); }
                    else Line(mesh, p - way * thick * 0.5f, q + way * thick * 0.5f, thick, Walls);
                }
            }

            static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float wide, Color look)
            {
                Vector2 way = (b - a).normalized * (wide * 0.5f), side = new Vector2(-way.y, way.x);
                int n = mesh.currentVertCount;
                mesh.AddVert(a - side, look, Vector4.zero); mesh.AddVert(a + side, look, Vector4.zero); mesh.AddVert(b + side, look, Vector4.zero); mesh.AddVert(b - side, look, Vector4.zero);
                mesh.AddTriangle(n, n + 1, n + 2); mesh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }
}
