using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// The places where the other roads end: abbey, mine, border fort and harbour, and the lanterns of the village.
    /// Each has a level yard. Its own metres: z runs on in the direction in which the carriage arrives, x to the right of that, 0 in the middle.
    /// The carriage stops at z -7 with the horses before it, the road ends at z 13. The right side near the middle stays free for the king.
    static partial class PlaceBuilder
    {
        static Material wood, stone, iron, bronze, dark, red, coal, warm;

        public static void Build(Transform parent)
        {
            Random.InitState(60413);
            wood = Kit.Load("Fences/big_fence").GetComponentInChildren<MeshRenderer>().sharedMaterial;
            stone = Kit.Load("Castle walls/stone_half_wall").GetComponentInChildren<MeshRenderer>().sharedMaterial;
            iron = Paint("Iron", new Color(0.12f, 0.12f, 0.13f), 0.45f);
            bronze = Paint("Bronze", new Color(0.36f, 0.25f, 0.11f), 0.62f);
            dark = Paint("Dark", Color.black, 0, true);
            red = Paint("Cloth", new Color(0.32f, 0.03f, 0.03f), 0.05f);
            coal = Paint("Ore", new Color(0.09f, 0.085f, 0.1f), 0.5f);
            warm = Paint("Deep", new Color(0.42f, 0.16f, 0.035f), 0, true);
            Abbey(new Spot(Goal.Abbey, parent));
            Mine(new Spot(Goal.Mine, parent));
            Fort(new Spot(Goal.Fort, parent));
            Harbour(new Spot(Goal.Harbour, parent));
            VillageLanterns(Kit.Group("Village Lanterns", parent));
        }

        // ---------------------------------------------------------------- Shapes

        static Material Paint(string name, Color color, float smoothness, bool unlit = false)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/" + (unlit ? "Unlit" : "Lit")));
            m.SetColor("_BaseColor", color);
            if (!unlit) m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, Kit.Generated + "/Materials/Place_" + name + ".mat");
            return m;
        }

        static Transform Shown(Mesh mesh, Material material, Transform parent, Vector3 at, Quaternion turn, Vector3 size)
        {
            var t = new GameObject("Shape").transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localRotation = turn;
            t.localScale = size;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }

        static Transform Box(Transform parent, Material material, Vector3 at, Vector3 size, Quaternion? turn = null)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.SetParent(parent, false);
            box.localPosition = at;
            box.localRotation = turn ?? Quaternion.identity;
            box.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            return box;
        }

        /// A beam between two points.
        static Transform Beam(Transform parent, Material material, Vector3 from, Vector3 to, float thick)
        {
            Vector3 way = to - from;
            return Box(parent, material, (from + to) / 2, new Vector3(thick, thick, way.magnitude), Quaternion.LookRotation(way, Mathf.Abs(way.normalized.y) > 0.98f ? Vector3.forward : Vector3.up));
        }

        /// Something round about the y axis, from a list of radius and height, from below to above. Hollow things are seen from inside too.
        static Mesh Lathe(int sides, bool hollow, params (float r, float y)[] profile)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int skin = 0; skin < (hollow ? 2 : 1); skin++)
            {
                int first = points.Count;
                foreach (var (r, y) in profile)
                    for (int s = 0; s <= sides; s++)
                    {
                        float a = s * Mathf.PI * 2 / sides;
                        points.Add(new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r));
                        uvs.Add(new Vector2(s * 2f / sides, y * 0.4f));
                    }
                for (int p = 0; p + 1 < profile.Length; p++)
                    for (int s = 0; s < sides; s++)
                    {
                        int low = first + p * (sides + 1) + s, up = low + sides + 1;
                        if (skin == 0) triangles.AddRange(new[] { low + 1, up + 1, up, low + 1, up, low });
                        else triangles.AddRange(new[] { low + 1, up, up + 1, low + 1, low, up });
                    }
            }
            return Finished(points, uvs, triangles);
        }

        static Mesh Finished(List<Vector3> points, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = "Shape" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// Things that move or light up later: one mesh, without a collider.
        static void Alive(Transform root, string name)
        {
            Kit.Merge(root, "Place_" + name, false, 0.008f);
            GameObjectUtility.SetStaticEditorFlags(root.gameObject, 0);
        }

        /// One of the places, with its own metres.
        internal class Spot
        {
            public readonly Yard Yard;
            public readonly Vector2 Forward, Right;
            public readonly float Facing, Floor;
            public readonly Transform Root, Props, Lights;

            public Spot(Goal goal, Transform parent)
            {
                Yard = YardOf(goal);
                var way = Ways[(int)goal + 3];
                Forward = (Route[way.From] - Yard.At).normalized;
                Right = new Vector2(Forward.y, -Forward.x);
                Facing = Mathf.Atan2(Forward.x, Forward.y) * Mathf.Rad2Deg;
                Floor = Yard.Height;
                if (parent == null) return;
                Root = Kit.Group(goal.ToString(), parent, new Vector3(Yard.At.x, Floor, Yard.At.y));
                Props = Kit.Group("Props", Root, Root.position);
                Props.rotation = Quaternion.Euler(0, Facing, 0); // children live in the place's own metres
                Lights = Kit.Group("Lights", Root, Root.position);
            }

            public Vector2 Flat(float x, float z) => Yard.At + Right * x + Forward * z;
            public Vector3 Above(float x, float z, float height = 0) { var p = Flat(x, z); return new Vector3(p.x, Floor + height, p.y); }
            public Vector3 At(float x, float z, float lift = 0) { var p = Flat(x, z); return new Vector3(p.x, Kit.GroundAt(p.x, p.y) + lift, p.y); }

            /// A piece of the packs on the floor of the yard.
            public Transform Add(string piece, float x, float z, float yaw = 0, float scale = 1, float height = 0) => Kit.Put(piece, Props, Above(x, z, height), Facing + yaw, scale);

            /// Rocks and trees of the nature pack in their simpler version.
            public Transform Nature(string piece, float x, float z, float yaw, float scale, float height = 0) =>
                Kit.Piece("Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Nature/" + piece, Props, new Vector3(x, height, z), Quaternion.Euler(0, yaw, 0), scale, 1);

            /// A building that was made before. It gets another name, so that nobody takes it for a part of village or castle.
            public Transform Place(string made, float x, float z, float yaw, float scale = 1, float height = 0)
            {
                var t = Kit.Place(Kit.Load(Kit.Generated + "/Prefabs/" + made), Root, Above(x, z, height), Facing + yaw, scale);
                t.name = "Place_" + made;
                return t;
            }

            public void Level(float x, float z, float radius, float blend = 6, float height = 0)
            {
                Kit.Flatten(Flat(x, z), radius, blend, Floor + height);
                Clear(x, z, radius + 1);
            }
            public void Clear(float x, float z, float radius) { var p = Flat(x, z); Kit.Clearings.Add(new Vector3(p.x, p.y, radius)); }

            public void Lamp(LampKind kind, Tone tone, float x, float z, float yaw = 0, float power = 1) => RoadLights.Place(kind, tone, Lights, At(x, z), Facing + yaw, power);

            public void Fire(float x, float z, float size, Tone tone = Tone.Amber)
            {
                Add("Complex prefabs/Three firewoods", x, z, x * 31, size, 0.12f * size);
                Kit.Flame(Props, Above(x, z, 0.62f * size), 0.34f * size, tone);
                Kit.Flame(Props, Above(x + 0.25f * size, z + 0.1f, 0.48f * size), 0.2f * size, tone);
                Kit.PointLight(Lights, Above(x, z, 1.4f), 16, 16);
            }

            /// Something that is not merged with the rest.
            public Transform Group(string name, float x, float z, float height, float yaw = 0)
            {
                var t = Kit.Group(name, Root, Above(x, z, height));
                t.rotation = Quaternion.Euler(0, Facing + yaw, 0);
                return t;
            }

            public DestinationWork Done(string host, Vector3 king, Vector3 work, Transform moves, Transform turns, Transform lit, Light sweep = null)
            {
                Kit.Merge(Props, "Place_" + Yard.Goal, true, 0.02f);
                Clear(0, 0, Yard.Radius);
                Vector3 kingAt = Above(king.x, king.z), thing = Above(work.x, work.z, work.y), way = Walker.Flat(thing - kingAt).normalized;
                var d = Root.gameObject.AddComponent<DestinationWork>();
                d.Setup(Yard.Goal, host, kingAt, kingAt + way * 1.6f, thing);
                d.Give(moves, turns, lit != null ? lit.gameObject : null, sweep);
                return d;
            }
        }

        // ---------------------------------------------------------------- The abbey

        /// A chapel on the hill, a cloister, graves, and the bell in an open tower.
        static void Abbey(Spot s)
        {
            s.Level(-4, 35, 14, 9);
            s.Place("Castle_Chapel", -4, 34, 90, 0.7f);
            Kit.PointLight(s.Lights, s.Above(-4, 24.5f, 3), 13, 12, Tone.Candle);
            Kit.PointLight(s.Lights, s.Above(-4, 34, 4), 14, 15, Tone.Candle);

            // The tower: a round shaft, four pillars, and a pointed roof over the bell.
            const float x = 13, z = 18, top = 7.44f;
            var tower = Kit.Module("Place_BellTower", r =>
            {
                var shaft = Kit.Group("Shaft", r);
                CastleBuilder.Tower(shaft, Vector3.zero, false, 2, false);
                shaft.localScale = Vector3.one * 0.62f;
                for (int i = 0; i < 4; i++)
                {
                    float a = i % 2 * 2 - 1, b = i / 2 * 2 - 1;
                    Box(r, stone, new Vector3(a * 1.75f, top + 1.9f, b * 1.75f), new Vector3(0.62f, 3.8f, 0.62f), Quaternion.Euler(0, a * b * 3, 0));
                    Box(r, stone, a > 0 ? new Vector3(0, top + 3.75f, b * 1.75f) : new Vector3(b * 1.75f, top + 3.75f, 0), a > 0 ? new Vector3(4.4f, 0.5f, 0.75f) : new Vector3(0.75f, 0.5f, 4.4f));
                }
                Box(r, wood, new Vector3(0, top + 3.45f, 0), new Vector3(3.6f, 0.3f, 0.3f));
                Shown(Lathe(4, true, (3.35f, 0), (2.1f, 1.5f), (0, 4.6f)), wood, r, Vector3.up * (top + 3.9f), Quaternion.Euler(0, 45, 0), Vector3.one);
                Box(r, iron, new Vector3(0, top + 9.1f, 0), new Vector3(0.09f, 1.5f, 0.09f));
                Box(r, iron, new Vector3(0, top + 9.4f, 0), new Vector3(0.7f, 0.09f, 0.09f));
            }, true, 0.006f);
            Kit.Place(tower, s.Root, s.Above(x, z), s.Facing + 8);

            var bell = s.Group("Bell", x, z, top + 3.3f, 8);
            Shown(Lathe(14, true, (1.05f, -2.3f), (0.98f, -2.12f), (0.74f, -1.55f), (0.62f, -0.9f), (0.5f, -0.5f), (0.2f, -0.32f), (0, -0.3f)), bronze, bell, Vector3.zero, Quaternion.identity, Vector3.one);
            Box(bell, iron, new Vector3(0, -0.15f, 0), new Vector3(0.24f, 0.4f, 0.24f));
            Box(bell, iron, new Vector3(0, -1.6f, 0), new Vector3(0.09f, 1.5f, 0.09f));
            Shown(Lathe(6, false, (0, -0.2f), (0.2f, 0), (0, 0.2f)), iron, bell, new Vector3(0, -2.35f, 0), Quaternion.identity, Vector3.one);
            Alive(bell, "Bell");

            Kit.PointLight(s.Lights, s.Above(x - 1.6f, z - 2.6f, top + 0.6f), 13, 12, Tone.Moon, LampHabit.Breathing); // so that the silent bell can be seen
            // Afterwards candles burn below the bell and on the steps.
            var lit = s.Group("Afterwards", x, z, 0, 8);
            for (int i = 0; i < 4; i++) Kit.Flame(lit, lit.TransformPoint(i % 2 * 3 - 1.5f, top + 0.32f, i / 2 * 3 - 1.5f), 0.17f, Tone.Candle);
            for (int i = 0; i < 9; i++) Kit.Flame(lit, s.Above(-5.6f + i * 0.9f, 18.2f + Mathf.Sin(i * 2.3f) * 0.6f, 0.2f), 0.08f, Tone.Candle);
            Alive(lit, "AbbeyCandles");
            Kit.PointLight(lit, lit.TransformPoint(0, top + 1.1f, 0), 22, 46, Tone.Candle, LampHabit.Breathing);

            // A tall cross where the road ends.
            Shown(Lathe(4, false, (1.5f, 0), (1.5f, 0.3f), (1.05f, 0.3f), (1.05f, 0.62f), (0, 0.62f)), stone, s.Props, new Vector3(-1.4f, 0, 17), Quaternion.Euler(0, 45, 0), Vector3.one);
            Box(s.Props, stone, new Vector3(-1.4f, 2.5f, 17), new Vector3(0.42f, 4, 0.36f), Quaternion.Euler(0, 0, 2));
            Box(s.Props, stone, new Vector3(-1.46f, 3.5f, 17), new Vector3(1.9f, 0.38f, 0.34f), Quaternion.Euler(0, 0, 2));

            // The cloister: pillars, a lean-to roof and its back wall. One pillar has fallen.
            var pillar = Lathe(8, false, (0.36f, 0), (0.36f, 0.24f), (0.23f, 0.34f), (0.2f, 2.5f), (0.34f, 2.7f), (0.34f, 2.95f), (0, 2.95f));
            for (int i = 0; i < 7; i++)
            {
                float at = -11 + i * 3.7f;
                if (i == 2) Shown(pillar, stone, s.Props, new Vector3(-14.4f, 0.3f, at - 0.6f), Quaternion.Euler(88, 62, 0), Vector3.one);
                else Shown(pillar, stone, s.Props, new Vector3(-16, 0.02f, at), Quaternion.Euler(Random.Range(-1.4f, 1.4f), 0, Random.Range(-1.4f, 1.4f)), Vector3.one);
                if (i < 6)
                {
                    Box(s.Props, wood, new Vector3(-16, 3.1f, at + 1.85f), new Vector3(0.3f, 0.28f, 3.9f));
                    if (i != 4) Box(s.Props, wood, new Vector3(-17.9f, 3.65f, at + 1.85f), new Vector3(4.5f, 0.12f, 3.6f), Quaternion.Euler(Random.Range(-1, 1f), 0, -14 + Random.Range(-1.5f, 1.5f)));
                    Box(s.Props, stone, new Vector3(-19.8f, 1.9f, at + 1.85f), new Vector3(0.6f, 4.4f, 3.72f));
                    if (i % 2 == 1) s.Add("Chairs/Benches/bench.002", -19, at + 1.8f, 90);
                }
            }
            foreach (var g in new[] { new Vector3(17, -13, 24), new Vector3(-21, 21, -30) })
            {
                if (g.x < 0) s.Level(g.x, g.y, 8, 7);
                s.Place("Castle_Graves", g.x, g.y, g.z, 0.92f, -0.05f);
            }
            s.Place("Castle_Well", -9.5f, 6, 40);
            s.Add("Miscellaneous/bucket", -8, 7.4f, 20);
            s.Add("Chairs/Benches/bench", 5.4f, 16.6f, 12);
            s.Add("Miscellaneous/Barrels/barrel.003", 9, 19.3f, 0);
            s.Add("Miscellaneous/basket", 8.4f, 18, 30);

            s.Lamp(LampKind.Candles, Tone.Candle, -3.4f, 16.6f, 0, 1.1f);
            s.Lamp(LampKind.Candles, Tone.Candle, 1.3f, 20.6f, 0, 1);
            s.Lamp(LampKind.Hook, Tone.Candle, 5, -14, 200, 1.1f);
            s.Lamp(LampKind.Hook, Tone.Candle, -5.2f, -17, 20, 1);
            s.Lamp(LampKind.Post, Tone.Candle, 16.8f, 7, 250, 1.3f);
            s.Lamp(LampKind.Candles, Tone.Candle, -14.6f, 6.5f, 90, 1);
            s.Lamp(LampKind.Bowl, Tone.Candle, -14.6f, -7, 90, 1);
            s.Lamp(LampKind.Candles, Tone.Ghost, 18, -10, 0, 0.8f);
            s.Done("Abbot", new Vector3(7.5f, 0, 0.5f), new Vector3(x, top + 1.9f, z), bell, null, lit);
        }

        // ---------------------------------------------------------------- The mine

        const string Stones = "EA_Swamp_Stones_02a_PRE";

        /// A barred gate in the mountain side, the wheel over the shaft, huts, and ore carts on their rails.
        static void Mine(Spot s)
        {
            // The mountain behind the gate.
            foreach (var hill in new[] { new Vector4(9, 42, 9, 11), new Vector4(26, 34, 6, 8), new Vector4(-6, 42, 7, 7.5f), new Vector4(17, 46, 9, 14) })
                Kit.Flatten(s.Flat(hill.x, hill.y), hill.z, 11, s.Floor + hill.w);
            const float x = 9, z = 21.5f;
            var p = s.Props;
            foreach (var (deep, tilt) in new[] { (0f, 1.5f), (1.7f, -2f), (3f, 1f) })
            {
                foreach (int side in new[] { -1, 1 }) Box(p, wood, new Vector3(x + side * 2.7f, 2.1f, z + deep), new Vector3(0.46f, 4.4f, 0.46f), Quaternion.Euler(0, 0, tilt * side));
                Box(p, wood, new Vector3(x, 4.35f, z + deep), new Vector3(6.5f, 0.5f, 0.55f), Quaternion.Euler(0, 0, tilt * 0.5f));
            }
            foreach (int side in new[] { -1, 1 }) Box(p, stone, new Vector3(x + side * 3.05f, 2.1f, z + 1.8f), new Vector3(0.5f, 4.4f, 3.8f));
            Box(p, wood, new Vector3(x, 4.7f, z + 1.8f), new Vector3(6.6f, 0.25f, 3.9f));
            Box(p, dark, new Vector3(x, 2.2f, z + 3.5f), new Vector3(6, 4.6f, 0.1f));
            Box(p, wood, new Vector3(x, 0.04f, z + 1.6f), new Vector3(5.2f, 0.1f, 3.6f));
            // The frame in which the bars go up, with the king's sign on it.
            foreach (int side in new[] { -1, 1 })
            {
                Box(p, iron, new Vector3(x + side * 2.45f, 4.2f, z - 0.45f), new Vector3(0.24f, 8.6f, 0.34f));
                Beam(p, wood, new Vector3(x + side * 4.6f, 0, z - 0.2f), new Vector3(x + side * 2.6f, 7.8f, z - 0.1f), 0.3f);
            }
            Box(p, wood, new Vector3(x, 8.5f, z - 0.45f), new Vector3(6.4f, 0.5f, 0.6f));
            Shown(Lathe(10, false, (0.45f, -0.4f), (0.45f, 0.4f)), wood, p, new Vector3(x, 9, z - 0.45f), Quaternion.Euler(0, 0, 90), Vector3.one);
            Box(p, bronze, new Vector3(x, 5.6f, z - 0.75f), new Vector3(1.1f, 1.1f, 0.12f), Quaternion.Euler(0, 0, 45));

            var bars = s.Group("Bars", x, z - 0.45f, 0);
            for (int i = 0; i < 8; i++)
            {
                Box(bars, iron, new Vector3(-2.1f + i * 0.6f, 2.05f, 0), new Vector3(0.13f, 4, 0.13f));
                Shown(Lathe(4, false, (0, 0), (0.1f, 0.26f)), iron, bars, new Vector3(-2.1f + i * 0.6f, -0.1f, 0), Quaternion.identity, Vector3.one);
            }
            foreach (float y in new[] { 0.6f, 1.75f, 2.9f, 3.95f }) Box(bars, iron, new Vector3(0, y, 0.03f), new Vector3(4.7f, 0.16f, 0.1f));
            Alive(bars, "Bars");

            var lit = s.Group("Afterwards", x, z, 0);
            Box(lit, warm, new Vector3(0, 2.2f, 3.4f), new Vector3(4.9f, 4.2f, 0.05f));
            Kit.Flame(lit, lit.TransformPoint(-1.7f, 2.6f, 2.3f), 0.26f);
            Kit.Flame(lit, lit.TransformPoint(1.8f, 2.9f, 1.4f), 0.24f);
            Kit.Flame(lit, lit.TransformPoint(0.4f, 1.1f, 3), 0.2f);
            Alive(lit, "MineLight");
            Kit.PointLight(lit, lit.TransformPoint(0, 2.4f, 0.9f), 26, 74, Tone.Amber, LampHabit.Breathing);

            // Rock around and above it.
            foreach (var r in new[] { new Vector4(3.6f, 24, 30, 2.1f), new Vector4(14.6f, 24.2f, 200, 2.2f), new Vector4(1, 26.5f, 100, 2.6f), new Vector4(18.5f, 26, 310, 2.7f), new Vector4(-4, 25, 10, 1.7f), new Vector4(22, 21, 77, 1.6f) })
                s.Nature(Stones, r.x, r.y, r.z, r.w, s.At(r.x, r.y).y - s.Floor - 0.5f);
            s.Nature(Stones, 8.4f, 26.4f, -80, 1.9f, 4.4f);
            s.Nature(Stones, 11.5f, 27.5f, 40, 2.2f, 5);

            // Rails and carts.
            for (int i = 0; i < 14; i++) Box(p, wood, new Vector3(x + Random.Range(-0.05f, 0.05f), 0.03f, 8 + i), new Vector3(1.5f, 0.08f, 0.2f), Quaternion.Euler(0, Random.Range(-5, 5f), 0));
            foreach (int side in new[] { -1, 1 }) Box(p, iron, new Vector3(x + side * 0.45f, 0.1f, 14.4f), new Vector3(0.07f, 0.09f, 13.4f));
            Box(p, wood, new Vector3(x, 0.45f, 7.6f), new Vector3(1.5f, 0.35f, 0.3f));
            Cart(p, new Vector3(13.6f, 0, 14.5f), Quaternion.Euler(0, 24, 0), true);
            Cart(p, new Vector3(-6.6f, 0, 14.6f), Quaternion.Euler(0, 78, 0), true);
            Cart(p, new Vector3(3, 0.35f, 18.2f), Quaternion.Euler(0, 130, 74), false);
            for (int i = 0; i < 13; i++) Box(p, coal, new Vector3(4.4f + Random.Range(-1.1f, 1.1f), 0.12f, 17.2f + Random.Range(-1, 1f)), Vector3.one * Random.Range(0.2f, 0.45f), Random.rotation);

            // The winding gear over the old shaft.
            const float gx = -12.5f, gz = 14.5f;
            foreach (int a in new[] { -1, 1 })
                foreach (int b in new[] { -1, 1 }) Beam(p, wood, new Vector3(gx + a * 2.3f, -0.2f, gz + b * 2.6f), new Vector3(gx + a * 0.75f, 8.4f, gz + b * 0.5f), 0.32f);
            foreach (float y in new[] { 2.8f, 5.6f })
            {
                float wide = Mathf.Lerp(2.3f, 0.75f, y / 8.4f), long_ = Mathf.Lerp(2.6f, 0.5f, y / 8.4f);
                foreach (int a in new[] { -1, 1 }) { Beam(p, wood, new Vector3(gx + a * wide, y, gz - long_), new Vector3(gx + a * wide, y, gz + long_), 0.18f); Beam(p, wood, new Vector3(gx - wide, y, gz + a * long_), new Vector3(gx + wide, y, gz + a * long_), 0.18f); }
            }
            foreach (int a in new[] { -1, 1 }) Box(p, wood, new Vector3(gx + a * 0.75f, 8.5f, gz), new Vector3(0.3f, 0.34f, 1.7f));
            Shown(Lathe(8, true, (1.25f, 0), (1.25f, 0.9f)), wood, p, new Vector3(gx, 0, gz), Quaternion.identity, Vector3.one);
            Box(p, dark, new Vector3(gx, 0.7f, gz), new Vector3(1.7f, 0.05f, 1.7f));
            Beam(p, iron, new Vector3(gx, 0.7f, gz - 0.1f), new Vector3(gx, 8.8f, gz - 0.1f), 0.05f);
            Beam(p, iron, new Vector3(gx, 9.6f, gz + 1.1f), new Vector3(gx - 0.4f, 1.4f, gz + 8), 0.05f);
            Shown(Lathe(8, false, (0.6f, -1), (0.6f, 1)), wood, p, new Vector3(gx - 0.4f, 1.1f, gz + 8.2f), Quaternion.Euler(0, 0, 90), Vector3.one);
            var wheel = s.Group("Wheel", gx, gz, 8.9f);
            var spin = Kit.Group("Spin", wheel, wheel.position);
            Shown(Lathe(16, true, (1.3f, -0.08f), (1.3f, 0.08f)), wood, spin, Vector3.zero, Quaternion.Euler(0, 0, 90), Vector3.one);
            Shown(Lathe(16, true, (1.12f, -0.08f), (1.12f, 0.08f)), iron, spin, Vector3.zero, Quaternion.Euler(0, 0, 90), Vector3.one);
            for (int i = 0; i < 4; i++) Box(spin, wood, Vector3.zero, new Vector3(0.1f, 2.5f, 0.12f), Quaternion.Euler(i * 45, 0, 0));
            Box(spin, iron, Vector3.zero, new Vector3(1.6f, 0.14f, 0.14f));
            Alive(spin, "MineWheel");

            // Where the miners live.
            s.Level(-21, 0, 8, 6);
            s.Place("Castle_HouseA", -19.5f, -1, 96);
            s.Level(19, -14, 8, 6);
            s.Place("Castle_HouseA", 18.5f, -14, -62, 0.94f);
            s.Place("Castle_Goods", 16.5f, -2, 20);
            s.Add("Miscellaneous/Pile of planks/pile_of_planks.002", -9, 8.6f, 14);
            s.Add("Miscellaneous/rack_for_weapons_small", 17.6f, 5.4f, -80);
            s.Add("Miscellaneous/anvil", -8, -9, 40);
            s.Fire(-9, 1.2f, 0.95f);
            s.Lamp(LampKind.Hook, Tone.Ghost, 5, -13, 190, 1.2f);
            s.Lamp(LampKind.Post, Tone.Moon, -5, -17, 20, 1);
            s.Lamp(LampKind.Hook, Tone.Ghost, 15.8f, 9.4f, 240, 1.2f);
            s.Lamp(LampKind.Brazier, Tone.Ember, 4.6f, 14.6f, 0, 1.1f);
            s.Lamp(LampKind.Post, Tone.Ghost, -8.4f, 17.4f, 130, 1);
            s.Lamp(LampKind.Hook, Tone.Moon, -13.4f, -8, 80, 1);
            s.Lamp(LampKind.Stump, Tone.Ghost, 13.4f, 18.4f, 0, 0.8f);
            s.Done("Foreman", new Vector3(6.8f, 0, 0), new Vector3(x, 2.6f, z - 0.4f), bars, spin, lit);
        }

        static void Cart(Transform parent, Vector3 at, Quaternion turn, bool full)
        {
            var c = new GameObject("Cart").transform;
            c.SetParent(parent, false);
            c.localPosition = at;
            c.localRotation = turn;
            Box(c, wood, new Vector3(0, 0.5f, 0), new Vector3(1, 0.1f, 1.7f));
            foreach (int a in new[] { -1, 1 })
            {
                Box(c, wood, new Vector3(a * 0.6f, 0.92f, 0), new Vector3(0.08f, 0.85f, 1.8f), Quaternion.Euler(0, 0, -a * 13));
                Box(c, wood, new Vector3(0, 0.92f, a * 0.86f), new Vector3(1.24f, 0.8f, 0.08f));
                Box(c, iron, new Vector3(0, 1.2f, a * 0.9f), new Vector3(1.4f, 0.09f, 0.06f));
                foreach (int b in new[] { -1, 1 }) Shown(Lathe(8, false, (0, -0.05f), (0.24f, -0.05f), (0.24f, 0.05f), (0, 0.05f)), iron, c, new Vector3(a * 0.45f, 0.24f, b * 0.5f), Quaternion.Euler(0, 0, 90), Vector3.one);
            }
            if (full) for (int i = 0; i < 9; i++) Box(c, coal, new Vector3(Random.Range(-0.38f, 0.38f), Random.Range(1.05f, 1.32f), Random.Range(-0.6f, 0.6f)), Vector3.one * Random.Range(0.25f, 0.5f), Random.rotation);
        }
    }
}
