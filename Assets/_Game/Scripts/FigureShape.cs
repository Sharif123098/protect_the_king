using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// Colours of the shared palette. Each is a column of shades from dark to light.
    enum Ink
    {
        Skin, Tan, Brown, Hair, Black, Red, Blond, Grey, Steel, Iron, Mail, Pale, Blue, DeepBlue, Leather, Boot,
        Cloth, Crimson, DeepRed, Gold, Fur, Violet, Moss, DeepMoss, Rag, DarkRag, Rust, Wood, Straw, Sack, Rope, Bone,
        Hide, White, Night, Ruby, Sapphire, Umber,
        // For the creatures of the jungle
        Bark, DeadBark, Lichen, Heartwood, PaleFlesh, BruisedFlesh, Gore, DarkHide, MattedFur, OldBone, Antler, Shroud, DeepShroud, Maw, Claw, Fungus,
        // These shine by themselves
        EmberGlow, SapGlow, GhostGlow, BloodGlow
    }

    /// Where one outline of a round form lies: height, half width, depth to the front and to the back.
    struct Ring
    {
        public float y, x, front, back, z, side, shade, fold, open;
        public Ring(float y, float x, float front, float back, float z = 0, float shade = 0, float fold = 0, float open = 0, float side = 0)
        { this.y = y; this.x = x; this.front = front; this.back = back; this.z = z; this.shade = shade; this.fold = fold; this.open = open; this.side = side; }
        public Ring(float y, float r) : this(y, r, r, r) { }
    }

    /// Collects simple forms into one mesh with bones, and paints soft shade into it. Used while building only.
    sealed class Shape
    {
        public const int Across = 16, Up = 4, CellWide = 4, CellHigh = 16;
        const float Cell = 0.03f;
        const int Wide = 72, High = 72;

        /// The near version: all details. Otherwise a rough one for the distance.
        public readonly bool Fine;
        /// Which bones carry a point: the first, the second, and the part of the second.
        public Func<Vector3, (int, int, float)> Bones = _ => (0, 0, 0);
        /// Forms only shade others of the same group.
        public int Group;
        public float Tone; // added to every shade
        /// What the following is made of, when it is not what its colour usually is. Null: as usual.
        public Stuff? Made;
        /// What is blue is painted steel here and not cloth.
        public bool Steely;
        /// On people the pale colours are linen, not fur and bone.
        public bool Linen;
        /// Bodies and what they wear. On all other things brown, red and dark boards are painted wood.
        public bool Living;
        bool board, holds;
        Stuff Own(Ink ink)
        {
            if (Steely && (ink == Ink.DeepBlue || ink == Ink.Blue)) return Stuff.Metal;
            if (Linen && (ink == Ink.Fur || ink == Ink.Bone)) return Stuff.Cloth;
            var usual = Grain.Of(ink);
            if (!Living && board && usual == Stuff.Bark) return Stuff.Wood;
            if (Living || !board || usual != Stuff.Cloth && usual != Stuff.Wool && usual != Stuff.Leather) return usual;
            return ink == Ink.Umber || ink == Ink.Boot || ink == Ink.Hide || ink == Ink.DarkHide || ink == Ink.Rust || ink == Ink.Crimson || ink == Ink.DeepRed ? Stuff.Wood : usual;
        }
        /// Laid over the colour of what follows.
        public Color Tinge = Color.white;
        public bool Flat; // no soft shade between its parts: for things greater than a man

        readonly List<Vector3> spots = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Ink> inks = new List<Ink>();
        readonly List<float> shades = new List<float>();
        readonly List<Vector2> places = new List<Vector2>(); // where on its cloth a point lies, in metres
        readonly List<Color> tinges = new List<Color>();
        readonly List<byte> stuffs = new List<byte>();
        readonly List<int> groups = new List<int>(), tris = new List<int>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        Vector3 origin;
        Quaternion turn = Quaternion.identity;

        public Shape(bool fine) => Fine = fine;

        public void On(int bone) => Bones = _ => (bone, bone, 0);
        /// What follows is drawn from this place.
        public void At(Vector3 place, Quaternion? turned = null) { origin = place; turn = turned ?? Quaternion.identity; }
        public void AtFeet() => At(Vector3.zero);

        // Forms that a face can take besides its own: how far each point moves.
        readonly List<(string name, List<(int point, Vector3 by)> moves)> forms = new List<(string, List<(int, Vector3)>)>();
        /// How many points there are so far.
        public int Points => spots.Count;
        /// Another form of what has been drawn since a point: by tells for each place, as it was given, how far it moves.
        public void Form(string name, int since, Func<int, Vector3, Vector3> by)
        {
            int i = forms.FindIndex(f => f.name == name);
            if (i < 0) { i = forms.Count; forms.Add((name, new List<(int, Vector3)>())); }
            var back = Quaternion.Inverse(turn);
            for (int k = since; k < spots.Count; k++) { Vector3 way = by(k - since, back * (spots[k] - origin)); if (way.sqrMagnitude > 1e-10f) forms[i].moves.Add((k, turn * way)); }
        }

        int Sides(int n) => Fine ? n : Mathf.Max(n > 5 ? 5 : 3, Mathf.CeilToInt(n * 0.55f));

        int Add(Vector3 p, Vector3 n, Ink ink, float shade, Vector2 place = default, Color? tinge = null)
        {
            places.Add(place + patch); tinges.Add(tinge ?? Tinge); stuffs.Add((byte)(Made ?? Own(ink)));
            p = origin + turn * p;
            n = (turn * n).normalized;
            spots.Add(p); normals.Add(n); inks.Add(ink); groups.Add(Group);
            bool metal = ink == Ink.Steel || ink == Ink.Iron || ink == Ink.Gold;
            shades.Add(0.65f + shade + Tone + n.y * (metal ? 0.2f : 0.07f));
            var (a, b, w) = Bones(p);
            weights.Add(w <= 0.5f ? new BoneWeight { boneIndex0 = a, weight0 = 1 - w, boneIndex1 = b, weight1 = w } : new BoneWeight { boneIndex0 = b, weight0 = w, boneIndex1 = a, weight1 = 1 - w });
            return spots.Count - 1;
        }

        void Tri(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(spots[b] - spots[a], spots[c] - spots[a]);
            if (face.sqrMagnitude < 1e-14f) return;
            bool turned = Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0;
            tris.Add(a); tris.Add(turned ? c : b); tris.Add(turned ? b : c);
        }

        void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(c, b, d); }

        /// Every part is cut from another place of its cloth, so that two boards or sleeves never look alike.
        Vector2 patch;
        void Cut() { if (!holds) board = false; holds = false; int k = spots.Count; patch = new Vector2(k * 0.6180339f % 1, k * 0.7548776f % 1) * 3; }

        /// A round form through several outlines, from the lowest to the highest. A shell is seen from both sides.
        public void Loft(int sides, Ink ink, Ring[] rings, bool shell = false, int folds = 0, float box = 2, Func<Vector3, Vector4> warp = null, Ink? lining = null, Func<Vector3, Color> blush = null)
        {
            Cut();
            if (!Fine && rings.Length > 4)
            {
                var less = new List<Ring>();
                for (int i = 0; i < rings.Length; i++) if (i % 2 == 0 || i == rings.Length - 1) less.Add(rings[i]);
                rings = less.ToArray();
            }
            sides = folds > 0 ? Fine ? folds * 3 : folds * 2 : Sides(sides);
            int row = sides + 1;
            bool round = true;
            // What is closed all around has its seam behind.
            float seam = 180;
            foreach (var r in rings) if (r.open > 0) seam = 0;
            var p = new Vector3[rings.Length * row];
            var tint = new float[p.Length];
            // Around it goes by the mean girth, so that threads keep running straight up.
            float girth = 0, up = 0;
            foreach (var r in rings) girth += (r.x * 2 + r.front + r.back) * (Mathf.PI / 2) * (1 - r.open / 180) / rings.Length;
            var length = new float[rings.Length];
            for (int j = 1; j < rings.Length; j++) { float a = (rings[j].front + rings[j].back) / 2 - (rings[j - 1].front + rings[j - 1].back) / 2, b = rings[j].y - rings[j - 1].y, c = rings[j].x - rings[j - 1].x; length[j] = up += Mathf.Sqrt(b * b + (a * a + c * c) / 2); }
            for (int j = 0; j < rings.Length; j++)
            {
                var r = rings[j];
                if (r.open > 0) round = false;
                for (int i = 0; i <= sides; i++)
                {
                    float angle = (seam + Mathf.Lerp(r.open, 360 - r.open, i / (float)sides)) * Mathf.Deg2Rad, sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                    float wave = folds > 0 ? Mathf.Cos(folds * i * Mathf.PI * 2 / sides) : 0, swell = 1 + r.fold * wave;
                    if (box != 2) { sin = Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), 2 / box); cos = Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), 2 / box); }
                    var at = new Vector3(r.side + sin * r.x * swell, r.y, r.z + cos * (cos > 0 ? r.front : r.back) * swell);
                    float shade = r.shade + wave * Mathf.Min(0.22f, r.fold * 1.8f);
                    if (warp != null) { var w = warp(at); at += (Vector3)w; shade += w.w; }
                    p[j * row + i] = at;
                    tint[j * row + i] = shade;
                }
            }
            for (int face = 0; face < (shell ? 2 : 1); face++)
            {
                int first = spots.Count;
                for (int j = 0; j < rings.Length; j++)
                    for (int i = 0; i <= sides; i++)
                    {
                        int left = i > 0 ? i - 1 : round ? sides - 1 : 0, right = i < sides ? i + 1 : round ? 1 : sides, low = Mathf.Max(0, j - 1), high = Mathf.Min(rings.Length - 1, j + 1);
                        Vector3 around = p[j * row + right] - p[j * row + left], along = p[high * row + i] - p[low * row + i];
                        if (around.sqrMagnitude < 1e-7f) around = j > 0 ? p[(j - 1) * row + right] - p[(j - 1) * row + left] : p[(j + 1) * row + right] - p[(j + 1) * row + left];
                        Vector3 n = Vector3.Cross(around, along).normalized;
                        if (rings[j].x < 0.012f && !shell) n = new Vector3(0, j == 0 ? -1 : 1, 0);
                        int k = j * row + i;
                        var place = new Vector2(i / (float)sides * girth, length[j]);
                        Color? red = blush != null ? blush(p[k]) * Tinge : (Color?)null;
                        if (face == 0) Add(p[k], n, ink, tint[k], place, red); else Add(p[k] - n * 0.007f, -n, lining ?? ink, tint[k] - 0.22f, place, red);
                        if (i > 0 && j > 0) { int v = first + k; Quad(v - row - 1, v - 1, v - row, v); }
                    }
            }
        }

        /// A skin over a net of points that the caller works out, as a face needs it. outward: which way is out at a point.
        public void Skin(Ink ink, float[] us, float[] vs, Func<float, float, (Vector3, float, Color)> at, Func<Vector3, Vector3> outward, bool thin = false)
        {
            Cut();
            int wide = us.Length, high = vs.Length, first = spots.Count;
            var p = new (Vector3 place, float shade, Color tint)[wide * high];
            for (int j = 0; j < high; j++) for (int i = 0; i < wide; i++) p[j * wide + i] = at(us[i], vs[j]);
            bool round = (p[0].place - p[wide - 1].place).sqrMagnitude < 1e-8f && (p[wide * (high / 2)].place - p[wide * (high / 2) + wide - 1].place).sqrMagnitude < 1e-8f;
            var along = new Vector2[p.Length];
            int middle = wide / 2;
            for (int j = 0; j < high; j++)
                for (int i = 0; i < wide; i++)
                {
                    int k = j * wide + i;
                    if (j > 0) along[k].y = along[(j - 1) * wide + middle].y + (p[j * wide + middle].place - p[(j - 1) * wide + middle].place).magnitude;
                    if (i > 0) along[k].x = along[high / 2 * wide + i - 1].x + (p[high / 2 * wide + i].place - p[high / 2 * wide + i - 1].place).magnitude;
                }
            if (high > 0) for (int j = 0; j < high / 2; j++) for (int i = 0; i < wide; i++) along[j * wide + i].x = along[high / 2 * wide + i].x;
            for (int j = 0; j < high; j++)
                for (int i = 0; i < wide; i++)
                {
                    int left = i > 0 ? i - 1 : round ? wide - 2 : 0, right = i < wide - 1 ? i + 1 : round ? 1 : wide - 1, low = Mathf.Max(0, j - 1), up = Mathf.Min(high - 1, j + 1), k = j * wide + i;
                    Vector3 around = p[j * wide + right].place - p[j * wide + left].place, rise = p[up * wide + i].place - p[low * wide + i].place, away = outward(p[k].place);
                    Vector3 n = around.sqrMagnitude < 1e-10f || rise.sqrMagnitude < 1e-10f ? away : Vector3.Cross(around, rise) * (thin ? 1e6f : 1); // or a very thin strip would have no direction
                    if (Vector3.Dot(n, away) < 0) n = -n;
                    Add(p[k].place, n, ink, p[k].shade, along[k], p[k].tint * Tinge);
                    if (i > 0 && j > 0) { int v = first + k; Quad(v - wide - 1, v - 1, v - wide, v); }
                }
        }

        /// A smooth cord through all the points, thick as told at each.
        public void Tube(Ink ink, int sides, Vector3[] way, float[] thick, float shade = 0)
        {
            int steps = Fine ? 3 : 1, last = (way.Length - 1) * steps;
            Vector3 On(int k)
            {
                int i = Mathf.Min(k / steps, way.Length - 2);
                float t = k / (float)steps - i;
                Vector3 b = way[i], c = way[i + 1], a = i > 0 ? way[i - 1] : 2 * b - c, d = i + 2 < way.Length ? way[i + 2] : 2 * c - b;
                return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            }
            sides = Sides(sides);
            Cut();
            int first = spots.Count;
            float far = 0, girth = 0;
            foreach (float r in thick) girth += r * Mathf.PI * 2 / thick.Length;
            var turn = Quaternion.identity;
            for (int k = 0; k <= last; k++)
            {
                Vector3 at = On(k), axis = (On(Mathf.Min(last, k + 1)) - On(Mathf.Max(0, k - 1))).normalized;
                turn = Quaternion.FromToRotation(turn * Vector3.up, axis) * turn;
                if (k > 0) far += (at - On(k - 1)).magnitude;
                int j = Mathf.Min(k / steps, way.Length - 2);
                float r = Mathf.Lerp(thick[j], thick[j + 1], k / (float)steps - j);
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i * Mathf.PI * 2 / sides;
                    Vector3 n = turn * new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    Add(at + n * r, n, ink, shade, new Vector2(i / (float)sides * girth, far));
                    if (i > 0 && k > 0) { int v = first + k * (sides + 1) + i; Quad(v - sides - 2, v - 1, v - sides - 1, v); }
                }
            }
        }

        /// A stick from a to b.
        public void Rod(Vector3 a, Vector3 b, float ra, float rb, Ink ink, int sides = 6, float shade = 0)
        {
            Vector3 axis = (b - a).normalized;
            var way = Quaternion.FromToRotation(Vector3.up, axis);
            sides = Sides(sides);
            Cut();
            int first = spots.Count;
            float girth = (ra + rb) * Mathf.PI, far = (b - a).magnitude;
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides;
                Vector3 n = way * new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Add(a + n * ra, n, ink, shade, new Vector2(i / (float)sides * girth, 0));
                Add(b + n * rb, n, ink, shade, new Vector2(i / (float)sides * girth, far));
                if (i > 0) { int v = first + i * 2; Quad(v - 2, v - 1, v, v + 1); }
            }
            for (int end = 0; end < 2; end++)
            {
                if ((end == 0 ? ra : rb) < 0.008f) continue;
                int middle = Add(end == 0 ? a : b, end == 0 ? -axis : axis, ink, shade);
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i * Mathf.PI * 2 / sides;
                    int v = Add((end == 0 ? a : b) + way * new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (end == 0 ? ra : rb), end == 0 ? -axis : axis, ink, shade, new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * (end == 0 ? ra : rb));
                    if (i > 0) Tri(middle, v - 1, v);
                }
            }
        }

        /// An oval ball, or only its part above a latitude in degrees.
        public void Ball(Vector3 middle, Vector3 radius, Ink ink, float bottom = -90, int sides = 8, int rings = 5, float shade = 0, Quaternion? turned = null)
        {
            var way = turned ?? Quaternion.identity;
            sides = Sides(sides);
            if (!Fine) rings = Mathf.Max(2, rings - 2);
            Cut();
            int first = spots.Count, row = sides + 1;
            float girth = (radius.x + radius.z) * Mathf.PI, high = (radius.y * 2 + radius.x + radius.z) * Mathf.PI / 4;
            for (int j = 0; j <= rings; j++)
            {
                float up = Mathf.Lerp(bottom, 90, j / (float)rings) * Mathf.Deg2Rad;
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i * Mathf.PI * 2 / sides;
                    var d = new Vector3(Mathf.Sin(angle) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(angle) * Mathf.Cos(up));
                    int v = Add(middle + way * Vector3.Scale(d, radius), way * new Vector3(d.x / radius.x, d.y / radius.y, d.z / radius.z), ink, shade, new Vector2(i / (float)sides * girth, up / Mathf.PI * high));
                    if (i > 0 && j > 0) Quad(v - row - 1, v - 1, v - row, v);
                }
            }
        }

        /// A block. Taper makes its top smaller.
        public void Box(Vector3 middle, Vector3 size, Ink ink, Quaternion? turned = null, float shade = 0, float taper = 1)
        {
            board = holds = true;
            var way = turned ?? Quaternion.identity;
            Cut();
            for (int side = 0; side < 6; side++)
            {
                Vector3 n = Vector3.zero, u = Vector3.zero, w = Vector3.zero;
                int axis = side / 2;
                n[axis] = side % 2 == 0 ? 1 : -1;
                u[(axis + 1) % 3] = 1;
                w[(axis + 2) % 3] = 1;
                int first = spots.Count;
                float us = size[(axis + 1) % 3] / 2, ws = size[(axis + 2) % 3] / 2; // the grain runs along the longer side
                for (int i = 0; i < 4; i++)
                {
                    var corner = n + u * (i % 2 * 2 - 1) + w * (i / 2 * 2 - 1);
                    float pu = (i % 2 * 2 - 1) * us, pw = (i / 2 * 2 - 1) * ws;
                    var place = (us > ws ? new Vector2(pw, pu) : new Vector2(pu, pw)) + Vector2.one * (side * 0.37f);
                    if (corner.y > 0) { corner.x *= taper; corner.z *= taper; }
                    Add(middle + way * Vector3.Scale(corner, size * 0.5f), way * n, ink, shade, place);
                }
                Quad(first, first + 1, first + 2, first + 3);
            }
        }

        /// A flat hard-edged face.
        public void Facet(Vector3 outward, Ink ink, float shade, params Vector3[] corners)
        {
            Vector3 n = Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]).normalized;
            if (Vector3.Dot(n, outward) < 0) n = -n;
            Cut();
            // The longest edge shows where the grain runs.
            Vector3 along = corners[1] - corners[0];
            for (int i = 1; i < corners.Length; i++) { var e = corners[(i + 1) % corners.Length] - corners[i]; if (e.sqrMagnitude > along.sqrMagnitude) along = e; }
            along = along.normalized;
            var aside = Vector3.Cross(n, along);
            int first = spots.Count;
            foreach (var c in corners) Add(c, n, ink, shade, new Vector2(Vector3.Dot(c - corners[0], aside), Vector3.Dot(c - corners[0], along)));
            for (int i = 2; i < corners.Length; i++) Tri(first, first + i - 1, first + i);
        }

        /// A flat face in many small cells, so that light can change across it. u and v are its whole edges; skip leaves out cells by their middle in metres along u and v.
        public void Sheet(Vector3 corner, Vector3 u, Vector3 v, Vector3 outward, float[] us, float[] vs, Func<float, float, bool> skip, Func<float, float, (Ink, float)> paint)
        {
            Cut();
            float wide = u.magnitude, high = v.magnitude;
            var before = Made;
            for (int j = 0; j + 1 < vs.Length; j++)
                for (int i = 0; i + 1 < us.Length; i++)
                {
                    float mu = (us[i] + us[i + 1]) / 2, mv = (vs[j] + vs[j + 1]) / 2;
                    if (skip != null && skip(mu, mv)) continue;
                    var (ink, shade) = paint(mu, mv);
                    // Floors and walls of houses are stone and plaster, whatever their colour, or boards.
                    if (Flat && before == null) Made = ink == Ink.Wood || ink == Ink.Heartwood || ink == Ink.Bark || ink == Ink.Umber ? Stuff.Wood : Stuff.Stone;
                    int first = spots.Count;
                    for (int k = 0; k < 4; k++) Add(corner + u * us[i + k % 2] + v * vs[j + k / 2], outward, ink, shade, new Vector2(us[i + k % 2] * wide, vs[j + k / 2] * high));
                    Quad(first, first + 1, first + 2, first + 3);
                }
            Made = before;
        }

        /// A blade along z with a ridge: half as wide as given on each side of it, edges up and down.
        public void Blade(float from, float to, float point, float width, float thick, Ink ink, float narrow = 0.75f)
        {
            for (int side = -1; side <= 1; side += 2)
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    var outside = new Vector3(side, edge * 0.3f, 0);
                    float shade = edge * 0.12f + side * 0.04f;
                    Vector3 ridge = new Vector3(side * thick, 0, from), rim = new Vector3(0, edge * width, from), ridge2 = new Vector3(side * thick * narrow, 0, to), rim2 = new Vector3(0, edge * width * narrow, to);
                    Facet(outside, ink, shade, ridge, rim, rim2, ridge2);
                    Facet(outside, ink, shade + 0.05f, ridge2, rim2, new Vector3(0, 0, point));
                }
        }

        /// A flat board with a convex outline, facing along the turned z axis.
        public void Plate(Vector2[] outline, Vector3 middle, Quaternion way, float thick, Ink ink, float shade = 0)
        {
            board = holds = true;
            Vector3 front = way * Vector3.forward, half = front * (thick * 0.5f);
            Vector2 centre = Vector2.zero;
            foreach (var p in outline) centre += p / outline.Length;
            Cut();
            for (int side = -1; side <= 1; side += 2)
            {
                int first = spots.Count;
                foreach (var p in outline) Add(middle + way * p + half * side, front * side, ink, shade, p);
                for (int i = 2; i < outline.Length; i++) Tri(first, first + i - 1, first + i);
            }
            if (thick < 0.004f) return;
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % outline.Length];
                Vector3 edge = way * ((p + q) * 0.5f - centre);
                int v = Add(middle + way * p + half, edge, ink, shade);
                Add(middle + way * p - half, edge, ink, shade);
                Add(middle + way * q + half, edge, ink, shade);
                Add(middle + way * q - half, edge, ink, shade);
                Quad(v, v + 1, v + 2, v + 3);
            }
        }

        /// A bulging board facing z: rim, painted field and wooden back. Bulge: how much it falls back at 1 m to the side and up.
        public void Board(Vector2[] outline, Vector2 bulge, Ink rim, Ink field, float edge = 0.9f)
        {
            board = holds = true;
            float Back(Vector2 p) => -bulge.x * p.x * p.x - bulge.y * p.y * p.y;
            Vector3 Out(Vector2 p) => new Vector3(2 * bulge.x * p.x, 2 * bulge.y * p.y, 1);
            int n = outline.Length;
            Cut();
            void Band(float outer, float inner, Ink ink, float lift, float dark, float light, int side)
            {
                int first = spots.Count;
                for (int i = 0; i <= n; i++)
                {
                    Vector2 p = outline[i % n] * outer, q = outline[i % n] * inner;
                    Add(new Vector3(p.x, p.y, Back(p) + lift), Out(p) * side, ink, dark, p);
                    Add(new Vector3(q.x, q.y, Back(q) + lift), Out(q) * side, ink, light, q);
                    if (i > 0) { int v = first + i * 2; Quad(v - 2, v - 1, v, v + 1); }
                }
            }
            Band(1, edge, rim, 0.012f, -0.05f, 0.05f, 1);
            Band(edge, 0.5f, field, 0.004f, -0.2f, 0, 1);
            Band(0.5f, 0, field, 0.004f, 0, 0.12f, 1);
            Band(1, 0.6f, Ink.Wood, -0.012f, -0.15f, -0.25f, -1);
            Band(0.6f, 0, Ink.Wood, -0.012f, -0.25f, -0.3f, -1);
            int start = spots.Count;
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = outline[i % n];
                Add(new Vector3(p.x, p.y, Back(p) + 0.012f), p, rim, 0);
                Add(new Vector3(p.x, p.y, Back(p) - 0.012f), p, rim, -0.1f);
                if (i > 0) { int v = start + i * 2; Quad(v - 2, v - 1, v, v + 1); }
            }
        }

        /// A painted stripe on a board that bulges the same way.
        public void Stripe(Vector2 from, Vector2 to, float width, Vector2 bulge, Ink ink, int parts = 4)
        {
            if (!Fine) parts = Mathf.Max(1, parts / 2);
            Vector2 across = new Vector2(from.y - to.y, to.x - from.x).normalized * (width * 0.5f);
            int first = spots.Count;
            for (int i = 0; i <= parts; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 p = Vector2.Lerp(from, to, i / (float)parts) + across * s;
                    Add(new Vector3(p.x, p.y, -bulge.x * p.x * p.x - bulge.y * p.y * p.y + 0.011f), new Vector3(2 * bulge.x * p.x, 2 * bulge.y * p.y, 1), ink, 0, p);
                    if (i > 0 && s > 0) { int v = spots.Count - 1; Quad(v - 3, v - 2, v - 1, v); }
                }
        }

        /// A hanging cloth in the x-y plane, seen from both sides. Shape gives left, right and depth at each part of its length.
        public void Cloth(Vector3 top, float width, float length, int across, int down, Func<float, float, Vector2> bend, Func<float, float, (Ink, float)> paint)
        {
            if (!Fine) { across = Mathf.Max(2, across / 2); down = Mathf.Max(3, down / 2); }
            int row = across + 1;
            Cut();
            for (int side = -1; side <= 1; side += 2)
            {
                int first = spots.Count;
                for (int j = 0; j <= down; j++)
                    for (int i = 0; i <= across; i++)
                    {
                        float u = i / (float)across, v = j / (float)down;
                        var b = bend(u, v);
                        var (ink, shade) = paint(u, v);
                        int k = Add(top + new Vector3((u - 0.5f) * width, -v * length - b.x, b.y + side * 0.004f), new Vector3(0, 0, side), ink, shade, new Vector2(u * width, v * length));
                        if (i > 0 && j > 0) Quad(k - row - 1, k - 1, k - row, k);
                    }
            }
        }

        /// Where the palette has the colour of a point. Its place within the column of the colour tells the stuff, see Stuff.hlsl.
        Vector2 Coat(int i)
        {
            int ink = (int)inks[i];
            return new Vector2((ink % Across + 0.2f + 0.6f * stuffs[i] / 14f) / Across, (ink / Across + (0.5f + Mathf.Clamp01(shades[i]) * (CellHigh - 1)) / CellHigh) / Up);
        }

        /// Paints over what is there already: mud on hems, soot on a wall.
        public void Stain(Func<Vector3, Color> by) { for (int i = 0; i < spots.Count; i++) tinges[i] *= by(spots[i]); }

        /// The same for everything of one colour: old cloth and new.
        public void Dye(Ink ink, Color by) { for (int i = 0; i < spots.Count; i++) if (inks[i] == ink) tinges[i] *= by; }

        /// Turns the collected forms into a mesh. Rest places of the bones may be null for a mesh without bones.
        public Mesh Finish(string name, Matrix4x4[] bind)
        {
            Shade();
            var uvs = new Vector4[spots.Count];
            var colours = new Color32[spots.Count];
            for (int i = 0; i < uvs.Length; i++)
            {
                var c = Coat(i);
                uvs[i] = new Vector4(c.x, c.y, places[i].x, places[i].y);
                colours[i] = tinges[i];
            }
            var mesh = new Mesh { name = name };
            Mend(spots, normals, tris);
            mesh.SetVertices(spots);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.colors32 = colours;
            mesh.SetTriangles(tris, 0);
            if (bind != null) { mesh.boneWeights = weights.ToArray(); mesh.bindposes = bind; }
            foreach (var (form, moves) in forms) { var by = new Vector3[spots.Count]; foreach (var (point, way) in moves) by[point] += way; mesh.AddBlendShapeFrame(form, 100, by, null, null); }
            mesh.RecalculateBounds();
            mesh.Optimize();
            return mesh;
        }

        /// Where a form is drawn together to a fold, as at the corner of an eye, a corner can end up without a direction. Its light would come out as
        /// no number, and the glow would spread that over half the screen. Such corners take the direction of the faces around them. Gives how many there were.
        public static int Mend(IList<Vector3> spots, IList<Vector3> normals, IList<int> tris)
        {
            int lost = 0;
            for (int i = 0; i < normals.Count; i++) if (!(normals[i].sqrMagnitude > 0.01f)) lost++;
            if (lost == 0) return 0;
            var ways = new Dictionary<Vector3Int, Vector3>(); // by place, as faces that touch often have corners of their own
            Vector3Int Near(Vector3 p) => Vector3Int.RoundToInt(p * 1000);
            for (int i = 0; i < normals.Count; i++) if (normals[i].sqrMagnitude > 0.01f) { var at = Near(spots[i]); ways.TryGetValue(at, out var way); ways[at] = way + normals[i]; }
            for (int round = 0; round < 4; round++) // from the healthy corners inwards
                for (int t = 0; t < tris.Count; t += 3)
                    for (int c = 0; c < 3; c++)
                    {
                        int me = tris[t + c];
                        if (normals[me].sqrMagnitude > 0.01f) continue;
                        Vector3 way = normals[tris[t + (c + 1) % 3]] + normals[tris[t + (c + 2) % 3]];
                        if (!(way.sqrMagnitude > 0.01f)) ways.TryGetValue(Near(spots[me]), out way);
                        if (way.sqrMagnitude > 0.01f) normals[me] = way.normalized;
                    }
            for (int i = 0; i < normals.Count; i++) if (!(normals[i].sqrMagnitude > 0.01f)) normals[i] = Vector3.up;
            return lost;
        }

        /// Puts everything on uneven ground: by how much each place is raised.
        public void Lift(Func<Vector3, float> by) { for (int i = 0; i < spots.Count; i++) spots[i] += Vector3.up * by(spots[i]); }

        /// The same without normals, but with light painted into its corners, for the shader Room: rgb the root of a quarter of the light, a how much of it flickers. breath: how far a corner rises and falls, and when.
        public Mesh Lit(string name, Func<Vector3, Vector3, Ink, Color> light, Func<Vector3, Vector2> breath = null)
        {
            var uvs = new Vector2[spots.Count]; var colours = new Color32[spots.Count]; var lies = new Vector2[spots.Count]; var moves = breath != null ? new Vector4[spots.Count] : null;
            for (int i = 0; i < uvs.Length; i++)
            {
                uvs[i] = Coat(i); lies[i] = places[i];
                var c = light(spots[i], normals[i], inks[i]);
                c.r *= tinges[i].r; c.g *= tinges[i].g; c.b *= tinges[i].b;
                float Root(float v) => Mathf.Sqrt(Mathf.Clamp01(v / 4));
                colours[i] = new Color(Root(c.r), Root(c.g), Root(c.b), Mathf.Clamp01(c.a));
                if (moves != null) { var b = breath(spots[i]); moves[i] = new Vector4(uvs[i].x, uvs[i].y, b.x, b.y); }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(spots); mesh.uv = uvs; mesh.colors32 = colours;
            if (moves != null) mesh.SetUVs(0, moves);
            mesh.SetUVs(3, lies); // the second is taken for light maps when things are joined
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.Optimize();
            return mesh;
        }

        public int Corners => spots.Count;

        /// Darkens what lies close to other forms: marks the space they fill and looks from every point into several directions.
        void Shade()
        {
            if (Flat) return;
            var filled = new Dictionary<int, bool[]>();
            var low = new Vector3(-Wide / 2 * Cell, -0.1f, -Wide / 2 * Cell);
            int Place(Vector3 p)
            {
                int x = (int)((p.x - low.x) / Cell), y = (int)((p.y - low.y) / Cell), z = (int)((p.z - low.z) / Cell);
                return x < 0 || y < 0 || z < 0 || x >= Wide || y >= High || z >= Wide ? -1 : (y * Wide + z) * Wide + x;
            }
            for (int t = 0; t < tris.Count; t += 3)
            {
                Vector3 a = spots[tris[t]], b = spots[tris[t + 1]] - a, c = spots[tris[t + 2]] - a;
                if (!filled.TryGetValue(groups[tris[t]], out var space)) filled[groups[tris[t]]] = space = new bool[Wide * Wide * High];
                int parts = Mathf.CeilToInt(Mathf.Max(b.magnitude, c.magnitude, (c - b).magnitude) / (Cell * 0.7f)) + 1;
                for (int i = 0; i <= parts; i++)
                    for (int j = 0; i + j <= parts; j++)
                    {
                        int at = Place(a + b * (i / (float)parts) + c * (j / (float)parts));
                        if (at >= 0) space[at] = true;
                    }
            }
            for (int v = 0; v < spots.Count; v++)
            {
                var space = filled.TryGetValue(groups[v], out var s) ? s : null;
                if (space == null) continue;
                Vector3 n = normals[v], from = spots[v] + n * (Cell * 1.5f);
                float hidden = 0, all = 0;
                for (int k = 0; k < 14; k++)
                {
                    float up = 1 - 2 * (k + 0.5f) / 14, around = k * 2.399963f, flat = Mathf.Sqrt(1 - up * up);
                    var way = (new Vector3(Mathf.Cos(around) * flat, up, Mathf.Sin(around) * flat) + n * 1.05f).normalized;
                    float weight = 1 + 0.4f * way.y; // the sky counts more than the ground
                    all += weight;
                    for (float d = Cell; d < 0.22f; d += Cell)
                    {
                        int at = Place(from + way * d);
                        if (at < 0 || !space[at]) continue;
                        hidden += weight * (1 - d / 0.26f);
                        break;
                    }
                }
                shades[v] -= hidden / all * 0.75f;
            }
        }
    }
}
