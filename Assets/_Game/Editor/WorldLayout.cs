using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// The map: hills, rivers, lakes, the king's path, and the outlines of village and castle. All builders read from here.
    /// Everything is drawn by hand and then bent by noise, so nothing repeats. Safe to call from several threads.
    static partial class WorldLayout
    {
        public static readonly Vector3 Size = new Vector3(2000, 340, 2000);
        public static readonly Vector2 Village = new Vector2(430, 330), Castle = new Vector2(1570, 1700);
        public const float VillageBase = 36, LowerWard = 162, UpperWard = 172;

        /// A place where the path passes through a wall, straight for at least 10 m on both sides.
        public struct Gate { public Vector2 Position, Direction; public Gate(float x, float z, float dx, float dz) { Position = new Vector2(x, z); Direction = new Vector2(dx, dz).normalized; } }
        public static readonly Gate VillageGate = new Gate(540, 455, 0.5f, 0.866f), OuterGate = new Gate(1466, 1590, 0.6f, 0.8f),
            InnerGate = new Gate(1545, 1650, 0.958f, 0.287f), KeepDoor = new Gate(1600, 1720, 0.342f, 0.94f);
        /// The path ends here, 36 m straight behind the keep door.
        public static readonly Vector2 Throne = new Vector2(1600, 1720) + new Vector2(0.342f, 0.94f).normalized * 36;

        /// Wall lines, counter-clockwise. The gates sit in the middle of their edge, square to the path.
        public static readonly Vector2[] VillageOutline =
        {
            new Vector2(550.4f, 449), new Vector2(529.6f, 461), new Vector2(470, 482), new Vector2(402, 468), new Vector2(334, 446), new Vector2(286, 382), new Vector2(272, 300),
            new Vector2(312, 222), new Vector2(378, 184), new Vector2(456, 178), new Vector2(532, 214), new Vector2(578, 282), new Vector2(598, 360), new Vector2(580, 418)
        };
        public static readonly Vector2[] CastleOutline =
        {
            new Vector2(1485.2f, 1575.6f), new Vector2(1560, 1560), new Vector2(1640, 1590), new Vector2(1700, 1650), new Vector2(1712, 1730), new Vector2(1675, 1810),
            new Vector2(1600, 1838), new Vector2(1520, 1815), new Vector2(1462, 1760), new Vector2(1425, 1690), new Vector2(1446.8f, 1604.4f)
        };
        /// The wall between lower and upper ward, from one outline corner to another.
        public static readonly Vector2[] InnerWall =
            { new Vector2(1560, 1560), new Vector2(1549, 1636.6f), new Vector2(1541, 1663.4f), new Vector2(1500, 1720), new Vector2(1462, 1760) };
        static readonly Vector2[] UpperOutline;

        /// Village lanes (about 3.5 m wide), besides the path itself.
        public static readonly List<Vector2>[] Lanes;

        public class River { public Vector3[] Points; public float[] HalfWidths; public int[] Falls; }
        public struct Lake { public Vector3 Centre; public float Radius; }
        public static readonly River[] Rivers;
        public static readonly Lake[] Lakes =
            { new Lake { Centre = new Vector3(960, 48, 650), Radius = 80 }, new Lake { Centre = new Vector3(960, 85, 1225), Radius = 46 } };

        /// Where the path crosses a river. The bridge deck is flat at Deck for HalfSpan metres on both sides of the crossing.
        public struct Bridge { public int RouteIndex; public float HalfSpan, Deck, Water; }
        public static readonly List<Bridge> Bridges = new List<Bridge>();

        /// All roads, about 2 m between two points: first the Forest road from the village to the throne (Main points), then the other ways one after the other (Ways), each from its far end towards the castle.
        public static readonly List<Vector2> Route = new List<Vector2>();
        public static readonly int Main;
        public static readonly float[] PathHeights;

        public enum Biome { Broadleaf, Pine, Dead, Swamp, Meadow, Rocky, Thicket, Burnt, Graves, Ruined }
        static readonly (Vector2 at, Biome biome)[] BiomeSeeds;

        /// What the road passes through, stretch by stretch, in walking order: x, z of the middle of each.
        static readonly (float x, float z, Biome biome)[] Stretches =
        {
            (548, 505, Biome.Meadow), (505, 618, Biome.Broadleaf), (412, 705, Biome.Thicket), (415, 805, Biome.Rocky), (530, 832, Biome.Pine), (628, 770, Biome.Dead), (752, 688, Biome.Broadleaf),
            (848, 795, Biome.Swamp), (812, 925, Biome.Ruined), (700, 992, Biome.Thicket), (585, 1070, Biome.Swamp), (606, 1208, Biome.Ruined), (722, 1236, Biome.Pine), (820, 1162, Biome.Meadow),
            (950, 1155, Biome.Broadleaf), (1070, 1055, Biome.Graves), (1008, 942, Biome.Burnt), (1085, 822, Biome.Thicket), (1220, 800, Biome.Rocky), (1328, 915, Biome.Pine), (1285, 1045, Biome.Dead),
            (1212, 1160, Biome.Broadleaf), (1245, 1240, Biome.Graves), (1340, 1276, Biome.Ruined), (1450, 1205, Biome.Thicket), (1560, 1198, Biome.Pine), (1645, 1300, Biome.Swamp), (1610, 1400, Biome.Rocky),
            (1510, 1434, Biome.Burnt), (1412, 1440, Biome.Ruined), (1398, 1520, Biome.Dead)
        };

        /// How the land beside the road is shaped. Metres: height of banks and knolls, depth of gullies, small bumps; Flat = share of the ground that is levelled into a bog.
        struct Form { public float Bank, Knoll, Gully, Rough, Flat; public Color Tint; }
        /// Tint: the colour the ground textures are multiplied with; its alpha is how wet the ground is.
        static readonly Dictionary<Biome, Form> Forms = new Dictionary<Biome, Form>
        {
            [Biome.Broadleaf] = new Form { Bank = 0.9f, Knoll = 1.6f, Rough = 0.8f, Tint = new Color(1.05f, 0.92f, 0.7f, 0.1f) },
            [Biome.Pine] = new Form { Bank = 1.3f, Knoll = 3.2f, Rough = 0.6f, Tint = new Color(0.62f, 0.72f, 0.74f, 0.05f) },
            [Biome.Dead] = new Form { Gully = 2.6f, Knoll = 0.8f, Rough = 0.9f, Tint = new Color(1.18f, 1.05f, 0.95f, 0) },
            [Biome.Swamp] = new Form { Flat = 0.95f, Rough = 0.35f, Tint = new Color(0.5f, 0.66f, 0.4f, 0.9f) },
            [Biome.Meadow] = new Form { Flat = 0.35f, Knoll = 0.7f, Rough = 0.3f, Tint = new Color(1.2f, 1.08f, 0.58f, 0) },
            [Biome.Rocky] = new Form { Bank = 2.3f, Knoll = 4, Gully = 1, Rough = 2, Tint = new Color(0.9f, 0.94f, 1.08f, 0.15f) },
            [Biome.Thicket] = new Form { Bank = 3.4f, Knoll = 1.8f, Rough = 0.9f, Tint = new Color(0.62f, 0.86f, 0.48f, 0.3f) },
            [Biome.Burnt] = new Form { Gully = 1.7f, Rough = 0.6f, Tint = new Color(0.34f, 0.31f, 0.31f, 0) },
            [Biome.Graves] = new Form { Knoll = 2.4f, Bank = 0.5f, Rough = 0.5f, Tint = new Color(0.86f, 0.8f, 1.02f, 0.2f) },
            [Biome.Ruined] = new Form { Bank = 1.6f, Knoll = 1.2f, Rough = 0.5f, Tint = new Color(0.8f, 1, 0.98f, 0.25f) }
        };

        /// Beside these places the land keeps its own shape, because something is built there: x, z.
        static readonly float[] Built =
        {
            576,540, 537,584, 403,790, 620,801, 668,714, 770,691, 849,880, 778,954, 573,1056, 560,1116, 613,1219, 820,1157, 960,1160, 1056,1012, 1006,927, 1069,833, 1213,798, 1312,1009, 1230,1088,
            1236,1238, 1305,1272, 1446,1205, 1653,1343, 1519,1433, 1407,1455, 1410,1527
        };

        /// Fog thickness by place: x, z, radius, multiplier.
        public static readonly Vector4[] FogZones =
        {
            new Vector4(430, 330, 190, 0.75f), new Vector4(400, 690, 60, 1.7f), new Vector4(400, 790, 80, 0.6f), new Vector4(530, 832, 70, 1.3f), new Vector4(640, 750, 60, 2.1f), new Vector4(748, 690, 60, 0.7f),
            new Vector4(850, 790, 65, 1.9f), new Vector4(805, 930, 60, 0.75f), new Vector4(700, 1000, 60, 1.5f), new Vector4(575, 1080, 90, 2.5f), new Vector4(612, 1210, 60, 0.8f), new Vector4(730, 1230, 60, 1.6f),
            new Vector4(830, 1160, 65, 0.6f), new Vector4(960, 1160, 60, 1.2f), new Vector4(1070, 1050, 55, 2.2f), new Vector4(1008, 935, 65, 0.65f), new Vector4(1085, 822, 60, 1.8f), new Vector4(1220, 800, 70, 0.7f),
            new Vector4(1330, 915, 65, 1.4f), new Vector4(1290, 1040, 55, 0.7f), new Vector4(1225, 1200, 75, 2.4f), new Vector4(1340, 1276, 55, 1), new Vector4(1450, 1205, 60, 1.7f), new Vector4(1560, 1200, 60, 0.65f),
            new Vector4(1650, 1310, 60, 2), new Vector4(1605, 1400, 55, 0.65f), new Vector4(1500, 1435, 60, 1.3f), new Vector4(1405, 1470, 60, 2.2f), new Vector4(1570, 1700, 190, 0.65f)
        };

        // The path: x, z. It doubles back, climbs, drops into hollows and follows water.
        static readonly float[] RouteControls =
        {
            430,330, 455,361, 498,392, 524,427.3f, 534,444.6f, 540,455, 546,465.4f, 556,482.7f, 566,535, 512,612, 436,662, 392,752, 462,836, 588,822, 640,742, 748,684, 838,738, 856,850,
            772,962, 650,1006, 566,1092, 596,1204, 716,1246, 792,1172, 884,1146, 1010,1160, 1078,1052, 1004,946, 1064,836, 1200,796, 1326,872, 1312,1010, 1206,1122, 1236,1238, 1366,1276,
            1478,1186, 1594,1222, 1652,1352, 1560,1432, 1436,1426, 1392,1500, 1437.2f,1551.6f, 1451.6f,1570.8f, 1460,1582, 1466,1590, 1474.4f,1601.2f, 1498,1628, 1524,1643.7f, 1535.4f,1647.1f,
            1545,1650, 1556.5f,1653.4f, 1582,1674, 1593.2f,1701.2f, 1596.6f,1710.6f, 1600,1720, 1606.2f,1737, 1612.3f,1753.8f
        };

        // Large land shape: x, z, height.
        static readonly float[] Land =
        {
            430,330,36, 250,180,58, 700,300,52, 1000,300,58, 560,530,50, 440,660,66, 392,752,92, 480,840,98, 590,815,92, 640,742,82, 748,684,66, 840,740,58, 772,962,84, 650,1006,86, 566,1092,82,
            596,1204,104, 716,1246,112, 792,1172,96, 884,1146,90, 1010,1160,90, 1078,1052,96, 1004,946,88, 1064,836,68, 1200,796,74, 1326,872,98, 1312,1010,122, 1206,1122,110, 1236,1238,134,
            1366,1276,140, 1478,1186,152, 1594,1222,142, 1652,1352,146, 1560,1432,150, 1436,1426,146, 1392,1500,150, 1570,1700,166, 1420,1760,140, 1700,1560,150, 1770,1720,165, 1560,1890,160,
            300,1000,124, 300,1500,170, 600,1480,160, 800,1400,152, 1300,600,86, 1600,700,118, 1800,1000,180, 1700,480,66, 1300,1680,186, 1200,1880,220, 1850,1900,240, 700,1780,215, 220,560,98,
            130,900,160, 1000,500,58, 1500,950,150, 850,1050,104, 640,600,64
        };

        // Rivers: x, water height, z, half width; a drop of more than 5 m between two neighbours is a waterfall.
        static readonly float[][] RiverControls =
        {
            new[] { 60,190,1330,3.5f, 200,150,1240,4, 288,128,1172,4.5f, 291,104,1170,4.5f, 400,92,1052,5, 505,82,942,5.5f, 640,74,900,6, 735,70,876,6.5f, 783,68,846,7, 786,54,844,7,
                    850,52,806,7.5f, 905,49.5f,752,8, 940,48,700,8 },
            new[] { 1015,48,600,7, 1120,46,540,7, 1262,43,472,7.5f, 1420,40,434,8, 1423,33,433,8, 1600,29,360,8, 1800,25,284,9, 1996,22,226,9 },
            new[] { 900,215,1975,3.5f, 960,185,1800,4, 1035,160,1662,4.5f, 1036,138,1659,4.5f, 1066,125,1510,5.5f, 1058,118,1406,6, 1012,113,1328,6, 986,111,1284,6.5f, 984.5f,85,1281,6.5f, 968,85,1244,7 },
            new[] { 1000,85,1212,6, 1078,83.5f,1172,6, 1138,81.5f,1108,6, 1152,80,1040,6, 1152,63,1037,6, 1138,61.5f,940,6.5f, 1140,59,812,6.5f, 1104,54,734,7, 1028,48,676,7 },
            new[] { 1975,262,1790,3, 1862,215,1612,3.5f, 1768,182,1482,4, 1706,165,1392,4.5f, 1704,136,1389.5f,4.5f, 1634,132.5f,1296,5, 1520,129,1322,5, 1400,126,1352,5, 1250,123,1366,5, 1130,120,1396,5.5f, 1062,118,1409,6 }
        };

        const float Bucket = 40, PathReach = 62, ValleyReach = 110;
        static readonly int Columns = Mathf.CeilToInt(Size.x / Bucket) + 1;
        static readonly int[][] NearPath, AroundPath, NearRiver, AroundRiver;
        static readonly Vector4[] RiverPoints; // x, water height, z, half width of all rivers in one list

        static WorldLayout()
        {
            UpperOutline = InnerWall.Take(1).Concat(CastleOutline.Skip(2).Take(6)).Concat(InnerWall.Skip(1).Reverse()).ToArray();
            Lanes = new[]
            {
                Smoothed(425,325, 388,340, 346,322, 306,340), Smoothed(432,322, 424,284, 452,246, 440,204), Smoothed(462,362, 500,338, 536,312, 566,336),
                Smoothed(402,336, 392,378, 422,424, 474,448), Smoothed(346,322, 338,276, 366,232, 398,214), Smoothed(500,338, 494,296, 516,252), Smoothed(306,340, 322,392, 356,424)
            };

            var all = new List<Vector4>();
            Rivers = RiverControls.Select(BuildRiver).ToArray();
            foreach (var r in Rivers)
                for (int i = 0; i < r.Points.Length; i++) all.Add(new Vector4(r.Points[i].x, r.Points[i].y, r.Points[i].z, r.HalfWidths[i]));
            RiverPoints = all.ToArray();
            NearRiver = Buckets(RiverPoints.Select(p => new Vector2(p.x, p.z)).ToArray(), -1);

            AroundRiver = Buckets(RiverPoints.Select(p => new Vector2(p.x, p.z)).ToArray(), ValleyReach);

            Route.AddRange(Wander(Curve(RouteControls, 2, 2)));
            var raw = new float[Route.Count];
            for (int i = 0; i < raw.Length; i++) raw[i] = Ground(Route[i].x, Route[i].y);
            var heights = new List<float>(PathProfile(raw));
            Main = Route.Count;
            Ways.Add(new Way { From = 0, To = Main - 1 });
            AddWays(heights);
            Roads = AllRoads(heights);
            PathHeights = heights.ToArray();
            NearPath = Buckets(Route.ToArray(), -1);
            AroundPath = Buckets(Route.ToArray(), PathReach);

            // Along the road the stretches are chosen by hand; further away the forest is mixed at random.
            var seeds = new System.Random(77);
            var types = new[] { Biome.Broadleaf, Biome.Pine, Biome.Broadleaf, Biome.Rocky, Biome.Pine, Biome.Meadow, Biome.Thicket, Biome.Dead, Biome.Pine };
            BiomeSeeds = Enumerable.Range(0, 60).Select(i => (at: new Vector2((float)seeds.NextDouble() * Size.x, (float)seeds.NextDouble() * Size.z), biome: types[seeds.Next(types.Length)]))
                .Where(b => PathDistance(b.at.x, b.at.y, out _) > 115).Concat(Stretches.Concat(FarStretches).Select(t => (new Vector2(t.x, t.z), t.biome))).ToArray();
        }

        // ---------------------------------------------------------------- building blocks

        static Vector2 CatmullRom(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) =>
            0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

        /// Points about step metres apart on a smooth curve through the controls.
        static List<Vector2> Curve(float[] values, int stride, float step)
        {
            int n = values.Length / stride;
            Vector2 P(int i) { i = Mathf.Clamp(i, 0, n - 1) * stride; return new Vector2(values[i], values[i + stride - 1]); }
            var result = new List<Vector2> { P(0) };
            for (int i = 0; i < n - 1; i++)
            {
                // Centripetal tangents: no loops where long and short pieces meet.
                Vector2 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2);
                float bc = Vector2.Distance(b, c), ab = Mathf.Max(1, Vector2.Distance(a, b)), cd = Mathf.Max(1, Vector2.Distance(c, d));
                Vector2 m1 = (c - a) * (bc / (ab + bc)), m2 = (d - b) * (bc / (bc + cd));
                for (int s = 1; s <= 300; s++)
                {
                    float t = s / 300f, t2 = t * t, t3 = t2 * t;
                    var p = (2 * t3 - 3 * t2 + 1) * b + (t3 - 2 * t2 + t) * m1 + (3 * t2 - 2 * t3) * c + (t3 - t2) * m2;
                    if ((p - result[result.Count - 1]).sqrMagnitude >= step * step) result.Add(p);
                }
            }
            return result;
        }

        /// Trails never bend evenly: they sidestep, hesitate and cut corners. Straight only at gates, bridges and inside the walls.
        static List<Vector2> Wander(List<Vector2> path, System.Func<Vector2, float> freedom = null)
        {
            var bent = new List<Vector2>();
            for (int i = 0; i < path.Count; i++)
            {
                var p = path[i];
                var dir = (path[Mathf.Min(i + 2, path.Count - 1)] - path[Mathf.Max(i - 2, 0)]).normalized;
                float river = RiverDistance(p.x, p.y, out _, out float half) - half;
                foreach (var lake in Lakes) river = Mathf.Min(river, ShoreDistance(lake, p.x, p.y));
                float free = Smooth(14, 60, river) * Smooth(22, 70, VillageDistance(p.x, p.y)) * Smooth(22, 70, CastleDistance(p.x, p.y));
                if (freedom != null) free *= freedom(p);
                float calm = 0.3f + 0.7f * Smooth(0.35f, 0.65f, Noise(p.x, p.y, 0.006f, 700));
                bent.Add(p + new Vector2(-dir.y, dir.x) * (free * calm * ((Noise(p.x, p.y, 0.016f, 710) - 0.5f) * 58 + (Noise(p.x, p.y, 0.042f, 720) - 0.5f) * 17)));
            }
            var result = new List<Vector2> { bent[0] };
            for (int i = 1; i < bent.Count; i++)
                while (Vector2.Distance(result[result.Count - 1], bent[i]) >= 2) result.Add(Vector2.MoveTowards(result[result.Count - 1], bent[i], 2));
            return result;
        }

        static List<Vector2> Smoothed(params float[] values) => Curve(values, 2, 2);

        static River BuildRiver(float[] c)
        {
            var points = new List<Vector3>();
            var widths = new List<float>();
            var falls = new List<int>();
            int n = c.Length / 4;
            Vector2 P(int i) { i = Mathf.Clamp(i, 0, n - 1) * 4; return new Vector2(c[i], c[i + 2]); }
            for (int i = 0; i < n; i++)
            {
                points.Add(new Vector3(P(i).x, c[i * 4 + 1], P(i).y));
                widths.Add(c[i * 4 + 3]);
                if (i == n - 1) break;
                Vector2 b = P(i), e = P(i + 1);
                float length = Vector2.Distance(b, e);
                if (c[i * 4 + 1] - c[i * 4 + 5] > 5 && length < 6) { falls.Add(points.Count - 1); continue; }
                int steps = Mathf.Max(1, Mathf.RoundToInt(length / 3));
                // Near a waterfall the neighbour is only a few metres away, so skip over it when bending the river.
                Vector2 a = i > 0 && Vector2.Distance(P(i - 1), b) < 6 ? P(i - 2) : P(i - 1), d = i + 2 < n && Vector2.Distance(e, P(i + 2)) < 6 ? P(i + 3) : P(i + 2);
                for (int s = 1; s < steps; s++)
                {
                    float t = s / (float)steps, bend = Mathf.Sin(t * Mathf.PI);
                    var p = CatmullRom(a, b, e, d, t);
                    var side = new Vector2(-(e - b).y, (e - b).x) / length;
                    p += side * ((Noise(p.x, p.y, 0.022f, 300) - 0.5f) * 26 * bend); // meanders
                    points.Add(new Vector3(p.x, Mathf.Lerp(c[i * 4 + 1], c[i * 4 + 5], t), p.y));
                    widths.Add(Mathf.Lerp(c[i * 4 + 3], c[i * 4 + 7], t) * (0.8f + 0.45f * Noise(p.x, p.y, 0.03f, 340)));
                }
            }
            return new River { Points = points.ToArray(), HalfWidths = widths.ToArray(), Falls = falls.ToArray() };
        }

        static float[] Evened(float[] raw)
        {
            int n = raw.Length;
            var h = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sum = 0;
                for (int k = -7; k <= 7; k++) sum += raw[Mathf.Clamp(i + k, 0, n - 1)];
                h[i] = sum / 15;
            }
            return h;
        }

        /// The path follows the land but is never steeper than about 13 degrees, and is level on bridges and inside the castle gates.
        static float[] PathProfile(float[] raw)
        {
            int n = raw.Length;
            var h = Evened(raw);
            var held = new List<(int from, int to, float height)> { (0, 6, VillageGround(Village.x, Village.y)) };
            void Hold(Vector2 at, int around, float height) { int i = NearestIndex(at); held.Add((Mathf.Max(0, i - around), Mathf.Min(n - 1, i + around), height)); }
            Hold(OuterGate.Position, 6, LowerWard);
            Hold(InnerGate.Position, 5, UpperWard);
            int keep = NearestIndex(KeepDoor.Position);
            held.Add((keep - 12, n - 1, UpperWard));
            return Levelled(h, held, 0);
        }

        /// Fits heights to what is held at a level, to the bridges the way needs, and to the steepest grade. offset: where its points begin in Route.
        static float[] Levelled(float[] h, List<(int from, int to, float height)> held, int offset)
        {
            const float grade = 0.23f * 2;
            int n = h.Length;
            foreach (var river in Rivers)
                for (int r = 0; r < river.Points.Length - 1; r++)
                    for (int i = 0; i < n - 1; i++)
                    {
                        Vector2 a = Route[offset + i], b = Route[offset + i + 1], c = new Vector2(river.Points[r].x, river.Points[r].z), d = new Vector2(river.Points[r + 1].x, river.Points[r + 1].z);
                        if ((a - c).sqrMagnitude > 100 || !Cross(a, b, c, d)) continue;
                        float sin = Mathf.Abs(Vector3.Cross((b - a).normalized, (d - c).normalized).z);
                        float span = (river.HalfWidths[r] * 1.25f + 1.5f) / Mathf.Max(0.5f, sin);
                        Bridges.Add(new Bridge { RouteIndex = offset + i, HalfSpan = span, Water = river.Points[r].y, Deck = river.Points[r].y + 2.6f });
                        int around = Mathf.CeilToInt(span / 2) + 2;
                        held.Add((i - around, i + around, river.Points[r].y + 2.6f));
                    }
            for (int i = 0; i < n; i++)
                foreach (var f in held)
                {
                    float room = grade * (i < f.from ? f.from - i : i > f.to ? i - f.to : 0);
                    h[i] = Mathf.Clamp(h[i], f.height - room, f.height + room);
                }
            // Halfway between the highest and the lowest profile that respects the grade.
            float[] low = (float[])h.Clone(), high = (float[])h.Clone();
            for (int i = 1; i < n; i++) { low[i] = Mathf.Min(low[i], low[i - 1] + grade); high[i] = Mathf.Max(high[i], high[i - 1] - grade); }
            for (int i = n - 2; i >= 0; i--) { low[i] = Mathf.Min(low[i], low[i + 1] + grade); high[i] = Mathf.Max(high[i], high[i + 1] - grade); }
            for (int i = 0; i < n; i++) h[i] = (low[i] + high[i]) / 2;
            return h;
        }

        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0;
        }

        /// For each 40 m square: all points within reach of it, or (reach below 0) those that can be the nearest to something inside it.
        static int[][] Buckets(Vector2[] points, float reach)
        {
            var result = new int[Columns * Columns][];
            for (int cz = 0; cz < Columns; cz++)
                for (int cx = 0; cx < Columns; cx++)
                {
                    var centre = new Vector2((cx + 0.5f) * Bucket, (cz + 0.5f) * Bucket);
                    float limit = Bucket * 0.71f + reach;
                    if (reach < 0)
                    {
                        float best = float.MaxValue;
                        foreach (var p in points) best = Mathf.Min(best, (p - centre).sqrMagnitude);
                        limit = Mathf.Sqrt(best) + Bucket * 1.42f;
                    }
                    var list = new List<int>();
                    for (int i = 0; i < points.Length; i++) if ((points[i] - centre).sqrMagnitude <= limit * limit) list.Add(i);
                    result[cz * Columns + cx] = list.ToArray();
                }
            return result;
        }

        static int BucketOf(float x, float z) => Mathf.Clamp((int)(z / Bucket), 0, Columns - 1) * Columns + Mathf.Clamp((int)(x / Bucket), 0, Columns - 1);

        public static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3 - 2 * t);
        }

        /// Smooth noise from 0 to 1. scale = 1 / size in metres of its features.
        public static float Noise(float x, float z, float scale, float seed = 0)
        {
            x = x * scale + 31.7f + seed * 1.37f; z = z * scale + 12.3f + seed * 0.73f;
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float fx = x - ix, fz = z - iz, u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fz * fz * fz * (fz * (fz * 6 - 15) + 10);
            float G(int gx, int gz, float dx, float dz)
            {
                unchecked
                {
                    uint h = (uint)(gx * 374761393 + gz * 668265263); h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16;
                    float angle = (h & 0xffff) / 65536f * Mathf.PI * 2;
                    return Mathf.Cos(angle) * dx + Mathf.Sin(angle) * dz;
                }
            }
            float n = Mathf.Lerp(Mathf.Lerp(G(ix, iz, fx, fz), G(ix + 1, iz, fx - 1, fz), u), Mathf.Lerp(G(ix, iz + 1, fx, fz - 1), G(ix + 1, iz + 1, fx - 1, fz - 1), u), v);
            return Mathf.Clamp01(n * 0.72f + 0.5f);
        }

        // ---------------------------------------------------------------- distances

        public static float EdgeDistance(float x, float z) => Mathf.Min(Mathf.Min(x, Size.x - x), Mathf.Min(z, Size.z - z));

        static float LineDistance(IReadOnlyList<Vector2> line, float x, float z, bool closed)
        {
            float best = float.MaxValue;
            for (int i = 0; i < line.Count - (closed ? 0 : 1); i++)
            {
                Vector2 a = line[i], ab = line[(i + 1) % line.Count] - a;
                float t = Mathf.Clamp01(((x - a.x) * ab.x + (z - a.y) * ab.y) / ab.sqrMagnitude), dx = a.x + ab.x * t - x, dz = a.y + ab.y * t - z;
                best = Mathf.Min(best, dx * dx + dz * dz);
            }
            return Mathf.Sqrt(best);
        }

        /// Distance to a wall outline: below 0 inside, above 0 outside.
        public static float OutlineDistance(Vector2[] outline, float x, float z)
        {
            bool inside = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
                if (outline[i].y > z != outline[j].y > z && x < (outline[j].x - outline[i].x) * (z - outline[i].y) / (outline[j].y - outline[i].y) + outline[i].x) inside = !inside;
            float d = LineDistance(outline, x, z, true);
            return inside ? -d : d;
        }

        /// Below 0 inside the palisade, above 0 outside.
        public static float VillageDistance(float x, float z) => OutlineDistance(VillageOutline, x, z);
        /// Below 0 inside the outer castle wall, above 0 outside.
        public static float CastleDistance(float x, float z) => OutlineDistance(CastleOutline, x, z);
        /// Distance to the nearest village lane centre line (not the main path). Only meaningful in or near the village.
        public static float LaneDistance(float x, float z)
        {
            float best = float.MaxValue;
            foreach (var lane in Lanes) best = Mathf.Min(best, LineDistance(lane, x, z, false));
            return best;
        }

        public static int NearestIndex(Vector2 p)
        {
            int best = 0;
            for (int i = 1; i < Route.Count; i++) if ((Route[i] - p).sqrMagnitude < (Route[best] - p).sqrMagnitude) best = i;
            return best;
        }

        public static float PathDistance(float x, float z, out int index)
        {
            float best = float.MaxValue;
            index = 0;
            foreach (int i in NearPath[BucketOf(x, z)])
            {
                float dx = Route[i].x - x, dz = Route[i].y - z, d = dx * dx + dz * dz;
                if (d < best) { best = d; index = i; }
            }
            float result = Mathf.Sqrt(best);
            var p = new Vector2(x, z);
            var way = WayOf(index);
            for (int i = Mathf.Max(way.From, index - 1); i <= Mathf.Min(index, way.To - 1); i++)
            {
                Vector2 a = Route[i], ab = Route[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                result = Mathf.Min(result, Vector2.Distance(p, a + ab * t));
            }
            return result;
        }

        public static Vector2 PathDirection(int i)
        {
            var way = WayOf(i);
            return (Route[Mathf.Min(i + 2, way.To)] - Route[Mathf.Max(i - 2, way.From)]).normalized;
        }

        /// Half the width of the trodden path: a broad road here, a narrow trail there.
        public static float PathHalfWidth(int i) => 1.4f + 2 * Noise(Route[i].x, Route[i].y, 0.02f, 210);

        /// Distance to the nearest river centre line; also gives the water height and half width there.
        public static float RiverDistance(float x, float z, out float water, out float halfWidth)
        {
            float best = float.MaxValue;
            int index = 0;
            foreach (int i in NearRiver[BucketOf(x, z)])
            {
                float dx = RiverPoints[i].x - x, dz = RiverPoints[i].z - z, d = dx * dx + dz * dz;
                if (d < best) { best = d; index = i; }
            }
            water = RiverPoints[index].y;
            halfWidth = RiverPoints[index].w;
            return Mathf.Sqrt(best);
        }

        /// Metres to the nearest water's edge (rivers and lakes); below 0 in the water.
        public static float WaterDistance(float x, float z)
        {
            float best = RiverDistance(x, z, out _, out float half) - half;
            foreach (var lake in Lakes) best = Mathf.Min(best, ShoreDistance(lake, x, z));
            return best;
        }

        /// Lakes have an irregular shore.
        static float ShoreDistance(Lake lake, float x, float z)
        {
            float dx = x - lake.Centre.x, dz = z - lake.Centre.z, d = Mathf.Sqrt(dx * dx + dz * dz);
            var rim = new Vector2(dx, dz) / Mathf.Max(d, 0.1f) * lake.Radius;
            return d - lake.Radius * (0.72f + 0.62f * Noise(rim.x, rim.y, 0.018f, 400) + 0.12f * Noise(rim.x, rim.y, 0.06f, 420));
        }

        /// Borders between two kinds of forest are ragged, never a straight line.
        static Vector2 Ragged(float x, float z) => new Vector2(x + (Noise(x, z, 0.012f, 500) - 0.5f) * 90 + (Noise(x, z, 0.05f, 510) - 0.5f) * 30, z + (Noise(x, z, 0.012f, 520) - 0.5f) * 90 + (Noise(x, z, 0.05f, 530) - 0.5f) * 30);

        public static Biome BiomeAt(float x, float z)
        {
            var p = Ragged(x, z);
            float best = float.MaxValue;
            var biome = Biome.Broadleaf;
            foreach (var s in BiomeSeeds)
            {
                float d = (s.at - p).sqrMagnitude;
                if (d < best) { best = d; biome = s.biome; }
            }
            return biome;
        }

        /// The shape and colour of the land, blended softly where two kinds of forest meet.
        static Form FormAt(float x, float z, float softness)
        {
            var p = Ragged(x, z);
            float nearest = float.MaxValue, weights = 0;
            foreach (var s in BiomeSeeds) nearest = Mathf.Min(nearest, (s.at - p).sqrMagnitude);
            nearest = Mathf.Sqrt(nearest);
            var sum = new Form();
            foreach (var s in BiomeSeeds)
            {
                float behind = Vector2.Distance(s.at, p) - nearest;
                if (behind > softness * 5) continue;
                float w = Mathf.Exp(-behind / softness);
                var f = Forms[s.biome];
                sum.Bank += f.Bank * w; sum.Knoll += f.Knoll * w; sum.Gully += f.Gully * w; sum.Rough += f.Rough * w; sum.Flat += f.Flat * w; sum.Tint += f.Tint * w;
                weights += w;
            }
            sum.Bank /= weights; sum.Knoll /= weights; sum.Gully /= weights; sum.Rough /= weights; sum.Flat /= weights; sum.Tint /= weights;
            return sum;
        }

        /// Colour of the ground, 1 = as the texture; alpha = wetness.
        public static Color GroundTint(float x, float z)
        {
            var tint = FormAt(x, z, 9).Tint;
            float shade = 0.82f + 0.36f * Noise(x, z, 0.05f, 540), warm = (Noise(x, z, 0.022f, 550) - 0.5f) * 0.24f;
            float inside = 1 - Smooth(-6, 14, Mathf.Min(VillageDistance(x, z), CastleDistance(x, z), YardDistance(x, z) + 6));
            var result = new Color(tint.r * shade * (1 + warm), tint.g * shade, tint.b * shade * (1 - warm), tint.a * Smooth(0.3f, 0.6f, Noise(x, z, 0.06f, 560)));
            return Color.Lerp(result, new Color(1, 1, 1, 0), inside);
        }

        /// Banks, knolls, gullies and bogs beside the road. The road itself, its edges, water and everything built stay as they are.
        static float Shaped(float x, float z, float h, float path, float d)
        {
            if (d < 4 || d > PathReach) return h;
            float free = Smooth(4, 11, d) * (1 - Smooth(44, PathReach, d)) * Smooth(5, 22, WaterDistance(x, z)) * Smooth(14, 42, VillageDistance(x, z)) * Smooth(16, 44, CastleDistance(x, z));
            for (int i = 0; i < Built.Length && free > 0; i += 2) free *= Smooth(18, 34, Mathf.Sqrt((Built[i] - x) * (Built[i] - x) + (Built[i + 1] - z) * (Built[i + 1] - z)));
            for (int i = 0; i < FarBuilt.Length && free > 0; i += 2) free *= Smooth(18, 34, Mathf.Sqrt((FarBuilt[i] - x) * (FarBuilt[i] - x) + (FarBuilt[i + 1] - z) * (FarBuilt[i + 1] - z)));
            foreach (var yard in Yards) free *= Smooth(yard.Radius + 6, yard.Radius + 34, Vector2.Distance(yard.At, new Vector2(x, z)));
            foreach (var b in Bridges) free *= Smooth(b.HalfSpan + 8, b.HalfSpan + 24, Vector2.Distance(Route[b.RouteIndex], new Vector2(x, z)));
            if (free <= 0.001f) return h;
            var form = FormAt(x, z, 16);

            // A bog lies a little lower than the road, wherever the land is not too steep for it.
            float level = path - 0.55f + (Noise(x, z, 0.06f, 1190) - 0.5f) * 1.3f;
            h = Mathf.Lerp(h, level, form.Flat * free * (1 - Smooth(24, 42, d)) * (1 - Smooth(5, 13, Mathf.Abs(h - path))));
            // Banks rise beside the road, on one side here and on both there, so that it runs in a hollow.
            h += form.Bank * free * Smooth(0.36f, 0.62f, Noise(x, z, 0.019f, 1200)) * (1 - 0.55f * Smooth(14, 32, d)) * (0.75f + 0.5f * Noise(x, z, 0.09f, 1205));
            h += form.Knoll * free * Smooth(0.56f, 0.76f, Noise(x, z, 0.04f, 1210)) * Smooth(7, 16, d);
            // Dry channels wind through the woods.
            h -= form.Gully * free * (1 - Smooth(0.004f, 0.05f, Mathf.Abs(Noise(x, z, 0.017f, 1220) - 0.5f))) * Smooth(7, 13, d);
            return h + (Noise(x, z, 0.085f, 1230) - 0.5f) * form.Rough * 1.8f * free;
        }

        // ---------------------------------------------------------------- height

        static float VillageGround(float x, float z) => VillageBase + (Noise(x, z, 0.011f, 600) - 0.5f) * 9;

        static float CastleGround(float x, float z) => Mathf.Lerp(UpperWard, LowerWard, Smooth(6, 58, OutlineDistance(UpperOutline, x, z)));

        /// Wild land, before anything is built or carved.
        static float Natural(float x, float z)
        {
            float wx = x + (Noise(x, z, 0.006f, 1) - 0.5f) * 120, wz = z + (Noise(x, z, 0.006f, 2) - 0.5f) * 120;
            float sum = 0, weights = 0;
            for (int i = 0; i < Land.Length; i += 3)
            {
                float dx = Land[i] - wx, dz = Land[i + 1] - wz, d = dx * dx + dz * dz, w = Mathf.Exp(-d / 16000) + 0.0002f / (1 + d / 20000);
                sum += Land[i + 2] * w;
                weights += w;
            }
            float h = sum / weights;
            float rough = 0.35f + 0.65f * Smooth(0.35f, 0.7f, Noise(x, z, 0.004f, 3)); // Calm land here, broken land there.
            float hills = (Noise(wx, wz, 0.012f, 4) - 0.5f) * 44 + (Noise(wx, wz, 0.027f, 5) - 0.5f) * 20;
            float ridge = 1 - Mathf.Abs(Noise(wx, wz, 0.008f, 6) * 2 - 1);
            h += (hills + Mathf.Pow(ridge, 4) * 24 - 5) * rough + (Noise(x, z, 0.07f, 7) - 0.5f) * 5 * rough + (Noise(x, z, 0.18f, 8) - 0.5f) * 1.3f;
            // Broken mountains close the map.
            float edge = 1 - Smooth(12, 90 + 110 * Noise(x, z, 0.006f, 9), EdgeDistance(x, z));
            return h + edge * edge * (46 + 90 * Noise(x, z, 0.011f, 10) + 26 * Noise(x, z, 0.04f, 11));
        }

        /// Water height that the valley follows. Beside a waterfall it changes over a distance that grows away from the river,
        /// so the drop is a cliff at the water and breaks up into steep, uneven slopes further out.
        static float ValleyLevel(float x, float z, float nearest, float d)
        {
            x += (Noise(x, z, 0.06f, 800) - 0.5f) * 16; z += (Noise(x, z, 0.06f, 810) - 0.5f) * 16;
            float sum = 0, weights = 0;
            foreach (int i in AroundRiver[BucketOf(x, z)])
            {
                float dx = RiverPoints[i].x - x, dz = RiverPoints[i].z - z, q = dx * dx + dz * dz, edge = 1 - q / (ValleyReach * ValleyReach);
                if (edge <= 0) continue;
                float w = edge * edge / (q * q + 1);
                sum += RiverPoints[i].y * w;
                weights += w;
            }
            return weights > 0 ? Mathf.Lerp(sum / weights, nearest, Smooth(50, 85, d)) : nearest;
        }

        /// Land with river valleys, lake basins and the building ground of village and castle.
        static float Ground(float x, float z)
        {
            float h = Natural(x, z);
            float d = RiverDistance(x, z, out float water, out float half), side = 1 + 0.9f * Noise(x, z, 0.02f, 12); // Banks: steep here, gentle there.
            if (d < 200) water = Mathf.Lerp(water, ValleyLevel(x, z, water, d), Smooth(half * 0.9f, half * 1.6f, d));
            h = Mathf.Lerp(water + 1.4f, h, Smooth(half * 1.3f, half * 1.3f + (13 + 1.0f * Mathf.Abs(h - water)) * side, d));
            foreach (var lake in Lakes)
            {
                float shore = ShoreDistance(lake, x, z);
                if (shore < 130) h = Mathf.Lerp(lake.Centre.y + 1, h, Smooth(1, 16 + 1.3f * Mathf.Abs(h - lake.Centre.y), shore));
            }
            float village = VillageDistance(x, z);
            if (village < 90) { float g = VillageGround(x, z); h = Mathf.Lerp(g, h, Smooth(6, 26 + 1.5f * Mathf.Abs(h - g), village)); }
            float castle = CastleDistance(x, z);
            if (castle < 90) { float g = CastleGround(x, z); h = Mathf.Lerp(g, h, Smooth(7, 20 + 1.1f * Mathf.Abs(h - g), castle)); }
            foreach (var yard in Yards)
            {
                float away = Vector2.Distance(yard.At, new Vector2(x, z)) - yard.Radius;
                if (away < 90) h = Mathf.Lerp(yard.Height + (Noise(x, z, 0.03f, 1300) - 0.5f) * 0.7f, h, Smooth(0, 9 + 1.2f * Mathf.Abs(h - yard.Height), away));
            }
            return h;
        }

        /// Final ground height.
        public static float Height(float x, float z)
        {
            float h = Ground(x, z);
            float d = PathDistance(x, z, out _);
            if (d < PathReach)
            {
                // Weighted by closeness, so neighbouring bends at different heights blend without a seam.
                float sum = 0, weights = 0;
                foreach (int i in AroundPath[BucketOf(x, z)])
                {
                    float dx = Route[i].x - x, dz = Route[i].y - z, q = dx * dx + dz * dz;
                    if (q > PathReach * PathReach) continue;
                    float w = 1 / (q * q + 2);
                    sum += PathHeights[i] * w;
                    weights += w;
                }
                if (weights > 0)
                {
                    float path = sum / weights;
                    h = Shaped(x, z, Mathf.Lerp(path, h, Smooth(3.4f, Mathf.Min(PathReach - 4, 11 + 1.5f * Mathf.Abs(h - path)), d)), path, d);
                }
            }
            // Water beds are cut last, so they also pass under the bridges.
            float r = RiverDistance(x, z, out float water, out float half);
            if (r < half * 1.25f) h = Mathf.Lerp(water - 1.4f, h, Smooth(half * 0.75f, half * 1.25f, r));
            foreach (var lake in Lakes)
            {
                float shore = ShoreDistance(lake, x, z);
                if (shore < 2) h = Mathf.Lerp(lake.Centre.y - 2.5f, h, Smooth(-14, 2, shore));
            }
            return Mathf.Clamp(h, 0, Size.y);
        }
    }
}
