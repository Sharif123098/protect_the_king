using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// The steam engine before the carriage, on the road as in the menu: puts itself in the place of horses, pole and reins, turns its wheels and rods, and blows smoke, sparks and steam. What it changes in the game stands in CartEngine, how it looks in EngineShape.
    /// Five things are drawn: the engine, two axles, two rods. That is less than the two horses with their harness.
    sealed class Engine : MonoBehaviour
    {
        Transform root, great, small;
        readonly Transform[] rods = new Transform[2];
        MeshFilter body, hull;
        GameObject glass;
        SaloonParts saloon;
        bool closed;
        Mesh usual; // of the carriage, with the bench of the coachman
        ParticleSystem sparks;
        float turned, wheeled, puffAt, push, jetUntil, jetAt; // push: how hard the last beat still drives the smoke
        int beat;

        /// It stands on the body of the carriage, see CartFittings.
        internal static Engine On(Transform body) => body.TryGetComponent<Engine>(out var one) ? one : body.gameObject.AddComponent<Engine>();
        /// The long closed carriage runs behind it.
        internal bool Saloon => There && closed;
        /// Moves the doors and the hatch of that carriage. True when one of them begins to move.
        internal bool Slide(bool tail, bool sides, bool hatch, float dt) => saloon != null && saloon.Slide(tail, sides, hatch, dt);
        /// It is there instead of the horses.
        internal bool There { get; private set; }
        internal Transform Root => root;
        /// Where he stands who drives it: the open one he leans out of, in the closed one he looks through the window.
        internal Vector3 Post => closed ? EngineShape.Inside : EngineShape.Lean;
        /// How fast its great wheels turn now, in metres of their rim per second.
        internal float Turns { get; private set; }

        /// What stands for the engine, and what for the horses. The horses themselves are left to whoever owns them.
        /// number: as in the shop. 0 horses, 1 the open engine, 2 the closed one.
        internal void Show(int number)
        {
            bool on = number > 0;
            if (on && EngineModels.Now == null) return;
            There = on;
            if (on && root == null) Make(EngineModels.Now);
            if (root == null) return;
            root.gameObject.SetActive(on);
            closed = number == 2;
            hull.sharedMesh = closed ? EngineModels.Now.closed : EngineModels.Now.hull;
            glass.SetActive(closed);
            body.sharedMesh = closed ? EngineModels.Now.saloon : on ? EngineModels.Now.body : usual;
            if (closed && saloon == null) saloon = new SaloonParts(transform, root, EngineModels.Now, Part);
            var pole = transform.Find("Shafts");
            if (pole != null) pole.GetComponent<MeshRenderer>().enabled = !on; // the room it takes stays
            var reins = transform.parent.GetComponentInChildren<Reins>(true);
            if (reins != null) reins.Show(!on);
            var paint = Paints.Lacquer(WareModels.Now.figure);
            foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true)) if (part.gameObject != glass) part.sharedMaterial = paint;
            if (saloon != null) saloon.Show(closed, paint);
        }

        void Make(EngineModels models)
        {
            body = GetComponent<MeshFilter>();
            usual = body.sharedMesh;
            root = Part("Engine", transform.parent, models.hull);
            hull = root.GetComponent<MeshFilter>();
            glass = Part("Engine Glass", root, models.glass).gameObject;
            glass.GetComponent<MeshRenderer>().sharedMaterial = WareModels.Now.glass;
            great = Part("Engine Driving Wheels", root, models.great);
            great.localPosition = EngineShape.Driver;
            small = Part("Engine Small Wheels", root, models.small);
            small.localPosition = EngineShape.Runner;
            for (int i = 0; i < 2; i++) rods[i] = Part("Engine Rod", root, models.rod);
            root.localPosition = new Vector3(0, 0, CartBody.Hitch);
            Turn(0);
        }

        Transform Part(string name, Transform parent, Mesh mesh)
        {
            var part = new GameObject(name) { hideFlags = HideFlags.DontSave, layer = gameObject.layer };
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = part.AddComponent<MeshRenderer>();
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            drawn.lightProbeUsage = LightProbeUsage.Off;
            drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return part.transform;
        }

        void OnDestroy() { if (root != null) Destroy(root.gameObject); if (saloon != null) saloon.Clear(); }

        /// The lamp of the carriage hangs before the chimney now, and lights the road from there.
        internal void Carry(Light lamp, bool ahead)
        {
            lamp.transform.SetParent(There ? root : transform, false);
            if (There) lamp.transform.localPosition = new Vector3(0, ahead ? 2.95f : 2.7f, ahead ? 4.9f : 4.6f);
        }

        /// A man on its seat, or on the bench when horses pull. His own place is the middle of the carriage, or the hinge.
        internal static void Seat(Figure man)
        {
            var cart = man.transform.parent;
            var one = cart != null ? cart.GetComponentInChildren<Engine>() : null;
            man.Levers = one != null && one.There;
            if (!man.Levers) { man.Sit(CartBody.CoachSeat, false); return; }
            man.transform.SetPositionAndRotation(one.root.position, one.root.rotation);
            man.Sit(EngineShape.Seat, false);
        }

        /// The wheels have rolled so many metres more. great wheels slip when it is stuck. fire: 0 cold, 1 under steam. True when it has made a beat: steam goes up the chimney, four times for one turn.
        internal bool Roll(float moved, float slipped, float fire, float dt)
        {
            wheeled = (wheeled + moved / EngineShape.Small) % (Mathf.PI * 2);
            small.localRotation = Quaternion.Euler(wheeled * Mathf.Rad2Deg, 0, 0);
            float by = (moved + slipped) / EngineShape.Big;
            Turns = Mathf.Lerp(Turns, by * EngineShape.Big / dt, 1 - Mathf.Exp(-8 * dt));
            if (by != 0) Turn(turned + by);
            float now = Time.time;
            if (closed && eye != null) { bool near = (eye.position - root.position).sqrMagnitude < GlassSeen * GlassSeen; if (glass.activeSelf != near) glass.SetActive(near); saloon.Follow(near); }
            if (now < jetUntil && now > jetAt) { jetAt = now + 0.09f; int side = beat++ % 2 * 2 - 1; Vector3 cock = EngineShape.Cock; cock.x *= side; MistField.Smoke(root.TransformPoint(cock), root.TransformDirection(new Vector3(side * 2.2f, -0.2f, 0.5f)), 0.8f, 1.2f, 5.9f, 2.2f); }
            if (fire <= 0) return false;
            // The smoke never stops: one puff overlaps the next, and each beat throws up a thicker one. Fast ones are sooner gone, so that there are never many at once.
            float hard = Mathf.Clamp01(Mathf.Abs(Turns) / 4.5f);
            push *= Mathf.Exp(-3.5f * dt);
            int quarter = Mathf.FloorToInt(turned / (Mathf.PI * 0.5f));
            bool beats = quarter != last;
            if (beats) { last = quarter; push = 1; if (Random.value < 0.3f + 0.4f * hard) Spark(1 + (int)(hard * 2.5f)); }
            else if (now > puffAt && Random.value < 0.06f * fire) Spark(1);
            if (now > puffAt || beats && now > puffAt - 0.12f)
            {
                bool rests = Mathf.Abs(Turns) < 0.3f;
                puffAt = now + (rests ? 0.5f : Mathf.Lerp(0.3f, 0.125f, hard)) * Random.Range(0.8f, 1.2f);
                Vector3 way = Vector3.up * (0.8f + 1.1f * push) + root.forward * Turns * 0.55f + Random.insideUnitSphere * 0.22f;
                MistField.Plume(root.TransformPoint(EngineShape.Chimney), way, (1.15f + 0.3f * push) * Mathf.Lerp(0.5f, 1, fire), Mathf.Lerp(3.1f, 1.7f, hard), 2.1f + 0.9f * push);
            }
            return beats;
        }
        int last;
        const float GlassSeen = 26; // metres: further off in the fog glass would glow
        static Transform eye => Ambushes.Eye;

        void Turn(float to)
        {
            turned = Mathf.Repeat(to, Mathf.PI * 2);
            great.localRotation = Quaternion.Euler(turned * Mathf.Rad2Deg, 0, 0);
            for (int i = 0; i < 2; i++) { EngineShape.Lay(i * 2 - 1, turned, out var at, out var way); rods[i].SetLocalPositionAndRotation(at, way); }
        }

        /// Steam hisses out below, on both sides.
        internal void Jet(float seconds) => jetUntil = Mathf.Max(jetUntil, Time.time + seconds);

        /// Glowing bits of wood out of the chimney. They are small and soon gone.
        internal void Spark(int many)
        {
            if (sparks == null)
            {
                var stuff = Ambushes.Stuff;
                if (stuff == null) return;
                sparks = GraveEarth.Make(stuff, Ink.EmberGlow, 24, "Engine Sparks");
                sparks.transform.SetParent(root, false);
                var main = sparks.main;
                main.gravityModifier = 0.06f;
            }
            for (int i = 0; i < many; i++)
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = root.TransformPoint(EngineShape.Chimney) + Random.insideUnitSphere * 0.1f, velocity = Vector3.up * Random.Range(1.1f, 2.3f) + Random.insideUnitSphere * 0.6f + root.forward * Turns * 0.6f,
                    startSize = Random.Range(0.018f, 0.034f), startLifetime = Random.Range(0.5f, 1.4f), startColor = Color.white, rotation3D = Random.insideUnitSphere * 180
                }, 1);
        }
    }
}
