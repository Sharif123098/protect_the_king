using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// The three places where the castle feasts, the people for them, and coloured lanterns wherever it was dark.
    static partial class GateBuilder
    {
        static readonly Ink[][] tones =
        {
            new[] { Ink.Gold, Ink.Crimson, Ink.Blue, Ink.Gold, Ink.Moss }, // the upper yard
            new[] { Ink.Crimson, Ink.Gold, Ink.Crimson, Ink.Blond }, // by the gate
            new[] { Ink.Violet, Ink.Blue, Ink.Gold, Ink.Violet } // the quiet end
        };
        static Color Glow(Ink ink) => ink == Ink.Crimson ? new Color(1, 0.22f, 0.13f) : ink == Ink.Blue ? new Color(0.25f, 0.5f, 1) : ink == Ink.Violet ? new Color(0.68f, 0.3f, 1) : ink == Ink.Moss ? new Color(0.4f, 1, 0.35f) : new Color(1, 0.62f, 0.24f);

        /// Where the feet of all of them will be, to try whether a place is good.
        static readonly Vector2[] needs =
        {
            new Vector2(0, 0), new Vector2(1.6f, 0), new Vector2(-1.6f, 0), new Vector2(0, 1.6f), new Vector2(0, -1.6f), new Vector2(3.1f, 0), new Vector2(-3.1f, 0), new Vector2(0, 3.1f), new Vector2(0, -3.1f), new Vector2(2.2f, 2.2f), new Vector2(-2.2f, -2.2f),
            new Vector2(-4.75f, -1.9f), new Vector2(4.75f, -1.2f), new Vector2(3.4f, -4.6f), new Vector2(-1.7f, 6.4f), new Vector2(1.8f, 6.6f), new Vector2(-4.7f, 2.4f), new Vector2(4.9f, 3.1f), new Vector2(-6.4f, -1), new Vector2(5.6f, 0.9f),
            new Vector2(-6.2f, -4.2f), new Vector2(4.8f, -3.6f), new Vector2(6.5f, -3.6f), new Vector2(5.6f, 5.6f), new Vector2(-7, 3), new Vector2(0, -7), new Vector2(7, -1)
        };

        static float Land(Vector3 at) => Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y;

        static void Feast(Transform escort)
        {
            var on = new GameObject("Feast").transform;
            on.SetParent(root, false);
            var road = EscortGround.PathOnGround().Take(Main).ToArray();
            var places = new List<Vector3>(); var colours = new List<Color>(); var strengths = new List<float>();
            var sites = new List<Transform>(); var rounds = new List<NavMeshObstacle>();
            var shine = Shine();
            foreach (var (x, z) in new[] { (57f, 154f), (-37f, 60f), (1f, 136f) })
            {
                int which = sites.Count;
                // The best spot near by: free, level, off the road.
                Vector3 best = Vector3.zero; float yaw = 0, least = 1e9f;
                for (int i = 0; i < 700; i++)
                {
                    float a = i * 2.399963f, r = 0.3f * Mathf.Sqrt(i), turn = i * 47 % 360;
                    Vector3 at = root.TransformPoint(x + Mathf.Cos(a) * r, 0, z + Mathf.Sin(a) * r);
                    float bad = r * 0.12f + Bad(at, turn, road);
                    if (bad < least) { least = bad; best = at; yaw = turn; }
                }
                best.y = Land(best);
                var site = new GameObject("Site " + "ABC"[which]).transform;
                site.SetParent(on, false);
                site.SetPositionAndRotation(best, Quaternion.Euler(0, yaw, 0));
                told.Append(", feast ").Append("ABC"[which]).Append(' ').Append(root.InverseTransformPoint(best).ToString("0")).Append(" bad ").Append(least.ToString("0.0"));
                var hang = new List<(Vector3 at, Ink ink)>();
                Thing("Place", "Gate Feast " + "ABC"[which], () => FeastPlace(site, which, hang), site, Vector3.zero);
                Thing("Lanterns", "Gate Feast Lights " + "ABC"[which], () => Lanterns(hang), site, Vector3.zero, shine);
                FeastWalls(site);
                // Two real colours for each place: its own over the dancers, another at the stage.
                places.Add(site.TransformPoint(0.3f, 3.6f, -0.8f)); colours.Add(new Color(1, 0.62f, 0.28f)); strengths.Add(2.4f);
                places.Add(site.TransformPoint(-3.2f, 3, 5.2f)); colours.Add(Glow(tones[which][1])); strengths.Add(1.7f);
                places.Add(site.TransformPoint(5.2f, 2.8f, -4.6f)); colours.Add(Glow(tones[which][which == 0 ? 2 : 0])); strengths.Add(1.7f);
                var ring = new GameObject("Dance Floor").AddComponent<NavMeshObstacle>();
                ring.transform.SetParent(site, false);
                ring.shape = NavMeshObstacleShape.Capsule; ring.radius = 5.4f; ring.height = 3; ring.center = V(0, 1, 0); ring.carving = true; ring.enabled = false;
                sites.Add(site); rounds.Add(ring);
            }

            // The people.
            var folk = new List<Figure>(); var parts = new List<Revels.Part>(); var numbers = new List<int>();
            void Add(string name, Role role, int which, Revels.Part part, int number)
            {
                var man = Man(name, role, Duty.Shield, which, on, V(folk.Count, 0, 0), Vector3.forward);
                var figure = man.GetComponent<Figure>();
                Equip(figure, part);
                man.SetActive(false);
                folk.Add(figure); parts.Add(part); numbers.Add(number);
            }
            var pairs = new[] { (Role.Peasant, 1), (Role.Villager, 2), (Role.Peasant, 3), (Role.Worker, 4), (Role.Peasant, 5), (Role.Villager, 6) };
            for (int i = 0; i < pairs.Length; i++) Add("Dancer " + (i + 1), pairs[i].Item1, pairs[i].Item2, Revels.Part.Ring, i);
            Add("Dancing Man", Role.Villager, 8, Revels.Part.Lead, 0); Add("Dancing Woman", Role.Peasant, 7, Revels.Part.Lady, 0);
            Add("Dancing Man 2", Role.Worker, 9, Revels.Part.Lead, 1); Add("Dancing Woman 2", Role.Peasant, 10, Revels.Part.Lady, 1);
            Add("Jumper", Role.Villager, 11, Revels.Part.Jig, 0);
            Add("Fiddler", Role.Villager, 12, Revels.Part.Fiddle, 0); Add("Drummer", Role.Worker, 13, Revels.Part.Drum, 0); Add("Flute Player", Role.Peasant, 14, Revels.Part.Flute, 0); Add("Lute Player", Role.Villager, 15, Revels.Part.Lute, 0);
            Add("Clapper", Role.Peasant, 16, Revels.Part.Clap, 0); Add("Clapper 2", Role.Worker, 17, Revels.Part.Clap, 1);
            Add("Laughing Man", Role.Villager, 18, Revels.Part.Laugh, 0); Add("Drinker", Role.Worker, 19, Revels.Part.Drink, 0); Add("Drinker 2", Role.Villager, 20, Revels.Part.Drink, 1);
            Add("Running Child", Role.Child, 1, Revels.Part.Run, 0); Add("Running Child 2", Role.Child, 2, Revels.Part.Run, 1);
            Add("Old Berthold", Role.Elder, 3, Revels.Part.Tell, 0);
            for (int i = 0; i < 3; i++) Add("Listening Child " + (i + 1), Role.Child, 3 + i, Revels.Part.Listen, i);
            Add("Young Man", Role.Villager, 21, Revels.Part.LoverL, 0); Add("Girl", Role.Peasant, 22, Revels.Part.LoverR, 0);
            Add("Dice Player", Role.Worker, 23, Revels.Part.Dice, 0); Add("Dice Player 2", Role.Villager, 24, Revels.Part.Dice, 1);
            if (!Figure.Meshes.TryGetValue("Gate Mug", out var mug) || mug == null) Figure.Meshes["Gate Mug"] = mug = Mug();
            on.gameObject.AddComponent<Revels>().Assign(folk.ToArray(), parts.ToArray(), numbers.ToArray(), sites.ToArray(), rounds.ToArray(), mug);

            Corners(on, sites, road, places, colours, strengths, shine);
            var lamps = new Light[4];
            for (int i = 0; i < lamps.Length; i++)
            {
                var lamp = lamps[i] = new GameObject("Lantern Light").AddComponent<Light>();
                lamp.transform.SetParent(on, false);
                lamp.type = LightType.Point; lamp.shadows = LightShadows.None; lamp.range = 12; lamp.intensity = 0; lamp.enabled = false;
            }
            on.gameObject.AddComponent<CastleLanterns>().Assign(places.ToArray(), colours.ToArray(), strengths.ToArray(), lamps);
            on.gameObject.AddComponent<CastleGlow>().Assign(WorldLayout.CastleOutline);
        }

        static float Bad(Vector3 at, float yaw, Vector3[] road)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            float bad = 0, level = Land(at);
            foreach (var one in needs)
            {
                Vector3 p = at + turn * V(one.x, 0, one.y);
                p.y = Land(p);
                bad += Mathf.Max(0, Mathf.Abs(p.y - level) - 0.12f) * 3;
                if (!NavMesh.SamplePosition(p, out var hit, 0.6f, NavMesh.AllAreas) || Walker.Flat(hit.position - p).sqrMagnitude > 0.05f) bad += 3;
                if (Physics.CheckCapsule(p + Vector3.up * 0.75f, p + Vector3.up * 1.7f, 0.45f, ~0, QueryTriggerInteraction.Ignore)) bad += 3;
            }
            foreach (var one in road) if (Walker.Flat(one - at).sqrMagnitude < 11 * 11) bad += 4;
            return bad;
        }

        static void FeastWalls(Transform site)
        {
            var walls = new GameObject("Walls").transform;
            walls.SetParent(site, false);
            void Solid(float x, float z, Vector3 size, float yaw = 0) { float y = Land(site.TransformPoint(x, 0, z)) - site.position.y; Wall(walls, V(x, y + size.y / 2, z), size, Quaternion.Euler(0, yaw, 0)); }
            Solid(0, 0, V(0.3f, 4, 0.3f));
            Wall(walls, V(0.1f, Revels.StageHigh - 0.5f, 6.7f), V(5.4f, 1, 2.2f));
            Solid(5.5f, 5.6f, V(0.9f, 1.1f, 0.9f));
            Solid(5.7f, -3.6f, V(0.75f, 0.75f, 0.75f));
            Solid(-6.6f, -4.45f, V(1.8f, 0.5f, 0.45f), 50 + 180);
        }

        /// The pole with its strings of lanterns, stage, benches, barrel, dice table. Seen from the middle of the place; every piece stands on the ground below it.
        static Mesh FeastPlace(Transform site, int which, List<(Vector3, Ink)> hang)
        {
            var s = new Shape(true);
            var tone = tones[which];
            int n = which * 5 + 2, lit = 0;
            float G(float x, float z) => Land(site.TransformPoint(x, 0, z)) - site.position.y;
            Vector3 On(float x, float z, float y = 0) => V(x, G(x, z) + y, z);
            // The pole, with ribbons wound round it.
            s.Rod(On(0, 0, -0.3f), V(0, 4.7f, 0), 0.11f, 0.08f, Ink.Wood, 8);
            for (int i = 0; i < 22; i++) s.Box(V(0, 0.7f + i * 0.17f, 0), V(0.225f, 0.07f, 0.225f), tone[i % tone.Length], Quaternion.Euler(12, i * 34, 0));
            s.Ball(V(0, 4.78f, 0), V(0.16f, 0.16f, 0.16f), Ink.Gold, -90, 8, 5);
            var wreath = V(0, 4.25f, 0);
            for (int i = 0; i < 12; i++) s.Ball(wreath + Quaternion.Euler(0, i * 30, 0) * V(0, i % 2 * 0.04f, 0.42f), V(0.13f, 0.09f, 0.13f), i % 4 == 0 ? Ink.Crimson : i % 4 == 2 ? Ink.Gold : Ink.Moss, -90, 5, 3, Odd(i));
            // Poles around, no two at the same distance.
            float[] angles = { 30, 79, 121, 168, 216, 264, 324 };
            for (int i = 0; i < angles.Length; i++)
            {
                float a = angles[i] + Odd(i + which * 3) * 120, r = 7.7f + Odd(i * 3 + which) * 9;
                Vector3 foot = On(Mathf.Sin(a * Mathf.Deg2Rad) * r, Mathf.Cos(a * Mathf.Deg2Rad) * r, -0.3f), top = foot + V(Odd(i) * 2, 3.35f + Odd(i + 4) * 4, Odd(i + 2) * 2);
                s.Rod(foot, top, 0.075f, 0.055f, Ink.Bark, 6);
                Vector3 from = wreath, to = top - Vector3.up * 0.1f, before = from;
                const int bits = 12;
                for (int k = 1; k <= bits; k++)
                {
                    float t = k / (float)bits;
                    Vector3 at = Vector3.Lerp(from, to, t) - Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.62f);
                    s.Rod(before, at, 0.012f, 0.012f, Ink.Rope, 4);
                    if (k % 3 == 0 && k < bits) hang.Add((at - Vector3.up * 0.2f, tone[(lit++ * 2 + i) % tone.Length]));
                    else if (k > 1 && k < bits) // a pennant
                    {
                        Vector3 way = (at - before).normalized;
                        var turn = Quaternion.LookRotation(Vector3.Cross(way, Vector3.up).normalized);
                        Ink cloth = tone[(k + i) % tone.Length];
                        s.Box(at - Vector3.up * 0.07f, V(0.2f, 0.13f, 0.014f), cloth, turn); s.Box(at - Vector3.up * 0.2f, V(0.12f, 0.14f, 0.013f), cloth, turn, Odd(k));
                    }
                    before = at;
                }
            }
            // The stage: boards on trestles.
            float high = Revels.StageHigh;
            for (int i = 0; i < 22; i++) s.Box(V(-2.52f + i * 0.25f, high - 0.03f, 6.7f), V(0.235f, 0.06f, 2.15f + Odd(i) * 1.5f), Plank(n++), null, Odd(n));
            foreach (float x in new[] { -2.4f, 0.1f, 2.6f }) { s.Box(V(x, high - 0.12f, 6.7f), V(0.14f, 0.13f, 2.05f), Ink.Bark); foreach (float z in new[] { 5.75f, 7.6f }) { float low = G(x, z) - 0.15f; s.Box(V(x, (low + high) / 2 - 0.1f, z), V(0.16f, Mathf.Max(0.1f, high - low), 0.16f), Ink.Umber); } }
            s.Box(V(0.1f, high - 0.2f, 5.63f), V(5.2f, 0.26f, 0.03f), tone[1], null, 0.02f);
            // A log for the listeners, a bench for two.
            s.Rod(On(-1.55f, 3.44f, 0.12f), On(1.5f, 3.42f, 0.13f), 0.17f, 0.15f, Ink.Bark, 8);
            var bench = Quaternion.Euler(0, 50, 0);
            Vector3 mid = On(-6.6f, -4.45f);
            s.Box(mid + Vector3.up * 0.42f, V(1.7f, 0.07f, 0.4f), Ink.Wood, bench);
            foreach (float x in new[] { -0.65f, 0.65f }) s.Box(mid + bench * V(x, 0.2f, 0), V(0.09f, 0.42f, 0.34f), Ink.Bark, bench);
            // The barrel with cider and mugs.
            void Keg(Vector3 at, float size) { s.At(at); s.Loft(12, Ink.Wood, new[] { new Ring(0, 0.27f * size), new Ring(0.25f * size, 0.36f * size), new Ring(0.55f * size, 0.37f * size), new Ring(0.92f * size, 0.27f * size), new Ring(0.92f * size, 0.02f) }); foreach (float y in new[] { 0.17f, 0.7f }) s.Loft(12, Ink.Iron, new[] { new Ring(y * size, 0.345f * size), new Ring((y + 0.06f) * size, 0.355f * size) }, true); s.AtFeet(); }
            Vector3 cider = On(5.5f, 5.6f);
            Keg(cider, 1.1f); Keg(On(6.3f, 5.9f), 0.8f); Keg(On(5.9f, 6.5f), 0.95f);
            for (int i = 0; i < 4; i++) Cup(s, cider + V(Mathf.Cos(i * 1.9f) * 0.17f, 1.02f, Mathf.Sin(i * 1.9f) * 0.17f), Quaternion.Euler(-90, i * 80, 0));
            // Where the dice fall.
            Vector3 table = On(5.7f, -3.6f);
            Keg(table, 0.76f); s.Box(table + Vector3.up * 0.72f, V(0.85f, 0.05f, 0.85f), Ink.Wood, Quaternion.Euler(0, 17, 0));
            foreach (var (dx, dz) in new[] { (0.1f, 0.05f), (-0.08f, 0.12f), (0.02f, -0.1f) }) s.Box(table + V(dx, 0.765f, dz), V(0.04f, 0.04f, 0.04f), Ink.White, Quaternion.Euler(0, dx * 900, 0));
            Cup(s, table + V(-0.25f, 0.75f, -0.22f), Quaternion.Euler(-90, 30, 0)); Cup(s, table + V(0.28f, 0.75f, 0.2f), Quaternion.Euler(-90, 200, 0));
            foreach (float x in new[] { 4.43f, 6.97f }) s.Rod(On(x, -3.6f, -0.05f), On(x, -3.6f, 0.43f), 0.2f, 0.17f, Ink.Bark, 8);
            return s.Finish("Gate Feast", null);
        }

        static void Cup(Shape s, Vector3 at, Quaternion turn)
        {
            // Its opening looks along z.
            s.Rod(at, at + turn * V(0, 0, 0.13f), 0.05f, 0.046f, Ink.Wood, 8);
            s.Rod(at + turn * V(0, 0, 0.131f), at + turn * V(0, 0, 0.142f), 0.046f, 0.03f, Ink.White, 8);
            foreach (float z in new[] { 0.025f, 0.1f }) s.Rod(at + turn * V(0, 0, z - 0.008f), at + turn * V(0, 0, z + 0.008f), 0.054f, 0.052f, Ink.Iron, 8);
            s.Box(at + turn * V(0, 0.075f, 0.065f), V(0.02f, 0.02f, 0.085f), Ink.Wood, turn);
            foreach (float z in new[] { 0.027f, 0.103f }) s.Box(at + turn * V(0, 0.058f, z), V(0.02f, 0.045f, 0.018f), Ink.Wood, turn);
        }

        /// Held by its handle: the hand is at 0.
        static Mesh Mug() { var s = new Shape(true); Cup(s, V(0, -0.08f, -0.065f), Quaternion.identity); return s.Finish("Gate Mug", null); }

        static Mesh Lanterns(List<(Vector3 at, Ink ink)> hang)
        {
            var s = new Shape(true);
            foreach (var (at, ink) in hang) s.Ball(at, V(0.105f, 0.145f, 0.105f), ink, -90, 7, 5, ink == Ink.Gold ? -0.05f : 0.05f);
            return s.Finish("Gate Lanterns", null);
        }

        // ---------------------------------------------------------------- What they play on

        static void Equip(Figure man, Revels.Part part)
        {
            void Fit(string key, System.Func<Mesh> draw, int bone, Vector3 at, Quaternion turn)
            {
                if (!Figure.Meshes.TryGetValue(key, out var mesh) || mesh == null) { mesh = draw(); mesh.name = key; Figure.Meshes[key] = mesh; }
                man.Fit(mesh, looks[0], bone, at, turn);
            }
            Vector3 fist = V(0, -Bone.Grip, 0);
            switch (part)
            {
                case Revels.Part.Fiddle:
                    Fit("Gate Fiddle", Fiddle, Bone.Chest, FigureMotion.FiddleAt, Quaternion.LookRotation(FigureMotion.FiddleWay, Vector3.up));
                    Fit("Gate Bow", () => { var s = new Shape(true); s.Rod(V(0, 0, -0.05f), V(0, 0, 0.58f), 0.009f, 0.006f, Ink.Umber, 5); s.Box(V(0, -0.022f, 0.27f), V(0.006f, 0.003f, 0.56f), Ink.White); s.Box(V(0, -0.012f, 0), V(0.012f, 0.022f, 0.04f), Ink.Black); return s.Finish("Gate Bow", null); }, Bone.HandR, fist, Quaternion.identity);
                    break;
                case Revels.Part.Drum: Fit("Gate Drum", Drum, Bone.Chest, FigureMotion.DrumAt, Quaternion.identity); break;
                case Revels.Part.Flute: Fit("Gate Flute", () => { var s = new Shape(true); s.Rod(V(0, 0, -0.33f), V(0, 0, 0.1f), 0.013f, 0.016f, Ink.Wood, 7); foreach (float z in new[] { -0.3f, 0.09f }) s.Rod(V(0, 0, z - 0.01f), V(0, 0, z + 0.01f), 0.019f, 0.019f, Ink.Bone, 7); return s.Finish("Gate Flute", null); }, Bone.HandR, fist, Quaternion.identity); break;
                case Revels.Part.Lute: Fit("Gate Lute", Lute, Bone.Chest, FigureMotion.LuteAt, Quaternion.LookRotation(FigureMotion.LuteWay, Vector3.forward)); break;
                case Revels.Part.Drink: Fit("Gate Mug", Mug, Bone.HandR, fist, Quaternion.identity); break;
            }
        }

        /// Neck along z, strings upwards; 0 is the end at the shoulder.
        static Mesh Fiddle()
        {
            var s = new Shape(true);
            s.Ball(V(0, 0, 0.09f), V(0.1f, 0.03f, 0.095f), Ink.Umber, -90, 10, 5); s.Ball(V(0, 0, 0.25f), V(0.082f, 0.029f, 0.085f), Ink.Umber, -90, 10, 5); s.Box(V(0, 0, 0.17f), V(0.105f, 0.045f, 0.12f), Ink.Umber);
            s.Box(V(0, 0.027f, 0.42f), V(0.026f, 0.02f, 0.3f), Ink.Black); s.Box(V(0, 0.04f, 0.2f), V(0.05f, 0.03f, 0.008f), Ink.Wood); s.Ball(V(0, 0.02f, 0.59f), V(0.02f, 0.025f, 0.03f), Ink.Umber, -90, 6, 4);
            for (int i = 0; i < 2; i++) s.Box(V(i * 0.012f - 0.006f, 0.046f, 0.33f), V(0.003f, 0.002f, 0.44f), Ink.White);
            foreach (float x in new[] { -0.03f, 0.03f }) s.Rod(V(-x, 0.022f, 0.56f), V(x, 0.022f, 0.56f), 0.006f, 0.006f, Ink.Black, 4);
            return s.Finish("Gate Fiddle", null);
        }

        static Mesh Drum()
        {
            var s = new Shape(true);
            s.Rod(V(0, -0.16f, 0), V(0, 0.1f, 0), 0.165f, 0.165f, Ink.Crimson, 14); s.Rod(V(0, 0.1f, 0), V(0, 0.112f, 0), 0.158f, 0.156f, Ink.Bone, 14);
            foreach (float y in new[] { -0.15f, 0.085f }) s.Rod(V(0, y - 0.018f, 0), V(0, y + 0.018f, 0), 0.176f, 0.176f, Ink.Wood, 14);
            for (int i = 0; i < 10; i++) s.Rod(Quaternion.Euler(0, i * 36, 0) * V(0, 0.07f, 0.172f), Quaternion.Euler(0, i * 36 + 18, 0) * V(0, -0.14f, 0.172f), 0.006f, 0.006f, Ink.Rope, 4);
            foreach (float x in new[] { -1f, 1 }) s.Rod(V(0.15f * x, 0.09f, -0.06f), V(0.14f * x, 0.44f, -0.3f), 0.013f, 0.013f, Ink.Leather, 4); // the strap over the shoulders
            return s.Finish("Gate Drum", null);
        }

        /// Neck along z, the strings on the side of y; 0 is the middle of its belly.
        static Mesh Lute()
        {
            var s = new Shape(true);
            s.Ball(V(0, -0.03f, 0), V(0.135f, 0.085f, 0.18f), Ink.Wood, -90, 12, 6); s.Box(V(0, 0.045f, 0), V(0.2f, 0.012f, 0.26f), Ink.Blond);
            s.Rod(V(0, 0.05f, 0.03f), V(0, 0.056f, 0.03f), 0.042f, 0.042f, Ink.Black, 10); s.Box(V(0, 0.03f, 0.36f), V(0.045f, 0.03f, 0.42f), Ink.Umber); s.Box(V(0, 0, 0.6f), V(0.055f, 0.022f, 0.14f), Ink.Umber, Quaternion.Euler(50, 0, 0));
            for (int i = 0; i < 3; i++) s.Box(V(i * 0.012f - 0.012f, 0.061f, 0.22f), V(0.003f, 0.002f, 0.62f), Ink.White);
            s.Box(V(0, 0.055f, -0.09f), V(0.09f, 0.014f, 0.014f), Ink.Black);
            return s.Finish("Gate Lute", null);
        }

        // ---------------------------------------------------------------- Dark corners

        /// A lantern of its own colour wherever the next light was far away, always beside a wall, with something that belongs there.
        static void Corners(Transform on, List<Transform> sites, Vector3[] road, List<Vector3> places, List<Color> colours, List<float> strengths, Material shine)
        {
            var lit = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.type == LightType.Point && l.range > 5 && !l.transform.IsChildOf(on)).Select(l => l.transform.position).Where(p => WorldLayout.CastleDistance(p.x, p.z) < 10).ToList();
            foreach (var one in sites) lit.Add(one.position + Vector3.up);
            var free = new List<(Vector3 at, float yaw)>();
            float left = WorldLayout.CastleOutline.Min(p => p.x), right = WorldLayout.CastleOutline.Max(p => p.x), low = WorldLayout.CastleOutline.Min(p => p.y), high = WorldLayout.CastleOutline.Max(p => p.y);
            for (float x = left; x < right; x += 2.3f)
                for (float z = low; z < high; z += 2.3f)
                {
                    Vector3 at = V(x + Mathf.PerlinNoise(x * 0.37f, z * 0.41f) * 2, 0, z + Mathf.PerlinNoise(z * 0.33f, x * 0.29f) * 2);
                    if (WorldLayout.CastleDistance(at.x, at.z) > -2.5f) continue;
                    at.y = Land(at);
                    if (!NavMesh.SamplePosition(at, out var hit, 0.5f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - at.y) > 0.4f || Physics.CheckSphere(at + Vector3.up * 0.95f, 0.5f, ~0, QueryTriggerInteraction.Ignore) || road.Any(p => Walker.Flat(p - at).sqrMagnitude < 36) || sites.Any(s => Walker.Flat(s.position - at).sqrMagnitude < 100)) continue;
                    // A wall near by, and the lantern looks away from it.
                    float near = 2.3f, yaw = -1;
                    for (int k = 0; k < 8; k++) if (Physics.Raycast(at + Vector3.up, Quaternion.Euler(0, k * 45, 0) * Vector3.forward, out var wall, near, ~0, QueryTriggerInteraction.Ignore)) { near = wall.distance; yaw = Mathf.Atan2(wall.normal.x, wall.normal.z) * Mathf.Rad2Deg; }
                    if (yaw >= 0 || near < 2.3f) free.Add((at, yaw));
                }
            var signs = new[] { Ink.Gold, Ink.Crimson, Ink.Blue, Ink.Moss, Ink.Violet };
            int count = 0;
            for (; count < 34 && free.Count > 0; count++)
            {
                var best = free.OrderByDescending(f => lit.Min(l => Walker.Flat(l - f.at).sqrMagnitude)).First();
                if (lit.Min(l => Walker.Flat(l - best.at).sqrMagnitude) < 10 * 10) break;
                lit.Add(best.at);
                // Neighbours like the same colours, but not always.
                float area = Mathf.PerlinNoise(best.at.x * 0.017f + 3, best.at.z * 0.017f + 9);
                int tone = (Mathf.FloorToInt(area * 11) + (count % 4 == 3 ? 2 : 0)) % signs.Length, kind = count * 7 % 4;
                var spot = new GameObject("Lantern Corner").transform;
                spot.SetParent(on, true);
                spot.SetPositionAndRotation(best.at, Quaternion.Euler(0, best.yaw + Odd(count) * 200, 0));
                Thing("Corner", "Gate Corner " + kind, () => Corner(kind), spot, Vector3.zero);
                Thing("Lantern", "Gate Corner Light " + tone, () => { var s = new Shape(true); s.Ball(V(0, 2.13f, 0.42f), V(0.13f, 0.17f, 0.13f), signs[tone], -90, 8, 5, signs[tone] == Ink.Gold ? -0.05f : 0.05f); return s.Finish("Gate Corner Light", null); }, spot, Vector3.zero, shine);
                Wall(spot, V(0, 0.5f, 0), V(kind == 3 ? 0.25f : 0.9f, 1, 0.5f));
                var stop = spot.gameObject.AddComponent<NavMeshObstacle>();
                stop.shape = NavMeshObstacleShape.Box; stop.center = V(0, 0.5f, 0); stop.size = V(1, 1, 0.6f); stop.carving = true;
                places.Add(spot.TransformPoint(0, 2.05f, 0.6f)); colours.Add(Glow(signs[tone])); strengths.Add(1.25f);
            }
            told.Append(", lantern corners ").Append(count).Append(" of ").Append(free.Count).Append(" places, lights before ").Append(lit.Count - count);
        }

        static Mesh Corner(int kind)
        {
            var s = new Shape(true);
            s.Rod(V(0, -0.3f, 0), V(0.02f, 2.55f, 0), 0.06f, 0.05f, Ink.Bark, 6); s.Rod(V(0.01f, 2.42f, -0.05f), V(0, 2.46f, 0.5f), 0.032f, 0.026f, Ink.Wood, 5); s.Rod(V(0.01f, 2.05f, 0.03f), V(0, 2.42f, 0.3f), 0.022f, 0.022f, Ink.Wood, 5);
            s.Rod(V(0, 2.44f, 0.42f), V(0, 2.28f, 0.42f), 0.009f, 0.009f, Ink.Iron, 4); s.Rod(V(0, 2.27f, 0.42f), V(0, 2.31f, 0.42f), 0.08f, 0.02f, Ink.Iron, 7);
            void Keg(Vector3 at, float k) { s.At(at); s.Loft(10, Ink.Wood, new[] { new Ring(0, 0.25f * k), new Ring(0.3f * k, 0.34f * k), new Ring(0.6f * k, 0.33f * k), new Ring(0.86f * k, 0.25f * k), new Ring(0.86f * k, 0.02f) }); foreach (float y in new[] { 0.16f, 0.64f }) s.Loft(10, Ink.Iron, new[] { new Ring(y * k, 0.325f * k), new Ring((y + 0.06f) * k, 0.33f * k) }, true); s.AtFeet(); }
            void Box(Vector3 at, float yaw, float k) { var t = Quaternion.Euler(0, yaw, 0); s.Box(at + Vector3.up * k / 2, Vector3.one * k, Ink.Wood, t); foreach (float y in new[] { 0.07f, 0.93f }) foreach (float x in new[] { -0.47f, 0.47f }) s.Box(at + t * V(0, y * k, x * k), V(1.03f * k, 0.09f * k, 0.09f * k), Ink.Bark, t); }
            if (kind == 0) { Keg(V(0.42f, 0, 0), 1); Keg(V(-0.36f, 0, 0.06f), 0.75f); }
            else if (kind == 1)
            {
                Box(V(-0.38f, 0, 0), 9, 0.6f); Box(V(0.38f, 0, 0.03f), -14, 0.45f); // apples in the lower one
                for (int i = 0; i < 9; i++) s.Ball(V(0.38f + (i % 3 - 1) * 0.12f, 0.47f, 0.03f + (i / 3 - 1) * 0.12f), Vector3.one * 0.062f, i % 3 == 1 ? Ink.Moss : Ink.Crimson, -90, 6, 4, Odd(i));
            }
            else if (kind == 2)
            {
                foreach (float x in new[] { -0.36f, 0.4f }) // flowers in tubs
                {
                    s.At(V(x, 0, 0)); s.Loft(9, Ink.Umber, new[] { new Ring(0, 0.2f), new Ring(0.36f, 0.26f), new Ring(0.36f, 0.22f), new Ring(0.3f, 0.02f) }); s.AtFeet();
                    for (int i = 0; i < 11; i++) { Vector3 way = Quaternion.Euler(0, i * 137, 0) * V(0, 0, 0.05f + i * 0.018f); s.Ball(V(x, 0.42f + i % 3 * 0.07f, 0) + way, V(0.09f, 0.07f, 0.09f), i % 2 == 0 ? Ink.Moss : i % 3 == 0 ? Ink.Gold : x > 0 ? Ink.Crimson : Ink.Violet, -90, 5, 3, Odd(i)); }
                }
            }
            else for (int i = 0; i < 5; i++) s.Box(V(0, 1.75f - i * 0.2f, 0.075f + 0.02f * Mathf.Sin(i * 1.4f)), V(0.5f - i * 0.03f, 0.205f, 0.02f), i == 1 ? Ink.Gold : Ink.Crimson, null, i % 2 * 0.04f); // a small banner on the post
            return s.Finish("Gate Corner", null);
        }
    }
}
