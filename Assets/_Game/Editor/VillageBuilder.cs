using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// A palisaded village that grew without a plan: houses lean along crooked lanes, crowd together here and leave holes there.
    /// First everything is planned on paper (Plan: plain numbers, no Unity objects), where each thing claims a rectangle, so nothing
    /// can overlap or block a lane or the king's path. Then the ground is levelled, and only then is anything built.
    static class VillageBuilder
    {
        const string Misc = "Miscellaneous/", Small = "Fences/Small/";
        const float Fence = 2.836f; // Width of one palisade fence.

        public enum Kind
        {
            HouseA, HouseB, HouseC, Hall, Well, FirePit, Wagons, BrokenWagon, Stall1, Stall2, Stall3, Stall4, Smith, Carpenter, Stable, Pen, Shrine,
            RuinA, RuinB, YardA, YardB, PileA, PileB, PileC, Garden, Lamp, DarkLamp
        }

        /// Half width, half depth, and where the middle of that rectangle lies in the module (x, z).
        static readonly Dictionary<Kind, Vector4> Sizes = new Dictionary<Kind, Vector4>
        {
            { Kind.HouseA, new Vector4(6.85f, 3.9f, 0.87f, 0.1f) }, { Kind.HouseB, new Vector4(7.15f, 6.9f, 1.02f, -2.14f) }, { Kind.HouseC, new Vector4(7.2f, 6.65f, -1.13f, 2.2f) },
            { Kind.Hall, new Vector4(10.2f, 9.2f, -3.4f, 0) }, { Kind.Well, new Vector4(2.4f, 1.8f, 0, 0) }, { Kind.FirePit, new Vector4(3.3f, 3.3f, 0, 0) },
            { Kind.Wagons, new Vector4(2.6f, 2.2f, 0, 0) }, { Kind.BrokenWagon, new Vector4(2.4f, 2.2f, 0, 0) },
            { Kind.Stall1, new Vector4(3.2f, 2.1f, 0, 0) }, { Kind.Stall2, new Vector4(3.2f, 2.1f, 0, 0) }, { Kind.Stall3, new Vector4(3.2f, 2.1f, 0, 0) }, { Kind.Stall4, new Vector4(3.2f, 2.1f, 0, 0) },
            { Kind.Smith, new Vector4(4.6f, 3.2f, 0, 0) }, { Kind.Carpenter, new Vector4(7, 4.6f, 0, 0) }, { Kind.Stable, new Vector4(6.6f, 2.8f, 0, 0) }, { Kind.Pen, new Vector4(5.4f, 4, 0, 0) },
            { Kind.Shrine, new Vector4(4, 4.2f, 0, 0) }, { Kind.RuinA, new Vector4(4, 3.4f, 0, 0) }, { Kind.RuinB, new Vector4(4.2f, 3.6f, 0, 0) },
            { Kind.YardA, new Vector4(3.1f, 3.8f, 0, 0) }, { Kind.YardB, new Vector4(3.1f, 3.8f, 0, 0) }, { Kind.Garden, new Vector4(4.6f, 3.2f, 0, 0) },
            { Kind.PileA, new Vector4(1.1f, 2.3f, 0, 0) }, { Kind.PileB, new Vector4(1.1f, 2.3f, 0, 0) }, { Kind.PileC, new Vector4(1.1f, 2.3f, 0, 0) },
            { Kind.Lamp, new Vector4(0.25f, 0.25f, 0, 0) }, { Kind.DarkLamp, new Vector4(0.25f, 0.25f, 0, 0) }
        };

        /// Something that stands in the village. At is the middle of its rectangle, Yaw the way its front looks.
        public class Site
        {
            public Kind Kind;
            public Vector2 At;
            public float Yaw, Scale = 1, Ground;
            public Site Parent; // A yard stands at the height of its house.
            public float HalfWidth => Sizes[Kind].x * Scale;
            public float HalfDepth => Sizes[Kind].y * Scale;
            public bool IsHouse => Kind <= Kind.HouseC;
            public bool Pad => Kind != Kind.Lamp && Kind != Kind.DarkLamp && (Kind < Kind.PileA || Kind > Kind.PileC);
        }

        struct Plot
        {
            public Vector2 Centre, Right, Forward;
            public float HalfWidth, HalfDepth;
            public float Reach(Vector2 axis) => HalfWidth * Mathf.Abs(Vector2.Dot(Right, axis)) + HalfDepth * Mathf.Abs(Vector2.Dot(Forward, axis));
        }

        static readonly List<Plot> Taken = new List<Plot>();
        static readonly List<Site> Sites = new List<Site>();
        static System.Random dice;

        public static void Build(Transform parent)
        {
            Random.InitState(1203);
            int lightsBefore = Kit.Lights.Count;
            Plan();
            Level();
            var modules = BuildModules();
            var lights = Kit.Group("Village Lights", parent);
            var houses = Kit.Group("Houses", parent);
            var things = Kit.Group("Village Things", parent);
            foreach (var site in Sites)
            {
                if (site.Kind == Kind.Lamp || site.Kind == Kind.DarkLamp)
                {
                    Kit.Lamp(lights, new Vector3(site.At.x, site.Ground - 0.05f, site.At.y), site.Yaw - 90, site.Kind == Kind.Lamp); // The lantern hangs on the lamp's +x side.
                    continue;
                }
                var size = Sizes[site.Kind];
                var middle = Quaternion.Euler(0, site.Yaw, 0) * new Vector3(size.z, 0, size.w) * site.Scale;
                var placed = Kit.Place(modules[site.Kind], site.IsHouse ? houses : things, new Vector3(site.At.x, site.Ground, site.At.y) - middle, site.Yaw, site.Scale);
                Light(site.Kind, placed, lights);
                Kit.Clearings.Add(new Vector3(site.At.x, site.At.y, new Vector2(site.HalfWidth, site.HalfDepth).magnitude + (site.IsHouse ? 1.5f : 0.7f)));
            }
            Kit.Clearings.Add(new Vector3(Village.x, Village.y, 24));
            BuildPalisade(Kit.Group("Palisade", parent), lights);
            Debug.Log($"Village: {Sites.Count(s => s.IsHouse)} houses, {Sites.Count} things, {Kit.Lights.Count - lightsBefore} lights");
        }

        // ---------------------------------------------------------------- Plan: claiming ground

        static float Dice(float from, float to) => from + (float)dice.NextDouble() * (to - from);
        static bool Chance(float share) => dice.NextDouble() < share;
        static Vector2 Facing(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        static float YawOf(Vector2 direction) => Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;

        static Plot PlotOf(Vector2 centre, float yaw, float halfWidth, float halfDepth) =>
            new Plot { Centre = centre, Right = Facing(yaw + 90), Forward = Facing(yaw), HalfWidth = halfWidth, HalfDepth = halfDepth };

        /// Two rectangles are apart if there is a gap along any of their four side directions.
        static bool Overlap(Plot a, Plot b)
        {
            foreach (var axis in new[] { a.Right, a.Forward, b.Right, b.Forward })
                if (Mathf.Abs(Vector2.Dot(a.Centre - b.Centre, axis)) > a.Reach(axis) + b.Reach(axis)) return false;
            return true;
        }

        static bool Free(Plot plot)
        {
            foreach (var other in Taken) if (Overlap(plot, other)) return false;
            return true;
        }

        /// Reserves the ground for something. Null if it would touch a lane, the king's path, the palisade or something already there.
        static Site Claim(Kind kind, Vector2 centre, float yaw, float scale = 1, Site parent = null)
        {
            var site = new Site { Kind = kind, At = centre, Yaw = yaw, Scale = scale, Parent = parent };
            bool lamp = kind >= Kind.Lamp;
            // Half a metre of air around everything but lamps.
            var plot = PlotOf(centre, yaw, site.HalfWidth + (lamp ? 0 : 0.3f), site.HalfDepth + (lamp ? 0 : 0.3f));
            for (int i = -4; i <= 4; i++)
                for (int j = -4; j <= 4; j++)
                {
                    var p = centre + plot.Right * (plot.HalfWidth * i / 4) + plot.Forward * (plot.HalfDepth * j / 4);
                    float square = Vector2.Distance(p, Village);
                    if (LaneDistance(p.x, p.y) < (lamp ? 2.3f : 3.1f) || PathDistance(p.x, p.y, out _) < (parent != null ? 7 : 3.6f) || square < (site.IsHouse ? 21 : 5) ||
                        VillageDistance(p.x, p.y) > -5.2f) return null;
                }
            if (!Free(plot)) return null;
            if (site.IsHouse)
            {
                // The doorstep must be free, and stays free.
                var step = PlotOf(centre + plot.Forward * (site.HalfDepth + 1.2f), yaw, site.HalfWidth * 0.8f, 0.9f);
                if (!Free(step)) return null;
                Taken.Add(step);
            }
            Taken.Add(plot);
            Sites.Add(site);
            return site;
        }

        /// A place beside a lane, its front turned to the lane. Setback is measured from the middle of the lane to the front.
        static Site Beside(IReadOnlyList<Vector2> lane, float metres, int side, float setback, float lean, Kind kind, float scale = 1)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt(metres / 2), 0, lane.Count - 1);
            var along = (lane[Mathf.Min(i + 2, lane.Count - 1)] - lane[Mathf.Max(i - 2, 0)]).normalized;
            var away = new Vector2(along.y, -along.x) * side;
            float yaw = YawOf(-away) + lean;
            return Claim(kind, lane[i] + away * setback - Facing(yaw) * (Sizes[kind].y * scale), yaw, scale);
        }

        static Kind AnyHouse() => Chance(0.32f) ? Kind.HouseA : Chance(0.5f) ? Kind.HouseB : Kind.HouseC;

        // ---------------------------------------------------------------- Plan: what goes where

        /// Whatever comes first gets its place.
        public static List<Site> Plan()
        {
            Taken.Clear();
            Sites.Clear();
            dice = new System.Random(4127);
            var path = Route.GetRange(0, NearestIndex(VillageGate.Position) - 3);

            // The square: hall in the south-west, the rest dropped where there was room.
            Vector2 Square(float east, float north) => Village + new Vector2(east, north);
            Claim(Kind.Hall, Square(-25, -25), 38);
            Claim(Kind.Well, Square(11, -8), 24);
            Claim(Kind.FirePit, Square(-9.5f, 10), 15);
            Claim(Kind.Stall1, Square(0.5f, 21), 192);
            Claim(Kind.Stall2, Square(-9.5f, 25), 151);
            Claim(Kind.Stall4, Square(22, -2), 283);
            Claim(Kind.Stall3, Square(23.5f, 8.5f), 238);
            Claim(Kind.Stall2, Square(9.5f, -21), 334);
            Claim(Kind.Stall1, Square(-20, -3.5f), 97);
            Claim(Kind.Wagons, Square(17.5f, -15.5f), 40);
            foreach (var lamp in new[] { new Vector3(12, 5, 250), new Vector3(-13, -9, 40), new Vector3(-17, 14, 130), new Vector3(3, -15, 350), new Vector3(5, 16.5f, 200) })
                Claim(Kind.Lamp, Square(lamp.x, lamp.y), lamp.z);

            // Crafts and animals: smith and farm on the path, the carpenter in a lane where the noise bothers nobody.
            Beside(path, 52, -1, 8, 9, Kind.Smith);
            foreach (float at in new[] { 60f, 52, 68, 76, 44 }) if (Beside(Lanes[2], at, 1, 6.5f, -7, Kind.Carpenter) != null || Beside(Lanes[2], at, -1, 6.5f, 8, Kind.Carpenter) != null) break;
            foreach (float at in new[] { 128f, 122, 134, 116 }) if (Beside(path, at, 1, 7.5f, 12, Kind.Stable) != null) break;
            foreach (float at in new[] { 128f, 121, 135, 112 }) if (Beside(path, at, 1, 17.5f, -6, Kind.Pen) != null) break;
            foreach (float at in new[] { 107f, 101, 95 }) if (Beside(path, at, 1, 9, 17, Kind.Pen) != null) break;
            Beside(Lanes[4], 88, -1, 8, -14, Kind.Pen);
            Beside(Lanes[6], 60, 1, 7, 21, Kind.Pen);

            // A forgotten shrine on the highest quiet spot.
            var hill = Enumerable.Range(0, 500).Select(_ => new Vector2(Dice(280, 590), Dice(185, 475)))
                .Where(p => VillageDistance(p.x, p.y) < -13 && LaneDistance(p.x, p.y) > 13 && PathDistance(p.x, p.y, out int _) > 30 && Vector2.Distance(p, Village) > 65)
                .OrderByDescending(p => Height(p.x, p.y));
            foreach (var p in hill)
            {
                if (Claim(Kind.Shrine, p, YawOf(Village - p) + 25) == null) continue;
                Taken.Add(PlotOf(p, 0, 11, 11)); // Nobody wanted to live next to it.
                break;
            }

            PlanLamps(path);
            PlanHouses(path);

            // Sheds that nobody repairs any more, out by the palisade.
            int ruins = 0;
            for (int i = 0; i < 400 && ruins < 5; i++)
            {
                var p = new Vector2(Dice(280, 590), Dice(185, 475));
                if (VillageDistance(p.x, p.y) > -32 && PathDistance(p.x, p.y, out _) > 25 && Lanes.All(l => Vector2.Distance(l[l.Count - 1], p) > 28) && Sites.All(s => s.Kind != Kind.RuinA && s.Kind != Kind.RuinB || Vector2.Distance(s.At, p) > 60) &&
                    Claim(ruins % 2 == 0 ? Kind.RuinA : Kind.RuinB, p, Dice(0, 360), Dice(0.9f, 1.1f)) != null) ruins++;
            }
            Beside(Lanes[3], 96, 1, 5.5f, 30, Kind.BrokenWagon);
            Beside(Lanes[1], 74, -1, 5.5f, -40, Kind.BrokenWagon);
            Beside(Lanes[4], 40, 1, 6, 70, Kind.Wagons);
            PlanYards();
            return Sites;
        }

        /// Bright on the path, thinning out along the lanes, nearly dark in the back.
        static void PlanLamps(List<Vector2> path)
        {
            void Row(IReadOnlyList<Vector2> lane, float first, float shortest, float longest, float off, float dark)
            {
                int side = Chance(0.5f) ? 1 : -1;
                for (float at = first; at < lane.Count * 2 - 3; at += Dice(shortest, longest))
                {
                    // Try a little further on if a lane joins here.
                    for (int k = 0; k < 4; k++) if (Beside(lane, at + k * 2, side, off + Dice(0, 0.7f), Dice(-25, 25), Chance(dark) ? Kind.DarkLamp : Kind.Lamp) != null) break;
                    if (Chance(0.7f)) side = -side;
                }
            }
            Row(path, 27, 9, 25, 4, 0);
            for (int i = 0; i < Lanes.Length; i++)
                if (i < 4) Row(Lanes[i], Dice(22, 34), 17, 46, 2.8f, 0.15f);
                else Row(Lanes[i], Dice(20, 60), 45, 80, 2.8f, 0.4f);
        }

        static void PlanHouses(List<Vector2> path)
        {
            // Three small courtyards away from the lanes, each around its own lamp.
            int yards = 0;
            for (int i = 0; i < 900 && yards < 3; i++)
            {
                var c = new Vector2(Dice(300, 580), Dice(200, 460));
                float lane = Mathf.Min(LaneDistance(c.x, c.y), PathDistance(c.x, c.y, out _));
                if (lane < 13 || lane > 32 || VillageDistance(c.x, c.y) > -26 || Vector2.Distance(c, Village) < 45) continue;
                int sites = Sites.Count, plots = Taken.Count, homes = 0;
                float turn = Dice(0, 360);
                for (int k = 0; k < 4; k++, turn += Dice(72, 112))
                {
                    var kind = AnyHouse();
                    float scale = Dice(0.85f, 1.02f), yaw = turn + 180 + Dice(-13, 13);
                    if (Claim(kind, c + Facing(turn) * Dice(8, 11) - Facing(yaw) * (Sizes[kind].y * scale), yaw, scale) != null) homes++;
                }
                if (homes >= 3 && Sites.Skip(sites).All(s => Vector2.Distance(s.At, c) > 9)) { Claim(Kind.Lamp, c + Facing(turn) * 2, turn); yards++; }
                else { Sites.RemoveRange(sites, Sites.Count - sites); Taken.RemoveRange(plots, Taken.Count - plots); }
            }

            // Rows along the lanes: a few houses shoulder to shoulder, then a hole.
            void Row(IReadOnlyList<Vector2> lane, int side, float first, float crowded)
            {
                float at = first, setback = Dice(5, 9);
                while (at < lane.Count * 2)
                {
                    var kind = AnyHouse();
                    float scale = Dice(0.85f, 1.1f);
                    // Neighbours stand roughly in line, but only roughly.
                    setback = Mathf.Clamp(setback + Dice(-3.5f, 3.5f), 4.6f, 14);
                    var house = Beside(lane, at, side, setback, Dice(-20, 20), kind, scale) ?? Beside(lane, at, side, setback + 2, Dice(-7, 7), kind, scale);
                    if (house == null) { at += 4; continue; }
                    if (Chance(0.3f))
                    {
                        // Back to back with a second house that looks the other way.
                        var back = AnyHouse();
                        float size = Dice(0.85f, 1.05f), yaw = house.Yaw + 180 + Dice(-5, 5);
                        Claim(back, house.At - Facing(house.Yaw) * (house.HalfDepth + Sizes[back].y * size + 1.9f) + Facing(house.Yaw + 90) * Dice(-4, 4), yaw, size);
                    }
                    at += 14.5f * scale + (Chance(crowded) ? Dice(0.5f, 5) : Dice(18, 52));
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Row(path, side, Dice(24, 32), 0.55f);
                for (int i = 0; i < Lanes.Length; i++) Row(Lanes[i], side, Dice(4, 24), i < 4 ? 0.45f : 0.25f);
            }

            // Some houses burnt down or were never built: their ground stays an empty gap.
            var rows = Sites.Where(s => s.IsHouse).Skip(yards * 3).ToList();
            for (int extra = Sites.Count(s => s.IsHouse) - 57; extra > 0; extra--)
            {
                int pick = dice.Next(rows.Count);
                Sites.Remove(rows[pick]);
                rows.RemoveAt(pick);
            }

            // A few people who prefer to live alone.
            int lonely = 0;
            for (int i = 0; i < 1500 && lonely < 5; i++)
            {
                var p = new Vector2(Dice(280, 590), Dice(185, 475));
                if (LaneDistance(p.x, p.y) > 21 && PathDistance(p.x, p.y, out _) > 21 && Sites.All(s => !s.IsHouse || Vector2.Distance(s.At, p) > 25) &&
                    Claim(AnyHouse(), p, YawOf(Village - p) + Dice(-70, 70), Dice(0.85f, 1)) != null) lonely++;
            }
        }

        /// Fenced yards and piles fill some of the gaps between the houses, kitchen gardens lie behind them.
        static void PlanYards()
        {
            int gardens = 0, yards = 0, piles = 0;
            foreach (var house in Sites.Where(s => s.IsHouse).ToArray())
            {
                Vector2 right = Facing(house.Yaw + 90), forward = Facing(house.Yaw);
                int first = Chance(0.5f) ? -1 : 1;
                if (Chance(0.75f))
                    foreach (int side in new[] { first, -first })
                    {
                        float shift = Dice(-2.5f, 2.5f), turn = house.Yaw + Dice(-12, 12);
                        if (yards < 15 && Claim(Kind.YardA + dice.Next(2), house.At + right * (side * (house.HalfWidth + 4.6f)) + forward * shift, turn, 1, house) != null) { yards++; break; }
                        if (piles < 24 && Claim(Kind.PileA + dice.Next(3), house.At + right * (side * (house.HalfWidth + 2)) + forward * shift, turn, 1, house) != null) { piles++; break; }
                    }
                if (gardens < 12 && Chance(0.5f) &&
                    Claim(Kind.Garden, house.At - forward * (house.HalfDepth + 4.6f) + right * Dice(-3, 3), house.Yaw + 180 + Dice(-14, 14), 1, house) != null) gardens++;
            }
        }

        // ---------------------------------------------------------------- Ground

        /// Gives everything wider than a pile a level pad. Close neighbours share a similar height, so no pad cuts into the next one.
        static void Level()
        {
            var pads = Sites.Where(s => s.Pad).ToArray();
            foreach (var s in Sites)
            {
                s.Ground = Kit.GroundAt(s.At.x, s.At.y);
                if (!s.Pad) continue;
                for (int i = 0; i < 4; i++)
                {
                    var p = s.At + Facing(s.Yaw + 90) * ((i % 2 - 0.5f) * 1.4f * s.HalfWidth) + Facing(s.Yaw) * ((i / 2 - 0.5f) * 1.4f * s.HalfDepth);
                    s.Ground += Kit.GroundAt(p.x, p.y);
                }
                s.Ground /= 5;
            }
            Harmonise(pads);
            foreach (var s in pads.Where(s => s.Parent != null)) s.Ground = s.Parent.Ground;

            // Small things first; then the houses, whose floors matter most, once wide and once more under their middle.
            float Diagonal(Site s) => new Vector2(s.HalfWidth, s.HalfDepth).magnitude;
            foreach (var s in pads.Where(s => !s.IsHouse)) Kit.Flatten(s.At, Diagonal(s) * 0.85f, 3.5f, s.Ground);
            foreach (var s in pads.Where(s => s.IsHouse)) Kit.Flatten(s.At, Diagonal(s) * 0.93f, 5, s.Ground);
            foreach (var s in pads.Where(s => s.IsHouse || s.Kind == Kind.Hall)) Kit.Flatten(s.At, Mathf.Min(s.HalfWidth, s.HalfDepth) + 0.8f, 3, s.Ground);
            // Lamps and small things follow whatever the ground has become; houses sit a finger above their pad.
            foreach (var s in Sites) s.Ground = s.IsHouse || s.Kind == Kind.Hall ? s.Ground + 0.05f : Kit.GroundAt(s.At.x, s.At.y);
        }

        public static void Harmonise(Site[] pads)
        {
            for (int pass = 0; pass < 8; pass++)
                foreach (var a in pads)
                {
                    float sum = a.Ground, weights = 1;
                    foreach (var b in pads)
                    {
                        if (a == b) continue;
                        float w = 1 - Smooth(11, 25, Vector2.Distance(a.At, b.At));
                        sum += b.Ground * w;
                        weights += w;
                    }
                    a.Ground = sum / weights;
                }
        }

        // ---------------------------------------------------------------- Modules

        static Transform Put(Transform root, string path, float x, float y, float z, float yaw = 0, float scale = 1) =>
            Kit.Put(path, root, new Vector3(x, y, z), yaw, scale);

        static Transform Tilt(Transform t, float x, float y, float z) { t.rotation = Quaternion.Euler(x, y, z); return t; }

        static Transform Stretch(Transform t, float x, float y, float z)
        {
            t.localScale = Vector3.Scale(t.localScale, new Vector3(x, y, z));
            return t;
        }

        /// Solid stone below a building, 3 m deep, so that no gap ever shows where the ground falls away.
        static void Plinth(Transform root, float x0, float x1, float z0, float z1, float top)
        {
            int rows = Mathf.CeilToInt((z1 - z0) / 2.4f);
            float half = (x1 - x0) / 2, deep = (z1 - z0) / rows;
            for (int r = 0; r < rows; r++)
                for (int i = 1; i <= 2; i++) // The piece runs from x = -6 to 0.
                    Stretch(Put(root, "Castle walls/stone_half_wall_bottom.001", x0 + half * i, top - 3, z0 + deep * (r + 0.5f)), half / 6, 1, deep / 2.4f);
        }

        /// Rectangle of small fences around the origin, 1.45 m per piece, with one piece left out of the +z side. Some are broken.
        static void FenceBox(Transform root, int wide, int deep, int gap, string fence)
        {
            const float step = 1.45f;
            float x = wide * step / 2, z = deep * step / 2;
            void Piece(float px, float pz, float yaw)
            {
                var piece = Put(root, Small + (Random.value < 0.16f ? "fence_half.001" : fence), px, Random.Range(-0.12f, 0), pz);
                Tilt(piece, Random.Range(-6f, 6f), yaw + Random.Range(-2f, 2f), 0);
            }
            for (int i = 0; i < wide; i++)
            {
                Piece(-x + i * step, -z, 0);
                if (i != gap) Piece(-x + i * step, z, 0);
            }
            for (int i = 0; i < deep; i++)
            {
                Piece(-x, -z + i * step, -90);
                Piece(x, -z + i * step, -90);
            }
        }

        /// Open shelter, 6.1 m wide per bay and 4 m deep, open towards +z, roof sloping down to the front.
        static void Shed(Transform root, float x, float z, int bays)
        {
            float left = x - 3.05f * bays;
            for (int i = 0; i <= bays; i++) Put(root, "Columns/wood_column.003", left + 6.1f * i, 0, z + 1.35f);
            for (int i = 0; i < bays; i++)
            {
                float middle = left + 6.1f * (i + 0.5f);
                Put(root, "Walls/wood_wall.009", middle, 0, z - 2);
                Tilt(Put(root, "Platforms/platform", middle, 4.3f, z - 2.3f), 8, 0, 0);
            }
        }

        static Dictionary<Kind, GameObject> BuildModules()
        {
            var m = new Dictionary<Kind, GameObject>();
            void Make(Kind kind, System.Action<Transform> build) => m[kind] = Kit.Module("Village_" + kind, build);

            string[] houses = { "Houses/House.001", "Houses/house.002", "Houses/house.003" };
            for (int i = 0; i < 3; i++)
            {
                string house = houses[i];
                var size = Sizes[(Kind)i];
                Make((Kind)i, root =>
                {
                    Put(root, house, 0, 0, 0);
                    Plinth(root, size.z - size.x + 0.4f, size.z + size.x - 0.4f, size.w - size.y + 0.4f, size.w + size.y - 0.4f, -0.12f);
                });
            }
            Make(Kind.Hall, Hall);

            // ---- Square
            Make(Kind.Well, root =>
            {
                Put(root, Misc + "Wells/well.001", 0.28f, 0, 0);
                Put(root, Misc + "bucket", 1.9f, 0, 1.2f);
            });
            Make(Kind.FirePit, root =>
            {
                Put(root, "Complex prefabs/Three firewoods", 0, 0.12f, 0);
                for (int i = 0; i < 9; i++)
                {
                    var stone = Quaternion.Euler(0, i * 40, 0) * Vector3.forward * 1.15f;
                    Stretch(Put(root, Misc + "granite_panel", stone.x, 0.12f, stone.z, i * 40 + 8), 0.33f, 1.1f, 0.2f);
                }
                foreach (float angle in new[] { 35f, 171f, 278f })
                {
                    var seat = Quaternion.Euler(0, angle, 0) * Vector3.forward * 2.6f;
                    Put(root, "Chairs/Benches/bench", seat.x, 0, seat.z, angle + Random.Range(-14f, 14f));
                }
                Kit.Flame(root, new Vector3(0, 0.85f, 0), 0.5f);
                Kit.Flame(root, new Vector3(0.32f, 0.65f, 0.15f), 0.34f);
                Kit.Flame(root, new Vector3(-0.28f, 0.65f, -0.2f), 0.36f);
            });
            Make(Kind.Wagons, root =>
            {
                Put(root, Misc + "wagon", -1.2f, 0, 0.3f, 12);
                Put(root, Misc + "Boxes/box.002", 1, 0, -0.9f, 8);
                Put(root, Misc + "Boxes/box.001", 1.1f, 1, -0.9f, 35, 0.8f);
                Put(root, Misc + "bag", 1.3f, 0, 0.4f, 60);
                Put(root, Misc + "Barrels/barrel.002", 1.8f, 0, 1.5f);
            });
            Make(Kind.BrokenWagon, root =>
            {
                Tilt(Put(root, Misc + "wagon", -0.6f, -0.12f, 0), 0, 25, 13);
                Put(root, Misc + "Boxes/box.004", 1.5f, -0.1f, -0.9f, 50, 0.8f);
                Tilt(Put(root, Misc + "Barrels/barrel.001", 0.9f, 0.5f, 1.3f), 90, 65, 0);
                Tilt(Put(root, "Fences/Small/fence_half.002", -1.6f, 0.05f, 1.6f), 84, 15, 0);
            });
            string[][] goods =
            {
                new[] { "basket", "Vases/vase.001", "basket" }, new[] { "spice_bag", "bucket", "spice_bag" },
                new[] { "Vases/vase", "Vases/vase.002", "bucket" }, new[] { "bag", "basket", "bag" }
            };
            string[] screens = { "windbreak", "windbreak.002", "windbreak_expensive", "windbreak_expensive.002" };
            for (int s = 0; s < 4; s++)
            {
                int type = s;
                Make(Kind.Stall1 + s, root =>
                {
                    Put(root, type % 2 == 0 ? "Tables/table.002" : "Tables/table", 0, 0, 0.7f, 90 + type * 2 - 3);
                    Put(root, Misc + "Windbreaks/" + screens[type], 0, 0, -1.25f, 0, 1.15f);
                    for (int g = 0; g < 3; g++) Put(root, Misc + goods[type][g], -0.95f + g * 0.95f, 1, 0.7f, g * 40 + type * 25, 0.55f);
                    // Cloth roof on four thin posts, lower in front.
                    foreach (float x in new[] { -2.2f, 2.2f })
                    {
                        Stretch(Put(root, "Columns/wood_column.003", x, -0.1f, -1.1f), 0.35f, 0.82f, 0.35f);
                        Stretch(Put(root, "Columns/wood_column.003", x, -0.1f, 1.6f), 0.35f, 0.65f, 0.35f);
                    }
                    Put(root, Misc + "carpet", 0, 2.55f, 0.25f).rotation = Quaternion.Euler(13, 0, 0) * Quaternion.Euler(0, 90, 0);
                    Put(root, "Storage/crate.001", 2.5f, 0, 0.5f, 90 + type * 5);
                    if (type % 2 == 0) Put(root, Misc + "Barrels/barrel.00" + (type + 1), -2.6f, 0, 0.2f);
                    else Put(root, Misc + "Boxes/box.00" + (type + 1), -2.6f, 0, 0.1f, 15);
                });
            }

            // ---- Crafts and animals
            Make(Kind.Smith, root =>
            {
                Shed(root, -0.5f, -0.7f, 1);
                Put(root, Misc + "furnace", -0.5f, 0, -1.7f);
                Put(root, "Columns/Stone/stone_column", -0.5f, 1.15f, -2, 0, 1.15f);
                Kit.Flame(root, new Vector3(-0.5f, 0.45f, -0.85f), 0.36f);
                Put(root, Misc + "anvil", -1, 0, 0.8f, 20);
                Put(root, Misc + "bucket", 0.6f, 0, 0.6f);
                Put(root, Misc + "Barrels/barrel.005", 1.7f, 0, -1.8f);
                Put(root, Misc + "rack_for_weapons", 3.7f, 0, 0.2f, 90);
                Put(root, Misc + "firewood_no_support", -3, 0, 2.2f, 10);
            });
            Make(Kind.Carpenter, root =>
            {
                Shed(root, -3.5f, -2, 1);
                Put(root, "Tables/table", -4.6f, 0, -3, 90);
                Put(root, Misc + "Pile of planks/pile_of_planks", -2, 0, -2.4f, 4);
                Put(root, Misc + "Pile of planks/pile_of_planks.001", -2, 0.23f, -2.4f, -3);
                Put(root, Misc + "Pile of planks/pile_of_planks.002", -4.2f, 0, 1.9f, 80);
                Put(root, Misc + "sawing_wood", 2.8f, 0, 1.6f, 15);
                Put(root, Misc + "trunk", 0.1f, 0, 2.6f);
                Put(root, Misc + "trunk", 5.6f, 0, 2.4f, 50, 0.8f);
                // Six logs in a pyramid.
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i < 3 - row; i++) Put(root, Misc + "tree", 3.8f, 0.3f + row * 0.52f, -3.6f + row * 0.3f + i * 0.6f, 0, 0.6f);
            });
            Make(Kind.Pen, root =>
            {
                FenceBox(root, 7, 5, 3, "fence.002");
                Put(root, "Storage/crate", -2.6f, 0, -2.4f, 4);
                Put(root, "Storage/crate", 0.2f, 0, -2.5f, -9);
                Put(root, Misc + "bucket", 2, 0, -2.3f);
                Put(root, Misc + "trunk", 3.6f, 0, 1.6f, 0, 0.8f);
            });
            Make(Kind.Stable, root =>
            {
                Shed(root, 0, -0.3f, 2);
                foreach (float x in new[] { -6.05f, 6.05f }) Stretch(Put(root, "Walls/wood_wall.009", x, 0, -0.45f, 90), 0.58f, 0.85f, 1);
                foreach (float x in new[] { -3f, 0f, 3f })
                    for (int i = 0; i < 2; i++) Put(root, Small + "fence.002", x, 0, -2.1f + i * 1.45f, -90);
                foreach (float x in new[] { -4.5f, -1.5f, 1.5f }) Put(root, "Storage/crate.001", x, 0, -1.6f);
                Put(root, Misc + "spice_bag", 4.2f, 0, -1.5f);
                Put(root, Misc + "bag", 5.2f, 0, -1.4f, 30);
                Put(root, Misc + "bucket", 4.4f, 0, 0.2f);
            });

            // ---- Forgotten places
            Make(Kind.Shrine, root =>
            {
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                        Tilt(Put(root, Misc + "granite_panel", x * 2.02f, Random.Range(-0.08f, 0.02f), z * 2.02f), Random.Range(-2f, 2f), Random.Range(-5f, 5f), Random.Range(-2f, 2f));
                Put(root, "Columns/Stone/stone_column", -2.6f, 0, -2.6f, 10);
                Tilt(Put(root, "Columns/Stone/stone_column.001", 2.6f, -0.2f, -2.5f), 4, 30, 3);
                Put(root, "Columns/Stone/stone_column.001", -2.7f, -2.9f, 2.5f, 25);      // broken off
                Tilt(Put(root, "Columns/Stone/stone_column.001", 2.9f, 0.25f, 3.3f), 0, -10, 88); // fallen over
                Stretch(Put(root, "Castle walls/stone_quarter_wall", 0.95f, 0, -1.7f), 0.63f, 0.34f, 0.45f);
                Put(root, Misc + "Vases/vase.002", 1.6f, 0.1f, -1.4f, 0, 0.8f);
                Put(root, Misc + "Vases/vase", -1.7f, 0.1f, -1.9f, 0, 0.7f);
                Kit.Flame(root, new Vector3(-0.5f, 1.12f, -1.6f), 0.14f);
                Kit.Flame(root, new Vector3(0.1f, 1.1f, -1.75f), 0.1f);
                Kit.Flame(root, new Vector3(0.55f, 1.12f, -1.55f), 0.13f);
            });
            Make(Kind.RuinA, root =>
            {
                // The front posts gave way: the roof hangs from the back wall down to the ground.
                Put(root, "Walls/wood_wall.009", 0, -0.2f, -2.2f);
                Tilt(Put(root, "Platforms/platform.004", 0, 3.15f, -2), 51, 0, 0);
                Tilt(Put(root, "Columns/wood_column.003", 3.2f, -0.2f, 1), 24, 0, 16);
                Tilt(Put(root, "Columns/wood_column.003", -3.4f, 0.2f, 1.1f), 88, 24, 0);
                Put(root, Misc + "Boxes/box.003", 2.4f, -0.15f, 1.8f, 33);
                Tilt(Put(root, Misc + "Pile of planks/pile_of_planks.001", -1.2f, 0.02f, 2), 0, 37, 0);
            });
            Make(Kind.RuinB, root =>
            {
                // Two walls left standing, a log across them, the third on the ground.
                Tilt(Put(root, "Walls/wood_wall.010", 0, -0.35f, -2.6f), -7, 0, 0);
                Stretch(Tilt(Put(root, "Walls/wood_wall.011", -3.1f, -0.3f, -0.2f), 5, 90, 0), 0.8f, 0.7f, 1);
                Tilt(Put(root, "Walls/wood_wall.009", 1.2f, 0.18f, -1.4f), 88, 8, 0);
                Tilt(Put(root, Misc + "tree", 0.5f, 1.5f, 0.2f, 0, 0.7f), 0, 40, 20);
                Tilt(Put(root, Misc + "Barrels/barrel.004", 3.2f, 0.45f, 2.6f), 90, 120, 0);
                Put(root, Misc + "firewood_single", -2.2f, 0, 2.4f, 70);
            });

            // ---- Yards
            Make(Kind.YardA, root =>
            {
                FenceBox(root, 4, 5, 1, "fence.002");
                Put(root, Misc + "firewood_no_support", -1.5f, 0, -2.6f);
                Put(root, Misc + "trunk", 0.8f, 0, -0.6f);
                Put(root, Misc + "Barrels/barrel.001", 2, 0, -2.7f);
                Put(root, Misc + "Boxes/box.003", 1.9f, 0, 2.4f, 90);
            });
            Make(Kind.YardB, root =>
            {
                FenceBox(root, 4, 5, 2, "fence.003");
                Put(root, Misc + "wagon", -1.4f, 0, -1.2f, 170);
                Put(root, Misc + "Boxes/box.002", 1.9f, 0, -2.7f, 6);
                Put(root, Misc + "Boxes/box.005", 2, 0, -1.4f, 95);
                Put(root, Misc + "Pile of planks/pile_of_planks.001", 1.3f, 0, 1.5f, 5);
            });
            Make(Kind.PileA, root =>
            {
                Put(root, Misc + "firewood_no_support", 0, 0, -1, 90);
                Put(root, Misc + "Barrels/barrel.002", 0.1f, 0, 0.8f);
                Put(root, Misc + "bucket", -0.2f, 0, 1.8f);
            });
            Make(Kind.PileB, root =>
            {
                Put(root, Misc + "Boxes/box", 0, 0, -1.2f, 90);
                Put(root, Misc + "Boxes/box.001", 0.1f, 0, 0.3f, 8);
                Put(root, Misc + "Boxes/box.004", 0, 1, -0.7f, 25, 0.85f);
                Put(root, "Storage/crate.001", 0, 0, 1.6f, 90);
            });
            Make(Kind.PileC, root =>
            {
                Put(root, Misc + "Barrels/barrel.003", 0, 0, -1.4f);
                Put(root, Misc + "spice_bag", 0.1f, 0, -0.2f, 80);
                Put(root, Misc + "bag", 0, 0, 0.8f, 100);
                Put(root, Misc + "trunk", 0, 0, 1.8f, 0, 0.7f);
            });
            Make(Kind.Garden, root =>
            {
                FenceBox(root, 6, 4, 4, "fence.003");
                for (int i = 0; i < 3; i++) Stretch(Put(root, "Storage/crate", -2.6f + i * 2.4f, 0, -0.5f, 87 + i * 3), 1.6f, 0.6f, 1);
                Put(root, Misc + "basket", 3.4f, 0, 1.8f, 30);
            });
            return m;
        }

        /// Stone hall, 12 x 17 m, with a steep plank roof and a 17 m bell tower. The door is on +z.
        static void Hall(Transform root)
        {
            const string stone = "Castle walls/";
            void Wall(string piece, float x, float y, float z, Vector3 along, float length = 6) =>
                Kit.Straight(stone + piece, root, new Vector3(x, y, z), along, 1, length);

            Wall("stone_half_gate", 0, 0, 7.2f, Vector3.right);
            foreach (int side in new[] { -1, 1 })
            {
                Wall("stone_quarter_wall", side * 4.5f, 0, 7.2f, Vector3.right, 3);
                Wall("stone_quarter_wall", side * 4.5f, 3, 7.2f, Vector3.right, 3);
                Wall("stone_wall", side * 3, 0, -7.2f, Vector3.right);
                Wall("stone_wall_detailed", side * 4.8f, 0, 3, Vector3.forward);
                Wall("stone_wall_detailed", side * 4.8f, 0, -3, Vector3.forward);
                // The sloped walls are tall at local -x: two of them make a gable.
                foreach (float z in new[] { -8f, 8f }) Put(root, "Walls/Sloped/wood_wall.007", side * 3.09f, 6, z, side > 0 ? 0 : 180);
                // Roof: planks laid from the ridge down to the eaves.
                const float pitch = 33 * Mathf.Deg2Rad;
                var down = new Vector3(side * Mathf.Cos(pitch), -Mathf.Sin(pitch), 0);
                var normal = new Vector3(side * Mathf.Sin(pitch), Mathf.Cos(pitch), 0);
                for (int i = -1; i <= 1; i++)
                    for (int row = 0; row < 2; row++)
                        Put(root, "Platforms/platform", 0, 0, 0).SetPositionAndRotation(
                            new Vector3(0, 10.35f, i * 6.1f) + down * (row * 4 - 0.1f), Quaternion.LookRotation(down, normal));
            }
            for (int i = 0; i < 3; i++)
                Tilt(Stretch(Put(root, "Columns/wood_column.004", 0, 10.3f, -9.2f + i * 6.1f), 0.6f, 1.03f, 0.6f), 90, 0, 0);
            Plinth(root, -5.9f, 5.9f, -8.3f, 8.3f, -0.12f);

            // Bell tower on the west side: a buried foot, two round floors and an open timber top.
            for (int q = 0; q < 4; q++)
            {
                Put(root, stone + "Tower/tower_small.001", -9.3f, -5.98f, 4.4f, q * 90);
                Put(root, stone + "Tower/tower_small.001", -9.3f, 0, 4.4f, q * 90);
                Put(root, stone + "Tower/Windows/tower_small_window", -9.3f, 6, 4.4f, q * 90);
            }
            Put(root, stone + "Wall passage/wall_passage.004", -9.3f, 11.95f, 4.4f, 0, 1.15f);
            Kit.Flame(root, new Vector3(-9.3f, 13.6f, 4.4f), 0.6f);

            // Inside: benches, a carpet and a high table.
            Put(root, Misc + "carpet", 0, 0.02f, 2);
            Put(root, Misc + "carpet", 0, 0.02f, -2.9f);
            for (int i = 0; i < 4; i++)
                foreach (float x in new[] { -2.3f, 2.3f }) Put(root, "Chairs/Benches/bench", x, 0, 4 - i * 2, Random.Range(-6f, 6f));
            Put(root, "Tables/table.002", 0, 0, -4.9f, 90);
            Kit.Flame(root, new Vector3(-0.8f, 1.2f, -4.9f), 0.14f);
            Kit.Flame(root, new Vector3(0.8f, 1.2f, -4.9f), 0.14f);
        }

        /// The lights that belong to a building.
        static void Light(Kind kind, Transform at, Transform lights)
        {
            Vector3 P(float x, float y, float z) => at.TransformPoint(new Vector3(x, y, z));
            switch (kind)
            {
                case Kind.Hall:
                    Kit.Torch(lights, P(-4.4f, 2.3f, 8.55f));
                    Kit.Torch(lights, P(4.4f, 2.3f, 8.55f));
                    Kit.PointLight(lights, P(0, 3.6f, -1), 14, 14);
                    Kit.PointLight(lights, P(-9.3f, 14, 4.4f), 18, 22);
                    break;
                case Kind.FirePit: Kit.PointLight(lights, P(0, 1.5f, 0), 20, 24); break;
                case Kind.Smith: Kit.PointLight(lights, P(-0.5f, 1.5f, 0.2f), 13, 16); break;
                case Kind.Stable: Kit.Torch(lights, P(0, 1.8f, 1.33f)); break;
                case Kind.Shrine: Kit.PointLight(lights, P(0, 1.9f, -1), 11, 9); break;
            }
        }

        // ---------------------------------------------------------------- Palisade

        static readonly string[] Fences = { "Fences/big_fence", "Fences/big_fence.001", "Fences/big_fence.003" };

        /// A straight run of fences around the origin; outside is +z. Mended runs have planks and props where fences were lost.
        static GameObject PalisadeRun(string name, int fences, bool mended) => Kit.Module(name, root =>
        {
            int hole = mended ? Random.Range(1, fences - 1) : -1;
            for (int k = 0; k < fences; k++)
            {
                float x = (k - (fences - 1) / 2f) * Fence;
                if (k == hole)
                {
                    // A floor board set upright, and two poles that hold it from inside.
                    var patch = Put(root, "Platforms/platform.003", x + Fence / 2 + 0.1f, -0.5f, 0.05f);
                    patch.rotation = Quaternion.LookRotation(Vector3.up, Vector3.back);
                    Stretch(patch, 1, 1, Random.Range(0.75f, 0.88f));
                    foreach (float dx in new[] { -0.8f, 0.7f })
                        Stretch(Tilt(Put(root, "Columns/wood_column.001", x + dx, -0.3f, -1.7f), 32, dx * 8, 0), 0.5f, 0.85f, 0.5f);
                    continue;
                }
                var piece = Stretch(Put(root, Fences[Random.Range(0, 3)], x, -0.45f, Random.Range(-0.07f, 0.07f)), 1.05f, Random.Range(0.97f, 1.14f), 1);
                Tilt(piece, Random.Range(-3f, 3f), Random.Range(-1.5f, 1.5f), Random.Range(-1.2f, 1.2f));
            }
        });

        /// The palisade follows the outline and the ground: each run is tilted to the slope between its ends and sunk until no gap shows.
        static void BuildPalisade(Transform parent, Transform lights)
        {
            var runs = Enumerable.Range(1, 4).Select(n => PalisadeRun("Village_Palisade" + n, n, false)).ToArray();
            var longRuns = new[]
            {
                PalisadeRun("Village_PalisadeA", 5, false), PalisadeRun("Village_PalisadeB", 5, false), PalisadeRun("Village_PalisadeC", 5, false), PalisadeRun("Village_PalisadeMended", 5, true)
            };
            var post = Kit.Module("Village_CornerPost", root => Put(root, "Columns/wood_column.004", 0, -1.4f, 0));

            // Gates: outline edge, distance along it, metres taken to the left and to the right.
            var gates = new List<(int edge, float at, float left, float right, GameObject module, Vector2 position, float yaw)>();
            void AddGate(Vector2 near, float left, float right, GameObject module)
            {
                float best = float.MaxValue;
                (int, float, float, float, GameObject, Vector2, float) gate = default;
                for (int e = 0; e < VillageOutline.Length; e++)
                {
                    Vector2 a = VillageOutline[(e + 1) % VillageOutline.Length], b = VillageOutline[e], along = (b - a).normalized;
                    float length = Vector2.Distance(a, b);
                    if (length < left + right + 1) continue;
                    float at = Mathf.Clamp(Vector2.Dot(near - a, along), left + 0.5f, length - right - 0.5f), d = Vector2.Distance(near, a + along * at);
                    if (d < best) { best = d; gate = (e, at, left, right, module, a + along * at, YawOf(new Vector2(-along.y, along.x))); }
                }
                gates.Add(gate);
            }
            AddGate(VillageGate.Position, 8.8f, 9.5f, MainGate());
            for (int i = 0; i < 3; i++) AddGate(Lanes[i][Lanes[i].Count - 1], 5.6f, 5.6f, BlockedGate(i)); // Where the lanes used to go on.
            foreach (var gate in gates)
            {
                bool main = gate.left > 6;
                float ground = Kit.Flatten(gate.position, main ? 11 : 6, 4, main ? Kit.GroundAt(gate.position.x, gate.position.y) : float.NaN);
                var placed = Kit.Place(gate.module, parent, new Vector3(gate.position.x, ground, gate.position.y), gate.yaw);
                Kit.Clearings.Add(new Vector3(gate.position.x, gate.position.y, main ? 14 : 8));
                if (!main) continue;
                // One torch on a tower post, one on the round tower, both facing the village.
                Kit.Torch(lights, placed.TransformPoint(new Vector3(-5.3f, 2.2f, -2.02f)));
                Kit.Torch(lights, placed.TransformPoint(new Vector3(6.6f, 2.5f, -2.42f)));
            }

            int lastLong = -1;
            void Run(Vector2 a, Vector2 b)
            {
                Vector2 along = (b - a).normalized;
                float length = Vector2.Distance(a, b);
                if (length < 0.3f) return;
                int fences = Mathf.Clamp(Mathf.RoundToInt(length / Fence), 1, 5);
                GameObject module;
                if (fences < 5) module = runs[fences - 1];
                else
                {
                    int pick = Random.Range(0, longRuns.Length);
                    if (pick == lastLong) pick = (pick + 1) % longRuns.Length;
                    module = longRuns[lastLong = pick];
                }
                float ha = Kit.GroundAt(a.x, a.y), hb = Kit.GroundAt(b.x, b.y), sink = 0;
                for (int i = 1; i < 6; i++)
                {
                    var p = Vector2.Lerp(a, b, i / 6f);
                    sink = Mathf.Max(sink, Mathf.Lerp(ha, hb, i / 6f) - Kit.GroundAt(p.x, p.y) - 0.15f);
                }
                var slope = new Vector3(b.x - a.x, hb - ha, b.y - a.y).normalized;
                var outside = Vector3.Cross(slope, Vector3.up).normalized;
                var run = Kit.Place(module, parent, new Vector3((a.x + b.x) / 2, (ha + hb) / 2 - Mathf.Min(sink, 1), (a.y + b.y) / 2));
                run.rotation = Quaternion.LookRotation(outside, Vector3.Cross(outside, slope)) * Quaternion.Euler(Random.Range(-2f, 2f), 0, 0);
                run.localScale = new Vector3(length / (fences * Fence) * 1.01f, Random.Range(0.96f, 1.08f), 1);
                for (float s = 2; s < length; s += 5) Kit.Clearings.Add(new Vector3(a.x + along.x * s, a.y + along.y * s, 3.5f));
            }
            void Fill(Vector2 a, Vector2 b)
            {
                int parts = Mathf.CeilToInt(Vector2.Distance(a, b) / 13.6f);
                float from = 0;
                for (int i = 1; i <= parts; i++)
                {
                    float to = i == parts ? 1 : (i + Random.Range(-0.08f, 0.08f)) / parts;
                    Run(Vector2.Lerp(a, b, from), Vector2.Lerp(a, b, to));
                    from = to;
                }
            }
            for (int e = 0; e < VillageOutline.Length; e++)
            {
                // Walked clockwise, so that the outside is on the left, which is each run's +z.
                Vector2 a = VillageOutline[(e + 1) % VillageOutline.Length], b = VillageOutline[e], along = (b - a).normalized;
                var from = a;
                foreach (var gate in gates.Where(g => g.edge == e).OrderBy(g => g.at))
                {
                    Fill(from, a + along * (gate.at - gate.left));
                    from = a + along * (gate.at + gate.right);
                }
                Fill(from, b);
                Kit.Place(post, parent, new Vector3(b.x, Kit.GroundAt(b.x, b.y) - Random.Range(0, 0.9f), b.y), Random.Range(0, 90));
            }
        }

        /// Wooden arch over the path between a timber watchtower and an old round stone one. Outside is +z.
        static GameObject MainGate() => Kit.Module("Village_MainGate", root =>
        {
            Put(root, "Columns/Gate/wood_gate", 0.05f, -0.1f, 0);

            foreach (float dx in new[] { -1.6f, 1.6f })
                foreach (float z in new[] { -1.6f, 1.6f }) Stretch(Put(root, "Columns/wood_column.004", -6.9f + dx, -1, z), 1, 1.16f, 1);
            Stretch(Put(root, Fences[0], -6.9f, -0.35f, 0), 1.4f, 1, 1);
            Put(root, "Castle walls/Wall passage/wall_passage.007", -6.9f, 5.95f, 0, 0, 0.7f);
            Kit.Flame(root, new Vector3(-6.9f, 7.1f, 0), 0.28f);

            for (int q = 0; q < 4; q++)
            {
                Put(root, "Castle walls/Tower/tower_small.001", 7.2f, -1.2f, 0, q * 90, 0.6f);
                Put(root, "Castle walls/Tower/tower_small.001", 7.2f, 2.38f, 0, q * 90, 0.6f);
                Put(root, "Castle walls/Tower/Windows/tower_small_window", 7.2f, 5.96f, 0, q * 90, 0.6f);
            }
            Put(root, "Castle walls/Wall passage/wall_passage.004", 7.2f, 9.5f, 0, 12, 0.72f);
            Kit.Flame(root, new Vector3(7.2f, 10.6f, 0), 0.36f);

            Put(root, Misc + "rack_for_weapons", -7.2f, 0, -2.6f, 180);
            Put(root, Misc + "Barrels/barrel.003", 8.3f, 0, -3.2f);
            Put(root, Misc + "Boxes/box.001", 6.9f, 0, -3.6f, 22);
        });

        /// A smaller gate that was given up: fenced shut, and blocked with whatever was at hand.
        static GameObject BlockedGate(int type) => Kit.Module("Village_BlockedGate" + (type + 1), root =>
        {
            for (int k = 0; k < 4; k++) Stretch(Put(root, Fences[(k + type) % 3], (k - 1.5f) * Fence, -0.4f, 0), 1.04f, 1.02f + 0.04f * ((k * 2 + type) % 3), 1);
            Put(root, "Columns/Gate/wood_gate", 0.05f, -0.2f, -0.12f, 0, 0.85f + type * 0.04f);
            if (type == 0)
            {
                Put(root, Misc + "tree", 0, 1.6f, -0.65f, 2, 0.7f);
                Put(root, Misc + "wagon", -1.6f, 0, -2.6f, 80);
                Put(root, Misc + "Boxes/box.003", 1.6f, 0, -2, 10);
                Put(root, Misc + "Barrels/barrel.004", 4.2f, 0, -1.6f);
            }
            else if (type == 1)
            {
                // Logs leaning against it, and a heap of felled trunks in front.
                foreach (float x in new[] { -2.6f, -0.4f, 2.1f }) Stretch(Tilt(Put(root, "Columns/wood_column.002", x, -0.2f, -2.4f), 40, x * 6, 0), 0.7f, 1, 0.7f);
                Tilt(Put(root, Misc + "tree", 0.6f, 0.3f, -3.1f, 0, 0.7f), 0, 8, 0);
                Tilt(Put(root, Misc + "tree", -0.4f, 0.28f, -3.9f, 0, 0.6f), 0, -5, 0);
                Put(root, Misc + "trunk", 4.6f, 0, -2.6f, 30);
            }
            else
            {
                Put(root, Misc + "Boxes/box", -2.4f, 0, -1.4f, 8);
                Put(root, Misc + "Boxes/box.002", -0.9f, 0, -1.5f, 40);
                Put(root, Misc + "Boxes/box.005", -1.8f, 1, -1.4f, -12, 0.9f);
                Put(root, Misc + "Barrels/barrel", 0.8f, 0, -1.6f);
                Put(root, Misc + "Barrels/barrel.002", 2.1f, 0, -1.3f);
                Put(root, "Storage/crate", 3.8f, 0, -1.8f, 14);
                Tilt(Put(root, Small + "fence_half.003", -4.6f, 0.05f, -2.4f), 82, 40, 0);
            }
        });
    }
}
