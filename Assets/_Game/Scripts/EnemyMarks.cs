using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// What one has to know about an enemy at a glance: a small bar above his head for how much he can still take, and a point above it when he has come for the commander himself.
    /// Only for those whom one could see: not for what hides, and not through trees. Only the man who has his hands on the king is marked wherever he is.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EnemyMarks : Graphic
    {
        const float Far = 34, Near = 7;

        static EnemyMarks marks;
        Canvas canvas;
        Camera lens;
        int turn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (marks != null) return;
            var holder = new GameObject("Enemy Marks").AddComponent<Canvas>();
            holder.renderMode = RenderMode.ScreenSpaceOverlay;
            holder.sortingOrder = 5;
            DontDestroyOnLoad(holder.gameObject);
            marks = new GameObject("Bars").AddComponent<EnemyMarks>();
            marks.transform.SetParent(holder.transform, false);
            marks.rectTransform.sizeDelta = Vector2.zero;
            marks.raycastTarget = false;
            marks.canvas = holder;
            holder.enabled = false;
        }

        void LateUpdate()
        {
            var eye = Ambushes.Eye;
            bool any = false;
            if (eye != null && !Story.Plays && !Journey.Over && !Curtain.Covers)
            {
                if (lens == null || lens.transform != eye) lens = eye.GetComponent<Camera>();
                float dt = Time.unscaledDeltaTime;
                if (Creature.All.Count > 0) { turn = (turn + 1) % Creature.All.Count; Creature.All[turn].Glimpse(eye.position); } // one look in a frame is enough
                foreach (var one in Creature.All) any |= one.Mark(eye.position, Far, dt);
            }
            if (canvas.enabled != any) canvas.enabled = any;
            if (any) SetVerticesDirty();
        }

        static readonly Color Back = new Color(0.03f, 0.025f, 0.025f, 0.62f), Life_ = new Color(0.8f, 0.17f, 0.1f, 0.95f), Lost = new Color(0.93f, 0.82f, 0.62f, 0.9f), Comes = new Color(1, 0.5f, 0.14f, 0.95f), Thief = new Color(1, 0.79f, 0.3f, 1);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (lens == null) return;
            float unit = Screen.height / 720f, wide = Screen.width * 0.5f, high = Screen.height * 0.5f;
            foreach (var one in Creature.All)
            {
                if (one.Marked <= 0) continue;
                Vector3 at = lens.WorldToScreenPoint(one.MarkPlace);
                if (at.z < 0.5f) continue;
                float size = Mathf.Clamp(Near / at.z, 0.5f, 1.15f) * unit, half = (one.IsChampion ? 52 : 27) * size, thick = 2.6f * Mathf.Max(size, 0.8f * unit), fade = one.Marked;
                float x = at.x - wide, y = at.y - high;
                bool takes = Ambushes.Kidnapper == one;
                Box(mesh, x - half - 1.5f * unit, x + half + 1.5f * unit, y - thick - 1.5f * unit, y + thick + 1.5f * unit, Back, fade);
                Box(mesh, x - half, x - half + 2 * half * one.ShareSeen, y - thick, y + thick, Lost, fade);
                Box(mesh, x - half, x - half + 2 * half * one.Share, y - thick, y + thick, Life_, fade);
                if (takes || one.AfterCommander) Point(mesh, x, y + thick + 5 * size, (takes ? 11 : 7) * Mathf.Max(size, 0.75f * unit), takes ? Thief : Comes, fade);
            }
        }

        static void Box(VertexHelper mesh, float left, float right, float low, float high, Color tint, float fade)
        {
            tint.a *= fade;
            int v = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, low), tint, Vector2.zero); mesh.AddVert(new Vector3(left, high), tint, Vector2.zero);
            mesh.AddVert(new Vector3(right, high), tint, Vector2.zero); mesh.AddVert(new Vector3(right, low), tint, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2); mesh.AddTriangle(v, v + 2, v + 3);
        }

        static void Point(VertexHelper mesh, float x, float y, float size, Color tint, float fade)
        {
            tint.a *= fade;
            int v = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x, y), tint, Vector2.zero); mesh.AddVert(new Vector3(x - size * 0.8f, y + size), tint, Vector2.zero); mesh.AddVert(new Vector3(x + size * 0.8f, y + size), tint, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2);
        }
    }

    public sealed partial class Creature
    {
        bool glimpsed;
        /// 0 to 1: how clearly its bar is shown. ShareSeen follows Share a little later, so that one sees what a blow was worth.
        internal float Marked { get; private set; }
        internal float ShareSeen { get; private set; } = 1;
        internal float Share => Mathf.Clamp01(Threat.Health / Mathf.Max(1, full));
        internal Vector3 MarkPlace => body.Head + Vector3.up * (IsChampion ? 0.62f : 0.36f);
        internal bool AfterCommander => State == CreatureState.Attacking && prey != null && prey.Who == Who.Commander;

        /// Is there nothing but air between an eye and its head?
        internal void Glimpse(Vector3 eye)
        {
            if (!Lives || Threat.Hidden) { glimpsed = false; return; }
            Vector3 to = body.Head - eye;
            glimpsed = !Physics.Raycast(eye, to, Mathf.Max(0, to.magnitude - 0.6f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// Every frame: does its bar show?
        internal bool Mark(Vector3 eye, float far, float dt)
        {
            bool shows = Lives && !Threat.Hidden && State == CreatureState.Attacking && (Ambushes.Kidnapper == this || glimpsed && (Position - eye).sqrMagnitude < far * far);
            Marked = Mathf.MoveTowards(Marked, shows ? 1 : 0, dt * (shows ? 5 : 3));
            if (Marked <= 0) { ShareSeen = Share; return false; }
            ShareSeen = ShareSeen < Share ? Share : Mathf.MoveTowards(ShareSeen, Share, dt * (Time.time < hitAt + 0.35f ? 0 : 0.9f));
            return true;
        }
    }
}
