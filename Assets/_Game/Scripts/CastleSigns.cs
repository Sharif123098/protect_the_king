using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// Builds the signposts, the painted signs with their masts, and the paving of the ways. All signs of a part of the castle are one mesh; the light of their lanterns is painted in, and only a soft glow is drawn in the fog.
    public sealed partial class CastleWays
    {
        const float High = 0.27f, Text = High / 1.515f; // of a board, and of its letters: a letter with its room above and below fills the board
        static readonly Color Oak = new Color(0.2f, 0.125f, 0.07f), Plank = new Color(0.17f, 0.1f, 0.055f), Iron = new Color(0.05f, 0.05f, 0.055f), Flame = new Color(1, 0.5f, 0.16f);
        const float Rod = 6.4f; // how high a mast is

        readonly List<Mesh> made = new List<Mesh>();
        readonly List<NightLights.FarGlow> near = new List<NightLights.FarGlow>(), masts = new List<NightLights.FarGlow>();
        Material wood, trodden;
        Texture2D stones;
        static readonly int Burns = Shader.PropertyToID("_Burns");

        // The mesh that is being built.
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> paints = new List<Color>();
        readonly List<Vector4> uvs = new List<Vector4>();
        readonly List<Vector2> mores = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        readonly List<(Vector3 at, Color look)> lanterns = new List<(Vector3, Color)>();

        /// Four corners as one sees them: low left, high left, high right, low right.
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color paint, Stuff stuff, Rect letter, float shine = 0)
        {
            int n = points.Count;
            Vector3 normal = (Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a)).normalized;
            float wide = (d - a).magnitude, high = (b - a).magnitude, from = (a.x + a.z) * 0.7f + a.y;
            void Put(Vector3 p, float u, float v, float x, float y)
            {
                points.Add(p); normals.Add(normal); paints.Add(new Color(paint.r, paint.g, paint.b, shine));
                uvs.Add(new Vector4(u, v, from + x, y)); mores.Add(new Vector2(0, (int)stuff));
            }
            Put(a, letter.xMin, letter.yMin, 0, 0); Put(b, letter.xMin, letter.yMax, 0, high); Put(c, letter.xMax, letter.yMax, wide, high); Put(d, letter.xMax, letter.yMin, wide, 0);
            tris.Add(n); tris.Add(n + 1); tris.Add(n + 2); tris.Add(n); tris.Add(n + 2); tris.Add(n + 3);
        }
        static readonly Rect Blank = new Rect(WayLetters.Empty, Vector2.zero);

        void Box(Vector3 middle, Vector3 size, Quaternion turn, Color paint, Stuff stuff, float shine = 0)
        {
            Vector3 x = turn * Vector3.right * size.x * 0.5f, y = turn * Vector3.up * size.y * 0.5f, z = turn * Vector3.forward * size.z * 0.5f;
            void Side(Vector3 o, Vector3 r, Vector3 u) => Quad(middle + o - r - u, middle + o - r + u, middle + o + r + u, middle + o + r - u, paint, stuff, Blank, shine);
            Side(-z, x, y); Side(z, -x, y); Side(x, z, y); Side(-x, -z, y); Side(y, x, z); Side(-y, x, -z);
        }

        void Pole(Vector3 foot, float high, float thick, Color paint)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 a = Quaternion.Euler(0, i * -60, 0) * Vector3.forward * thick, b = Quaternion.Euler(0, (i + 1) * -60, 0) * Vector3.forward * thick, up = Vector3.up * high;
                Quad(foot + a, foot + a * 0.8f + up, foot + b * 0.8f + up, foot + b, paint, Stuff.Bark, Blank);
            }
        }

        /// One face of a board with a word in its middle. right: from the first letter to the last.
        void Written(Vector3 middle, Vector3 right, float wide, float high, string word, Color paint)
        {
            Vector3 up = Vector3.up * high * 0.5f;
            float size = high / 1.515f, x = -wide * 0.5f, start = -WayLetters.Length(word) * size * 0.5f;
            void Part(float to, Rect letter) { if (to > x + 0.001f) Quad(middle + right * x - up, middle + right * x + up, middle + right * to + up, middle + right * to - up, paint, Stuff.Wood, letter); x = to; }
            Part(start, Blank);
            foreach (char c in word) { var at = WayLetters.Place(c, out float w, out _, out _); Part(x + w * size, at); }
            Part(wide * 0.5f, Blank);
        }

        /// A board that points along its way. Both sides can be read.
        void Finger(Vector3 pole, float yaw, string word, Color mark)
        {
            Vector3 way = Quaternion.Euler(0, yaw, 0) * Vector3.forward, side = Vector3.Cross(Vector3.up, way), up = Vector3.up * High * 0.5f;
            float wide = WayLetters.Length(word) * Text + 0.16f, thick = 0.022f;
            Vector3 from = pole + way * 0.06f, middle = from + way * (wide * 0.5f), end = from + way * wide, tip = end + way * 0.2f;
            Written(middle + side * thick, way, wide, High, word, Plank); // whoever stands on its right side sees it point to his right
            Written(middle - side * thick, -way, wide, High, word, Plank);
            foreach (float s in new[] { 1f, -1f })
            {
                Vector3 o = side * (thick * s);
                // The head, in the colour of the quarter to which it leads.
                if (s < 0) Quad(tip + o, tip + o, end + o + up, end + o - up, mark, Stuff.Wood, Blank); else Quad(end + o - up, end + o + up, tip + o, tip + o, mark, Stuff.Wood, Blank);
            }
            void Edge(Vector3 a, Vector3 b) { Vector3 o = side * thick; Quad(a - o, b - o, b + o, a + o, Plank, Stuff.Wood, Blank); }
            Edge(from + up, end + up); Edge(end + up, tip); Edge(tip, end - up); Edge(end - up, from - up); Edge(from - up, from + up);
        }

        void Lantern(Vector3 at, Color glow)
        {
            Box(at, new Vector3(0.1f, 0.15f, 0.1f), Quaternion.identity, glow, Stuff.Plain, 1);
            Box(at + Vector3.up * 0.1f, new Vector3(0.17f, 0.04f, 0.17f), Quaternion.identity, Iron, Stuff.Metal);
            Box(at - Vector3.up * 0.09f, new Vector3(0.15f, 0.03f, 0.15f), Quaternion.identity, Iron, Stuff.Metal);
            for (int i = 0; i < 4; i++) Box(at + Quaternion.Euler(0, i * 90, 0) * new Vector3(0.062f, 0, 0.062f), new Vector3(0.014f, 0.19f, 0.014f), Quaternion.identity, Iron, Stuff.Metal);
            lanterns.Add((at, glow));
        }

        static Color Shade(int quarter, float by = 0.62f) { var c = Quarters[quarter].Colour; return new Color(c.r * by, c.g * by, c.b * by); }

        void Raise(Stand s)
        {
            int from = points.Count;
            lanterns.Clear();
            var turn = Quaternion.LookRotation(s.Facing); // forward: to whom it speaks
            Vector3 foot = s.At - Vector3.up * 0.3f;
            if (s.Post)
            {
                int n = s.Boards.Count;
                float high = 1.72f + n * (High + 0.035f);
                Pole(foot, high + 0.55f, 0.075f, Oak);
                for (int i = 0; i < n; i++) Finger(s.At + Vector3.up * (high - (i + 0.5f) * (High + 0.035f)), s.Boards[i].yaw, s.Boards[i].word, Shade(s.Boards[i].quarter));
                // The lantern hangs out over the boards, towards the way.
                Vector3 arm = s.At + Vector3.up * (high + 0.3f);
                Box(arm + s.Facing * 0.22f, new Vector3(0.035f, 0.035f, 0.5f), turn, Iron, Stuff.Metal);
                Lantern(arm + s.Facing * 0.42f - Vector3.up * 0.15f, Flame);
            }
            else
            {
                bool mast = s.Of.Main;
                Vector3 right = -(turn * Vector3.right); // as the reader sees it
                if (Physics.CheckBox(s.At + right * 0.7f + Vector3.up * 2.5f, new Vector3(0.6f, 0.5f, 0.3f), turn, ~0, QueryTriggerInteraction.Ignore)) right = -right;
                Vector3 reads = -(turn * Vector3.right), at = s.At + right * 0.72f;
                Pole(foot, mast ? Rod + 0.3f : 3.7f, mast ? 0.1f : 0.08f, Oak);
                Box(s.At + right * 0.62f + Vector3.up * 3.12f, new Vector3(1.36f, 0.07f, 0.07f), turn, Oak, Stuff.Wood);
                string word = s.Name.ToUpperInvariant();
                float wide = Mathf.Max(0.92f, WayLetters.Length(word) * Text + 0.14f);
                if (wide > 1.24f) at = s.At + right * (wide * 0.5f + 0.1f);
                foreach (float side in new[] { 1f, -1f })
                {
                    Vector3 o = s.Facing * (side * 0.026f), r = reads * side;
                    Quad(at + o - r * 0.42f + Vector3.up * 2.18f, at + o - r * 0.42f + Vector3.up * 3.02f, at + o + r * 0.42f + Vector3.up * 3.02f, at + o + r * 0.42f + Vector3.up * 2.18f, Shade(s.Of.Quarter), Stuff.Wood, WayLetters.Place(s.Of.Picture));
                    Written(at + o + Vector3.up * 2.02f, r, wide, High, word, Plank);
                }
                Box(at + Vector3.up * 2.6f, new Vector3(0.9f, 0.9f, 0.045f), turn, Oak, Stuff.Wood);
                Box(at + Vector3.up * 2.02f, new Vector3(wide + 0.03f, High + 0.02f, 0.045f), turn, Oak, Stuff.Wood);
                Box(s.At + s.Facing * 0.3f + Vector3.up * 3.42f, new Vector3(0.035f, 0.035f, 0.6f), turn, Iron, Stuff.Metal);
                Lantern(s.At + s.Facing * 0.55f + Vector3.up * 3.26f + right * 0.05f, Flame);
                if (mast)
                {
                    // The colours of the quarter, and its lantern on top: seen over the roofs.
                    var cloth = Quarters[s.Of.Quarter].Colour;
                    Box(s.At + s.Facing * 0.09f + Vector3.up * (Rod - 0.45f), new Vector3(1.1f, 0.05f, 0.05f), turn, Oak, Stuff.Wood);
                    foreach (float side in new[] { 1f, -1f })
                    {
                        Vector3 r = reads * side, o = s.Facing * (0.13f + side * 0.006f), top = s.At + o + Vector3.up * (Rod - 0.47f), low = top - Vector3.up * 1.02f + s.Facing * 0.06f;
                        Quad(low - r * 0.48f, top - r * 0.5f, top + r * 0.5f, low + r * 0.48f, cloth, Stuff.Cloth, WayLetters.Place(s.Of.Picture));
                        Quad(low - r * 0.48f - Vector3.up * 0.55f, low - r * 0.48f, low, low - Vector3.up * 0.3f, cloth, Stuff.Cloth, Blank);
                        Quad(low - Vector3.up * 0.3f, low, low + r * 0.48f, low + r * 0.48f - Vector3.up * 0.55f, cloth, Stuff.Cloth, Blank);
                    }
                    Lantern(s.At + Vector3.up * (Rod + 0.12f), Color.Lerp(cloth * 1.5f, Flame, 0.2f));
                    masts.Add(new NightLights.FarGlow { place = s.At + Vector3.up * (Rod + 0.12f), radius = 2.4f, bright = 0.3f, colour = cloth * 1.5f });
                }
            }
            near.Add(new NightLights.FarGlow { place = lanterns[0].at, radius = 0.75f, bright = 0.11f, colour = new Color(1, 0.45f, 0.13f) });

            // What the lanterns give to every corner.
            for (int i = from; i < points.Count; i++)
            {
                float light = 0;
                foreach (var (at, _) in lanterns) { Vector3 to = at - points[i]; float far = to.sqrMagnitude; light += (0.4f + 0.6f * Mathf.Max(0, Vector3.Dot(normals[i], to.normalized))) / (0.75f + far * 0.55f); }
                mores[i] = new Vector2(Mathf.Min(light, 1.1f), mores[i].y);
            }

            // Nobody walks through the pole.
            var body = new GameObject(s.Name);
            body.transform.SetParent(transform, false);
            body.transform.position = s.At;
            var wall = body.AddComponent<CapsuleCollider>(); wall.radius = 0.11f; wall.height = 3.4f; wall.center = Vector3.up * 1.6f;
            var round = body.AddComponent<NavMeshObstacle>(); round.shape = NavMeshObstacleShape.Capsule; round.radius = 0.16f; round.height = 2; round.center = Vector3.up; round.carving = true;
        }

        void Draw()
        {
            wood = new Material(Resources.Load<Shader>("Sign")) { name = "Signs", hideFlags = HideFlags.HideAndDontSave };
            wood.SetTexture("_Letters", WayLetters.Map);
            wood.SetTexture("_GrainMap", Grain.Map);
            // In parts of 60 m, so that neither what lies behind one nor what the fog hides is drawn.
            int Part(Stand s) => Mathf.FloorToInt(s.At.x / 60) * 1000 + Mathf.FloorToInt(s.At.z / 60);
            var parts = new HashSet<int>();
            foreach (var s in stands) parts.Add(Part(s));
            foreach (int part in parts)
            {
                points.Clear(); normals.Clear(); paints.Clear(); uvs.Clear(); mores.Clear(); tris.Clear();
                foreach (var s in stands) if (Part(s) == part) Raise(s);
                var mesh = new Mesh { name = "Signs", indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(paints); mesh.SetUVs(0, uvs); mesh.SetUVs(1, mores); mesh.SetTriangles(tris, 0);
                Show(mesh, wood, 100);
            }
        }

        /// What is drawn, and how near one has to be for it.
        readonly List<(MeshRenderer drawn, Bounds lies, float near)> shown = new List<(MeshRenderer, Bounds, float)>();

        void Show(Mesh mesh, Material look, float near)
        {
            mesh.UploadMeshData(true);
            made.Add(mesh);
            var go = new GameObject(mesh.name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = go.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = look; drawn.shadowCastingMode = ShadowCastingMode.Off; drawn.receiveShadows = false; drawn.lightProbeUsage = LightProbeUsage.Off; drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
            shown.Add((drawn, drawn.bounds, near));
        }

        // ---- The paving

        static readonly float[] across = { -1, -0.62f, 0, 0.62f, 1 }, much = { 0, 0.85f, 1, 0.85f, 0 };
        const int Piece = 48; // so many metres of a way are one mesh

        IEnumerator Pave()
        {
            trodden = new Material(Resources.Load<Shader>("Trodden")) { name = "Ways", hideFlags = HideFlags.HideAndDontSave };
            stones = new Texture2D(Grid, Grid, TextureFormat.RGBA32, true, true) { name = "Paving", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
            yield return Stones(stones);
            trodden.SetTexture("_Stones", stones);
            var land = Terrain.activeTerrain;
            float low = land.transform.position.y;
            var share = new List<Vector2>();
            foreach (var way in Ways)
            {
                if (way == Ways[0]) continue; // the king's road is paved already
                for (int from = 0; from < way.Count - 1; from += Piece)
                {
                    points.Clear(); share.Clear(); tris.Clear();
                    for (int i = from; i <= from + Piece && i < way.Count; i++)
                    {
                        Vector3 here = way[i], ahead = Walker.Flat((Vector3)way[Mathf.Min(i + 1, way.Count - 1)] - (Vector3)way[Mathf.Max(i - 1, 0)]).normalized, right = new Vector3(ahead.z, 0, -ahead.x);
                        float wide = way[i].w * (0.9f + 0.25f * Mathf.PerlinNoise(here.x * 0.23f, here.z * 0.23f)) * 1.25f, ends = Mathf.Clamp01(Mathf.Min(i, way.Count - 1 - i) / 2f);
                        for (int k = 0; k < 5; k++)
                        {
                            Vector3 p = here + right * (across[k] * wide);
                            p.y = land.SampleHeight(p) + low;
                            bool lies = Mathf.Abs(p.y - here.y) < 0.7f; // not on stairs and floors
                            p.y += 0.035f;
                            points.Add(p); share.Add(new Vector2(lies ? much[k] * ends : 0, 0));
                            if (i == from || k == 0) continue;
                            int n = points.Count - 1;
                            tris.Add(n - 6); tris.Add(n - 1); tris.Add(n); tris.Add(n - 6); tris.Add(n); tris.Add(n - 5);
                        }
                    }
                    var mesh = new Mesh { name = "Way" };
                    mesh.SetVertices(points); mesh.SetUVs(0, share); mesh.SetTriangles(tris, 0);
                    Show(mesh, trodden, 50);
                }
                yield return null;
            }
        }

        const int Grid = 256;

        /// Flat stones of all sizes, dark earth between them. r: how light, a middle grey leaves the ground as it is; g: soft patches.
        /// A few rows in each frame: all at once a phone would stand still for a moment.
        static IEnumerator Stones(Texture2D picture)
        {
            const int Size = Grid, Cells = 10;
            var dice = new System.Random(77);
            var middles = new Vector3[Cells * Cells];
            for (int i = 0; i < middles.Length; i++) middles[i] = new Vector3(i % Cells + (float)dice.NextDouble(), i / Cells + (float)dice.NextDouble(), (float)dice.NextDouble());
            var dots = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                if (y % 8 == 7) yield return null;
                for (int x = 0; x < Size; x++)
                {
                    float px = (x + 0.5f) * Cells / Size, py = (y + 0.5f) * Cells / Size, first = 99, second = 99, tone = 0;
                    for (int b = -2; b <= 2; b++)
                        for (int a = -2; a <= 2; a++)
                        {
                            int cx = (int)px + a, cy = (int)py + b, wx = (cx + Cells) % Cells, wy = (cy + Cells) % Cells;
                            var m = middles[wy * Cells + wx];
                            float dx = m.x - wx + cx - px, dy = m.y - wy + cy - py, d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d < first) { second = first; first = d; tone = m.z; } else if (d < second) second = d;
                        }
                    float stone = Mathf.SmoothStep(0, 1, (second - first - 0.05f) * 5), light = Mathf.Lerp(0.2f, 0.66f + tone * 0.26f - first * 0.1f, stone), u = x * 6.2832f / Size, v = y * 6.2832f / Size;
                    float patch = 0.5f + 0.2f * Mathf.Sin(u + 2 * Mathf.Sin(v)) + 0.18f * Mathf.Sin(v * 2 + 1.5f * Mathf.Sin(u)) + 0.12f * Mathf.Sin(u * 3 + v * 2);
                    dots[y * Size + x] = new Color(light, patch, 0);
                }
            }
            picture.SetPixels32(dots);
            picture.Apply(true, true);
        }

        // ---- Glow

        float burns = 1;

        /// A few times in a second: whose glow hangs in the fog, and whether something has put the lanterns out.
        void Shine()
        {
            Vector3 eye = player.position;
            bool castle = (CastleGate.Place - eye).sqrMagnitude < 330 * 330;
            foreach (var one in near) Glow(one, castle && (one.place - eye).sqrMagnitude < 38 * 38);
            foreach (var one in masts) Glow(one, castle && (one.place - eye).sqrMagnitude < 170 * 170);
            foreach (var (drawn, lies, close) in shown) { bool on = lies.SqrDistance(eye) < close * close; if (drawn.enabled != on) drawn.enabled = on; }
            float left = NightLights.Left(eye);
            if (Mathf.Abs(left - burns) > 0.02f) { burns = Mathf.MoveTowards(burns, left, 0.35f); wood.SetFloat(Burns, burns); }
        }

        static void Glow(NightLights.FarGlow one, bool on)
        {
            bool was = NightLights.Far.Contains(one);
            if (on && !was) NightLights.Far.Add(one); else if (!on && was) NightLights.Far.Remove(one);
        }

        void Clear()
        {
            foreach (var one in near) NightLights.Far.Remove(one);
            foreach (var one in masts) NightLights.Far.Remove(one);
            foreach (var mesh in made) Destroy(mesh);
            if (wood != null) Destroy(wood);
            if (trodden != null) Destroy(trodden);
            if (stones != null) Destroy(stones);
        }
    }
}
