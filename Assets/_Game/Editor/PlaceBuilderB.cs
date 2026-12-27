using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// The border fort, the harbour, and what lights up in the village.
    static partial class PlaceBuilder
    {
        /// A ring of wall and palisade on the last hill before the border, and the tower with the beacon.
        static void Fort(Spot s)
        {
            var p = s.Props;
            const float x = 12, z = 16.5f, top = 7.44f;
            var tower = Kit.Module("Place_BeaconTower", r =>
            {
                var shaft = Kit.Group("Shaft", r);
                CastleBuilder.Tower(shaft, Vector3.zero, false, 2, true);
                shaft.localScale = Vector3.one * 0.62f;
                Shown(Lathe(6, false, (0.42f, 0), (0.24f, 0.5f), (0.2f, 2.6f)), stone, r, Vector3.up * top, Quaternion.identity, Vector3.one);
                // The iron basket with cold wood in it.
                foreach (var (radius, y) in new[] { (0.75f, 2.7f), (1.05f, 3.2f), (1.3f, 3.75f) }) Shown(Lathe(10, true, (radius, -0.05f), (radius, 0.05f)), iron, r, Vector3.up * (top + y), Quaternion.identity, Vector3.one);
                for (int i = 0; i < 10; i++) { var side = Quaternion.Euler(0, i * 36, 0) * Vector3.forward; Beam(r, iron, side * 0.3f + Vector3.up * (top + 2.55f), side * 1.32f + Vector3.up * (top + 3.95f), 0.06f); }
                for (int i = 0; i < 7; i++) Box(r, wood, new Vector3(0, top + 3 + i * 0.12f, 0), new Vector3(0.22f, 0.22f, 1.7f), Quaternion.Euler(Random.Range(-14, 14f), i * 53, 0));
            }, true, 0.006f);
            Kit.Place(tower, s.Root, s.Above(x, z), s.Facing + 20);

            var fire = s.Group("Beacon Fire", x, z, top + 3.5f);
            foreach (var f in new[] { new Vector4(0, 0.9f, 0, 1.7f), new Vector4(0.5f, 0.6f, 0.2f, 1.1f), new Vector4(-0.5f, 0.5f, -0.3f, 1.2f), new Vector4(0.05f, 0.6f, -0.6f, 0.9f) })
                Kit.Flame(fire, fire.position + new Vector3(f.x, f.y, f.z), f.w, f.w > 1.15f ? Tone.Amber : Tone.Ember);
            Alive(fire, "BeaconFire");
            var lit = s.Group("Afterwards", x, z, top + 3.5f);
            fire.SetParent(lit, true);
            Kit.PointLight(lit, lit.position + Vector3.up * 1.6f, 46, 240, Tone.Amber, LampHabit.Gusty);

            Kit.PointLight(s.Lights, s.Above(x - 1.6f, z - 3.6f, top + 1.6f), 14, 12, Tone.Ember, LampHabit.Nervous); // the cold basket against the sky
            Kit.Put("Miscellaneous/torch", s.Props, s.Above(x - 1.4f, z - 3.3f, top - 0.6f), 0, 1.3f);
            Kit.Flame(s.Props, s.Above(x - 1.4f, z - 3.3f, top + 0.65f), 0.18f, Tone.Ember);

            // The ring: stone where the enemy would come, wood towards the road. Gaps where it was stormed.
            const float ring = 23.6f;
            for (int i = 0; i < 25; i++)
            {
                float a = 180 + 14.4f * (i + 0.5f); // from the gate around
                float off = Mathf.Abs(Mathf.DeltaAngle(a, 180));
                if (off < 15) continue;
                var outward = Quaternion.Euler(0, a, 0) * Vector3.forward;
                bool stony = off > 88;
                if (stony)
                {
                    var wall = Kit.Straight("Castle walls/" + (i % 5 == 2 ? "stone_half_wall" : "stone_wall"), p, s.Above(outward.x * ring, outward.z * ring, i % 5 == 2 ? -0.6f : -2.4f), Quaternion.Euler(0, s.Facing + a, 0) * Vector3.right, 1.02f);
                    if (i % 5 == 2) wall.Rotate(0, 0, 3);
                }
                else
                    for (int k = -1; k <= 1; k += 2)
                    {
                        if (off > 60 && off < 75 && k > 0) continue;
                        var fence = Kit.Put(i % 2 == 0 ? "Fences/big_fence" : "Fences/big_fence.001", p, s.Above(outward.x * ring, outward.z * ring, -0.35f) + Quaternion.Euler(0, s.Facing + a, 0) * Vector3.right * (k * 1.45f), s.Facing + a);
                        fence.Rotate(Random.Range(-5, 5f), 0, Random.Range(-3, 3f));
                    }
            }
            foreach (int side in new[] { -1, 1 })
            {
                Box(p, wood, new Vector3(side * 4.7f, 2.4f, -23), new Vector3(0.55f, 5.4f, 0.55f), Quaternion.Euler(0, 0, side * 1.5f));
                Flag(p, new Vector3(side * 5.6f, 0, -21.6f), side * 20, 5.6f);
            }
            Box(p, wood, new Vector3(0, 5.2f, -23), new Vector3(10.6f, 0.45f, 0.5f), Quaternion.Euler(0, 0, 1.5f));

            // Quarters, a shed for horses, tents, and what is left of the stores.
            s.Place("Castle_HouseA", -9.5f, 17.5f, 160);
            var shed = Kit.Module("Place_Shed", r => CastleBuilder.Shed(r, 2));
            Kit.Place(shed, s.Root, s.Above(-17.5f, 1), s.Facing - 90);
            s.Place("LandB_Tent", 18, -3, 70, 1.05f);
            s.Place("LandB_Tent", 15, -13, 20, 1);
            s.Place("Castle_Barrels", -9.5f, -14, 30);
            s.Place("Castle_Goods", 17.4f, 7.6f, -70);
            s.Add("Miscellaneous/rack_for_weapons", -12.6f, 8.6f, 60);
            s.Add("Miscellaneous/rack_for_weapons_small", 8.4f, 19, 185);
            s.Add("Miscellaneous/firewood", 15.6f, 12.4f, 40);
            Flag(p, new Vector3(-3.5f, 0, 19), 8, 7);
            s.Fire(-8, 3.6f, 1.05f);
            s.Fire(14.4f, -8, 0.8f);
            s.Lamp(LampKind.Brazier, Tone.Ember, 6.2f, -20.4f, 0, 1.3f);
            s.Lamp(LampKind.Brazier, Tone.Ember, -6.4f, -20.2f, 0, 1.1f);
            s.Lamp(LampKind.Brazier, Tone.Ember, 6.6f, 12.6f, 0, 1.2f);
            s.Lamp(LampKind.Stump, Tone.Ember, -13.6f, -5, 0, 0.9f);
            s.Lamp(LampKind.Cage, Tone.Ember, -4.6f, 13.4f, 0, 1);
            s.Done("Castellan", new Vector3(7.2f, 0, 0), new Vector3(x, top + 4.4f, z), fire, null, lit);
        }

        static void Flag(Transform parent, Vector3 foot, float yaw, float high)
        {
            var f = new GameObject("Flag").transform;
            f.SetParent(parent, false);
            f.localPosition = foot;
            f.localRotation = Quaternion.Euler(Random.Range(-3, 3f), yaw, Random.Range(-4, 4f));
            Box(f, wood, Vector3.up * high / 2, new Vector3(0.1f, high, 0.1f));
            Box(f, wood, new Vector3(0.5f, high - 0.2f, 0), new Vector3(1.2f, 0.07f, 0.07f));
            Box(f, red, new Vector3(0.55f, high - 1.25f, 0), new Vector3(0.95f, 2, 0.03f), Quaternion.Euler(4, 0, 1));
        }

        // ---------------------------------------------------------------- The harbour

        /// Huts, nets and jetties at the lake, and the great signal lantern for ships that cannot see the shore.
        static void Harbour(Spot s)
        {
            var p = s.Props;
            float water = Lakes[0].Centre.y - s.Floor; // height of the water in the place's own metres
            float Shore(float x) { for (float z = 14; z < 70; z += 0.5f) { var at = s.Flat(x, z); if (WaterDistance(at.x, at.y) < 0) return z; } return 40; }
            void Jetty(float x, float beyond, float wide, float lean)
            {
                float from = 17, to = Shore(x) + beyond, deck = -0.22f;
                Quaternion turn = Quaternion.Euler(0, lean, 0);
                Vector3 On(float side, float z, float y) => new Vector3(x, 0, from) + turn * new Vector3(side, y, z - from);
                for (float z = from; z < to; z += 0.46f)
                {
                    if (Random.value < 0.05f && z > from + 6) continue; // a plank is missing
                    float y = Mathf.Lerp(0.02f, deck, (z - from) / 4) + Random.Range(-0.012f, 0.012f);
                    Box(p, wood, On(Random.Range(-0.06f, 0.06f), z, y), new Vector3(wide + Random.Range(-0.1f, 0.14f), 0.08f, 0.42f), turn * Quaternion.Euler(0, Random.Range(-2.5f, 2.5f), 0));
                }
                foreach (int side in new[] { -1, 1 })
                {
                    Beam(p, wood, On(side * wide * 0.4f, from + 3, deck - 0.16f), On(side * wide * 0.4f, to - 0.2f, deck - 0.16f), 0.18f);
                    for (float z = from + 4; z < to; z += 3.1f + Random.Range(-0.4f, 0.4f))
                    {
                        float high = Random.value < 0.4f ? 1 : 0.35f;
                        Box(p, wood, On(side * (wide / 2 + 0.06f), z, (high - 5) / 2), new Vector3(0.2f, 5 + high, 0.2f), turn * Quaternion.Euler(Random.Range(-3, 3f), 20, Random.Range(-3, 3f)));
                    }
                }
                s.Clear(x, (from + to) / 2, 7);
                RoadLights.Place(LampKind.Hook, Tone.Bog, s.Lights, s.Root.TransformPoint(Quaternion.Euler(0, s.Facing, 0) * On(wide / 2 - 0.25f, to - 1, deck)), s.Facing + 200, 1);
            }
            float left = Shore(-6), right = Shore(7);
            Jetty(-6, 12, 2.6f, -5);
            Jetty(7, 8, 2.1f, 7);
            for (float far = 24; far < Mathf.Max(left, right) + 4; far += 8) s.Clear(1, far, 9); // an open view over the water

            var hull = Hull();
            void Boat(float x, float z, float yaw, float roll, float height)
            {
                var b = new GameObject("Boat").transform;
                b.SetParent(p, false);
                b.localPosition = new Vector3(x, height, z);
                b.localRotation = Quaternion.Euler(0, yaw, roll);
                Shown(hull, wood, b, Vector3.zero, Quaternion.identity, Vector3.one);
                foreach (float at in new[] { -1f, 0.1f, 1.2f }) Box(b, wood, new Vector3(0, 0.26f, at), new Vector3(1.3f, 0.06f, 0.28f));
                Beam(b, wood, new Vector3(-0.3f, 0.36f, -1.6f), new Vector3(0.35f, 0.42f, 1.5f), 0.06f);
            }
            Boat(-8.7f, left + 5, 4, 3, water + 0.12f);
            Boat(-3.2f, left + 8.5f, -14, -4, water + 0.1f);
            Boat(9.6f, right + 5, 12, 5, water + 0.12f);
            Boat(1.5f, right + 11, 63, 2, water + 0.12f);
            Boat(-13.4f, 13.5f, 118, 0, 0.36f);
            var turned = Kit.Group("Turned Boat", p, s.Above(-17.5f, 11, 0.62f)); // keel up, for mending
            turned.localRotation = Quaternion.Euler(0, 32, 176);
            Shown(hull, wood, turned, Vector3.zero, Quaternion.identity, Vector3.one);

            // The signal: a mast with braces and ladder, and a lantern house that turns on it.
            const float x = 12, z = 16.5f, high = 7.2f;
            Beam(p, wood, new Vector3(x, -0.4f, z), new Vector3(x, high, z), 0.42f);
            for (int i = 0; i < 4; i++) { var side = Quaternion.Euler(0, 45 + i * 90, 0) * Vector3.forward; Beam(p, wood, new Vector3(x, -0.2f, z) + side * 2.3f, new Vector3(x, 4.6f, z) + side * 0.15f, 0.22f); }
            for (int i = 0; i < 15; i++) Box(p, wood, new Vector3(x, 0.5f + i * 0.44f, z - 0.42f), new Vector3(0.62f, 0.06f, 0.08f));
            foreach (int side in new[] { -1, 1 }) Beam(p, wood, new Vector3(x + side * 0.32f, 0, z - 0.42f), new Vector3(x + side * 0.32f, high, z - 0.42f), 0.08f);
            Shown(Lathe(8, false, (0.3f, -0.5f), (1.15f, 0), (1.15f, 0.12f), (0, 0.12f)), wood, p, new Vector3(x, high, z), Quaternion.identity, Vector3.one);

            var head = s.Group("Signal", x, z, high + 0.15f);
            for (int i = 0; i < 6; i++) { var side = Quaternion.Euler(0, 30 + i * 60, 0) * Vector3.forward * 0.62f; Beam(head, iron, side, side + Vector3.up * 1.5f, 0.08f); }
            Shown(Lathe(6, true, (0.92f, 0), (0.5f, 0.45f), (0.16f, 0.7f), (0.12f, 1), (0, 1.1f)), bronze, head, Vector3.up * 1.48f, Quaternion.identity, Vector3.one);
            Shown(Lathe(6, false, (0.7f, 0), (0.7f, 0.1f), (0, 0.1f)), iron, head, Vector3.zero, Quaternion.identity, Vector3.one);
            Shown(Lathe(10, true, (0.12f, 0), (0.55f, 0.28f)), bronze, head, new Vector3(0, 0.78f, -0.42f), Quaternion.Euler(90, 0, 0), Vector3.one); // the mirror
            Alive(head, "SignalHead");

            var lit = s.Group("Afterwards", x, z, high + 0.15f);
            Kit.Flame(lit, lit.position + Vector3.up * 0.75f, 0.42f, Tone.Candle);
            Alive(lit, "SignalFlame");
            Kit.PointLight(lit, lit.position + Vector3.up * 0.8f, 26, 60, Tone.Candle, LampHabit.Steady);
            var mount = Kit.Group("Turns", lit, lit.position);
            mount.rotation = lit.rotation;
            var beam = Shown(Beamed(), BeamPaint(), mount, Vector3.up * 0.8f, Quaternion.Euler(3.5f, 0, 0), Vector3.one);
            beam.name = "Beam";
            beam.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var sweep = Kit.Group("Sweep", mount, mount.position + Vector3.up * 0.8f).gameObject.AddComponent<Light>();
            sweep.transform.localRotation = Quaternion.Euler(7, 0, 0);
            sweep.type = LightType.Spot;
            sweep.spotAngle = 24;
            sweep.innerSpotAngle = 10;
            sweep.range = 70;
            sweep.intensity = 900;
            sweep.color = new Color(1, 0.8f, 0.52f);
            sweep.shadows = LightShadows.None;

            Kit.PointLight(s.Lights, s.Above(x - 1, z - 3, high - 0.6f), 12, 9, Tone.Bog, LampHabit.Breathing);
            // Huts, nets that dry, barrels of fish.
            s.Level(-20, -3, 8, 6);
            s.Place("Castle_HouseA", -18.5f, -3, 92);
            s.Level(20, -12, 8, 6);
            s.Place("Castle_HouseA", 19.5f, -11, -70, 0.95f);
            foreach (var n in new[] { new Vector3(-12, 7.5f, 60), new Vector3(-14.5f, 4.6f, 75), new Vector3(17.5f, 5, -80) }) s.Add("Miscellaneous/Windbreaks/windbreak.002", n.x, n.y, n.z);
            s.Place("Castle_Barrels", 17, -1.5f, -40);
            s.Add("Miscellaneous/Barrels/barrel.001", 9.4f, 19, 0);
            s.Add("Miscellaneous/Barrels/barrel.003", 8.5f, 18.3f, 50);
            s.Add("Miscellaneous/basket", 4.7f, 16.4f, 10);
            s.Add("Miscellaneous/Boxes/box.002", -3.4f, 16.6f, 34);
            s.Add("Miscellaneous/basket", -3, 15.2f, 80);
            s.Fire(-8.5f, -8, 0.85f);
            s.Lamp(LampKind.Hook, Tone.Bog, 5, -15, 200, 1.2f);
            s.Lamp(LampKind.Post, Tone.Bog, -5.4f, -17, 20, 1);
            s.Lamp(LampKind.Post, Tone.Candle, 16.2f, 9, 230, 1.2f);
            s.Lamp(LampKind.Hook, Tone.Bog, 1, 17.6f, 180, 1.1f);
            s.Lamp(LampKind.Stump, Tone.Candle, -12.4f, 1, 0, 1);
            var done = s.Done("Harbour mistress", new Vector3(7, 0, 0), new Vector3(x, high + 0.9f, z), mount, null, lit, sweep);
            EditorUtility.SetDirty(done);
        }

        /// A rowing boat, 4.6 m long, seen from both sides.
        static Mesh Hull()
        {
            const int along = 9;
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int skin = 0; skin < 2; skin++)
            {
                int first = points.Count;
                for (int i = 0; i < along; i++)
                {
                    float t = i / (along - 1f) * 2 - 1, wide = 0.78f * Mathf.Pow(1 - Mathf.Pow(Mathf.Abs(t), t > 0 ? 2.4f : 4.5f), 0.7f) + 0.02f, rim = 0.42f + 0.24f * t * t, keel = -0.3f + 0.3f * Mathf.Pow(Mathf.Abs(t), 4);
                    foreach (var q in new[] { new Vector2(-wide, rim), new Vector2(-wide * 0.78f, keel * 0.2f + 0.02f), new Vector2(0, keel), new Vector2(wide * 0.78f, keel * 0.2f + 0.02f), new Vector2(wide, rim) })
                    {
                        points.Add(new Vector3(q.x, q.y, t * 2.3f));
                        uvs.Add(new Vector2(t * 1.5f, q.x + q.y));
                    }
                }
                for (int i = 0; i + 1 < along; i++)
                    for (int k = 0; k < 4; k++)
                    {
                        int a = first + i * 5 + k, b = a + 1, c = a + 5, d = c + 1;
                        if (skin == 0) triangles.AddRange(new[] { a, d, b, a, c, d }); else triangles.AddRange(new[] { a, b, d, a, d, c });
                    }
            }
            return Finished(points, uvs, triangles);
        }

        /// The cone of the lantern's light, 46 m long; its texture runs along it.
        static Mesh Beamed()
        {
            const int sides = 16;
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int k = 0; k <= 4; k++)
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2 / sides, along = k / 4f, r = Mathf.Lerp(0.3f, 6.2f, along);
                    points.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.4f + along * 46));
                    uvs.Add(new Vector2(s / (float)sides, along));
                }
            for (int k = 0; k < 4; k++)
                for (int s = 0; s < sides; s++) { int a = k * (sides + 1) + s, c = a + sides + 1; triangles.AddRange(new[] { a, c, c + 1, a, c + 1, a + 1 }); }
            var mesh = Finished(points, uvs, triangles);
            AssetDatabase.CreateAsset(mesh, Kit.Generated + "/Meshes/Place_Beam.asset");
            return mesh;
        }

        static Material BeamPaint()
        {
            var m = new Material(Shader.Find("ProtectTheKing/Beam"));
            m.SetColor("_Tint", new Color(0.36f, 0.25f, 0.13f));
            AssetDatabase.CreateAsset(m, Kit.Generated + "/Materials/Place_Beam.mat");
            return m;
        }

        // ---------------------------------------------------------------- The village

        /// Lanterns on strings beside the square. They are lit one after the other when the king has done there what he came for.
        static void VillageLanterns(Transform root)
        {
            Physics.SyncTransforms();
            Vector3 On(Vector2 p) => new Vector3(p.x, Kit.GroundAt(p.x, p.y), p.y);
            bool Clear(Vector2 p, float radius) => PathDistance(p.x, p.y, out _) > 4.6f && Physics.OverlapCapsule(On(p) + Vector3.up * (radius + 0.4f), On(p) + Vector3.up * 5, radius, ~0, QueryTriggerInteraction.Ignore).All(c => c is TerrainCollider);
            // The carriage stops here; the king gets out on the side where there is most room.
            Vector2 stop = Route[ProtectTheKing.Cart.VillageStop], king = stop;
            float best = float.MinValue;
            for (int i = 0; i < 36; i++)
                for (float far = 5.5f; far < 8.6f; far += 1)
                {
                    var at = stop + new Vector2(Mathf.Sin(i * 10 * Mathf.Deg2Rad), Mathf.Cos(i * 10 * Mathf.Deg2Rad)) * far;
                    float worth = -Mathf.Abs(far - 6.5f) * 0.3f + Mathf.Min(PathDistance(at.x, at.y, out _), 6) * 0.4f;
                    for (int k = 0; k < 8; k++) { var side = new Vector2(Mathf.Sin(k * 0.785f), Mathf.Cos(k * 0.785f)); foreach (float r in new[] { 1.5f, 3, 5 }) if (Clear(at + side * r, 0.4f)) worth += 0.5f; }
                    if (Clear(at, 0.6f) && worth > best) { best = worth; king = at; }
                }
            var posts = new List<Vector2>();
            for (int i = 0; i < 48 && posts.Count < 5; i++)
            {
                var at = king + new Vector2(Mathf.Sin(i * 1.37f), Mathf.Cos(i * 1.37f)) * (8.5f + i % 5 * 1.6f);
                if (Clear(at, 0.45f) && posts.All(q => Vector2.Distance(q, at) > 7)) posts.Add(at);
            }
            Vector2 middle = posts.Count > 0 ? posts.Aggregate(Vector2.zero, (a, b) => a + b) / posts.Count : king + Vector2.up * 9;
            posts = posts.OrderBy(q => Mathf.Atan2(q.x - middle.x, q.y - middle.y)).ToList();
            var props = Kit.Group("Strings", root);
            var paper = Paint("Paper", new Color(0.42f, 0.32f, 0.2f), 0.05f);
            var lit = Kit.Group("Afterwards", root);
            int hung = 0;
            Vector3 work = On(middle) + Vector3.up * 4;
            float nearest = float.MaxValue;
            foreach (var q in posts) Beam(props, wood, On(q) - Vector3.up * 0.3f, On(q) + Vector3.up * 5.6f, 0.16f);
            for (int i = 0; i + 1 < posts.Count; i++)
            {
                Vector3 a = On(posts[i]) + Vector3.up * 5.5f, b = On(posts[i + 1]) + Vector3.up * 5.5f, last = a;
                int parts = Mathf.Max(3, Mathf.RoundToInt(Vector3.Distance(a, b) / 2.6f));
                for (int k = 1; k <= parts; k++)
                {
                    float t = k / (float)parts;
                    var at = Vector3.Lerp(a, b, t) - Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.9f);
                    Beam(props, dark, last, at, 0.025f);
                    last = at;
                    if (k == parts) break;
                    Vector3 lamp = at - Vector3.up * 0.4f;
                    Box(props, wood, lamp + Vector3.up * 0.22f, new Vector3(0.36f, 0.05f, 0.36f));
                    Box(props, wood, lamp - Vector3.up * 0.2f, new Vector3(0.3f, 0.05f, 0.3f));
                    Box(props, paper, lamp, new Vector3(0.24f, 0.36f, 0.24f));
                    Box(props, dark, lamp + Vector3.up * 0.3f, new Vector3(0.03f, 0.2f, 0.03f));
                    var glow = Kit.Group("Lantern", lit, lamp);
                    Box(glow, Kit.GlowOf(hung % 3 == 1 ? Tone.Candle : Tone.Amber), Vector3.zero, new Vector3(0.27f, 0.35f, 0.27f));
                    if (hung == 0) Kit.Merge(glow, "Place_LanternA", false, 0.004f); else Kit.Merge(glow, "Place_Lantern" + hung, false, 0.004f);
                    GameObjectUtility.SetStaticEditorFlags(glow.gameObject, 0);
                    if (hung % 4 == 1) Kit.PointLight(glow, lamp - Vector3.up * 0.4f, 13, 15, Tone.Candle);
                    hung++;
                    float away = Vector2.Distance(new Vector2(lamp.x, lamp.z), king);
                    if (away > 7 && away < nearest) { nearest = away; work = lamp; }
                }
            }
            if (posts.Count > 0) Kit.Merge(props, "Place_Strings", false, 0.01f);
            Vector3 stands = On(king);
            var d = root.gameObject.AddComponent<DestinationWork>();
            d.Setup(Goal.Village, "Elder", stands, stands + Walker.Flat(work - stands).normalized * 1.6f, work);
            d.Give(null, null, lit.gameObject, null);
            Debug.Log("Village lanterns: " + posts.Count + " posts, " + hung + " lanterns, the king stands " + Vector2.Distance(king, stop).ToString("0.0") + " m from the carriage");
        }
    }
}
