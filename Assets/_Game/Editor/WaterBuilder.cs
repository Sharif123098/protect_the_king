using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static ProtectTheKing.EditorTools.WorldLayout;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace ProtectTheKing.EditorTools
{
    /// Rivers, lakes and waterfalls, with their boulders and mist. The ground, already carved, clips the water's edges.
    static class WaterBuilder
    {
        const string Stones = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Nature/EA_Swamp_Stones_02a_PRE";
        const float PieceLength = 150;
        static Material water, foam, fall;
        static Mesh[] boulders;
        static Material stone;
        static int triangleCount, rendererCount;

        public static void Build(Transform parent)
        {
            triangleCount = rendererCount = 0;
            water = Save("Water", new Material(Find("Water")));
            // The foam ring lies on top of the water: drawn after it, without hiding it.
            foam = new Material(water);
            foam.SetFloat("_ZWrite", 0);
            foam.renderQueue = (int)RenderQueue.Transparent - 40;
            Save("WaterFoam", foam);
            fall = Save("Waterfall", new Material(Find("Waterfall")));
            MakeBoulders();

            var root = Kit.Group("Water", parent);
            for (int i = 0; i < Lakes.Length; i++) BuildLake(root, Lakes[i], i);
            int falls = Mathf.Max(1, Rivers.Sum(r => FallsOf(r).Length));
            for (int r = 0; r < Rivers.Length; r++)
            {
                BuildRiver(root, Rivers[r], r);
                foreach (int i in FallsOf(Rivers[r])) BuildFall(root, Rivers[r], i, "Water_Fall_" + r + "_" + i, Mathf.Clamp(420 / falls, 10, 26));
            }
            foreach (var mesh in boulders) Object.DestroyImmediate(mesh);
            Debug.Log("PTK water: " + triangleCount + " triangles, " + rendererCount + " renderers, " + falls + " falls");
        }

        static int[] FallsOf(River river) => river.Falls ?? new int[0];

        static Shader Find(string name)
        {
            var shader = Shader.Find("ProtectTheKing/" + name);
            if (shader == null) throw new System.InvalidOperationException("Missing shader ProtectTheKing/" + name);
            return shader;
        }

        static Material Save(string name, Material material)
        {
            AssetDatabase.CreateAsset(material, Kit.Generated + "/Materials/" + name + ".mat");
            return material;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        static float Range(Random random, float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        /// Collects one mesh, in world coordinates.
        class Sheet
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly List<Vector4> Across = new List<Vector4>(); // tangents
            public readonly List<Vector2> Uv = new List<Vector2>(), Edge = new List<Vector2>();
            public readonly List<Color> Colours = new List<Color>();
            public readonly List<int> Triangles = new List<int>();

            public void Add(Vector3 point, Vector3 across, Vector2 uv, Color colour, Vector2 edge = default)
            {
                Points.Add(point);
                Across.Add(new Vector4(across.x, across.y, across.z, 1));
                Uv.Add(uv);
                Colours.Add(colour);
                Edge.Add(edge);
            }

            /// Joins rows of equal length. Flat water is turned to face up; falling water keeps one winding, so its normals stay smooth.
            public void Join(int first, int rows, int columns, bool faceUp = true)
            {
                for (int r = 0; r < rows - 1; r++)
                    for (int c = 0; c < columns - 1; c++)
                    {
                        int a = first + r * columns + c, b = a + columns;
                        Face(a, b, a + 1, faceUp);
                        Face(a + 1, b, b + 1, faceUp);
                    }
            }

            void Face(int a, int b, int c, bool faceUp)
            {
                var normal = Vector3.Cross(Points[b] - Points[a], Points[c] - Points[a]);
                if (normal.sqrMagnitude < 1e-8f) return;
                Triangles.AddRange(faceUp && normal.y < 0 ? new[] { a, c, b } : new[] { a, b, c });
            }

            public Mesh Save(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = Points.Count < 65000 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
                mesh.SetVertices(Points);
                mesh.SetTangents(Across);
                mesh.SetUVs(0, Uv);
                mesh.SetUVs(1, Edge);
                mesh.SetColors(Colours);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, Kit.Generated + "/Meshes/" + name + ".asset");
                triangleCount += Triangles.Count / 3;
                return mesh;
            }
        }

        static void Show(Transform parent, Mesh mesh, Material material)
        {
            var go = Kit.Group(mesh.name, parent).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic);
            rendererCount++;
        }

        // ---------------------------------------------------------------- rivers

        struct Sample
        {
            public Vector3 Point, Side;
            public float HalfWidth, Foam, Travel;
            public bool InLake;
        }

        static void BuildRiver(Transform parent, River river, int number)
        {
            int start = 0, piece = 0;
            float travel = 0;
            foreach (int end in FallsOf(river).OrderBy(i => i).Append(river.Points.Length - 1))
            {
                var run = Run(river, start, end, ref travel);
                var sheet = new Sheet();
                int rows = 0;
                float length = 0;
                void Flush()
                {
                    if (rows > 1)
                    {
                        sheet.Join(0, rows, 5);
                        Show(parent, sheet.Save("Water_River_" + number + "_" + piece++), water);
                    }
                    sheet = new Sheet();
                    rows = 0;
                    length = 0;
                }
                for (int i = 0; i < run.Count; i++)
                {
                    var s = run[i];
                    // Inside a lake the lake's own surface takes over.
                    if (s.InLake) { Flush(); continue; }
                    if (rows > 0) length += Vector3.Distance(run[i - 1].Point, s.Point);
                    Row(sheet, s);
                    rows++;
                    if (length > PieceLength && i < run.Count - 1) { Flush(); Row(sheet, s); rows = 1; }
                }
                Flush();
                start = end + 1;
            }
        }

        static void Row(Sheet sheet, Sample s)
        {
            float half = s.HalfWidth * 1.35f + 1;
            for (int c = -2; c <= 2; c++)
                sheet.Add(s.Point + s.Side * (c * 0.5f * half), s.Side, new Vector2(c * 0.5f * half, s.Travel), new Color(s.Foam, 1, 0, 1));
        }

        /// The stretch between two falls, with foam where it is steep or just below a fall.
        static List<Sample> Run(River river, int start, int end, ref float travel)
        {
            var run = new List<Sample>();
            var p = river.Points;
            var falls = FallsOf(river);
            bool afterFall = falls.Contains(start - 1), beforeFall = falls.Contains(end);
            float since = 0;
            for (int i = start; i <= end; i++)
            {
                Vector3 along = Flat(p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                if (along == Vector3.zero) along = Vector3.forward;
                float step = 0, slope = 0;
                if (i > start)
                {
                    step = Vector3.Distance(p[i], p[i - 1]);
                    slope = Mathf.Max(0, p[i - 1].y - p[i].y) / Mathf.Max(0.1f, Flat(p[i] - p[i - 1]).magnitude);
                }
                since += step;
                // Steep water covers more metres per second, so the pattern is stretched there.
                travel += step / (1 + Mathf.Min(slope * 7, 2));
                float white = Mathf.Clamp((slope - 0.03f) * 2.2f, 0, 0.6f);
                if (afterFall) white = Mathf.Max(white, Mathf.Exp(-since / 7) * 0.9f);
                if (beforeFall && end - i < 2) white = Mathf.Max(white, 0.45f - 0.2f * (end - i));
                var sample = new Sample
                {
                    Point = p[i], Side = Vector3.Cross(Vector3.up, along), HalfWidth = river.HalfWidths[i],
                    Foam = white, Travel = travel, InLake = InsideLake(p[i])
                };
                // Reach back under the fall, and out over the lip.
                if (i == start && afterFall) run.Add(Moved(sample, -Flat(p[i] - p[i - 1]).normalized * Flat(p[i] - p[i - 1]).magnitude * 0.6f));
                run.Add(sample);
                if (i == end && beforeFall) run.Add(Moved(sample, Flat(p[i + 1] - p[i]).normalized * 0.35f));
            }
            return run;
        }

        static Sample Moved(Sample sample, Vector3 by)
        {
            sample.Point += by;
            sample.Travel += Vector3.Dot(by, Vector3.Cross(sample.Side, Vector3.up));
            return sample;
        }

        static bool InsideLake(Vector3 p) =>
            Lakes.Any(l => Mathf.Abs(l.Centre.y - p.y) < 0.6f && Flat(p - l.Centre).magnitude < l.Radius * 0.7f);

        static void BuildLake(Transform parent, Lake lake, int number)
        {
            const int rings = 7, sides = 36;
            var sheet = new Sheet();
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * Mathf.PI * 2 / sides;
                    var offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (lake.Radius * 1.45f * r / rings);
                    // A little lower than the rivers that run into it, so the two surfaces never flicker.
                    sheet.Add(lake.Centre + offset + Vector3.down * 0.03f, Vector3.right, new Vector2(offset.x, offset.z), new Color(0, 0.12f, 0, 1));
                }
            sheet.Join(0, rings + 1, sides + 1);
            Show(parent, sheet.Save("Water_Lake_" + number), water);
        }

        // ---------------------------------------------------------------- waterfalls

        static void BuildFall(Transform parent, River river, int index, string name, int rocks)
        {
            var random = new Random(name.Aggregate(17, (hash, c) => hash * 31 + c));
            Vector3 lip = river.Points[index], foot = river.Points[index + 1];
            float half = (river.HalfWidths[index] + river.HalfWidths[index + 1]) / 2;
            var out_ = Flat(foot - lip).normalized;
            if (out_ == Vector3.zero) out_ = Vector3.forward;
            var side = Vector3.Cross(Vector3.up, out_);
            var group = Kit.Group(name, parent);

            var sheet = new Sheet();
            // The main curtain is off centre; wide falls get thinner strands beside it.
            int strands = half < 2.5f ? 1 : half < 4.5f ? 2 : 3;
            float mainWidth = half * (strands == 1 ? 1.8f : 1.25f), shift = strands == 1 ? 0 : Range(random, -0.3f, 0.3f) * half;
            Strand(sheet, random, lip, foot, out_, side, shift, mainWidth, 0);
            for (int s = 1; s < strands; s++)
            {
                float direction = strands == 2 ? -Mathf.Sign(shift) : s == 1 ? -1 : 1;
                float width = half * Range(random, 0.3f, 0.5f);
                Strand(sheet, random, lip, foot, out_, side, shift + direction * (mainWidth / 2 + width / 2 + half * Range(random, 0.02f, 0.14f)), width, Range(random, -0.5f, 0.1f));
            }
            Show(group, sheet.Save(name), fall);
            FoamRing(group, name + "_Foam", foot + out_ * 0.6f, half * 1.25f + 1.5f, out_);
            FallMist(group, name + "_Mist", random, lip, foot, out_, side, half);
            FallRocks(group, name, random, lip, foot, out_, side, half, rocks);
        }

        /// One sheet of falling water, from just behind the lip to the pool.
        static void Strand(Sheet sheet, Random random, Vector3 lip, Vector3 foot, Vector3 out_, Vector3 side, float centre, float width, float push)
        {
            float drop = Mathf.Max(1, lip.y - foot.y), reach = Flat(foot - lip).magnitude + 0.8f + push;
            float seconds = Mathf.Sqrt(2 * drop / 9.81f), seed = Range(random, 0, 50);
            int rows = Mathf.Clamp(Mathf.RoundToInt(drop / 1.3f), 7, 16) + 2, columns = Mathf.Clamp(Mathf.RoundToInt(width / 0.9f), 3, 9) + 1;
            int first = sheet.Points.Count;
            float before = lip.y;
            for (int r = 0; r < rows; r++)
            {
                // Row 0 lies on the river behind the lip and fades in; the rest follow the curve of falling water.
                float t = Mathf.Max(0, (r - 1f) / (rows - 2)), forward = r == 0 ? -1.3f : reach * t;
                float y = lip.y + 0.06f - drop * t * t;
                var middle = Flat(lip) + out_ * forward + side * centre;
                // Where the rock sticks out, the water runs over it.
                if (r > 0 && r < rows - 1) y = Mathf.Min(before, Mathf.Max(y, Kit.GroundAt(middle.x, middle.z) + 0.3f));
                before = y;
                float spread = width * (1 + 0.22f * t + (Mathf.PerlinNoise(seed, t * 4) - 0.5f) * 0.35f * t);
                float sway = (Mathf.PerlinNoise(t * 3, seed) - 0.5f) * 0.9f * t;
                float foamy = Mathf.Clamp01(0.15f + Mathf.Pow(t, 3) * 0.85f);
                for (int c = 0; c < columns; c++)
                {
                    float u = c / (columns - 1f), x = (u - 0.5f) * spread;
                    // Folds, and a curve that wraps forward in the middle.
                    float depth = ((Mathf.PerlinNoise(seed + u * width * 0.8f, t * 2) - 0.5f) * 1.3f + (0.25f - (u - 0.5f) * (u - 0.5f)) * 1.2f) * Mathf.Min(1, t * 3);
                    var point = middle + side * (x + sway) + out_ * depth;
                    point.y = r == rows - 1 ? foot.y - 0.15f : y;
                    sheet.Add(point, side, new Vector2(u * width, r == 0 ? -0.35f : seconds * t),
                        new Color(foamy, 1, 0, r == 0 ? 0 : 1), new Vector2(Mathf.Min(u, 1 - u) * spread, seed));
                }
            }
            sheet.Join(first, rows, columns, false);
        }

        /// White water around the foot of a fall, spreading outward.
        static void FoamRing(Transform parent, string name, Vector3 centre, float radius, Vector3 out_)
        {
            const int rings = 4, sides = 18;
            var sheet = new Sheet();
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * Mathf.PI * 2 / sides, distance = radius * r / rings;
                    // Starts behind the fall, where the seam of the pattern is hidden.
                    var away = Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0) * -out_;
                    float wave = r == rings ? 0.8f + 0.4f * Mathf.PerlinNoise(away.x * 1.5f + centre.x, away.z * 1.5f + centre.z) : 1;
                    float near = 1 - r / (float)rings;
                    sheet.Add(centre + away * (distance * wave) + Vector3.up * 0.05f, Vector3.Cross(Vector3.up, away),
                        new Vector2(angle * radius * 0.7f, distance), new Color(near * 1.1f, 0.8f, 0, Mathf.Clamp01(near * 1.6f)));
                }
            sheet.Join(0, rings + 1, sides + 1);
            Show(parent, sheet.Save(name), foam);
        }

        static void FallMist(Transform parent, string name, Random random, Vector3 lip, Vector3 foot, Vector3 out_, Vector3 side, float half)
        {
            float drop = lip.y - foot.y, size = Mathf.Clamp(half * 1.6f + drop * 0.35f, 5, 14);
            var cards = new List<Vector4>();
            for (int i = 0; i < 3; i++)
            {
                var p = foot + out_ * Range(random, 0.8f, 4) + side * ((i - 1) * half * 0.8f + Range(random, -1, 1)) + Vector3.up * size * Range(random, 0.14f, 0.24f);
                cards.Add(new Vector4(p.x, p.y, p.z, size * Range(random, 0.8f, 1.2f)));
            }
            if (drop > 9)
            {
                var p = Vector3.Lerp(foot, lip, 0.4f) + out_ * 2.5f;
                cards.Add(new Vector4(p.x, p.y, p.z, size * 0.9f));
            }
            var material = MistAssets().Item1;
            Show(parent, Cards(name, cards, 0.75f, 0.8f, random), material);
        }

        // ---------------------------------------------------------------- rocks

        static void FallRocks(Transform parent, string name, Random random, Vector3 lip, Vector3 foot, Vector3 out_, Vector3 side, float half, int budget)
        {
            var big = Kit.Group("Boulders", parent, foot);
            var little = Kit.Group("Stones", parent, foot);
            float drop = lip.y - foot.y, reach = Flat(foot - lip).magnitude;
            int placed = 0;

            // sink = part of the rock's radius that is below the ground (or below the water, if level is given).
            void Rock(Vector3 at, float radius, float sink, float? level = null)
            {
                if (placed >= budget || RouteDistance(at) < 4 + radius) return;
                placed++;
                float ground = Kit.GroundAt(at.x, at.z);
                at.y = Mathf.Max(ground, level ?? ground) - radius * sink;
                var rock = Kit.Group("Rock", radius > 0.9f ? big : little, at);
                rock.rotation = Quaternion.Euler(Range(random, -18, 18), Range(random, 0, 360), Range(random, -18, 18));
                rock.localScale = new Vector3(Range(random, 0.85f, 1.35f), Range(random, 0.7f, 1.15f), Range(random, 0.85f, 1.2f)) * radius;
                rock.gameObject.AddComponent<MeshFilter>().sharedMesh = boulders[random.Next(boulders.Length)];
                rock.gameObject.AddComponent<MeshRenderer>().sharedMaterial = stone;
            }

            // The first ones matter most: both corners of the lip, then the foot, the pool and the cliff.
            foreach (int s in new[] { -1, 1 })
            {
                Rock(lip + side * (s * half * Range(random, 1.0f, 1.2f)) + out_ * Range(random, -0.8f, 0.2f), Range(random, 1.1f, 1.9f), 0.25f);
                Rock(foot + side * (s * half * Range(random, 1.05f, 1.35f)) + out_ * Range(random, -0.5f, 1.5f), Range(random, 1.5f, 2.7f), 0.25f);
            }
            for (int i = random.Next(2, 5); i > 0; i--)
                Rock(foot + out_ * Range(random, 1.2f, 6) + side * (half * Range(random, -0.9f, 0.9f)), Range(random, 0.5f, 1.3f), 0.3f, foot.y);
            for (int i = Mathf.RoundToInt(drop / 4) + 1; i > 0; i--)
            {
                float t = Range(random, 0.15f, 0.95f);
                int s = random.Next(2) * 2 - 1;
                Rock(lip + out_ * (reach * t) + side * (s * half * Range(random, 1.1f, 1.8f)), Range(random, 0.9f, 2.4f), 0.35f);
            }
            while (placed < budget && random.NextDouble() > 0.04)
            {
                // The rest lie loosely along both banks below the fall, fewer and smaller further away.
                float along = Mathf.Pow((float)random.NextDouble(), 1.6f) * 16;
                int s = random.Next(2) * 2 - 1;
                Rock(foot + out_ * along + side * (s * (half * 1.05f + Range(random, 0, 3.5f))), Range(random, 0.3f, 1.5f) * (1 - along / 30), 0.3f);
            }

            Finish(big, name + "_Boulders", true);
            Finish(little, name + "_Stones", false);
        }

        static void Finish(Transform group, string name, bool large)
        {
            if (group.childCount == 0) { Object.DestroyImmediate(group.gameObject); return; }
            triangleCount += group.GetComponentsInChildren<MeshFilter>().Sum(f => (int)f.sharedMesh.GetIndexCount(0) / 3);
            Kit.Merge(group, name, large, large ? 0.02f : 0.04f);
            if (!large) group.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            rendererCount++;
        }

        static float RouteDistance(Vector3 p)
        {
            float best = float.MaxValue;
            foreach (var r in Route) best = Mathf.Min(best, (r.x - p.x) * (r.x - p.x) + (r.y - p.z) * (r.y - p.z));
            return Mathf.Sqrt(best);
        }

        /// The packs have no large rocks, so these are chipped from a ball: 80 triangles each, coloured like the pack's stones.
        static void MakeBoulders()
        {
            var source = Kit.Load(Stones).GetComponentInChildren<LODGroup>().GetLODs()[0].renderers[0];
            stone = source.sharedMaterial;
            var sample = source.GetComponent<MeshFilter>().sharedMesh;
            var sampleUv = sample.uv;
            var sampleTriangles = sample.GetTriangles(0);
            var random = new Random(4711);

            // A ball: an icosahedron with every side split in four.
            float g = (1 + Mathf.Sqrt(5)) / 2;
            var corners = new[]
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g),
                new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
            };
            var sides = new[]
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            var ball = new List<Vector3>();
            for (int i = 0; i < sides.Length; i += 3)
            {
                Vector3 a = corners[sides[i]].normalized, b = corners[sides[i + 1]].normalized, c = corners[sides[i + 2]].normalized;
                Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                ball.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
            }

            boulders = new Mesh[7];
            for (int m = 0; m < boulders.Length; m++)
            {
                var cuts = Enumerable.Range(0, 7).Select(_ =>
                {
                    var n = new Vector3(Range(random, -1, 1), Range(random, -0.5f, 1), Range(random, -1, 1)).normalized;
                    return new Vector4(n.x, n.y, n.z, Range(random, 0.5f, 0.85f));
                }).ToArray();
                float seed = Range(random, 0, 90);
                var points = ball.Select(v =>
                {
                    // Depends only on the direction, so neighbouring triangles stay joined.
                    var p = v * (0.86f + 0.36f * Mathf.PerlinNoise(seed + v.x * 1.7f + v.y, seed + v.z * 1.7f - v.y));
                    foreach (var cut in cuts)
                    {
                        Vector3 n = cut;
                        float over = Vector3.Dot(p, n) - cut.w;
                        if (over > 0) p -= n * over;
                    }
                    return p;
                }).ToArray();
                var uv = new Vector2[points.Length];
                for (int i = 0; i < uv.Length; i += 3)
                {
                    int t = random.Next(sampleTriangles.Length / 3) * 3;
                    for (int k = 0; k < 3; k++) uv[i + k] = sampleUv.Length > 0 ? sampleUv[sampleTriangles[t + k]] : Vector2.zero;
                }
                var mesh = new Mesh { name = "Boulder" + m, vertices = points, uv = uv, triangles = Enumerable.Range(0, points.Length).ToArray() };
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                boulders[m] = mesh;
            }
        }

        // ---------------------------------------------------------------- mist

        /// Cards that Mist.shader turns to the camera. Each entry is a centre and a width.
        static Mesh Cards(string name, List<Vector4> cards, float shape, float opacity, Random random)
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var data = new List<Vector4>();
            var triangles = new List<int>();
            var bounds = new Bounds(cards[0], Vector3.zero);
            foreach (var card in cards)
            {
                int a = points.Count;
                float seed = random == null ? 0 : Range(random, 0, 1);
                foreach (var corner in new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 0), new Vector2(1, 1) })
                {
                    points.Add(card);
                    uv.Add(corner);
                    data.Add(new Vector4(card.w, card.w * shape, seed, opacity));
                }
                triangles.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
                bounds.Encapsulate(new Bounds(card, Vector3.one * card.w));
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, data);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = bounds; // The corners only spread out in the shader.
            AssetDatabase.CreateAsset(mesh, Kit.Generated + "/Meshes/" + name + ".asset");
            triangleCount += triangles.Count / 3;
            return mesh;
        }

        /// The material and card for MistField. Made on first use, then loaded.
        public static (Material, Mesh) MistAssets()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Kit.Generated + "/Materials/Mist.mat");
            if (material == null) material = Save("Mist", new Material(Find("Mist")) { enableInstancing = true });
            var quad = AssetDatabase.LoadAssetAtPath<Mesh>(Kit.Generated + "/Meshes/MistCard.asset");
            if (quad == null) quad = Cards("MistCard", new List<Vector4> { new Vector4(0, 0, 0, 1) }, 0.42f, 1, null);
            return (material, quad);
        }

        /// Places for ground fog (x, y, z, width): over water, at falls, and in uneven clusters along the path.
        public static Vector4[] MistBanks()
        {
            var random = new Random(90210);
            var banks = new List<Vector4>();
            void Bank(float x, float z, float width, float? level = null)
            {
                if (x < 5 || z < 5 || x > Size.x - 5 || z > Size.z - 5) return;
                float ground = Kit.GroundAt(x, z);
                banks.Add(new Vector4(x, Mathf.Max(ground, level ?? ground) + width * Range(random, 0.1f, 0.17f), z, width));
            }

            foreach (var river in Rivers)
            {
                for (float i = Range(random, 0, 8); i < river.Points.Length; i += random.NextDouble() < 0.6 ? Range(random, 3, 8) : Range(random, 14, 40))
                {
                    var p = river.Points[(int)i];
                    float half = river.HalfWidths[(int)i];
                    Bank(p.x + Range(random, -half, half), p.z + Range(random, -half, half), Range(random, 7, 14), p.y);
                }
                foreach (int i in FallsOf(river))
                    for (int k = 0; k < 2; k++)
                    {
                        var p = river.Points[Mathf.Min(i + 2 + k * 3, river.Points.Length - 1)];
                        Bank(p.x + Range(random, -4, 4), p.z + Range(random, -4, 4), Range(random, 9, 15), p.y);
                    }
            }
            foreach (var lake in Lakes)
                for (int i = Mathf.Clamp(Mathf.RoundToInt(lake.Radius * 0.45f), 4, 18); i > 0; i--)
                {
                    float angle = Range(random, 0, Mathf.PI * 2), distance = lake.Radius * Range(random, 0.25f, 1.25f);
                    Bank(lake.Centre.x + Mathf.Cos(angle) * distance, lake.Centre.z + Mathf.Sin(angle) * distance, Range(random, 9, 17), lake.Centre.y);
                }

            // Along the path: a cluster, then nothing for a while. Low stretches are foggier than high ones.
            for (float i = Range(random, 5, 30); i < Route.Count;)
            {
                int at = (int)i;
                float around = 0;
                int from = Mathf.Max(0, at - 20), to = Mathf.Min(Route.Count - 1, at + 20);
                for (int k = from; k <= to; k++) around += PathHeights[k] / (to - from + 1);
                bool hollow = PathHeights[at] < around - 0.4f;
                for (int k = random.Next(2, hollow ? 9 : 6); k > 0; k--)
                {
                    var p = Route[Mathf.Clamp(at + random.Next(-6, 7), 0, Route.Count - 1)];
                    float angle = Range(random, 0, Mathf.PI * 2), distance = 16 * Mathf.Sqrt((float)random.NextDouble());
                    Bank(p.x + Mathf.Cos(angle) * distance, p.y + Mathf.Sin(angle) * distance, Range(random, 6, 13));
                }
                i += hollow ? Range(random, 8, 25) : random.NextDouble() < 0.3 ? Range(random, 50, 95) : Range(random, 12, 45);
            }
            return banks.ToArray();
        }
    }
}
