using UnityEngine;

namespace ProtectTheKing
{
    /// A sack, a chest, a bucket that both hands take hold of: it lies in the world, is lifted off the ground, carried before the belly and put down where it belongs. The hands of its bearer follow it.
    /// Whatever ends his work ends this too: then it falls and is gone after a while.
    [DefaultExecutionOrder(64)] // after cart and horses, before the figures reach for it
    public sealed class HandLoad : MonoBehaviour
    {
        Figure who;
        Horse drinker;
        Held kind;
        Transform shape;
        Vector3 half, start, goal;
        Quaternion startTurn, goalTurn;
        float moved = 1, time = 1, arc, tilt, tilted, goneAt = -1;
        bool carried, vanishes;

        public float Low => half.y;
        public bool InHands => who != null;
        /// It has come to where it was moved.
        public bool Rests => moved >= 1;

        /// Lays it on the ground, before anybody has touched it.
        public static HandLoad Lay(Held what, Vector3 ground, Quaternion turn, Figure lookAlike)
        {
            var load = new GameObject("Load " + what).AddComponent<HandLoad>();
            load.kind = what;
            var mesh = TownThings.Of(what);
            var box = mesh.bounds;
            load.shape = new GameObject("Shape").transform;
            load.shape.SetParent(load.transform, false);
            if (what == Held.Bucket) { box = new Bounds(new Vector3(0, -0.34f, 0), new Vector3(0.29f, 0.26f, 0.29f)); }
            if (what == Held.Sack) { load.shape.localRotation = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(-68, 0, 0); box = new Bounds(new Vector3(0.035f, 0.03f, -0.33f), new Vector3(0.44f, 0.32f, 0.34f)); }
            load.shape.localPosition = -(load.shape.localRotation * box.center);
            load.half = box.extents;
            load.shape.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var skin = load.shape.gameObject.AddComponent<MeshRenderer>();
            skin.sharedMaterial = lookAlike.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            load.start = load.goal = ground + Vector3.up * load.half.y;
            load.startTurn = load.goalTurn = turn;
            load.transform.SetPositionAndRotation(load.goal, turn);
            return load;
        }

        /// Both hands take hold of its sides.
        public void Grab(Figure figure)
        {
            who = figure;
            goneAt = -1;
            float wide = Mathf.Min(half.x, 0.24f), high = kind == Held.Bucket ? 0.06f : -half.y * 0.25f;
            figure.Work(Labour.Load, transform, new Vector3(-wide, high, 0), new Vector3(wide, high, 0), 0.7f);
        }

        /// Up before his belly, and from then on it goes with him.
        public void Raise(float seconds) { Begin(seconds, 0.05f); carried = true; }

        /// To a place: that of its middle.
        public void Bring(Vector3 to, Quaternion turn, float seconds, float bow = 0.1f) { Begin(seconds, bow); carried = false; goal = to; goalTurn = turn; }

        /// Held out to a horse, which drinks from it.
        public void Water(Horse horse) { drinker = horse; }
        /// The bucket is tipped towards the horse, in degrees.
        public void Tip(float degrees) => tilt = degrees;

        /// His hands let go of it, and it slides on to there. vanishes: into the dark of the carriage.
        public void Shove(Vector3 to, float seconds, bool vanishes)
        {
            LetGo();
            Begin(seconds, 0);
            carried = false;
            goal = to; goalTurn = startTurn;
            this.vanishes = vanishes;
        }

        public void LetGo() { drinker = null; if (who != null && who.Labour == Labour.Load) who.Rest(); who = null; }

        void Begin(float seconds, float bow) { start = transform.position; startTurn = transform.rotation; moved = 0; time = Mathf.Max(0.05f, seconds); arc = bow; }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (goneAt > 0) { if (Time.time > goneAt) Destroy(gameObject); return; }
            if (!ReferenceEquals(who, null) && (who == null || who.Labour != Labour.Load || !who.isActiveAndEnabled)) { Falls(); return; }
            moved = Mathf.Min(1, moved + dt / time);
            if (carried && who != null)
            {
                var body = who.transform;
                goal = body.TransformPoint(0, 1.02f, 0.25f + half.z * 0.75f);
                goalTurn = body.rotation;
            }
            float k = moved * moved * (3 - 2 * moved);
            tilted = Mathf.MoveTowards(tilted, tilt, dt * 9);
            transform.SetPositionAndRotation(Vector3.Lerp(start, goal, k) + Vector3.up * (arc * Mathf.Sin(k * Mathf.PI)), Quaternion.Slerp(startTurn, goalTurn, k) * Quaternion.Euler(tilted, 0, 0));
            if (vanishes && moved >= 1) { Destroy(gameObject); return; }
            if (drinker != null && moved > 0.5f) drinker.Drink(transform.position + Vector3.up * 0.06f);
        }

        /// Whoever carried it has something else to do.
        void Falls()
        {
            who = null; drinker = null; carried = false;
            Vector3 at = transform.position;
            if (Physics.Raycast(at, Vector3.down, out var ground, 4, ~(1 << 2), QueryTriggerInteraction.Ignore)) at = ground.point + Vector3.up * half.y;
            transform.position = at;
            Sounds.Play(Noise.WoodHit, at, 0.2f);
            goneAt = Time.time + 9;
        }
    }
}
