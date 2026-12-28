using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// The big round tower beside the gate: a bridge from the wooden watch, a stair around its shaft, and on top men, fire, bell and spyglass. The other round towers of the castle get a man and a fire each.
    static partial class GateBuilder
    {
        const float Roof = 30.1f, Shaft = 8, StairFrom = 33.8f, StairTo = 122, LandingTo = 146;
        static readonly Vector3 Hub = V(-11.5f, 0, 0);

        /// A place around the tower; angles run from the gate (0) towards the yard (90).
        static Vector3 Around(float angle, float r, float y) => Hub + V(Mathf.Cos(angle * Mathf.Deg2Rad) * r, y, Mathf.Sin(angle * Mathf.Deg2Rad) * r);
        static Vector3 Along(float angle) => V(-Mathf.Sin(angle * Mathf.Deg2Rad), 0, Mathf.Cos(angle * Mathf.Deg2Rad));

        /// Colours of the palette that shine by themselves: lanterns, windows, embers. One material for all of them, so that every such mesh is one draw.
        static Material Shine()
        {
            const string at = Looks + "/CastleShine.mat";
            var shine = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(at);
            if (shine == null) UnityEditor.AssetDatabase.CreateAsset(shine = new Material(Shader.Find("Universal Render Pipeline/Unlit")), at);
            shine.SetTexture("_BaseMap", looks[0].GetTexture("_BaseMap"));
            shine.SetColor("_BaseColor", new Color(1.45f, 1.4f, 1.35f));
            UnityEditor.EditorUtility.SetDirty(shine);
            return shine;
        }

        static void RoundTowers(Transform tower)
        {
            var top = new GameObject("Round Tower").transform;
            top.SetParent(tower, false);
            Thing("Round Stair", "Gate Round Stair", RoundStair, top, Vector3.zero);
            Thing("Round Top", "Gate Round Top", () => RoundTop(7.4f, true), top, Hub + Vector3.up * Roof);
            Thing("Round Lights", "Gate Round Lights", () => RoundLights(true), top, Hub + Vector3.up * Roof, Shine());
            RoundWalls(top);

            Vector3 pan = Around(60, 5.3f, Roof), glass = Around(285, 6.2f, Roof), bell = Around(20, 5.9f, Roof);
            Fire(top, pan, 1.9f);
            var light = new GameObject("Round Light").AddComponent<Light>();
            light.transform.SetParent(top, false);
            light.transform.localPosition = pan + Vector3.up * 2;
            light.type = LightType.Point; light.shadows = LightShadows.None; light.color = new Color(1, 0.55f, 0.22f); light.range = 16; light.intensity = 11; light.enabled = false;

            // Each has his own part of the circle, so nobody walks through anybody.
            var posts = new List<TowerMan>();
            void Post(string name, Duty duty, int which, params float[] angles)
            {
                var spots = angles.Select((a, i) => i == angles.Length - 1 && a < 100 ? Around(a, 4.6f, Roof) : Around(a, 6.35f, Roof)).ToArray();
                var man = Man(name, Role.Guard, duty, FigureBody.Own + which, top, spots[0], spots[0] - V(Hub.x, spots[0].y, Hub.z)).AddComponent<TowerMan>();
                man.SetupRound(name, spots, Hub, pan);
                man.gameObject.SetActive(false);
                posts.Add(man);
            }
            Post("Lambert", Duty.Archer, 19, 172, 192, 210, 226);
            Post("Eilert", Duty.Archer, 22, 262, 278, 300, 314);
            Post("Old Wenzel", Duty.Archer, 25, 338, 356, 38, 47);

            var others = new List<TowerMan>();
            string[] names = { "Dietz", "Wolfram", "Hanno", "Kaspar", "Emmo", "Ludger", "Veit", "Rutger" };
            foreach (var one in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.InstanceID).Select(r => r.transform).Where(t => t.name.StartsWith("Castle_Tower") && !t.name.Contains("Ruin") && !t.name.Contains("Wooden"))
                .OrderBy(t => (t.position - root.position).sqrMagnitude))
            {
                if (others.Count >= names.Length) break;
                Vector3 from = one.position + Vector3.up * 45;
                if (!Physics.Raycast(from + one.forward * 2.6f, Vector3.down, out var roof, 60, ~0, QueryTriggerInteraction.Ignore)) continue;
                int k = others.Count;
                bool wide = !one.name.Contains("Small") && !one.name.Contains("Slim");
                float edge = (wide ? 7.4f : 4.6f) * one.lossyScale.x;
                var seat = new GameObject("Tower Post").transform;
                seat.SetParent(top, false);
                seat.position = V(one.position.x, roof.point.y, one.position.z);
                seat.rotation = Quaternion.Euler(0, k * 77 % 360, 0);
                Thing("Top", wide ? "Gate Tower Wide" : "Gate Tower Slim", () => RoundTop(wide ? 7.4f : 4.6f, false), seat, Vector3.zero).localScale = Vector3.one * one.lossyScale.x;
                float r = edge - 1.1f;
                Vector3 fire = V(-r * 0.45f, 0, -r * 0.3f);
                Fire(seat, fire, 1.5f);
                var spots = new[] { -70f, -20, 25, 75, 125 }.Select(a => Quaternion.Euler(0, a, 0) * V(0, 0, r)).ToArray();
                spots[4] = fire + V(0.75f, 0, 0.35f);
                var man = Man(names[k], Role.Guard, k % 3 == 1 ? Duty.Shield : Duty.Archer, FigureBody.Own + 12 + k * 3, seat, spots[1], spots[1]).AddComponent<TowerMan>();
                man.SetupRound(names[k], spots, Vector3.zero, fire);
                man.gameObject.SetActive(false);
                others.Add(man);
            }
            tower.GetComponent<Tower>().AssignRound(glass, Hub);
            top.gameObject.AddComponent<RoundWatch>().Assign(tower, posts.ToArray(), others.ToArray(), light, Hub + Vector3.up * Roof, bell);
            told.Append(", round towers with men ").Append(others.Count + 1);
        }

        static void Fire(Transform on, Vector3 at, float size)
        {
            foreach (var (off, part) in new[] { (V(0, 0.72f, 0), 1f), (V(-0.1f, 0.7f, 0.1f), 0.72f) })
            {
                var flame = Thing("Brazier Flame", "Tower Flame", () => FigureBody.Glow("Tower Flame", false, false), on, at + off, looks[1]);
                flame.localScale = Vector3.one * size * part;
            }
        }

        static void RoundWalls(Transform top)
        {
            var on = new GameObject("Walls").transform;
            on.SetParent(top, false);
            void Rail(Vector3 a, Vector3 b, float high = 2.6f)
            {
                Vector3 way = b - a;
                Wall(on, (a + b) / 2 + Vector3.up * high / 2, V(0.1f, high, way.magnitude + 0.06f), Quaternion.LookRotation(Walker.Flat(way)));
                on.GetChild(on.childCount - 1).gameObject.layer = 2;
            }
            // The bridge.
            Wall(on, V(-1, Floor - 0.1f, 4.55f), V(8.2f, 0.2f, 1.2f));
            Rail(V(3, Floor, 5.2f), V(-3.75f, Floor, 5.2f));
            Rail(V(3, Floor, 3.9f), V(-5.05f, Floor, 3.9f));
            Rail(V(-5.05f, Floor, 3.9f), V(-5, Floor, 4.6f));
            // The stair, in short straight pieces.
            const int parts = 16;
            for (int i = 0; i < parts; i++)
            {
                float a = Mathf.Lerp(StairFrom, StairTo, i / (float)parts), b = Mathf.Lerp(StairFrom, StairTo, (i + 1f) / parts), ya = Mathf.Lerp(Floor, Roof, i / (float)parts), yb = Mathf.Lerp(Floor, Roof, (i + 1f) / parts);
                Vector3 from = Around(a, 8.62f, ya), to = Around(b, 8.62f, yb);
                var turn = Quaternion.LookRotation(to - from);
                Wall(on, (from + to) / 2 + turn * V(0, -0.1f, 0), V(1.3f, 0.2f, (to - from).magnitude + 0.1f), turn);
                Rail(Around(a, 9.3f, ya), Around(b, 9.3f, ya), 3.2f);
            }
            // The landing, and what closes the gap in the battlements beside it.
            float middle = (StairTo + LandingTo) / 2;
            Wall(on, Around(middle, 8.3f, Roof - 0.1f), V(2.1f, 0.2f, 3.75f), Quaternion.LookRotation(Along(middle)));
            Rail(Around(StairTo, 9.3f, Roof), Around(middle, 9.35f, Roof));
            Rail(Around(middle, 9.35f, Roof), Around(LandingTo, 9.3f, Roof));
            Rail(Around(LandingTo, 9.3f, Roof), Around(LandingTo, 7.4f, Roof));
            Rail(Around(LandingTo, 7.45f, Roof), Around(159, 7.45f, Roof));
            Rail(Around(111, 7.45f, Roof), Around(120, 7.45f, Roof));
            // Things on top.
            Wall(on, Around(60, 5.3f, Roof + 0.4f), V(0.7f, 0.8f, 0.7f));
            Wall(on, Around(20, 6.3f, Roof + 1.2f), V(1.1f, 2.4f, 0.3f), Quaternion.LookRotation(Around(20, 1, 0) - Hub));
            Wall(on, Around(326, 6.2f, Roof + 0.45f), V(0.9f, 0.9f, 1.3f), Quaternion.LookRotation(Along(326)));
            Wall(on, Around(242, 6.3f, Roof + 0.45f), V(0.9f, 0.9f, 1.2f), Quaternion.LookRotation(Along(242)));
        }

        // ---------------------------------------------------------------- How it looks

        static Mesh RoundStair()
        {
            var s = new Shape(true);
            int n = 5;
            for (int i = 0; i < 34; i++) s.Box(V(2.95f - i * 0.238f, Floor - 0.035f, 4.55f), V(0.226f, 0.06f, 1.24f + n % 3 * 0.03f), Plank(n++), Quaternion.Euler(0, Odd(n) * 9, 0), Odd(n));
            foreach (float z in new[] { 3.96f, 5.14f })
            {
                float end = z > 4.5f ? -3.8f : -5.05f;
                s.Box(V((3 + end) / 2, Floor - 0.15f, z), V(3 - end, 0.18f, 0.1f), Ink.Bark);
                foreach (float up in new[] { 0.5f, 1.0f }) s.Box(V((3 + end) / 2, Floor + up, z), V(3 - end, 0.08f, 0.06f), Ink.Wood, null, Odd(n++));
                for (float x = 1.4f; x > end; x -= 1.75f) s.Box(V(x, Floor + 0.4f, z), V(0.1f, 1.35f, 0.1f), Plank(n++), null, Odd(n));
                s.Box(V(-1, (17.9f + Floor) / 2, z), V(0.16f, Floor - 17.9f, 0.16f), Ink.Bark);
            }
            const int steps = 36;
            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps, a = Mathf.Lerp(StairFrom, StairTo, t), y = Mathf.Lerp(Floor, Roof, (i + 1f) / steps);
                var turn = Quaternion.LookRotation(Along(a));
                s.Box(Around(a, 8.62f, y - 0.03f), V(1.3f, 0.055f, 0.41f), Plank(n++), turn * Quaternion.Euler(0, Odd(n) * 14, 0), Odd(n + 3));
                if (i % 3 != 1) continue;
                // A beam into the wall, a strut below it, and a post for the rail.
                s.Box(Around(a, 8.6f, y - 0.14f), V(1.5f, 0.14f, 0.13f), Ink.Bark, turn, Odd(n++));
                Vector3 low = Around(a, 7.95f, y - 1.25f), high = Around(a, 9.05f, y - 0.2f);
                s.Box((low + high) / 2, V(0.11f, (high - low).magnitude, 0.11f), Ink.Umber, Quaternion.FromToRotation(Vector3.up, high - low), Odd(n));
                s.Box(Around(a, 9.25f, y + 0.45f), V(0.09f, 1.25f, 0.09f), Plank(n++), turn, Odd(n));
            }
            for (int i = 0; i < 12; i++) // the rail
            {
                Vector3 a = Around(Mathf.Lerp(StairFrom, StairTo, i / 12f), 9.25f, Mathf.Lerp(Floor, Roof, i / 12f)), b = Around(Mathf.Lerp(StairFrom, StairTo, (i + 1) / 12f), 9.25f, Mathf.Lerp(Floor, Roof, (i + 1) / 12f));
                foreach (float up in new[] { 0.55f, 1.05f }) s.Box((a + b) / 2 + Vector3.up * up, V(0.06f, 0.08f, (b - a).magnitude + 0.04f), Ink.Wood, Quaternion.LookRotation(b - a), Odd(i));
            }
            float middle = (StairTo + LandingTo) / 2;
            var flat = Quaternion.LookRotation(Along(middle));
            for (int i = 0; i < 15; i++) s.Box(Around(middle, 8.3f, Roof - 0.03f) + flat * V(0, 0, -1.72f + i * 0.246f), V(2.1f, 0.06f, 0.234f), Plank(n++), flat, Odd(n));
            foreach (float side in new[] { -1.5f, 1.5f })
            {
                Vector3 low = Around(middle, 7.9f, Roof - 1.7f) + flat * V(0, 0, side), high = Around(middle, 9.2f, Roof - 0.12f) + flat * V(0, 0, side);
                s.Box((low + high) / 2, V(0.14f, (high - low).magnitude, 0.14f), Ink.Umber, Quaternion.FromToRotation(Vector3.up, high - low));
            }
            void Rail(Vector3 a, Vector3 b)
            {
                foreach (float up in new[] { 0.55f, 1.05f }) s.Box((a + b) / 2 + Vector3.up * up, V(0.06f, 0.08f, (b - a).magnitude), Ink.Wood, Quaternion.LookRotation(b - a), Odd(n++));
                s.Box(b + Vector3.up * 0.5f, V(0.1f, 1.2f, 0.1f), Plank(n++), null, Odd(n));
            }
            Rail(Around(StairTo, 9.25f, Roof), Around(middle, 9.3f, Roof)); Rail(Around(middle, 9.3f, Roof), Around(LandingTo, 9.25f, Roof)); Rail(Around(LandingTo, 9.25f, Roof), Around(LandingTo, 7.5f, Roof));
            Rail(Around(LandingTo, 7.45f, Roof), Around(159, 7.45f, Roof)); Rail(Around(111, 7.45f, Roof), Around(120, 7.45f, Roof));
            return s.Finish("Gate Round Stair", null);
        }

        /// Brazier, crates, banners over the edge; for the tower at the gate also bell, spyglass and spears. From the middle of the roof.
        static Mesh RoundTop(float edge, bool full)
        {
            var s = new Shape(true);
            int n = 3;
            Vector3 On(float a, float r, float y = 0) => Around(a, r, y) - Hub;
            void Brazier(Vector3 at)
            {
                for (int i = 0; i < 3; i++) { var way = Quaternion.Euler(0, i * 120, 0) * Vector3.forward; s.Rod(at + way * 0.3f, at + way * 0.17f + Vector3.up * 0.55f, 0.022f, 0.022f, Ink.Iron, 5); }
                s.At(at);
                s.Loft(10, Ink.Iron, new[] { new Ring(0.46f, 0.12f), new Ring(0.6f, 0.27f), new Ring(0.72f, 0.31f), new Ring(0.72f, 0.26f), new Ring(0.64f, 0.2f) });
                s.AtFeet();
                for (int i = 0; i < 7; i++) s.Ball(at + Quaternion.Euler(0, i * 51, 0) * V(0, 0.68f, i % 2 * 0.1f + 0.07f), Vector3.one * 0.075f, i % 3 == 0 ? Ink.Rust : Ink.Black, -90, 5, 3, 0.1f);
            }
            void Crate(Vector3 at, float yaw, float size)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                s.Box(at + Vector3.up * size / 2, Vector3.one * size, Ink.Wood, turn, Odd(n++));
                foreach (float x in new[] { -0.46f, 0.46f }) foreach (float y in new[] { 0.06f, 0.94f }) s.Box(at + turn * V(0, y * size, x * size), V(size * 1.03f, 0.09f * size, 0.1f * size), Ink.Bark, turn, Odd(n++));
            }
            void Keg(Vector3 at) { s.At(at); s.Loft(10, Ink.Wood, new[] { new Ring(0, 0.2f), new Ring(0.2f, 0.25f), new Ring(0.4f, 0.26f), new Ring(0.72f, 0.2f), new Ring(0.72f, 0.02f) }); foreach (float y in new[] { 0.14f, 0.56f }) s.Loft(10, Ink.Iron, new[] { new Ring(y, 0.245f), new Ring(y + 0.05f, 0.25f) }, true); s.AtFeet(); }
            void Banner(float a, float from, float length, Ink cloth, Ink sign)
            {
                var turn = Quaternion.LookRotation(On(a, 1));
                float r = edge + 0.63f;
                s.Rod(On(a, edge - 0.4f, from + 0.5f), On(a, r + 0.12f, from + 0.2f), 0.04f, 0.04f, Ink.Bark, 6);
                s.Rod(On(a, r, from + 0.2f) + turn * V(-0.75f, 0, 0), On(a, r, from + 0.2f) + turn * V(0.75f, 0, 0), 0.035f, 0.035f, Ink.Bark, 6);
                for (int i = 0; i < 6; i++) // hangs in soft folds
                    s.Box(On(a, r + 0.05f * Mathf.Sin(i * 1.3f + a), from + 0.2f - length * (i + 0.5f) / 6), V(1.3f - i * 0.03f, length / 6 + 0.02f, 0.025f), cloth, turn * Quaternion.Euler(Mathf.Cos(i * 1.3f + a) * 2.5f, 0, 0), (i % 2) * 0.05f);
                s.Box(On(a, r + 0.09f, from - length * 0.42f), V(0.52f, 0.52f, 0.05f), sign, turn * Quaternion.Euler(0, 0, 45));
                foreach (float x in new[] { -0.36f, 0.36f }) s.Box(On(a, r + 0.02f, from + 0.2f - length - 0.2f) + turn * V(x, 0, 0), V(0.45f, 0.5f, 0.025f), cloth, turn * Quaternion.Euler(0, 0, x * 40));
            }
            if (!full)
            {
                float r = edge - 1.1f;
                Brazier(V(-r * 0.45f, 0, -r * 0.3f));
                Crate(On(200, r * 0.95f), 12, 0.6f);
                Keg(On(228, r * 0.95f));
                Banner(100, -0.3f, 4.6f, Ink.Crimson, Ink.Gold);
                Banner(290, -0.3f, 4.2f, Ink.DeepBlue, Ink.White);
                return s.Finish("Gate Tower", null);
            }
            Brazier(On(60, 5.3f));
            Crate(On(326, 6.2f), 20, 0.75f); Crate(On(332, 5.5f), 51, 0.55f); Crate(On(325.5f, 6.2f, 0.75f), 60, 0.45f);
            Keg(On(242, 6.35f)); Keg(On(237, 6.1f)); Keg(On(239.5f, 5.7f));
            // Spears in a rack.
            var rack = Quaternion.LookRotation(-On(182, 1));
            Vector3 at_ = On(182, 6.95f);
            foreach (float y in new[] { 0.5f, 1.15f }) s.Box(at_ + Vector3.up * y, V(1.5f, 0.08f, 0.1f), Ink.Bark, rack);
            for (int i = 0; i < 6; i++) { Vector3 foot = at_ + rack * V(-0.62f + i * 0.25f, 0, 0.12f), tip = at_ + rack * V(-0.6f + i * 0.24f, 1.95f + i % 2 * 0.12f, -0.06f); s.Rod(foot, tip, 0.017f, 0.015f, Ink.Wood, 5); s.Rod(tip, tip + (tip - foot).normalized * 0.24f, 0.035f, 0.002f, Ink.Steel, 4); }
            // The bell under its little roof.
            var frame = Quaternion.LookRotation(On(20, 1));
            Vector3 bell = On(20, 6.3f);
            foreach (float x in new[] { -0.5f, 0.5f }) s.Box(bell + frame * V(x, 1.15f, 0), V(0.13f, 2.3f, 0.13f), Ink.Bark, frame);
            s.Box(bell + Vector3.up * 2.25f, V(1.3f, 0.13f, 0.14f), Ink.Umber, frame);
            foreach (int side in new[] { -1, 1 }) s.Box(bell + frame * V(0, 2.52f, side * 0.24f), V(1.5f, 0.05f, 0.62f), Ink.Umber, frame * Quaternion.Euler(side * 33, 0, 0), 0.04f);
            s.At(bell + Vector3.up * 1.62f);
            s.Loft(12, Ink.Gold, new[] { new Ring(0, 0.27f), new Ring(0.06f, 0.22f), new Ring(0.25f, 0.17f), new Ring(0.42f, 0.13f), new Ring(0.5f, 0.03f) }, true);
            s.AtFeet();
            s.Rod(bell + Vector3.up * 1.62f, bell + frame * V(0, 0.95f, -0.12f), 0.012f, 0.012f, Ink.Rope, 5);
            // The spyglass on three legs.
            Vector3 glass = On(285, 6.55f) + Vector3.up * 1.32f, outward = On(285, 1);
            for (int i = 0; i < 3; i++) s.Rod(glass, V(glass.x, 0, glass.z) + Quaternion.Euler(0, i * 120 + 20, 0) * V(0, 0, 0.42f), 0.022f, 0.026f, Ink.Wood, 5);
            Vector3 eye = glass - outward * 0.4f + Vector3.up * 0.1f, far = glass + outward * 0.55f - Vector3.up * 0.06f;
            s.Rod(eye, glass + outward * 0.05f, 0.032f, 0.045f, Ink.Gold, 8); s.Rod(glass, far, 0.05f, 0.062f, Ink.Leather, 8); s.Rod(far, far + outward * 0.05f, 0.07f, 0.07f, Ink.Gold, 8);
            // A stool with a game that never ends, and somebody's cloak over the wall.
            s.Box(On(305, 5.1f, 0.4f), V(0.62f, 0.05f, 0.62f), Ink.Wood, Quaternion.Euler(0, 15, 0)); s.Rod(On(305, 5.1f), On(305, 5.1f, 0.4f), 0.16f, 0.12f, Ink.Bark, 7);
            for (int i = 0; i < 7; i++) s.Ball(On(305, 5.1f, 0.44f) + V((i % 3 - 1) * 0.14f, 0, (i / 3 - 1) * 0.15f), Vector3.one * 0.028f, i % 2 == 0 ? Ink.White : Ink.Crimson, -90, 5, 3);
            Banner(270, -0.4f, 8.5f, Ink.Crimson, Ink.Gold); Banner(226, -0.4f, 7, Ink.DeepBlue, Ink.Gold); Banner(314, -0.4f, 7, Ink.DeepBlue, Ink.Gold); Banner(97, -0.4f, 6.5f, Ink.Crimson, Ink.Gold);
            return s.Finish("Gate Round Top", null);
        }

        /// Windows with light behind them all the way up the shaft, and lanterns along the stair.
        static Mesh RoundLights(bool full)
        {
            var s = new Shape(true);
            void Window(float a, float y)
            {
                var turn = Quaternion.LookRotation(Around(a, 1, 0) - Hub);
                Vector3 at = Around(a, Shaft + 0.03f, y - Roof) - Hub;
                foreach (float x in new[] { -0.17f, 0.17f }) foreach (float up in new[] { -0.3f, 0.3f }) s.Box(at + turn * V(x, up, 0), V(0.29f, 0.54f, 0.05f), Ink.Gold, turn, -0.15f + Mathf.Repeat(a + y * 3, 5) * 0.03f);
            }
            foreach (var (a, y) in new[] { (300f, 8.5f), (244f, 14.2f), (296f, 20.4f), (252f, 25.6f), (188f, 19f), (60f, 9.2f), (112f, 14.4f), (76f, 18.6f), (150f, 22.5f), (140f, 8.6f) }) Window(a, y);
            for (int i = 0; i < 5; i++)
            {
                float t = 0.06f + i * 0.22f, a = Mathf.Lerp(StairFrom, StairTo, t);
                Vector3 at = Around(a, 8.12f, Mathf.Lerp(Floor, Roof, t) + 2.1f - Roof) - Hub;
                s.Ball(at, V(0.1f, 0.14f, 0.1f), i % 3 == 0 ? Ink.Gold : i % 3 == 1 ? Ink.Crimson : Ink.Blond, -90, 7, 5, -0.05f);
            }
            return s.Finish("Gate Round Lights", null);
        }
    }
}
