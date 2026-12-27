using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// What stands beside the other roads. Each of these things exists only once, so that everybody knows by them where he is.
    static partial class PlaceBuilder
    {
        static int tight;

        public static void Sights(Transform parent)
        {
            Random.InitState(33871);
            tight = 0;
            // The avenue of the old kings.
            StoneKings(new Side("Stone Kings", parent, 3, 703, 472));
            Triumph(new Side("Triumphal Arch", parent, 3, 1235, 216));
            Rotunda(new Side("Rotunda", parent, 3, 897, 215));
            EmptyThrone(new Side("Empty Throne", parent, 3, 1039, 364), -1);
            Fountain(new Side("Dry Fountain", parent, 3, 1435, 764), 1);
            Obelisks(new Side("Obelisks", parent, 3, 1460, 1050));
            // The pilgrims' road.
            PrayerTree(new Side("Prayer Tree", parent, 4, 1160, 1580), 1);
            StoneMonks(new Side("Stone Monks", parent, 4, 924, 1566), -1);
            Ossuary(new Side("Bone House", parent, 4, 713, 1485), 1);
            HighCross(new Side("High Cross", parent, 4, 533, 1369), -1);
            // The miners' gorge.
            Trestle(new Side("Trestle", parent, 5, 1892, 1450));
            Kiln(new Side("Smelter", parent, 5, 1902, 1266), 1);
            TwelveCrosses(new Side("Twelve Crosses", parent, 5, 1853, 1076), -1);
            // The old war road.
            Watchpost(new Side("Watchpost", parent, 6, 1718, 709), 1);
            Trebuchet(new Side("Trebuchet", parent, 6, 1813, 549), -1);
            Spikes(new Side("Barricade", parent, 6, 1819, 890));
            WagonTrain(new Side("Lost Supplies", parent, 6, 1758, 1048), 1);
            FallenMen(new Side("Fallen Men", parent, 6, 1726, 367), -1);
            // The reed road.
            foreach (var (x, z, points) in new[] { (1678f, 1117f, 22), (1575f, 730f, 30), (1515f, 599f, 24), (1350f, 660f, 26), (1222f, 651f, 18) }) Boards(new Side("Boardwalk", parent, 7, x, z), points);
            ShipWreck(new Side("Ship Wreck", parent, 7, 1577, 445), 1);
            DrownedSpire(new Side("Drowned Spire", parent, 7, 1694, 839), -1);
            StiltHut(new Side("Reed Cutter", parent, 7, 1564, 936), 1);
            FishRacks(new Side("Fish Racks", parent, 7, 1286, 635), -1);
            Debug.Log("Sights beside the other roads: " + parent.childCount + ", things too near to the road: " + tight);
        }

        /// A place beside one of the Ways. Its own metres: z along the road, x to the right of it, height from the ground there.
        class Side
        {
            public readonly int Index;
            public readonly float Yaw;
            public readonly Transform Root, Props, Lights;
            readonly Vector3 origin;
            readonly string name;

            public Side(string name, Transform parent, int way, float x, float z)
            {
                this.name = name;
                var at = new Vector2(x, z);
                int best = Ways[way].From;
                for (int i = Ways[way].From; i <= Ways[way].To; i++) if ((Route[i] - at).sqrMagnitude < (Route[best] - at).sqrMagnitude) best = i;
                Index = best;
                var d = PathDirection(best);
                Yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                origin = new Vector3(Route[best].x, Kit.GroundAt(Route[best].x, Route[best].y), Route[best].y);
                Root = Kit.Group(name, parent, origin);
                Props = Kit.Group("Props", Root, origin);
                Props.rotation = Quaternion.Euler(0, Yaw, 0);
                Lights = Kit.Group("Lights", Root, origin);
            }

            public Vector3 World(float x, float z, float lift = 0)
            {
                var p = origin + Quaternion.Euler(0, Yaw, 0) * new Vector3(x, 0, z);
                p.y = Kit.GroundAt(p.x, p.z) + lift;
                return p;
            }
            /// The same as the children of Props see it.
            public Vector3 On(float x, float z, float lift = 0) => new Vector3(x, World(x, z).y - origin.y + lift, z);
            /// For solid things: tells when the carriage could scrape there.
            public Vector3 Solid(float x, float z, float lift = 0)
            {
                var p = World(x, z);
                if (PathDistance(p.x, p.z, out _) < 3.6f) { tight++; Debug.Log(name + " is too near to the road at " + x.ToString("0.0") + ", " + z.ToString("0.0")); }
                return On(x, z, lift);
            }
            public void Level(float x, float z, float radius, float blend = 5) { var p = World(x, z); Kit.Flatten(new Vector2(p.x, p.z), radius, blend); Clear(x, z, radius + 0.5f); }
            public void Clear(float x, float z, float radius) { var p = World(x, z); Kit.Clearings.Add(new Vector3(p.x, p.z, radius)); }
            public Transform Add(string piece, float x, float z, float yaw = 0, float scale = 1, float lift = 0) => Kit.Put(piece, Props, World(x, z, lift), Yaw + yaw, scale);
            public void Lamp(LampKind kind, Tone tone, float x, float z, float yaw = 0, float power = 1) => RoadLights.Place(kind, tone, Lights, World(x, z), Yaw + yaw, power);
            public void Flame(float x, float z, float lift, float size, Tone tone) => Kit.Flame(Props, World(x, z, lift), size, tone);
            public void Shine(float x, float z, float lift, float range, float strength, Tone tone) => Kit.PointLight(Lights, World(x, z, lift), range, strength, tone);
            public void Done(bool solid = true, float cull = 0.025f) => Kit.Merge(Props, "Sight_" + name.Replace(" ", "") + Index, solid, cull);
        }

        // ---------------------------------------------------------------- The avenue of the old kings

        /// A king of stone with crown and sword, seven metres tall. Its feet are at the origin of what is returned.
        static Transform StoneKing(Transform parent, Vector3 at, Quaternion turn, float size, bool headless = false)
        {
            var k = new GameObject("King").transform;
            k.SetParent(parent, false);
            k.localPosition = at;
            k.localRotation = turn;
            k.localScale = Vector3.one * size;
            Box(k, stone, new Vector3(0, 0.1f, 0), new Vector3(2.6f, 1.3f, 2.6f));
            Shown(Lathe(9, false, (1.05f, 0.7f), (0.9f, 1.4f), (0.72f, 3.4f), (0.98f, 4.7f), (0.86f, 5.2f), (0.26f, 5.5f), (0.24f, 5.7f)), stone, k, Vector3.zero, Quaternion.identity, new Vector3(1, 1, 0.72f));
            foreach (int side in new[] { -1, 1 }) Beam(k, stone, new Vector3(side * 0.95f, 4.9f, 0), new Vector3(side * 0.22f, 3.3f, 0.72f), 0.4f);
            Box(k, stone, new Vector3(0, 2.3f, 0.85f), new Vector3(0.24f, 3, 0.1f));
            Box(k, stone, new Vector3(0, 3.65f, 0.85f), new Vector3(1, 0.16f, 0.16f));
            if (headless) return k;
            Shown(Lathe(8, false, (0.2f, 5.6f), (0.42f, 5.85f), (0.44f, 6.3f), (0.3f, 6.6f), (0, 6.66f)), stone, k, Vector3.zero, Quaternion.identity, Vector3.one);
            Shown(Lathe(8, false, (0.1f, 5.1f), (0.34f, 5.75f), (0.36f, 6)), stone, k, new Vector3(0, 0, 0.16f), Quaternion.identity, Vector3.one); // the beard
            for (int i = 0; i < 7; i++) { var side = Quaternion.Euler(0, i * 51.4f, 0) * Vector3.forward; Box(k, stone, side * 0.42f + Vector3.up * 6.6f, new Vector3(0.2f, i == 3 ? 0.2f : 0.5f, 0.1f), Quaternion.LookRotation(side)); }
            return k;
        }

        static void StoneKings(Side s)
        {
            StoneKing(s.Props, s.Solid(-7.4f, -21, -0.3f), Quaternion.Euler(0, 86, 2), 1);
            StoneKing(s.Props, s.Solid(8.2f, -6, -0.6f), Quaternion.Euler(3, -97, -5), 1.12f, true);
            StoneKing(s.Props, s.Solid(-8.6f, 8, -0.4f), Quaternion.Euler(-4, 74, 3), 0.94f);
            // One lies beside his own feet, and his head a little further on.
            StoneKing(s.Props, s.Solid(8.6f, 14, 0.5f), Quaternion.Euler(-84, 30, 0), 1);
            foreach (var c in new[] { new Vector3(-7.4f, -21, 5), new Vector3(8.2f, -6, 5), new Vector3(-8.6f, 8, 5), new Vector3(10, 17, 7) }) s.Clear(c.x, c.y, c.z);
            s.Lamp(LampKind.Bowl, Tone.Moon, -5.2f, -18, 0, 1.2f);
            s.Lamp(LampKind.Candles, Tone.Violet, 5.4f, 11, 0, 0.9f);
            s.Done();
        }

        /// The road leads through it. One of its shoulders has come down.
        static void Triumph(Side s)
        {
            foreach (int side in new[] { -1, 1 })
            {
                Box(s.Props, stone, s.Solid(side * 6.6f, 0, 3.4f), new Vector3(3, 8, 3.4f), Quaternion.Euler(0, side * 2, side * 0.8f));
                Box(s.Props, stone, s.On(side * 6.6f, 0, 0.3f), new Vector3(3.7f, 1.6f, 4.1f));
                Box(s.Props, stone, s.On(side * 6.5f, 0, 7.3f), new Vector3(3.7f, 0.5f, 4));
                foreach (int end in new[] { -1, 1 }) Shown(Lathe(9, false, (0.5f, 0), (0.5f, 0.4f), (0.36f, 0.6f), (0.3f, 5.6f), (0.5f, 6), (0.5f, 6.3f)), stone, s.Props, s.Solid(side * 6.6f, end * 2.2f, 0.7f), Quaternion.identity, Vector3.one);
            }
            // Stones of the arch, from one pillar to the other.
            float ground = s.On(0, 0).y;
            for (int i = 0; i < 11; i++)
            {
                float a = Mathf.Lerp(-82, 82, i / 10f) * Mathf.Deg2Rad;
                Box(s.Props, stone, new Vector3(Mathf.Sin(a) * 5.6f, ground + 7 + Mathf.Cos(a) * 3.1f, 0), new Vector3(1.75f, 1.2f, 3), Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg * 0.62f));
            }
            Box(s.Props, stone, new Vector3(-1.8f, ground + 11.4f, 0), new Vector3(9.5f, 1.4f, 3.2f), Quaternion.Euler(0, 0, 1.4f));
            Box(s.Props, stone, new Vector3(-3.4f, ground + 12.6f, 0), new Vector3(5.2f, 1.2f, 2.6f), Quaternion.Euler(0, 0, 1.4f));
            Box(s.Props, stone, s.Solid(11.6f, 4.5f, 0.3f), new Vector3(3, 1.3f, 2.2f), Quaternion.Euler(16, 35, 12));
            Box(s.Props, stone, s.Solid(10.4f, -5.6f, 0.2f), new Vector3(1.7f, 1.2f, 2.4f), Quaternion.Euler(-10, 60, 24));
            s.Clear(-6.6f, 0, 5);
            s.Clear(8, 0, 7);
            s.Lamp(LampKind.Torch, Tone.Violet, -4.6f, -2.8f, 90, 1.2f);
            s.Lamp(LampKind.Torch, Tone.Violet, 4.6f, 2.9f, -90, 1);
            s.Done();
        }

        /// A ring of columns; the road goes right through the middle.
        static void Rotunda(Side s)
        {
            var column = Lathe(10, false, (0.75f, 0), (0.75f, 0.4f), (0.52f, 0.7f), (0.42f, 6.2f), (0.72f, 6.7f), (0.72f, 7), (0, 7));
            var stump = Lathe(10, false, (0.75f, 0), (0.75f, 0.4f), (0.52f, 0.7f), (0.48f, 2.6f), (0.1f, 3.1f));
            Vector3? before = null;
            for (int i = 0; i < 12; i++)
            {
                float a = (15 + i * 30) * Mathf.Deg2Rad, x = Mathf.Sin(a) * 11.5f, z = Mathf.Cos(a) * 11.5f;
                var w = s.World(x, z);
                if (PathDistance(w.x, w.z, out _) < 4.6f) { before = null; continue; }
                bool broken = i % 5 == 1;
                var foot = s.On(x, z, -0.3f);
                Shown(broken ? stump : column, stone, s.Props, foot, Quaternion.Euler(Random.Range(-1.5f, 1.5f), i * 17, Random.Range(-1.5f, 1.5f)), Vector3.one);
                s.Clear(x, z, 2.4f);
                var top = foot + Vector3.up * 7.3f;
                if (broken) { Shown(Lathe(10, false, (0.5f, 0), (0.44f, 4)), stone, s.Props, s.On(x * 1.22f, z * 1.22f, 0.35f), Quaternion.Euler(86, i * 47, 0), Vector3.one); before = null; continue; }
                if (before.HasValue) Beam(s.Props, stone, before.Value, top, 0.95f);
                before = top;
            }
            s.Clear(9, 0, 6);
            s.Clear(-9, 0, 6);
            s.Lamp(LampKind.Bowl, Tone.Moon, 8.4f, 1.5f, 0, 1.5f);
            s.Lamp(LampKind.Candles, Tone.Moon, -7.6f, -3, 0, 0.9f);
            s.Done();
        }

        /// A throne of stone at the end of seven steps. Somebody still keeps its candles burning.
        static void EmptyThrone(Side s, int side)
        {
            float x = side * 13;
            s.Level(x, 0, 6);
            for (int i = 0; i < 5; i++) Box(s.Props, stone, s.On(x + side * i * 0.45f, 0, 0.12f + i * 0.28f), new Vector3(7 - i * 0.9f, 0.3f, 7.5f - i), Quaternion.Euler(0, i * 0.7f, 0));
            float seat = 1.5f, back = x + side * 2;
            Box(s.Props, stone, s.On(back - side * 0.3f, 0, seat + 0.5f), new Vector3(1.8f, 0.9f, 2));
            Box(s.Props, stone, s.On(back + side * 0.6f, 0, seat + 2.2f), new Vector3(0.5f, 4.4f, 2.2f), Quaternion.Euler(0, 0, side * -3));
            foreach (int a in new[] { -1, 1 })
            {
                Box(s.Props, stone, s.On(back - side * 0.3f, a * 1.05f, seat + 1), new Vector3(1.9f, 1.1f, 0.34f));
                Shown(Lathe(6, false, (0.32f, 0), (0.24f, 0.9f), (0, 1.9f)), stone, s.Props, s.On(back + side * 0.6f, a * 0.95f, seat + 4.2f), Quaternion.identity, Vector3.one);
            }
            for (int i = 0; i < 9; i++) s.Flame(x - side * (0.6f + i % 3 * 0.4f), -2.6f + i * 0.65f, 0.55f + i % 3 * 0.12f, 0.08f, Tone.Violet);
            s.Shine(x - side * 0.8f, 0, 1.7f, 17, 20, Tone.Violet);
            for (float c = 4; c < 10; c += 2.5f) s.Clear(side * c, 0, 3);
            s.Done();
        }

        static void Fountain(Side s, int side)
        {
            float x = side * 11.5f;
            s.Level(x, 0, 5.4f, 10);
            var at = s.On(x, 0);
            Shown(Lathe(12, true, (3.4f, -0.2f), (3.5f, 0.8f), (3, 0.8f), (3, 0.05f)), stone, s.Props, at, Quaternion.identity, Vector3.one);
            Shown(Lathe(10, true, (0.7f, 0), (0.4f, 0.5f), (0.34f, 1.7f), (1.6f, 2.2f), (1.7f, 2.45f), (0.3f, 2.2f), (0.24f, 3.5f), (0.8f, 3.8f), (0.85f, 3.95f), (0, 3.8f)), stone, s.Props, at, Quaternion.Euler(3, 0, 2), Vector3.one);
            Shown(Lathe(12, false, (3.02f, 0), (0, 0)), Kit.GlowOf(Tone.Ghost), s.Props, at + Vector3.up * 0.32f, Quaternion.identity, new Vector3(0.24f, 1, 0.24f)); // something pale lies at the bottom
            s.Shine(x, 0, 1.2f, 15, 17, Tone.Ghost);
            s.Add("Chairs/Benches/bench.002", x, 5.4f, 5);
            s.Clear(side * 6, 0, 3);
            s.Done();
        }

        static void Obelisks(Side s)
        {
            var needle = Lathe(4, false, (1.5f, 0), (1.5f, 0.6f), (0.95f, 0.65f), (0.62f, 7.4f), (0, 8.5f));
            Shown(needle, stone, s.Props, s.Solid(-7.2f, -8, -0.4f), Quaternion.Euler(2, 41, -3), Vector3.one);
            Shown(needle, stone, s.Props, s.Solid(8.4f, 5, -0.4f), Quaternion.Euler(-5, 50, -9), new Vector3(1.1f, 1.2f, 1.1f));
            Shown(needle, stone, s.Props, s.Solid(-9.5f, 14, 0.5f), Quaternion.Euler(84, 24, 0), Vector3.one);
            foreach (var c in new[] { new Vector3(-7.2f, -8, 3.5f), new Vector3(8.4f, 5, 3.5f), new Vector3(-8.5f, 17, 5) }) s.Clear(c.x, c.y, c.z);
            s.Lamp(LampKind.Tall, Tone.Amber, 5.6f, 2.6f, -90, 1.1f);
            s.Done();
        }

        // ---------------------------------------------------------------- The pilgrims' road

        /// A dead tree, hung with the lights of all who went by.
        static void PrayerTree(Side s, int side)
        {
            float x = side * 9.5f;
            var tree = Kit.Piece("Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Nature/Trees/EA_Nature_Tree_12d_PRE", s.Props, s.Solid(x, 0, -0.2f), Quaternion.Euler(0, 40, 0), 1.5f);
            tree.name = "Tree";
            for (int i = 0; i < 26; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, far = 1 + 3.2f * Mathf.Sqrt(i / 26f), high = 2.3f + 2.6f * Mathf.Repeat(i * 0.618f, 1), px = x + Mathf.Sin(a) * far, pz = Mathf.Cos(a) * far;
                Beam(s.Props, wood, s.On(px, pz, high + 0.1f), s.On(px * 0.98f + x * 0.02f, pz * 0.98f, high + 1.5f), 0.014f);
                s.Flame(px, pz, high, 0.075f + 0.03f * (i % 3), i % 7 == 3 ? Tone.Ghost : Tone.Candle);
            }
            s.Shine(x - side, 1.5f, 3.2f, 20, 30, Tone.Candle);
            s.Shine(x + side * 2, -2, 2.6f, 14, 14, Tone.Candle);
            s.Clear(x, 0, 6.5f);
            s.Clear(side * 5, 0, 4);
            s.Done(false);
        }

        /// A row of monks of stone who look at the road. One place in the row is empty.
        static void StoneMonks(Side s, int side)
        {
            var robe = Lathe(8, false, (0.56f, 0), (0.44f, 0.6f), (0.38f, 1.15f), (0.44f, 1.45f), (0.3f, 1.62f), (0.27f, 1.74f), (0.24f, 1.98f), (0, 2.08f));
            for (int i = 0; i < 9; i++)
            {
                if (i == 6) continue;
                float z = -11 + i * 2.7f + Random.Range(-0.4f, 0.4f), x = side * (6.4f + 0.9f * Mathf.Sin(i * 0.8f)), size = Random.Range(0.9f, 1.12f);
                var m = new GameObject("Monk").transform;
                m.SetParent(s.Props, false);
                m.localPosition = s.Solid(x, z, -0.15f);
                m.localRotation = Quaternion.Euler(Random.Range(-3, 6f), -side * 90 + Random.Range(-14, 14f), Random.Range(-4, 4f));
                m.localScale = Vector3.one * size;
                Shown(robe, stone, m, Vector3.zero, Quaternion.identity, new Vector3(1, 1, 0.85f));
                Box(m, dark, new Vector3(0, 1.8f, 0.2f), new Vector3(0.24f, 0.26f, 0.12f)); // nobody has a face
                Beam(m, stone, new Vector3(-0.4f, 1.3f, 0.05f), new Vector3(0.05f, 1.05f, 0.42f), 0.17f);
                Beam(m, stone, new Vector3(0.4f, 1.3f, 0.05f), new Vector3(-0.05f, 1.05f, 0.42f), 0.17f);
                if (i % 4 == 1) Kit.Flame(m, m.TransformPoint(0, 1.24f, 0.46f), 0.08f, Tone.Candle);
                s.Clear(x, z, 1.7f);
            }
            s.Shine(side * 5.4f, -8, 1.7f, 11, 11, Tone.Candle);
            s.Shine(side * 5.4f, 3, 1.7f, 11, 11, Tone.Candle);
            s.Done();
        }

        /// A low house whose walls are bones.
        static void Ossuary(Side s, int side)
        {
            float x = side * 13;
            s.Level(x, 0, 6);
            var bone = Paint("Bone", new Color(0.5f, 0.45f, 0.35f), 0.12f);
            float ground = s.On(x, 0).y;
            Vector3 V(float dx, float y, float z) => new Vector3(x + side * dx, ground + y, z);
            Box(s.Props, stone, V(2.6f, 1.5f, 0), new Vector3(0.6f, 3.4f, 7));
            foreach (int a in new[] { -1, 1 })
            {
                Box(s.Props, stone, V(0, 1.5f, a * 3.3f), new Vector3(5.4f, 3.4f, 0.6f));
                Box(s.Props, stone, V(-2.6f, 1.5f, a * 2.3f), new Vector3(0.6f, 3.4f, 2.4f));
                Box(s.Props, wood, V(0, 3.95f, a * 1.9f), new Vector3(6.4f, 0.25f, 4.4f), Quaternion.Euler(a * 24, 0, 0));
            }
            // Skulls in rows beside the door, and one that lies on the threshold.
            var skull = Lathe(6, false, (0.09f, -0.14f), (0.13f, -0.05f), (0.17f, 0.04f), (0.12f, 0.15f), (0, 0.18f));
            for (int i = 0; i < 48; i++)
            {
                int a = i % 2 * 2 - 1, row = i / 2 % 6, column = i / 12;
                var at = V(-2.96f, 0.45f + row * 0.42f, a * (1.45f + column * 0.52f));
                Shown(skull, bone, s.Props, at, Quaternion.Euler(Random.Range(-12, 12f), Random.Range(0, 360), 0), Vector3.one * Random.Range(1, 1.2f));
                Box(s.Props, dark, at + new Vector3(-side * 0.15f, 0, 0.065f), new Vector3(0.05f, 0.06f, 0.05f));
                Box(s.Props, dark, at + new Vector3(-side * 0.15f, 0, -0.065f), new Vector3(0.05f, 0.06f, 0.05f));
            }
            Shown(skull, bone, s.Props, V(-3.6f, 0.2f, 0.4f), Quaternion.Euler(30, 50, 0), Vector3.one * 1.2f);
            s.Flame(x, 0, 1, 0.12f, Tone.Ghost);
            Box(s.Props, stone, V(0.6f, 0.4f, 0), new Vector3(1, 1, 2));
            s.Shine(x - side * 0.6f, 0, 1.8f, 13, 16, Tone.Ghost);
            for (float c = 4.5f; c < 10; c += 2.5f) s.Clear(side * c, 0, 3);
            s.Done();
        }

        /// A cross on steps where the forest opens.
        static void HighCross(Side s, int side)
        {
            float x = side * 9;
            s.Level(x, 0, 4);
            var at = s.On(x, 0);
            Shown(Lathe(8, false, (2.6f, -0.2f), (2.6f, 0.3f), (1.9f, 0.3f), (1.9f, 0.7f), (1.2f, 0.7f), (1.2f, 1.1f), (0, 1.1f)), stone, s.Props, at, Quaternion.identity, Vector3.one);
            Box(s.Props, stone, at + Vector3.up * 4.2f, new Vector3(0.5f, 6.6f, 0.55f), Quaternion.Euler(3, 0, 0));
            Box(s.Props, stone, at + Vector3.up * 5.8f + Vector3.forward * 0.1f, new Vector3(0.45f, 0.5f, 3), Quaternion.Euler(3, 0, 0));
            Shown(Lathe(12, true, (1.05f, -0.16f), (1.05f, 0.16f)), stone, s.Props, at + Vector3.up * 5.8f + Vector3.forward * 0.1f, Quaternion.Euler(0, 0, 90), Vector3.one);
            for (int i = 0; i < 11; i++) { float a = i * 0.62f; s.Flame(x + Mathf.Sin(a) * 1.55f, Mathf.Cos(a) * 1.55f, 0.76f, 0.07f, Tone.Candle); }
            s.Shine(x - side * 1.6f, 0, 1.7f, 17, 22, Tone.Candle);
            s.Clear(side * 5, 0, 3);
            s.Done();
        }

        // ---------------------------------------------------------------- The miners' gorge

        /// The old ore line crossed the gorge high above the road. In the middle it has come down, and one cart still hangs there.
        static void Trestle(Side s)
        {
            float deck = s.On(0, 0).y + 7.4f;
            foreach (float x in new[] { -13.5f, -7.4f, 7, 13 })
            {
                var foot = s.Solid(x, 0, -0.5f);
                foreach (int a in new[] { -1, 1 }) Beam(s.Props, wood, foot + Vector3.forward * a * 2.1f, new Vector3(x, deck, a * 0.8f), 0.34f);
                float mid = (foot.y + deck) / 2;
                Beam(s.Props, wood, new Vector3(x, foot.y + 0.8f, -1.9f), new Vector3(x, mid + 1.4f, 1.2f), 0.16f);
                Beam(s.Props, wood, new Vector3(x, foot.y + 0.8f, 1.9f), new Vector3(x, mid + 1.4f, -1.2f), 0.16f);
                Box(s.Props, wood, new Vector3(x, deck, 0), new Vector3(0.4f, 0.34f, 2.6f));
                s.Clear(x, 0, 3);
            }
            void Line(float from, float to, float drop)
            {
                foreach (int a in new[] { -1, 1 })
                {
                    Beam(s.Props, wood, new Vector3(from, deck + 0.3f, a * 0.7f), new Vector3(to, deck + 0.3f - drop, a * 0.7f), 0.26f);
                    Beam(s.Props, iron, new Vector3(from, deck + 0.62f, a * 0.45f), new Vector3(to, deck + 0.62f - drop, a * 0.45f), 0.07f);
                }
                int ties = Mathf.RoundToInt(Mathf.Abs(to - from) / 0.8f);
                for (int i = 0; i <= ties; i++) { float t = i / (float)ties; if (i % 6 != 4) Box(s.Props, wood, new Vector3(Mathf.Lerp(from, to, t), deck + 0.5f - drop * t, 0), new Vector3(0.22f, 0.12f, 2), Quaternion.Euler(0, Random.Range(-5, 5f), 0)); }
            }
            Line(-16, -7.4f, 0);
            Line(-7.4f, -2.2f, 1.1f);
            Line(16, 4.2f, 0);
            Cart(s.Props, new Vector3(-4.2f, deck - 0.1f, 0), Quaternion.Euler(0, 90, 0) * Quaternion.Euler(12, 0, 0), true);
            for (int i = 0; i < 8; i++) Beam(s.Props, wood, s.Solid(7.5f + Random.Range(-1.5f, 3f), 3.6f + Random.Range(-1, 2f), 0.15f), s.On(9.5f + Random.Range(-1, 3f), 5.5f + Random.Range(-2, 2f), 0.4f), 0.22f);
            s.Lamp(LampKind.Hook, Tone.Ghost, -5.4f, 2.6f, 90, 1.2f);
            s.Done();
        }

        /// The furnace of the miners, still warm.
        static void Kiln(Side s, int side)
        {
            float x = side * 12.5f;
            s.Level(x, 0, 6, 10);
            var at = s.On(x, 0);
            Shown(Lathe(9, true, (2.5f, -0.3f), (2.3f, 1.6f), (1.5f, 4), (1.05f, 8), (1.15f, 8.6f)), stone, s.Props, at, Quaternion.Euler(1.5f, 0, -2), Vector3.one);
            Box(s.Props, dark, at + new Vector3(-side * 2.05f, 0.9f, 0), new Vector3(0.9f, 1.5f, 1.4f));
            Box(s.Props, warm, at + new Vector3(-side * 2.35f, 0.7f, 0), new Vector3(0.4f, 1, 1.1f));
            Box(s.Props, stone, at + new Vector3(-side * 2.4f, 1.85f, 0), new Vector3(1, 0.5f, 2.2f));
            s.Flame(x - side * 2.6f, 0.2f, 0.5f, 0.2f, Tone.Ember);
            s.Shine(x - side * 3.3f, 0, 1.1f, 17, 24, Tone.Ember);
            for (int i = 0; i < 26; i++) Box(s.Props, coal, s.On(x - side * Random.Range(-1, 3f), 3.8f + Random.Range(-1.6f, 1.6f), Random.Range(0, 0.5f)), Vector3.one * Random.Range(0.25f, 0.6f), Random.rotation);
            Cart(s.Props, s.On(x - side * 3.4f, -3.4f), Quaternion.Euler(0, 62, 0), true);
            foreach (float z in new[] { -5.5f, -4.9f }) Beam(s.Props, wood, s.On(x - 1, z, 0.2f), s.On(x + 2.4f, z + 0.3f, 0.2f), 0.3f);
            s.Clear(side * 6, 0, 4);
            s.Done();
        }

        /// Twelve crosses with a miner's lamp each. Eleven of the lamps burn blue.
        static void TwelveCrosses(Side s, int side)
        {
            for (int i = 0; i < 12; i++)
            {
                float x = side * (6.2f + i % 3 * 2 + Random.Range(-0.4f, 0.4f)), z = -7 + i / 3 * 3.6f + i % 3 * 0.8f + Random.Range(-0.5f, 0.5f), high = Random.Range(1.2f, 1.6f);
                var turn = Quaternion.Euler(Random.Range(-8, 8f), 90 + Random.Range(-9, 9f), Random.Range(-8, 8f));
                var foot = s.Solid(x, z);
                Box(s.Props, wood, foot + turn * Vector3.up * high / 2, new Vector3(0.13f, high + 0.4f, 0.11f), turn);
                Box(s.Props, wood, foot + turn * Vector3.up * high * 0.72f, new Vector3(0.8f, 0.12f, 0.1f), turn);
                Shown(Lathe(6, false, (0.9f, -0.2f), (0.5f, 0.16f), (0, 0.2f)), coal, s.Props, s.On(x - side * 0.9f, z), Quaternion.identity, new Vector3(1, 1, 0.6f));
                s.Flame(x - side * 0.25f, z, 0.28f, 0.1f, i == 7 ? Tone.Ember : Tone.Ghost);
                s.Clear(x, z, 1.6f);
            }
            s.Shine(side * 7, -4.5f, 1, 12, 13, Tone.Ghost);
            s.Shine(side * 8, 3, 1, 12, 13, Tone.Ghost);
            s.Done();
        }

        // ---------------------------------------------------------------- The old war road

        static void Watchpost(Side s, int side)
        {
            float x = side * 14;
            s.Level(x, 0, 6.4f);
            foreach (var (piece, angle, y) in new[] { ("tower_small_enter", 270f, -0.2f), ("tower_small", 0f, -0.2f), ("tower_small_destroyed", 90f, -0.2f), ("tower_small", 180f, -0.2f), ("tower_small_destroyed", 0f, 5.8f) })
                s.Add("Castle walls/Tower/" + piece, x, 0, angle * side + 45, 1, y);
            Box(s.Props, stone, s.Solid(x - side * 6.6f, 5.4f, 0.2f), new Vector3(1.6f, 1, 1.2f), Quaternion.Euler(20, 30, 10));
            Box(s.Props, stone, s.Solid(x - side * 7, -4.4f, 0.1f), new Vector3(1.2f, 0.9f, 1.5f), Quaternion.Euler(-12, 70, 24));
            Flag(s.Props, s.On(x - side * 6, 1.8f), side * 70, 5.4f);
            s.Flame(x, 0, 0.5f, 0.2f, Tone.Ember);
            s.Shine(x, 0, 1.6f, 14, 16, Tone.Ember);
            s.Clear(side * 6, 0, 4.5f);
            s.Done();
        }

        /// It has thrown its last stone, and its arm lies across the ditch.
        static void Trebuchet(Side s, int side)
        {
            float x = side * 11;
            s.Level(x, 0, 5);
            foreach (int a in new[] { -1, 1 })
            {
                Beam(s.Props, wood, s.On(x + a * 1.3f, -3.6f, 0.3f), s.On(x + a * 1.3f, 3.6f, 0.3f), 0.42f);
                Beam(s.Props, wood, s.On(x + a * 1.3f, -2, 0.3f), s.On(x + a * 1.1f, 0, 5), 0.32f);
                Beam(s.Props, wood, s.On(x + a * 1.3f, 2, 0.3f), s.On(x + a * 1.1f, 0, 5), 0.32f);
                foreach (int b in new[] { -1, 1 }) Shown(Lathe(10, false, (0, -0.1f), (0.75f, -0.1f), (0.75f, 0.1f), (0, 0.1f)), wood, s.Props, s.On(x + a * 1.75f, b * 2.6f, 0.62f), Quaternion.Euler(0, 0, 90), Vector3.one);
            }
            Beam(s.Props, wood, s.On(x - 1.5f, 0, 5), s.On(x + 1.5f, 0, 5), 0.3f);
            Beam(s.Props, wood, s.On(x, -2.1f, 7.6f), s.On(x + 0.1f, 2.6f, 2.4f), 0.36f);
            Box(s.Props, stone, s.On(x + 0.1f, 2.5f, 1.7f), new Vector3(1.4f, 1.5f, 1.3f), Quaternion.Euler(12, 5, 0));
            Beam(s.Props, wood, s.Solid(x - side * 4.4f, -7.5f, 0.25f), s.On(x + side * 0.5f, -5.4f, 1.1f), 0.32f);
            var ball = Lathe(7, false, (0, -0.42f), (0.34f, -0.24f), (0.42f, 0), (0.34f, 0.24f), (0, 0.42f));
            foreach (var b in new[] { new Vector3(0, 5.4f, 0.3f), new Vector3(0.8f, 5.8f, 0.3f), new Vector3(0.35f, 5.5f, 0.95f), new Vector3(-side * 5, 3.4f, 0.1f) }) Shown(ball, stone, s.Props, s.On(x + b.x, b.y, b.z), Random.rotation, Vector3.one);
            s.Clear(side * 6, 0, 3.5f);
            s.Lamp(LampKind.Stump, Tone.Ember, side * 6.4f, 4.6f, 0, 1.1f);
            s.Done();
        }

        /// Sharpened stakes on both sides: whoever comes this way must go in single file.
        static void Spikes(Side s)
        {
            for (int row = 0; row < 7; row++)
            {
                int side = row % 2 * 2 - 1;
                float z = -10 + row * 3.4f + Random.Range(-0.7f, 0.7f), near = side * Random.Range(4.7f, 5.3f), far = side * Random.Range(7.4f, 9);
                Beam(s.Props, wood, s.Solid(near, z, 0.75f), s.On(far, z + 0.8f, 0.75f), 0.2f);
                for (int i = 0; i < 6; i++)
                {
                    float t = i / 5f, x = Mathf.Lerp(near, far, t), at = z + 0.8f * t;
                    foreach (int a in new[] { -1, 1 }) Beam(s.Props, wood, s.On(x, at + a * 0.75f, -0.1f), s.On(x + 0.1f, at - a * 0.62f, 1.65f + Random.Range(-0.2f, 0.2f)), 0.1f);
                }
                s.Clear((near + far) / 2, z, 2.2f);
            }
            s.Lamp(LampKind.Cage, Tone.Ember, -6, 12.6f, 0, 1.1f);
            s.Done();
        }

        static void WagonTrain(Side s, int side)
        {
            foreach (var (x, z, yaw, roll) in new[] { (6.8f, -10f, 14f, 0f), (7.6f, -2f, -20f, 24f), (8.8f, 7f, 75f, 90f) })
            {
                s.Solid(side * x, z);
                s.Add("Miscellaneous/wagon", side * x, z, yaw, 1.2f, roll > 40 ? 0.9f : 0).Rotate(0, 0, roll);
                s.Clear(side * x, z, 3);
            }
            s.Add("Miscellaneous/Boxes/box.002", side * 6.6f, 2.2f, 34, 1, -0.1f).Rotate(12, 0, 20);
            s.Add("Miscellaneous/Barrels/barrel.004", side * 9.6f, 2.5f, 20, 1, 0.3f).Rotate(88, 0, 0);
            s.Add("Miscellaneous/bag", side * 6.2f, 4.4f, 70);
            s.Add("Miscellaneous/basket", side * 9.4f, -5.6f, 0);
            foreach (var a in new[] { new Vector3(7, -10.4f, 1.6f), new Vector3(7.4f, -1.6f, 1.2f), new Vector3(8.4f, 6.4f, 1.6f), new Vector3(6.4f, -9.2f, 1.4f) }) // arrows
                Beam(s.Props, wood, s.On(side * a.x, a.y, a.z), s.On(side * (a.x - 0.6f), a.y + 0.2f, a.z + 0.55f), 0.03f);
            s.Lamp(LampKind.Hook, Tone.Ember, side * 5.2f, -6, -90, 0.9f);
            s.Done();
        }

        /// Graves of soldiers: their swords stand in the ground, and one banner is left.
        static void FallenMen(Side s, int side)
        {
            for (int i = 0; i < 14; i++)
            {
                float x = side * (6.4f + i % 4 * 1.9f + Random.Range(-0.4f, 0.4f)), z = -7 + i / 4 * 4.2f + Random.Range(-0.7f, 0.7f);
                var foot = s.Solid(x, z);
                Shown(Lathe(6, false, (0.95f, -0.2f), (0.55f, 0.18f), (0, 0.24f)), stone, s.Props, foot, Quaternion.Euler(0, 90, 0), new Vector3(0.55f, 1, 1.1f));
                var turn = Quaternion.Euler(Random.Range(-13, 13f), Random.Range(-20, 20f), Random.Range(-13, 13f));
                var top = s.On(x + side * 0.95f, z);
                Box(s.Props, iron, top + turn * Vector3.up * 0.4f, new Vector3(0.08f, 1, 0.025f), turn);
                Box(s.Props, iron, top + turn * Vector3.up * 0.9f, new Vector3(0.36f, 0.06f, 0.06f), turn);
                Box(s.Props, wood, top + turn * Vector3.up * 1.05f, new Vector3(0.05f, 0.26f, 0.05f), turn);
                if (i % 3 == 0) Shown(Lathe(7, false, (0.19f, 0), (0.18f, 0.12f), (0.1f, 0.26f), (0, 0.3f)), iron, s.Props, top + turn * Vector3.up * 1.1f, turn, Vector3.one);
                s.Clear(x, z, 1.8f);
            }
            Flag(s.Props, s.On(side * 9.4f, 1), side * 60, 5.8f);
            s.Lamp(LampKind.Brazier, Tone.Ember, side * 5.4f, 9.6f, 0, 1);
            s.Done();
        }

        // ---------------------------------------------------------------- The reed road

        /// Planks over the wet ground. Nobody can stumble over them: they have no collider.
        static void Boards(Side s, int points)
        {
            int from = Mathf.Max(Ways[7].From, s.Index - points / 2), to = Mathf.Min(Ways[7].To, s.Index + points / 2);
            for (int i = from; i < to; i++)
                for (int k = 0; k < 4; k++)
                {
                    if (Random.value < 0.07f) continue;
                    var p = Vector2.Lerp(Route[i], Route[i + 1], k / 4f);
                    var d = PathDirection(i);
                    var right = new Vector2(d.y, -d.x);
                    float shift = Random.Range(-0.2f, 0.2f), wide = 3.9f + Random.Range(-0.25f, 0.35f), yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + Random.Range(-3, 3f);
                    Vector2 l = p + right * (shift - wide / 2), r = p + right * (shift + wide / 2);
                    float hl = Kit.GroundAt(l.x, l.y), hr = Kit.GroundAt(r.x, r.y), up = Mathf.Max(Kit.GroundAt(p.x, p.y), (hl + hr) / 2) + 0.025f;
                    var plank = Box(s.Props, wood, Vector3.zero, new Vector3(wide, 0.07f, 0.4f));
                    plank.position = new Vector3(p.x + right.x * shift, up, p.y + right.y * shift);
                    plank.rotation = Quaternion.Euler(0, yaw, Mathf.Clamp(Mathf.Atan2(hr - hl, wide) * Mathf.Rad2Deg, -8, 8));
                }
            s.Done(false, 0.01f);
        }

        /// How it came here, so far from the water, nobody can say.
        static void ShipWreck(Side s, int side)
        {
            float x = side * 13;
            s.Clear(x, 0, 9);
            s.Clear(side * 6, 2, 4);
            var ship = new GameObject("Ship").transform;
            ship.SetParent(s.Props, false);
            ship.localPosition = s.On(x, 0, -0.5f);
            ship.localRotation = Quaternion.Euler(4, side * 24, side * -17);
            Beam(ship, wood, new Vector3(0, 0, -8), new Vector3(0, 0, 7.4f), 0.5f);
            Beam(ship, wood, new Vector3(0, 0, 7.2f), new Vector3(0, 4.8f, 9.6f), 0.45f);
            Beam(ship, wood, new Vector3(0, 0, -7.8f), new Vector3(0, 3.8f, -8.8f), 0.45f);
            for (int i = 0; i < 11; i++)
            {
                float z = -7 + i * 1.35f, wide = 2.6f * Mathf.Sqrt(Mathf.Max(0.08f, 1 - Mathf.Pow(z / 8.6f, 2))), high = 3.1f + 0.02f * z * z;
                foreach (int a in new[] { -1, 1 })
                {
                    float left = a == side && i % 4 == 2 ? 0.45f : 1; // some ribs are broken
                    Vector3 low = new Vector3(a * wide * 0.75f, 0.7f, z), mid = new Vector3(a * wide, 1.9f, z);
                    Beam(ship, wood, new Vector3(0, 0.1f, z), low, 0.22f);
                    Beam(ship, wood, low, mid, 0.2f);
                    if (left > 0.9f) Beam(ship, wood, mid, new Vector3(a * wide * 1.02f, high, z), 0.18f);
                    if (i < 10 && (i * 7 + a) % 5 != 0)
                    {
                        float next = 2.6f * Mathf.Sqrt(Mathf.Max(0.08f, 1 - Mathf.Pow((z + 1.35f) / 8.6f, 2)));
                        foreach (float y in new[] { 0.85f, 1.3f, 1.8f }) if ((i + Mathf.RoundToInt(y * 10)) % 4 != 1)
                            Box(ship, wood, new Vector3(a * (wide + next) * 0.5f * Mathf.Lerp(0.8f, 1.02f, (y - 0.7f) / 1.2f), y, z + 0.67f), new Vector3(0.08f, 0.4f, 1.5f), Quaternion.Euler(0, Mathf.Atan2(a * (next - wide), 1.35f) * Mathf.Rad2Deg, a * -14));
                    }
                }
            }
            Beam(ship, wood, new Vector3(0, 0.2f, 0.6f), new Vector3(0.5f, 8.6f, 1.6f), 0.34f);
            Beam(ship, wood, new Vector3(-2, 6.4f, 1.1f), new Vector3(2.6f, 6.9f, 1.6f), 0.18f);
            s.Shine(x, 0, 1.6f, 16, 18, Tone.Bog);
            s.Flame(x, 0, 1.4f, 0.13f, Tone.Bog);
            s.Done();
        }

        /// A village stood here once. The point of its chapel still looks out of the moor.
        static void DrownedSpire(Side s, int side)
        {
            float x = side * 11.5f;
            s.Clear(x, 0, 5);
            s.Clear(side * 6, 0, 3.5f);
            var tip = new GameObject("Spire").transform;
            tip.SetParent(s.Props, false);
            tip.localPosition = s.On(x, 0, -1.4f);
            tip.localRotation = Quaternion.Euler(-9, 30, side * 13);
            Box(tip, stone, new Vector3(0, 0.6f, 0), new Vector3(3.6f, 4, 3.6f));
            foreach (int a in new[] { -1, 1 }) { Box(tip, dark, new Vector3(a * 1.8f, 1.7f, 0), new Vector3(0.06f, 1.3f, 0.9f)); Box(tip, dark, new Vector3(0, 1.7f, a * 1.8f), new Vector3(0.9f, 1.3f, 0.06f)); }
            Shown(Lathe(4, true, (3, 0), (2, 1.2f), (0, 7)), wood, tip, Vector3.up * 2.6f, Quaternion.Euler(0, 45, 0), Vector3.one);
            Box(tip, iron, new Vector3(0, 10, 0), new Vector3(0.09f, 1.6f, 0.09f));
            Box(tip, iron, new Vector3(0, 10.2f, 0), new Vector3(0.8f, 0.09f, 0.09f));
            s.Flame(x - side * 1.4f, 0, 0.6f, 0.12f, Tone.Bog);
            s.Shine(x - side * 2.4f, 0, 1.4f, 15, 16, Tone.Bog);
            s.Done();
        }

        static void StiltHut(Side s, int side)
        {
            float x = side * 12, floor = s.On(x, 0).y + 1.7f;
            s.Clear(x, 0, 5.5f);
            s.Clear(side * 6, -1, 3.5f);
            Vector3 V(float dx, float y, float z) => new Vector3(x + side * dx, floor + y, z);
            foreach (int a in new[] { -1, 1 })
                foreach (int b in new[] { -1, 0, 1 }) Box(s.Props, wood, V(a * 1.9f, -1, b * 2.1f), new Vector3(0.24f, 4, 0.24f), Quaternion.Euler(a * 2, 0, b * 3));
            Box(s.Props, wood, V(-0.4f, 0, 0), new Vector3(5.4f, 0.16f, 5));
            Box(s.Props, wood, V(1.8f, 1.2f, 0), new Vector3(0.12f, 2.4f, 4.2f));
            foreach (int b in new[] { -1, 1 }) Box(s.Props, wood, V(0.2f, 1.2f, b * 2.1f), new Vector3(3.3f, 2.4f, 0.12f), Quaternion.Euler(0, 0, 1.5f * b));
            foreach (int b in new[] { -1, 1 }) Box(s.Props, wood, V(-1.4f, 1.2f, b * 1.45f), new Vector3(0.12f, 2.4f, 1.3f));
            Box(s.Props, wood, V(0.1f, 2.75f, 0), new Vector3(5.4f, 0.4f, 5.6f), Quaternion.Euler(0, 0, side * 14));
            for (int i = 0; i < 5; i++) Box(s.Props, wood, V(-3.4f - i * 0.32f, -0.25f - i * 0.34f, 0), new Vector3(0.36f, 0.08f, 1.2f));
            for (int i = 0; i < 22; i++) Beam(s.Props, wood, s.On(x + Random.Range(-0.5f, 0.5f), 4.4f + Random.Range(-0.7f, 0.7f), 0), s.On(x + Random.Range(-0.2f, 0.2f), 4.4f + Random.Range(-0.2f, 0.2f), 2.1f), 0.07f); // a sheaf of reeds
            Kit.Flame(s.Props, s.Props.TransformPoint(V(0.4f, 1, 0.4f)), 0.12f, Tone.Candle);
            Kit.PointLight(s.Lights, s.Props.TransformPoint(V(-0.6f, 1.5f, 0)), 13, 14, Tone.Candle);
            s.Done();
        }

        static void FishRacks(Side s, int side)
        {
            for (int row = 0; row < 3; row++)
            {
                float x = side * (6.6f + row * 2.3f), from = -5 + row * 1.4f, to = from + 7;
                foreach (float z in new[] { from, to }) foreach (int a in new[] { -1, 1 }) Beam(s.Props, wood, s.Solid(x + a * 0.5f, z, -0.1f), s.On(x - a * 0.1f, z, 2.2f), 0.1f);
                Beam(s.Props, wood, s.On(x, from - 0.4f, 2), s.On(x, to + 0.4f, 2), 0.09f);
                for (int i = 0; i < 15; i++) if ((i + row) % 6 != 2) Box(s.Props, iron, s.On(x, from + 0.3f + i * 0.45f, 1.62f), new Vector3(0.05f, 0.56f, 0.17f), Quaternion.Euler(Random.Range(-7, 7f), Random.Range(-40, 40f), 0));
                s.Clear(x, (from + to) / 2, 4.4f);
            }
            s.Add("Miscellaneous/basket", side * 5.6f, 4.2f, 20);
            s.Add("Miscellaneous/Barrels/barrel.003", side * 13.4f, 0, 0);
            s.Lamp(LampKind.Hook, Tone.Bog, side * 5.2f, -6.6f, -90, 1);
            s.Done();
        }
    }
}
