using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    using Deed = ProtectTheKing.HouseDeed;
    using Haunt = ProtectTheKing.HouseHaunt;

    /// One house behind the wall: how it is divided, its stairs, its rooms and its face to the yard. Seen from the wall: x along it, z towards the yard, y from the ground.
    static partial class LodgeBuilder
    {
        struct Hole { public float x0, x1, y0, y1; public bool door; public Cell cell; }

        /// A room with its place in the house.
        sealed class Cell
        {
            public Room r; public float x, y; public Haunt haunt; public bool upper, first, last, stairs; public int way; public float from, run, opens; // way: which way the stair climbs; opens: from which part of the run on there is no ceiling
            public readonly List<Hole> holes = new List<Hole>();
            public float Climb(float t) => way > 0 ? from + t : from + run - t;
        }

        static readonly Haunt[] below = { Haunt.Mess, Haunt.Kitchen, Haunt.Armoury, Haunt.Weavers, Haunt.Tavern, Haunt.Bakery, Haunt.Chapel, Haunt.Workshop, Haunt.Cellar, Haunt.Laundry, Haunt.Infirmary, Haunt.Barn, Haunt.Mess, Haunt.Kitchen, Haunt.Council, Haunt.Tavern, Haunt.Armoury, Haunt.Bakery, Haunt.Workshop, Haunt.Weavers, Haunt.Cellar, Haunt.Laundry };
        static readonly Haunt[] above = { Haunt.Barracks, Haunt.Library, Haunt.Dance, Haunt.Nursery, Haunt.Alchemist, Haunt.Bedroom, Haunt.Maps, Haunt.Painter, Haunt.Treasury, Haunt.Council, Haunt.Barracks, Haunt.Bedroom, Haunt.Library, Haunt.Weavers, Haunt.Dance, Haunt.Nursery, Haunt.Barracks, Haunt.Painter, Haunt.Infirmary, Haunt.Alchemist };
        static readonly Haunt[] landings = { Haunt.Stairs, Haunt.Guards, Haunt.Stairs, Haunt.Tavern, Haunt.Stairs, Haunt.Barn };
        static readonly Haunt[] upstairs = { Haunt.Guards, Haunt.Stairs, Haunt.Bedroom, Haunt.Stairs, Haunt.Guards, Haunt.Library };
        static int nextBelow, nextAbove, nextLanding;

        static readonly float[] tops = new float[11]; // height of the wall walk on every edge

        static void Edge(int e, out Vector3 from, out Vector3 along, out Vector3 inward, out float length)
        {
            Vector2 a = CastleOutline[e], b = CastleOutline[(e + 1) % 11], way = (b - a).normalized;
            from = V(a.x, 0, a.y); along = V(way.x, 0, way.y); inward = V(-way.y, 0, way.x); length = Vector2.Distance(a, b);
        }

        static void House(int which)
        {
            if (which == 0) { seen.Clear(); nextBelow = nextAbove = nextLanding = 0; }
            var (edge, from, to) = strips[which];
            Edge(edge, out var origin, out var along, out var inward, out _);
            float L = to - from;
            Vector3 foot = origin + along * from + inward * Back;
            float ground = float.MinValue;
            for (float x = 0; x <= L; x += 2) for (float z = 0; z <= Front; z += 2) ground = Mathf.Max(ground, Kit.GroundAt((foot + along * x + inward * z).x, (foot + along * x + inward * z).z));
            foot.y = ground;
            float T = tops[edge] - ground, Y = Sill + (T - Sill) * 0.49f; // roof and upper floor
            if (which == 0) routes.Clear();
            var on = new GameObject("House " + which).transform;
            on.SetParent(root, false);
            on.SetPositionAndRotation(foot, Quaternion.LookRotation(inward));
            var dice = new System.Random(which * 71 + 5);
            Clear(on, L, T);

            // ---- How it is divided: one or two stairs, the rest in rooms of uneven width.
            float run = Mathf.Max(T - Y, Y - Sill) / 0.82f, stairWide = run + 2.85f;
            var widths = new List<(float w, bool stairs)>();
            float rest = L - stairWide;
            if (rest < 6.6f) widths.Add((L, true));
            else
            {
                int stairsHere = L > 34 ? 2 : 1;
                rest = L - stairWide * stairsHere;
                int many = Mathf.Max(1, Mathf.RoundToInt(rest / 8.7f));
                var parts = Enumerable.Range(0, many).Select(i => 1 + ((float)dice.NextDouble() - 0.5f) * 0.3f).ToArray();
                float sum = parts.Sum();
                foreach (float p in parts) widths.Add((rest * p / sum, false));
                widths.Insert(stairsHere == 2 ? 1 : dice.Next(widths.Count + 1), (stairWide, true));
                if (stairsHere == 2) widths.Insert(widths.Count - dice.Next(2), (stairWide, true));
            }
            var cells = new List<Cell>();
            for (int floor = 0; floor < 2; floor++)
            {
                float x = 0;
                for (int i = 0; i < widths.Count; i++)
                {
                    var (w, stairs) = widths[i];
                    var haunt = stairs ? floor == 0 ? landings[(nextLanding + i) % landings.Length] : upstairs[(nextLanding + i) % upstairs.Length] : floor == 0 ? below[nextBelow++ % below.Length] : above[nextAbove++ % above.Length];
                    var r = new Room { W = w, H = Mathf.Min(4.5f, (floor == 0 ? Y - Sill : T - Y) - 0.42f), Upper = floor == 1, Stairs = stairs, haunt = haunt, dice = new System.Random(which * 100 + floor * 10 + i), n = which * 3 + i };
                    var cell = new Cell { r = r, x = x, y = floor == 0 ? Sill : Y, haunt = haunt, upper = floor == 1, first = i == 0, last = i == widths.Count - 1, stairs = stairs, way = (which + i) % 2 == 0 ? 1 : -1, run = run };
                    r.X0 = 0.16f; r.X1 = w - 0.16f; r.B = 0.02f;
                    if (stairs)
                    {
                        cell.from = cell.way > 0 ? 1.4f : w - 1.4f - run; // the foot of the stair near one end
                        cell.opens = (r.H - 2.25f) / ((floor == 0 ? Y - Sill : T - Y) / run);
                        r.B = Steps + 0.12f;
                        // Free before the foot, and upstairs also where one arrives.
                        if (cell.way > 0) { r.X0 = 1.35f; if (floor == 1) r.X1 = Mathf.Min(r.X1, cell.from + run - 0.1f); } else { r.X1 = w - 1.35f; if (floor == 1) r.X0 = Mathf.Max(r.X0, cell.from + 0.1f); }
                    }
                    cells.Add(cell);
                    x += w;
                }
            }
            nextLanding++;

            // ---- Doors and windows.
            var holes = new List<Hole>();
            int doorsHere = 0;
            float width = 1.0f + (which % 3) * 0.13f, high = 1.35f + which % 4 * 0.13f;
            foreach (var cell in cells)
            {
                float w = cell.r.W, door = -99;
                if (!cell.upper && (cell.stairs || cells.Count > 4 && !cells.Any(c => c.holes.Any(h => h.door && Mathf.Abs(h.x0 - cell.x - w / 2) < 12))))
                {
                    door = cell.stairs ? cell.way > 0 ? 1.5f : w - 1.5f : w * (0.4f + 0.2f * (float)dice.NextDouble());
                    cell.holes.Add(new Hole { x0 = cell.x + door - 0.75f, x1 = cell.x + door + 0.75f, y0 = 0, y1 = Sill + 2.45f, door = true, cell = cell });
                    doors.Add(on.TransformPoint(cell.x + door, 0, Front + 1.1f)); doorsHere++;
                }
                bool tall = cell.haunt == Haunt.Chapel;
                int count = Mathf.Max(1, Mathf.FloorToInt((w - 0.8f) / (tall ? 2f : 2.55f)));
                for (int i = 0; i < count; i++)
                {
                    float at = (i + 0.5f) / count * w + ((float)dice.NextDouble() - 0.5f) * 0.3f, half = tall ? 0.4f : width / 2;
                    if (Mathf.Abs(at - door) < 0.75f + half + 0.35f) continue;
                    cell.holes.Add(new Hole { x0 = cell.x + at - half, x1 = cell.x + at + half, y0 = cell.y + (tall ? 0.9f : 1), y1 = cell.y + (tall ? 3.1f : 1 + high), cell = cell });
                }
                holes.AddRange(cell.holes);
            }

            // ---- What holds the commander.
            var walls = new Solids(); var rails = new Solids();
            walls.Span(0, L, -0.3f, Sill, 0, Front);
            walls.Span(0, L, 0, T, -0.35f, 0.02f);
            walls.Span(-0.05f, 0.14f, 0, T, -0.3f, Front); walls.Span(L - 0.14f, L + 0.05f, 0, T, -0.3f, Front);
            float s0 = 0;
            foreach (var door in holes.Where(h => h.door).OrderBy(h => h.x0)) { walls.Span(s0, door.x0, 0, T, Deep, Front); walls.Span(door.x0, door.x1, door.y1, T, Deep, Front); s0 = door.x1; }
            walls.Span(s0, L, 0, T, Deep, Front);
            foreach (var cell in cells)
            {
                if (!cell.last) { float x = cell.x + cell.r.W; walls.Span(x - 0.12f, x + 0.12f, cell.y, cell.upper ? T : Y, 0, 4.62f); walls.Span(x - 0.12f, x + 0.12f, cell.y, cell.upper ? T : Y, 5.88f, Deep); walls.Span(x - 0.12f, x + 0.12f, cell.y + 2.5f, cell.upper ? T : Y, 4.6f, 5.9f); }
                float top = cell.upper ? T + 0.03f : Y, low = cell.upper ? -1.05f : 0;
                float h0 = cell.x, h1 = cell.x + cell.r.W;
                walls.Span(h0, h1, top - 0.28f, top, cell.stairs ? Steps + 0.05f : low, cell.upper ? Front + 0.1f : Deep);
                if (!cell.stairs) continue;
                if (cell.upper) walls.Span(h0, h1, top - 0.28f, top, low, -0.02f);
                float a = cell.x + Mathf.Min(cell.Climb(cell.opens), cell.Climb(run)), b = cell.x + Mathf.Max(cell.Climb(cell.opens), cell.Climb(run));
                walls.Span(h0, a, top - 0.28f, top, 0, Steps + 0.05f); walls.Span(b, h1, top - 0.28f, top, 0, Steps + 0.05f);
                if (cell.upper) // the hatch on the roof
                {
                    walls.Span(a - 0.1f, b, T, T + 1.05f, Steps + 0.02f, Steps + 0.12f); walls.Span(a - 0.1f, b, T, T + 1.05f, -0.12f, -0.02f);
                    float shut = cell.way > 0 ? a - 0.05f : b + 0.05f; walls.Span(shut - 0.05f, shut + 0.05f, T, T + 1.05f, -0.1f, Steps + 0.1f);
                }
            }

            // ---- The rooms.
            Mesh front; var glow = new Shape(true) { Flat = true };
            foreach (var cell in cells)
            {
                var r = cell.r;
                LodgeRooms.Furnish(r);
                Shell(cell, cells, dice);
                if (cell.stairs) Flight(cell, walls, cell.upper ? T - Y : Y - Sill, cell.upper ? T + 0.03f - Y : Y - Sill);
                foreach (var (middle, size, turn) in r.solid) walls.Box(middle + V(cell.x, cell.y, 0), size, turn);
                var place = new GameObject((cell.upper ? "Upper " : "") + cell.haunt).transform;
                place.SetParent(on, false);
                place.localPosition = V(cell.x, cell.y, 0);
                string name = "Lodge " + which + (cell.upper ? "b" : "a") + cells.IndexOf(cell);
                var inner = Thing("Inside", Bake(r, name + " " + cell.haunt), painted, place, Vector3.zero);
                var panes = Thing("Panes", Panes(cell, r), shine, place, Vector3.zero);
                panes.GetComponent<MeshFilter>().sharedMesh.name = name + " Panes";
                inner.gameObject.SetActive(false);
                Settle(r, place, 15, true, inner.gameObject, panes.gameObject, V(r.W / 2, 0, Deep / 2));
            }

            // ---- Ways for the test: in at the door, up, up again; and through all rooms of a floor.
            Vector3 W(float x, float y, float z) => on.TransformPoint(x, y, z);
            foreach (var cell in cells.Where(c => c.stairs && !c.upper))
            {
                var door = cell.holes.First(h => h.door); float d = (door.x0 + door.x1) / 2, low = cell.x + cell.Climb(-0.7f), head = cell.x + cell.Climb(run + 0.65f);
                routes.Add(("stairs of house " + which, new[] { W(d, Sill, Front + 1.4f), W(d, Sill, 5.2f), W(low, Sill, 5.2f), W(low, Sill, 0.66f), W(head, Y, 0.66f), W(head, Y, 5.2f), W(low, Y, 5.2f), W(low, Y, 0.66f), W(head, T, 0.66f), W(head, T, 2.2f), W(head, T, -1.2f) }));
            }
            foreach (float y in new[] { Sill, Y }) routes.Add(((y == Y ? "upper" : "lower") + " floor of house " + which, new[] { W(0.8f, y, 5.25f), W(L - 0.8f, y, 5.25f), W(0.8f, y, 5.25f) }));

            // ---- The face to the yard, and the roof.
            var s = new Shape(true) { Flat = true };
            Face(s, glow, cells, holes, L, T, Y, which, dice);
            Deck(s, cells, L, T, run);
            foreach (var lamp in doorLamps) { lampsAt.Add(on.TransformPoint(lamp + V(0, -0.1f, 0.3f))); lampsLook.Add(Room.Warm); }
            doorLamps.Clear();
            front = s.Finish("Lodge " + which + " Front", null);
            Thing("Front", front, looks[0], on, Vector3.zero);
            Thing("Front Lights", glow.Finish("Lodge " + which + " Lights", null), shine, on, Vector3.zero);
            Aloft(on, which, cells, L, T, run, walls);
            Hold(walls, "Lodge " + which + " Walls", on, false);
            Hold(rails, "Lodge " + which + " Rails", on, true);
            var block = new GameObject("No Way").AddComponent<NavMeshObstacle>();
            block.transform.SetParent(on, false);
            block.shape = NavMeshObstacleShape.Box; block.carving = true;
            block.center = V(L / 2, 2, Front / 2 - 0.5f); block.size = V(L + 0.2f, 4.4f, Front + 1.1f);
            told.Append("\nhouse ").Append(which).Append(" edge ").Append(edge).Append(" long ").Append(L.ToString("0.0")).Append(" high ").Append(T.ToString("0.0")).Append(": ").Append(string.Join(" ", cells.Select(c => c.haunt + (c.stairs ? "*" : "") + c.r.W.ToString("0.0")))).Append(", doors ").Append(doorsHere).Append(", front ").Append(front.vertexCount);
        }

        /// What stands in the way: things and plants. Walls and towers stay.
        static void Clear(Transform on, float L, float T)
        {
            var gone = new List<string>();
            foreach (var one in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (one.transform.IsChildOf(root)) continue;
                Vector3 at = on.InverseTransformPoint(one.bounds.center);
                if (at.x < -0.4f || at.x > L + 0.4f || at.z < 0.1f || at.z > Front + 0.5f || at.y < -1 || at.y > T + 1.5f) continue;
                Transform top = one.transform;
                while (top.parent != null && !top.name.StartsWith("Castle_") && !top.name.StartsWith("Lantern Corner")) top = top.parent;
                if (top.parent == null) { gone.Add("LEFT " + one.name + " below " + (one.transform.parent != null ? one.transform.parent.name : "-")); continue; }
                bool wall = top.name.StartsWith("Castle_Wall") && !top.name.StartsWith("Castle_WallStairs") || top.name.StartsWith("Castle_Tower");
                gone.Add((wall ? "KEPT " : "") + top.name);
                if (!wall) { top.gameObject.SetActive(false); UnityEditor.EditorUtility.SetDirty(top.gameObject); }
            }
            if (gone.Count > 0) told.Append("\n  in the way: ").Append(string.Join(", ", gone.Distinct()));
            // Plants of the ground.
            var data = Kit.Ground.terrainData; Vector3 zero = Kit.Ground.transform.position;
            bool In(Vector3 world, float more) { var p = on.InverseTransformPoint(world); return p.x > -more && p.x < L + more && p.z > -2 && p.z < Front + more; }
            var trees = data.treeInstances;
            var left = trees.Where(t => !In(V(zero.x + t.position.x * data.size.x, 0, zero.z + t.position.z * data.size.z), 0.9f)).ToArray();
            if (left.Length < trees.Length) { told.Append(", plants ").Append(trees.Length - left.Length); data.SetTreeInstances(left, false); }
            int D = data.detailWidth;
            if (D > 0 && data.detailPrototypes.Length > 0)
            {
                var corner = new[] { on.TransformPoint(0, 0, 0), on.TransformPoint(L, 0, 0), on.TransformPoint(0, 0, Front), on.TransformPoint(L, 0, Front) };
                int X(float w) => Mathf.Clamp(Mathf.RoundToInt((w - zero.x) / data.size.x * D), 0, D - 1); int Z(float w) => Mathf.Clamp(Mathf.RoundToInt((w - zero.z) / data.size.z * D), 0, D - 1);
                int x0 = X(corner.Min(c => c.x) - 1), x1 = X(corner.Max(c => c.x) + 1), z0 = Z(corner.Min(c => c.z) - 1), z1 = Z(corner.Max(c => c.z) + 1), count = 0;
                for (int layer = 0; layer < data.detailPrototypes.Length; layer++)
                {
                    var map = data.GetDetailLayer(x0, z0, x1 - x0 + 1, z1 - z0 + 1, layer); bool any = false;
                    for (int j = 0; j < map.GetLength(0); j++) for (int i = 0; i < map.GetLength(1); i++) if (map[j, i] != 0 && In(V(zero.x + (x0 + i + 0.5f) / D * data.size.x, 0, zero.z + (z0 + j + 0.5f) / D * data.size.z), 0.5f)) { map[j, i] = 0; any = true; count++; }
                    if (any) data.SetDetailLayer(x0, z0, layer, map);
                }
                if (count > 0) told.Append(", grass ").Append(count);
            }
            UnityEditor.EditorUtility.SetDirty(data);
        }

        // ---------------------------------------------------------------- Inside

        static readonly Dictionary<Haunt, (Ink wall, Ink low, Ink floor, Ink top)> paints = new Dictionary<Haunt, (Ink, Ink, Ink, Ink)>
        {
            { Haunt.Mess, (Ink.Sack, Ink.Wood, Ink.Cloth, Ink.Wood) }, { Haunt.Kitchen, (Ink.Bone, Ink.Cloth, Ink.Cloth, Ink.Bark) }, { Haunt.Bakery, (Ink.Straw, Ink.Rust, Ink.Cloth, Ink.Wood) }, { Haunt.Barracks, (Ink.Cloth, Ink.Umber, Ink.Wood, Ink.Bark) },
            { Haunt.Armoury, (Ink.Grey, Ink.Cloth, Ink.Cloth, Ink.Umber) }, { Haunt.Chapel, (Ink.Pale, Ink.Grey, Ink.Grey, Ink.DeepBlue) }, { Haunt.Dance, (Ink.Rust, Ink.Umber, Ink.Wood, Ink.Wood) }, { Haunt.Alchemist, (Ink.Cloth, Ink.Bark, Ink.Cloth, Ink.Bark) },
            { Haunt.Nursery, (Ink.Straw, Ink.Blue, Ink.Wood, Ink.Wood) }, { Haunt.Maps, (Ink.Moss, Ink.Umber, Ink.Wood, Ink.Umber) }, { Haunt.Treasury, (Ink.Violet, Ink.Umber, Ink.Grey, Ink.Umber) }, { Haunt.Workshop, (Ink.Sack, Ink.Bark, Ink.Wood, Ink.Wood) },
            { Haunt.Cellar, (Ink.Grey, Ink.Cloth, Ink.Cloth, Ink.Bark) }, { Haunt.Laundry, (Ink.Pale, Ink.Blue, Ink.Cloth, Ink.Wood) }, { Haunt.Library, (Ink.Crimson, Ink.Umber, Ink.Wood, Ink.Umber) }, { Haunt.Tavern, (Ink.Leather, Ink.Bark, Ink.Wood, Ink.Bark) },
            { Haunt.Weavers, (Ink.Bone, Ink.Moss, Ink.Wood, Ink.Wood) }, { Haunt.Infirmary, (Ink.White, Ink.Moss, Ink.Wood, Ink.Wood) }, { Haunt.Guards, (Ink.Sack, Ink.Cloth, Ink.Wood, Ink.Bark) }, { Haunt.Bedroom, (Ink.Rust, Ink.Violet, Ink.Wood, Ink.Umber) },
            { Haunt.Council, (Ink.Leather, Ink.Umber, Ink.Wood, Ink.Umber) }, { Haunt.Painter, (Ink.Bone, Ink.Wood, Ink.Wood, Ink.Wood) }, { Haunt.Barn, (Ink.Wood, Ink.Bark, Ink.Straw, Ink.Bark) }, { Haunt.Stairs, (Ink.Bone, Ink.Umber, Ink.Cloth, Ink.Wood) }
        };

        static readonly Dictionary<Haunt, int> seen = new Dictionary<Haunt, int>();
        static readonly Ink[] others = { Ink.Bone, Ink.Rust, Ink.Sack, Ink.Straw, Ink.Moss, Ink.Leather, Ink.Pale, Ink.Violet, Ink.Tan };

        /// Floor, walls and ceiling of a room, in cells small enough for the light, with holes for doors, windows and stairs.
        static void Shell(Cell cell, List<Cell> cells, System.Random dice)
        {
            var r = cell.r; var s = r.s;
            float W = r.W, H = r.H;
            var (wall, low, floor, top) = paints[cell.haunt];
            if (seen.TryGetValue(cell.haunt, out int before) && before > 0) wall = others[(before * 3 + (int)cell.haunt) % others.Length]; // the second of a kind has other walls
            seen[cell.haunt] = before + 1;
            const float step = 0.8f;
            bool wood = floor == Ink.Wood;
            float seed = cell.x * 3.1f + cell.y;
            Cell under = cell.upper ? cells.First(c => !c.upper && c.x == cell.x) : null;
            bool Open(Cell stair, float x) { float t = stair.way > 0 ? x - stair.from : stair.from + stair.run - x; return t > stair.opens && t < stair.run; }
            float[] Hatch(Cell stair) => new[] { stair.Climb(stair.opens), stair.Climb(stair.run) };
            (Ink, float) Wall(float u, float v) { float n = Noise(Mathf.Round(u * 2) + seed, Mathf.Round(v * 3)); return v < 1.02f ? (low, n * 0.04f - 0.02f) : (wall, n * 0.03f + 0.005f); }

            // Floor: boards along the room, or slabs.
            var stairsBelow = under != null && under.stairs ? under : null;
            s.Sheet(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up, Cuts(0, W, wood ? 1.1f : 0.72f, stairsBelow != null ? Hatch(stairsBelow) : new float[0]), Cuts(0, Deep, wood ? 0.33f : 0.72f, Steps), (u, v) => stairsBelow != null && v < Steps && Open(stairsBelow, u),
                (u, v) => { float n = Noise(Mathf.Floor(v * 3.03f), Mathf.Floor(u * 0.45f + v * 7) + seed); return (floor, n * (wood ? 0.16f : 0.13f) - 0.08f); });
            // Ceiling with beams.
            s.Sheet(V(0, H, 0), Vector3.right, Vector3.forward, Vector3.down, Cuts(0, W, step, cell.stairs ? Hatch(cell) : new float[0]), Cuts(0, Deep, step, Steps), (u, v) => cell.stairs && v < Steps && Open(cell, u), (u, v) => (top, Noise(u + seed, 3) * 0.08f - 0.1f));
            for (float x = 0.75f + r.R(0, 0.4f); x < W - 0.3f; x += 1.35f) { float z0 = cell.stairs ? Steps + 0.05f : 0; for (int k = 0; k < 4; k++) s.Box(V(x, H - 0.1f, z0 + (Deep - z0) * (k + 0.5f) / 4), V(0.17f, 0.2f, (Deep - z0) / 4), top == Ink.DeepBlue ? Ink.Gold : Ink.Bark, null, r.Odd()); }
            // Back wall, side walls with the ways to the neighbours, front with windows.
            s.Sheet(Vector3.zero, Vector3.right, Vector3.up, Vector3.forward, Cuts(0, W, step), Cuts(0, H, step, 1.02f), null, Wall);
            foreach (bool right in new[] { false, true })
            {
                bool way = right ? !cell.last : !cell.first;
                s.Sheet(V(right ? W - 0.12f : 0.12f, 0, 0), Vector3.forward, Vector3.up, right ? Vector3.left : Vector3.right, Cuts(0, Deep, step, 4.65f, 5.85f), Cuts(0, H, step, 1.02f, 2.5f), (u, v) => way && u > 4.65f && u < 5.85f && v < 2.5f, Wall);
                if (!way) continue;
                float x = right ? W - 0.06f : 0.06f; // half of the thickness each
                foreach (float z in new[] { 4.62f, 5.88f }) s.Box(V(x, 1.25f, z), V(0.16f, 2.5f, 0.1f), Ink.Bark, null, r.Odd());
                s.Box(V(x, 2.55f, 5.25f), V(0.16f, 0.14f, 1.36f), Ink.Bark, null, r.Odd());
            }
            var xs = new List<float>(); var ys = new List<float> { 1.02f };
            foreach (var h in cell.holes) { xs.Add(h.x0 - cell.x); xs.Add(h.x1 - cell.x); ys.Add(h.y0 - cell.y); ys.Add(h.y1 - cell.y); }
            bool Hole_(float u, float v) { foreach (var h in cell.holes) if (u > h.x0 - cell.x && u < h.x1 - cell.x && v > h.y0 - cell.y && v < h.y1 - cell.y) return true; return false; }
            s.Sheet(V(0, 0, Deep), Vector3.right, Vector3.up, Vector3.back, Cuts(0, W, step, xs.ToArray()), Cuts(0, H, step, ys.Distinct().ToArray()), Hole_, Wall);
            // Frames, a board under each window, and the thickness of the wall.
            foreach (var h in cell.holes)
            {
                float x0 = h.x0 - cell.x, x1 = h.x1 - cell.x, y0 = Mathf.Max(0, h.y0 - cell.y), y1 = h.y1 - cell.y, z = Deep + 0.14f;
                foreach (float x in new[] { x0 + 0.03f, x1 - 0.03f }) s.Box(V(x, (y0 + y1) / 2, z), V(0.08f, y1 - y0, 0.36f), Ink.Umber, null, r.Odd());
                s.Box(V((x0 + x1) / 2, y1 - 0.02f, z), V(x1 - x0 + 0.16f, 0.08f, 0.36f), Ink.Umber, null, r.Odd());
                s.Box(V((x0 + x1) / 2, y0 + 0.01f, z - (h.door ? 0 : 0.06f)), V(x1 - x0 + (h.door ? 0 : 0.24f), 0.05f, h.door ? 0.4f : 0.5f), h.door ? Ink.Cloth : Ink.Wood, null, 0.03f);
                if (h.door) continue;
                s.Box(V((x0 + x1) / 2, (y0 + y1) / 2, Deep + 0.2f), V(0.045f, y1 - y0, 0.045f), Ink.Umber); s.Box(V((x0 + x1) / 2, y0 + (y1 - y0) * 0.62f, Deep + 0.2f), V(x1 - x0, 0.045f, 0.045f), Ink.Umber);
                if (r.dice.Next(3) == 0) r.Jug((x0 + x1) / 2 + 0.25f, y0 + 0.03f, Deep + 0.05f, r.Pick(Ink.Rust, Ink.DeepBlue, Ink.Moss)); else if (r.dice.Next(2) == 0) foreach (float x in new[] { x0 - 0.06f, x1 + 0.06f }) for (int i = 0; i < 4; i++) s.Box(V(x, y1 + 0.1f - (i + 0.5f) * (y1 - y0 + 0.3f) / 4, Deep - 0.05f), V(0.24f - i % 2 * 0.03f, (y1 - y0 + 0.3f) / 4 + 0.01f, 0.05f), low == Ink.Cloth || low == Ink.Umber || low == Ink.Bark ? Ink.Crimson : low, null, i % 2 * 0.05f);
            }
        }

        /// A flight of the stair against the back wall, from the floor of its room up to the next floor, boarded towards the room.
        static void Flight(Cell cell, Solids walls, float rise, float upTo)
        {
            var r = cell.r; var s = r.s;
            float run = cell.run, slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg * cell.way, long_ = Mathf.Sqrt(rise * rise + run * run);
            int n = Mathf.CeilToInt(rise / 0.2f);
            float High(float t) => t / run * rise;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n * run, y = High(t);
                s.Box(V(cell.Climb(t), y - 0.02f + 0.02f * (i % 2), 0.66f), V(run / n + 0.04f, 0.06f, 1.26f), r.Plank(), null, r.Odd() + 0.03f);
                s.Box(V(cell.Climb(t + run / n / 2 - 0.01f), y + rise / n / 2, 0.66f), V(0.03f, rise / n, 1.22f), Ink.Umber, null, -0.06f);
            }
            var turn = Quaternion.Euler(0, 0, slope);
            Vector3 middle = V(cell.Climb(run / 2), rise / 2, 0);
            foreach (float z in new[] { 0.05f, Steps }) s.Box(middle + V(0, -0.09f, z), V(long_, 0.3f, 0.07f), Ink.Bark, turn);
            for (float t = 0.2f; t < run; t += 0.4f) { float h = High(t) - 0.1f; if (h > 0.08f) s.Box(V(cell.Climb(t), h / 2, Steps - 0.02f), V(0.39f, h, 0.04f), r.Plank(), null, r.Odd() - 0.02f); }
            for (float t = 0.15f; t < run; t += 1.15f) s.Box(V(cell.Climb(t), High(t) + 0.45f, Steps), V(0.07f, 0.95f, 0.07f), Ink.Bark, null, r.Odd());
            foreach (float up in new[] { 0.5f, 0.92f }) s.Box(middle + V(0, up, Steps), V(long_, 0.07f, 0.06f), Ink.Wood, turn);
            // Where it leaves the room: the sides of the opening up to the next floor.
            float x0 = Mathf.Min(cell.Climb(cell.opens), cell.Climb(run)), x1 = Mathf.Max(cell.Climb(cell.opens), cell.Climb(run)), H = r.H;
            if (upTo > H + 0.02f)
            {
                (Ink, float) Rough(float u, float v) => (Ink.Bark, Noise(u, v) * 0.1f - 0.05f);
                foreach (var (corner, way, wide, look) in new[] { (V(x0, H, 0), Vector3.right, x1 - x0, Vector3.forward), (V(x0, H, Steps), Vector3.right, x1 - x0, Vector3.back), (V(x0, H, 0), Vector3.forward, Steps, Vector3.right), (V(x1, H, 0), Vector3.forward, Steps, Vector3.left) })
                    s.Sheet(corner, way, Vector3.up, look, Cuts(0, wide, 0.8f), Cuts(0, upTo - H, 0.8f), null, Rough);
            }
            // The way itself is a ramp; below it is no room.
            Vector3 at = V(cell.x, cell.y, 0);
            walls.Box(at + middle + V(0, 0, 0.65f) + turn * V(0, -0.1f, 0), V(long_ + 0.12f, 0.2f, 1.32f), turn);
            walls.Box(at + middle + V(0, 0.45f, Steps), V(long_, 1.0f, 0.08f), turn);
// Upstairs the way from below comes up under this flight: only a thin side there.
            for (float t = 1; t < run; t += 1)
            {
                float h = High(t) - 0.35f; if (h <= 0.2f) continue;
                if (cell.upper && t + 1 > cell.opens - 0.4f) { float wide = Mathf.Min(1, run - t - 0.1f); walls.Box(at + V(cell.Climb(t + wide / 2), h / 2, Steps), V(wide, h, 0.08f)); } else walls.Box(at + V(cell.Climb(t + 0.5f), h / 2, 0.66f), V(1, h, 1.3f));
            }
        }

        /// The windows of a room that is not drawn: they shine.
        static Mesh Panes(Cell cell, Room r)
        {
            var s = new Shape(true) { Flat = true };
            var glow = cell.haunt == Haunt.Alchemist ? Ink.Moss : cell.haunt == Haunt.Dance || cell.haunt == Haunt.Bedroom ? Ink.Crimson : cell.haunt == Haunt.Chapel ? Ink.Violet : cell.haunt == Haunt.Laundry || cell.haunt == Haunt.Infirmary ? Ink.Bone : cell.haunt == Haunt.Cellar || cell.haunt == Haunt.Kitchen ? Ink.Rust : Ink.Gold;
            foreach (var h in cell.holes)
            {
                float x0 = h.x0 - cell.x, x1 = h.x1 - cell.x, y0 = h.y0 - cell.y, y1 = h.y1 - cell.y, z = Deep + 0.12f;
                if (h.door) { s.Box(V((x0 + x1) / 2, (y0 + y1) / 2, z), V(x1 - x0, y1 - y0, 0.02f), Ink.Rust, null, -0.35f); continue; }
                foreach (int i in new[] { 0, 1 }) foreach (int j in new[] { 0, 1 }) { float w = (x1 - x0) / 2, a = y0 + (y1 - y0) * 0.62f, low = j == 0 ? y0 : a, up = j == 0 ? a : y1; s.Box(V(x0 + (i + 0.5f) * w, (low + up) / 2, z), V(w - 0.04f, up - low - 0.04f, 0.02f), glow, null, -0.28f + r.Odd() + j * 0.04f); }
            }
            return s.Finish("Panes", null);
        }

        // ---------------------------------------------------------------- Outside

        static readonly (Ink low, Ink up, Ink wood, Ink cloth)[] faces =
        {
            (Ink.Cloth, Ink.Bone, Ink.Bark, Ink.Crimson), (Ink.Grey, Ink.Straw, Ink.Umber, Ink.DeepBlue), (Ink.Cloth, Ink.Rust, Ink.Bark, Ink.Moss), (Ink.Sack, Ink.Pale, Ink.Bark, Ink.Violet), (Ink.Cloth, Ink.Wood, Ink.Bark, Ink.Gold), (Ink.Grey, Ink.Sack, Ink.Umber, Ink.Crimson), (Ink.Rust, Ink.White, Ink.Bark, Ink.Blue)
        };

        static void Face(Shape s, Shape glow, List<Cell> cells, List<Hole> holes, float L, float T, float Y, int which, System.Random dice)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            int n = which * 5;
            Ink Plank() => ++n * 7 % 5 == 1 ? Ink.Bark : n * 5 % 13 == 2 ? Ink.Umber : Ink.Wood;
            float Odd() => (n++ * 37 % 11 - 5) * 0.012f;
            // Neighbouring rooms seldom belong to one house front: colours change every one or two rooms.
            var tone = new int[cells.Count / 2]; int now = which * 3 % faces.Length;
            for (int i = 0; i < tone.Length; i++) { if (i > 0 && dice.Next(3) > 0) now = (now + 1 + dice.Next(faces.Length - 1)) % faces.Length; tone[i] = now; }
            var ground = cells.Where(c => !c.upper).ToList();
            int Of(float x) { for (int i = ground.Count - 1; i > 0; i--) if (x >= ground[i].x) return i; return 0; }
            bool In(float u, float v) { foreach (var h in holes) if (u > h.x0 && u < h.x1 && v > h.y0 && v < h.y1) return true; return false; }
            s.Sheet(V(0, -0.4f, Front), Vector3.right, Vector3.up, Vector3.forward, Cuts(0, L, 1.05f, holes.SelectMany(h => new[] { h.x0, h.x1 }).Concat(ground.Select(c => c.x)).ToArray()), Cuts(0, T + 0.4f, 0.95f, holes.SelectMany(h => new[] { h.y0 + 0.4f, h.y1 + 0.4f }).Append(Y + 0.4f).Distinct().ToArray()),
                (u, v) => In(u, v - 0.4f), (u, v) => { var f = faces[tone[Of(u)]]; bool low = v - 0.4f < Y; float d = Noise(u * 1.7f, v * 2.3f); return (low ? f.low : f.up, d * (low ? 0.16f : 0.07f) - (low ? 0.14f : 0.05f) - (v < 0.9f ? 0.08f : 0)); });
            foreach (var (x, look) in new[] { (0f, Vector3.left), (L, Vector3.right) })
                s.Sheet(V(x, -0.4f, -0.3f), Vector3.forward, Vector3.up, look, Cuts(0, Front + 0.3f, 1.3f), Cuts(0, T + 0.4f, 1.2f), null, (u, v) => (faces[tone[x == 0 ? 0 : tone.Length - 1]].low, Noise(u, v) * 0.14f - 0.14f));

            void Beam(float x0, float x1, float y, float high, Ink ink, float thick = 0.1f) { for (float x = x0; x < x1 - 0.05f; x += 4.2f) { float e = Mathf.Min(x + 4.2f, x1); s.Box(V((x + e) / 2, y, Front + thick / 2 - 0.01f), V(e - x + 0.01f, high, thick), ink, null, Odd()); } }
            void Post(float x, float y0, float y1, Ink ink, float wide = 0.17f) => s.Box(V(x, (y0 + y1) / 2, Front + 0.035f), V(wide, y1 - y0, 0.09f), ink, null, Odd());
            for (int i = 0; i < ground.Count; i++)
            {
                var c = ground[i]; var f = faces[tone[i]]; float a = c.x, b = c.x + c.r.W;
                Beam(a, b, Y - 0.16f, 0.3f, f.wood, 0.16f);
                for (float x = a + 0.45f; x < b; x += 0.95f) s.Box(V(x, Y - 0.4f, Front + 0.1f), V(0.14f, 0.18f, 0.24f), Ink.Bark, null, Odd()); // ends of the beams
                // Rough stones in the lower wall.
                for (int k = 0; k < c.r.W * 1.7f; k++) { float x = R(a + 0.4f, b - 0.4f), y = R(0.1f, Y - 0.9f), w = R(0.3f, 0.62f); bool bad = false; foreach (var h in holes) if (x + w / 2 > h.x0 - 0.15f && x - w / 2 < h.x1 + 0.15f && y > h.y0 - 0.3f && y < h.y1 + 0.3f) bad = true; if (!bad) s.Box(V(x, y, Front), V(w, R(0.18f, 0.32f), R(0.05f, 0.1f)), k % 3 == 0 ? Ink.Grey : k % 3 == 1 ? Ink.Cloth : f.low, null, R(-0.16f, 0.04f)); }
                // Between two fronts a pillar of stone, or only a post.
                if (i > 0 && tone[i] != tone[i - 1]) for (int k = 0; k < 14; k++) s.Box(V(a + Odd(), (k + 0.5f) * T / 14, Front + 0.06f), V(k % 2 == 0 ? 0.62f : 0.48f, T / 14 - 0.015f, 0.18f), k % 4 == 1 ? Ink.Grey : Ink.Cloth, null, Odd() - 0.06f);
                else { Post(a, 0, T, f.wood, 0.22f); Post(b, 0, T, f.wood, 0.22f); }

                // Timber above: posts beside the windows, a rail under them, and slanting ones in the free fields.
                var up = holes.Where(h => !h.door && h.y0 > Y && h.x0 >= a - 0.01f && h.x1 <= b + 0.01f).OrderBy(h => h.x0).ToList();
                bool timber = tone[i] != 4;
                Beam(a, b, T - 0.22f, 0.24f, f.wood);
                if (timber)
                {
                    float left = a;
                    for (int k = 0; k <= up.Count; k++)
                    {
                        float right = k < up.Count ? up[k].x0 - 0.1f : b, room = right - left;
                        if (k < up.Count) { Post(up[k].x0 - 0.1f, Y, T - 0.3f, f.wood); Post(up[k].x1 + 0.1f, Y, T - 0.3f, f.wood); Beam(up[k].x0, up[k].x1, up[k].y1 + 0.95f, 0.14f, f.wood, 0.08f); }
                        if (room > 0.55f)
                        {
                            float y0 = Y + 0.05f, y1 = T - 0.35f, mid = Y + 1 + (n % 3) * 0.7f;
                            Beam(left, right, mid, 0.14f, f.wood, 0.08f);
                            Vector3 p = V(k % 2 == 0 ? left : right, y0, Front + 0.03f), q = V(k % 2 == 0 ? right : left, mid, Front + 0.03f);
                            s.Box((p + q) / 2, V(0.13f, (q - p).magnitude, 0.07f), f.wood, Quaternion.FromToRotation(Vector3.up, q - p), Odd());
                            if (n % 2 == 0) { p = V(k % 2 == 0 ? right : left, mid, Front + 0.03f); q = V(k % 2 == 0 ? left : right, y1, Front + 0.03f); s.Box((p + q) / 2, V(0.12f, (q - p).magnitude, 0.07f), f.wood, Quaternion.FromToRotation(Vector3.up, q - p), Odd()); }
                        }
                        if (k < up.Count) left = up[k].x1 + 0.1f;
                    }
                }
                else for (float x = a + 0.3f; x < b; x += 0.62f) if (!up.Any(h => x > h.x0 - 0.12f && x < h.x1 + 0.12f)) Post(x, Y, T - 0.3f, Ink.Umber, 0.06f); // boarded

                // What hangs on it.
                float free = a + c.r.W * R(0.3f, 0.7f);
                if (dice.Next(3) == 0 && !up.Any(h => Mathf.Abs((h.x0 + h.x1) / 2 - free) < 1.1f)) Hang(s, V(free, T - 0.5f, Front + 0.14f), 0.9f, R(2, 3.4f), f.cloth, f.cloth == Ink.Gold ? Ink.Crimson : Ink.Gold);
                if (dice.Next(3) == 0) for (int k = 0; k < 42; k++) { float h = R(0, 1), x = (dice.Next(2) == 0 ? a : a + 0.3f) + R(-1, 1) * (1.1f - h * 0.6f), y = h * T * 0.8f; if (!In(x, y)) s.Ball(V(x, y, Front + 0.08f), V(R(0.14f, 0.3f), R(0.12f, 0.26f), 0.1f), k % 4 == 0 ? Ink.DeepMoss : Ink.Moss, -90, 5, 3, R(-0.15f, 0.08f)); } // ivy
            }

            foreach (var h in holes)
            {
                var f = faces[tone[Of((h.x0 + h.x1) / 2)]]; float mid = (h.x0 + h.x1) / 2, w = h.x1 - h.x0, tall = h.y1 - h.y0;
                if (h.door)
                {
                    foreach (float x in new[] { h.x0 - 0.09f, h.x1 + 0.09f }) s.Box(V(x, h.y1 / 2, Front + 0.05f), V(0.2f, h.y1, 0.16f), f.wood, null, Odd());
                    s.Box(V(mid, h.y1 + 0.11f, Front + 0.07f), V(w + 0.6f, 0.24f, 0.2f), f.wood, null, Odd()); s.Box(V(mid, 0.02f, Front + 0.3f), V(w + 0.5f, 0.12f, 0.7f), Ink.Cloth, null, -0.04f);
                    // The leaf stands open against the wall.
                    float side = h.x1 + w / 2 + 0.22f < L ? 1 : -1, lx = mid + side * (w + 0.22f);
                    for (int k = 0; k < 5; k++) s.Box(V(lx - w / 2 + (k + 0.5f) * w / 5, h.y1 / 2 + 0.05f, Front + 0.19f), V(w / 5 - 0.015f, h.y1 - 0.12f, 0.06f), Plank(), null, Odd());
                    foreach (float y in new[] { 0.5f, h.y1 - 0.45f }) s.Box(V(lx, y, Front + 0.23f), V(w - 0.1f, 0.09f, 0.03f), Ink.Iron); s.Ball(V(lx + side * w * 0.36f, 1.15f, Front + 0.25f), Vector3.one * 0.05f, Ink.Iron, -90, 6, 4);
                    // A little roof over it.
                    for (int k = 0; k < 4; k++) s.Box(V(mid, h.y1 + 0.85f - k * 0.13f, Front + 0.14f + k * 0.26f), V(w + 1.1f - k % 2 * 0.06f, 0.05f, 0.34f), k % 2 == 0 ? Ink.Umber : Ink.Bark, Quaternion.Euler(27, 0, 0), Odd());
                    foreach (int k in new[] { -1, 1 }) { Vector3 p = V(mid + k * (w / 2 + 0.3f), h.y1 - 0.15f, Front + 0.06f), q = V(mid + k * (w / 2 + 0.3f), h.y1 + 0.5f, Front + 0.85f); s.Box((p + q) / 2, V(0.09f, (q - p).magnitude, 0.09f), Ink.Bark, Quaternion.FromToRotation(Vector3.up, q - p)); }
                    // Lantern and sign.
                    Vector3 lamp = V(mid - side * (w / 2 + 0.5f), h.y1 - 0.25f, Front + 0.42f);
                    s.Box(lamp + V(0, 0.27f, -0.2f), V(0.05f, 0.05f, 0.5f), Ink.Iron); s.Rod(lamp + V(0, 0.13f, 0), lamp + V(0, 0.27f, 0), 0.07f, 0.02f, Ink.Iron, 6); glow.Ball(lamp, V(0.1f, 0.14f, 0.1f), h.cell.haunt == Haunt.Tavern ? Ink.Crimson : Ink.Gold, -90, 7, 5);
                    Sign(s, V(mid - side * (w / 2 + 1.15f), h.y1 + 0.35f, Front), h.cell.haunt, f);
                    doorLamps.Add(lamp);
                    continue;
                }
                bool upper = h.y0 > Y;
                s.Box(V(mid, h.y0 - 0.05f, Front + 0.1f), V(w + 0.3f, 0.1f, 0.26f), f.wood, null, Odd()); s.Box(V(mid, h.y1 + 0.07f, Front + 0.05f), V(w + 0.26f, 0.15f, 0.14f), f.wood, null, Odd());
                if (tall < 2)
                {
                    Ink shutter = f.cloth == Ink.Gold ? Ink.Moss : f.cloth; float leaf = w * 0.48f;
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = side < 0 ? h.x0 : h.x1; if (x + side * leaf < 0.1f || x + side * leaf > L - 0.1f || holes.Any(o => o.door && x + side * leaf > o.x0 - 0.3f && x + side * leaf < o.x1 + 0.3f && !upper)) continue;
                        var turn = Quaternion.Euler(0, side * R(8, 24), 0); Vector3 at = V(x + side * 0.02f, (h.y0 + h.y1) / 2, Front + 0.1f) + turn * V(side * leaf / 2, 0, 0);
                        s.Box(at, V(leaf, tall, 0.045f), shutter, turn, Odd() - 0.05f); foreach (float y in new[] { -0.32f, 0.32f }) s.Box(at + turn * V(0, y * tall, 0.03f), V(leaf - 0.04f, 0.08f, 0.02f), Ink.Umber, turn);
                    }
                }
                if (upper && dice.Next(3) > 0)
                {
                    s.Box(V(mid, h.y0 - 0.02f, Front + 0.33f), V(w, 0.2f, 0.22f), Ink.Umber, null, Odd());
                    for (int k = 0; k < 11; k++) s.Ball(V(h.x0 + (k + 0.5f) / 11 * w, h.y0 + R(0.08f, 0.2f), Front + R(0.26f, 0.42f)), V(0.09f, 0.08f, 0.08f), k % 3 == 0 ? f.cloth : k % 3 == 1 ? Ink.Moss : k % 2 == 0 ? Ink.White : Ink.Gold, -90, 5, 3, Odd());
                }
            }
        }

        static readonly List<Vector3> doorLamps = new List<Vector3>();

        static void Hang(Shape s, Vector3 top, float wide, float long_, Ink cloth, Ink sign)
        {
            s.Rod(top + V(-wide / 2 - 0.1f, 0, 0), top + V(wide / 2 + 0.1f, 0, 0), 0.035f, 0.035f, Ink.Bark, 6);
            for (int i = 0; i < 6; i++) s.Box(top + V(0, -long_ * (i + 0.5f) / 6, 0.03f * Mathf.Sin(i * 1.4f + top.x)), V(wide - i * 0.02f, long_ / 6 + 0.015f, 0.025f), cloth, Quaternion.Euler(Mathf.Cos(i * 1.4f + top.x) * 3, 0, 0), i % 2 * 0.04f);
            s.Box(top + V(0, -long_ * 0.42f, 0.05f), V(wide * 0.42f, wide * 0.42f, 0.03f), sign, Quaternion.Euler(0, 0, 45));
            foreach (int a in new[] { -1, 1 }) s.Box(top + V(a * wide * 0.25f, -long_ - 0.08f, 0.01f), V(wide * 0.36f, wide * 0.36f, 0.024f), cloth, Quaternion.Euler(0, 0, 45));
        }

        /// A board on an iron arm that shows what is inside.
        static void Sign(Shape s, Vector3 at, Haunt haunt, (Ink low, Ink up, Ink wood, Ink cloth) f)
        {
            s.Box(at + V(0, 0.34f, 0.45f), V(0.05f, 0.06f, 0.9f), Ink.Iron); s.Box(at + V(0, 0, 0.5f), V(0.05f, 0.52f, 0.62f), Ink.Wood); s.Box(at + V(0, 0, 0.5f), V(0.06f, 0.42f, 0.52f), f.cloth, null, -0.05f);
            foreach (int a in new[] { -1, 1 })
            {
                var c = at + V(a * 0.04f, 0, 0.5f);
                switch (haunt)
                {
                    case Haunt.Tavern: case Haunt.Mess: case Haunt.Cellar: s.Box(c, V(0.03f, 0.22f, 0.17f), Ink.Gold); s.Box(c + V(0, 0.13f, 0), V(0.035f, 0.05f, 0.2f), Ink.White); s.Box(c + V(0, 0, 0.13f), V(0.02f, 0.12f, 0.04f), Ink.Gold); break;
                    case Haunt.Bakery: case Haunt.Kitchen: s.Ball(c, V(0.03f, 0.09f, 0.18f), Ink.Leather, -90, 8, 5, 0.15f); break;
                    case Haunt.Armoury: case Haunt.Guards: case Haunt.Barracks: s.Box(c, V(0.03f, 0.36f, 0.05f), Ink.Steel, Quaternion.Euler(35, 0, 0)); s.Box(c - V(0, 0.09f, 0.06f), V(0.035f, 0.04f, 0.17f), Ink.Gold, Quaternion.Euler(35, 0, 0)); break;
                    case Haunt.Chapel: s.Box(c, V(0.03f, 0.34f, 0.06f), Ink.Gold); s.Box(c + V(0, 0.06f, 0), V(0.03f, 0.06f, 0.2f), Ink.Gold); break;
                    default: s.Box(c, V(0.03f, 0.2f, 0.2f), Ink.Gold, Quaternion.Euler(45, 0, 0)); break;
                }
            }
        }

        /// Boards over everything, joined to the wall walk, with a low rail to the yard and hatches for the stairs.
        static void Deck(Shape s, List<Cell> cells, float L, float T, float run)
        {
            int n = 3; float Odd() => (n++ * 37 % 11 - 5) * 0.012f;
            var hatches = cells.Where(c => c.upper && c.stairs).Select(c => (a: c.x + Mathf.Min(c.Climb(c.opens), c.Climb(run)), b: c.x + Mathf.Max(c.Climb(c.opens), c.Climb(run)), c.way)).ToList();
            s.Sheet(V(0, T + 0.03f, -1.05f), Vector3.right, Vector3.forward, Vector3.up, Cuts(0, L, 2.7f, hatches.SelectMany(h => new[] { h.a, h.b }).ToArray()), Cuts(0, Front + 1.05f + 0.14f, 0.42f, 1.05f, 1.05f + Steps), (u, v) => v > 1.05f && v < 1.05f + Steps && hatches.Any(h => u > h.a && u < h.b), (u, v) => (Noise(Mathf.Floor(v * 2.4f), Mathf.Floor(u / 2.7f)) > 0.8f ? Ink.Umber : Ink.Wood, Noise(Mathf.Floor(v * 2.4f), Mathf.Floor(u / 2.7f + 9)) * 0.18f - 0.16f));
            for (float x = 0; x < L; x += 3) s.Box(V(Mathf.Min(x + 1.5f, L - 0.1f), T - 0.05f, Front + 0.12f), V(3, 0.17f, 0.1f), Ink.Bark, null, Odd());
            foreach (var (a, b, way) in hatches)
            {
                foreach (float z in new[] { -0.07f, Steps + 0.07f }) { foreach (float up in new[] { 0.5f, 1 }) s.Box(V((a + b) / 2, T + up, z), V(b - a + 0.1f, 0.07f, 0.06f), Ink.Wood, null, Odd()); for (float x = a; x <= b + 0.05f; x += (b - a) / 3) s.Box(V(x, T + 0.5f, z), V(0.09f, 1.1f, 0.09f), Ink.Bark, null, Odd()); }
                float shut = way > 0 ? a - 0.05f : b + 0.05f; foreach (float up in new[] { 0.5f, 1 }) s.Box(V(shut, T + up, Steps / 2), V(0.06f, 0.07f, Steps + 0.2f), Ink.Wood, null, Odd());
                // A small roof of shingles over the way down.
                foreach (float x in new[] { a, b }) foreach (float z in new[] { -0.07f, Steps + 0.07f }) s.Box(V(x, T + 1.5f, z), V(0.11f, 2.1f, 0.11f), Ink.Bark, null, Odd());
                foreach (int side in new[] { -1, 1 }) for (int k = 0; k < 4; k++) s.Box(V((a + b) / 2, T + 3.12f - k * 0.17f, Steps / 2 + side * (0.14f + k * 0.26f)), V(b - a + 0.8f - k % 2 * 0.07f, 0.05f, 0.34f), k % 2 == 0 ? Ink.Umber : Ink.Bark, Quaternion.Euler(side * 33, 0, 0), Odd());
                s.Box(V((a + b) / 2, T + 3.2f, Steps / 2), V(b - a + 0.85f, 0.1f, 0.14f), Ink.Bark);
            }
        }

        /// What stands on the roof: chimneys, fires, benches, and people who look out.
        static void Aloft(Transform on, int which, List<Cell> cells, float L, float T, float run, Solids walls)
        {
            var hatches = cells.Where(c => c.upper && c.stairs).Select(c => (a: c.x + Mathf.Min(c.Climb(c.opens), c.Climb(run)) - (c.way > 0 ? 0.5f : 1.8f), b: c.x + Mathf.Max(c.Climb(c.opens), c.Climb(run)) + (c.way > 0 ? 1.8f : 0.5f), c)).ToList();
            var chimneys = cells.SelectMany(c => c.r.chimneys.Select(x => c.x + x)).Where(x => !hatches.Any(h => x > h.a - 0.8f && x < h.b + 0.3f)).Distinct().ToList();
            int parts = Mathf.Max(1, Mathf.RoundToInt(L / 13));
            for (int i = 0; i < parts; i++)
            {
                float a = L * i / parts, w = L / parts;
                var r = new Room { W = w, H = 9, X0 = 0.4f, X1 = w - 0.4f, B = Steps + 0.4f, Upper = true, haunt = Haunt.Roof, dice = new System.Random(which * 31 + i), n = which + i * 3, ambient = new Color(0.2f, 0.21f, 0.27f) };
                foreach (float x in chimneys) if (x >= a && x < a + w) LodgeRooms.Chimney(r, x - a, 0.55f);
                LodgeRooms.Aloft(r, which * 2 + i, Front, x => hatches.Any(h => x + a > h.a - 0.3f && x + a < h.b));
                foreach (var (middle, size, turn) in r.solid) walls.Box(middle + V(a, T + 0.03f, 0), size, turn);
                var place = new GameObject("Roof " + i).transform;
                place.SetParent(on, false); place.localPosition = V(a, T + 0.03f, 0);
                var inner = Thing("Things", Bake(r, "Lodge " + which + " Roof " + i), painted, place, Vector3.zero);
                Settle(r, place, 19, true, null, null, V(w / 2, 0, 3));
            }
        }
    }
}
