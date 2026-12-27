using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// The other roads of the kingdom, and the places where they end. Each way begins at its far end and joins another one on its way to the castle.
    static partial class WorldLayout
    {
        /// Points From..To of Route belong together; between two ways there is no road.
        public struct Way { public int From, To; }
        public static readonly List<Way> Ways = new List<Way>();
        /// For each Road the points it leads over, from the place to the throne.
        public static readonly int[][] Roads;

        /// The level ground where a road ends. Behind: from its middle to the side away from the road, where the main building stands.
        public class Yard { public Goal Goal; public Vector2 At; public float Radius, Lift, Height; }
        public static readonly List<Yard> Yards = new List<Yard>();
        public static Yard YardOf(Goal goal) => Yards.First(y => y.Goal == goal);

        /// Metres to the nearest yard, below 0 on it.
        public static float YardDistance(float x, float z)
        {
            float best = float.MaxValue;
            foreach (var yard in Yards) best = Mathf.Min(best, Vector2.Distance(yard.At, new Vector2(x, z)) - yard.Radius);
            return best;
        }

        // Where each way leads: x, z, from its far end to the point where it joins an earlier one.
        /// From the gate towards the south-east: the beginning of three roads.
        static readonly float[] StemControls = { 1484,1489, 1464,1492, 1448,1508, 1441,1530, 1445,1562 };
        /// Below the castle walls to the bridge, and down the eastern valley.
        static readonly float[] EastControls = { 1742,1192, 1772,1262, 1738,1330, 1800,1400, 1812,1468, 1776,1510, 1712,1522, 1640,1486, 1560,1508, 1515,1484, 1484,1489 };
        static readonly float[] OldKingControls =
        {
            560,506, 590,530, 650,560, 720,500, 660,420, 690,340, 780,400, 830,320, 730,250, 790,190, 900,220, 880,330, 920,430, 1010,470, 1090,400, 990,330, 1000,230, 1110,200, 1140,290, 1240,215, 1290,300, 1200,380, 1252,450, 1272,505,
            1310,548, 1385,545, 1430,605, 1400,690, 1440,770, 1530,800, 1520,890, 1430,900, 1390,980, 1440,1050, 1520,1050, 1572,1100, 1570,1160, 1537,1205, 1500,1262, 1512,1322, 1480,1380, 1482,1432, 1470,1468, 1450,1504
        };
        static readonly float[] AbbeyControls =
        {
            352,1222, 392,1262, 372,1335, 440,1392, 520,1352, 585,1420, 560,1500, 650,1540, 730,1470, 800,1410, 880,1440, 870,1530, 950,1570, 1030,1532, 1090,1524, 1150,1580, 1226,1536, 1256,1462, 1294,1452,
            1334,1488, 1366,1482, 1398,1501
        };
        static readonly float[] MineControls = { 1890,1000, 1850,1060, 1900,1130, 1852,1200, 1912,1270, 1868,1345, 1918,1420, 1880,1500, 1840,1535, 1800,1565, 1745,1560, 1690,1528, 1645,1488 };
        static readonly float[] FortControls = { 1730,165, 1684,174, 1640,186, 1610,218, 1620,258, 1658,278, 1692,304, 1711,350, 1772,395, 1815,450, 1768,515, 1846,585, 1812,660, 1722,690, 1752,780, 1862,818, 1838,905, 1748,925, 1700,1000, 1778,1065, 1770,1140, 1744,1190 };
        static readonly float[] HarbourControls =
        {
            1066,640, 1125,628, 1190,668, 1262,632, 1330,668, 1400,632, 1480,612, 1530,540, 1560,460, 1640,430, 1700,500, 1640,590, 1570,680, 1600,790, 1690,830, 1640,920, 1550,950, 1610,1040, 1690,1080, 1680,1150, 1738,1194
        };

        /// What the other roads pass through.
        static readonly (float x, float z, Biome biome)[] FarStretches =
        {
            // To the south-east, and down the eastern valley.
            (1500, 1492, Biome.Dead), (1570, 1505, Biome.Rocky), (1650, 1500, Biome.Dead), (1735, 1522, Biome.Rocky), (1809, 1478, Biome.Rocky), (1802, 1395, Biome.Burnt), (1741, 1345, Biome.Dead),
            (1764, 1274, Biome.Thicket), (1744, 1200, Biome.Ruined),
            // The avenue of the old kings: paving, statues and gardens that the forest has taken back.
            (600, 535, Biome.Broadleaf), (700, 500, Biome.Ruined), (660, 400, Biome.Meadow), (711, 346, Biome.Broadleaf), (781, 398, Biome.Ruined), (830, 329, Biome.Thicket), (764, 290, Biome.Ruined),
            (746, 226, Biome.Graves), (819, 183, Biome.Broadleaf), (897, 215, Biome.Ruined), (888, 294, Biome.Meadow), (891, 371, Biome.Broadleaf), (935, 447, Biome.Ruined), (1017, 480, Biome.Thicket),
            (1081, 421, Biome.Swamp), (1039, 364, Biome.Ruined), (980, 308, Biome.Dead), (1008, 227, Biome.Broadleaf), (1090, 200, Biome.Ruined), (1114, 257, Biome.Thicket), (1189, 270, Biome.Broadleaf),
            (1235, 216, Biome.Graves), (1288, 280, Biome.Ruined), (1237, 346, Biome.Meadow), (1213, 403, Biome.Ruined), (1261, 475, Biome.Broadleaf), (1302, 551, Biome.Ruined), (1379, 546, Biome.Rocky),
            (1398, 689, Biome.Ruined), (1435, 764, Biome.Thicket), (1509, 781, Biome.Broadleaf), (1536, 853, Biome.Ruined), (1485, 896, Biome.Graves), (1416, 919, Biome.Ruined), (1396, 997, Biome.Broadleaf),
            (1460, 1050, Biome.Ruined), (1547, 1063, Biome.Meadow), (1575, 1137, Biome.Ruined), (1507, 1296, Biome.Ruined), (1481, 1377, Biome.Broadleaf), (1472, 1464, Biome.Ruined),
            // The pilgrims' road: pines, graves, and now and then a wide view.
            (1327, 1503, Biome.Pine), (1269, 1457, Biome.Graves), (1227, 1532, Biome.Pine), (1160, 1580, Biome.Meadow), (1093, 1526, Biome.Rocky), (1011, 1548, Biome.Pine), (924, 1566, Biome.Graves),
            (869, 1507, Biome.Pine), (862, 1424, Biome.Broadleaf), (776, 1421, Biome.Pine), (713, 1485, Biome.Meadow), (652, 1542, Biome.Graves), (572, 1509, Biome.Pine), (581, 1431, Biome.Rocky),
            (533, 1369, Biome.Pine), (477, 1369, Biome.Broadleaf), (401, 1372, Biome.Graves), (383, 1294, Biome.Pine), (352, 1222, Biome.Graves),
            // The miners' gorge: stone, and forests burnt for their furnaces.
            (1745, 1558, Biome.Rocky), (1828, 1546, Biome.Rocky), (1892, 1488, Biome.Burnt), (1914, 1407, Biome.Burnt), (1870, 1337, Biome.Rocky), (1902, 1266, Biome.Dead), (1846, 1199, Biome.Rocky),
            (1901, 1138, Biome.Burnt), (1853, 1076, Biome.Rocky), (1890, 1000, Biome.Rocky),
            // The old war road: burnt, cut down, and grown over again.
            (1771, 1125, Biome.Dead), (1758, 1048, Biome.Burnt), (1694, 1004, Biome.Dead), (1734, 927, Biome.Ruined), (1819, 919, Biome.Broadleaf), (1854, 851, Biome.Dead), (1818, 795, Biome.Ruined),
            (1737, 788, Biome.Burnt), (1718, 709, Biome.Pine), (1772, 678, Biome.Dead), (1839, 624, Biome.Ruined), (1813, 549, Biome.Meadow), (1781, 494, Biome.Dead), (1789, 425, Biome.Burnt),
            (1726, 367, Biome.Meadow), (1686, 288, Biome.Swamp), (1664, 220, Biome.Dead), (1730, 165, Biome.Ruined),
            // The reed road: from one swamp to the next.
            (1721, 1180, Biome.Thicket), (1678, 1117, Biome.Swamp), (1645, 1055, Biome.Pine), (1577, 1005, Biome.Swamp), (1564, 936, Biome.Thicket), (1647, 911, Biome.Meadow), (1694, 839, Biome.Swamp),
            (1617, 806, Biome.Dead), (1575, 730, Biome.Swamp), (1590, 648, Biome.Thicket), (1648, 583, Biome.Meadow), (1696, 513, Biome.Swamp), (1655, 446, Biome.Pine), (1577, 445, Biome.Swamp),
            (1538, 518, Biome.Thicket), (1515, 599, Biome.Swamp), (1431, 625, Biome.Broadleaf), (1350, 660, Biome.Swamp), (1286, 635, Biome.Meadow), (1222, 651, Biome.Swamp), (1150, 645, Biome.Thicket),
            (1066, 640, Biome.Swamp)
        };
        /// Built places beside them: x, z.
        static readonly float[] FarBuilt = new float[0];

        /// Fog along the other roads: thick in swamps and graveyards, thin where the land is open or burnt. Clear enough in the yards.
        public static IEnumerable<Vector4> FarFog()
        {
            float Thickness(Biome biome)
            {
                switch (biome)
                {
                    case Biome.Swamp: return 2.1f;
                    case Biome.Graves: return 1.9f;
                    case Biome.Thicket: return 1.6f;
                    case Biome.Pine: return 1.35f;
                    case Biome.Broadleaf: return 1.1f;
                    case Biome.Ruined: return 0.85f;
                    default: return 0.68f;
                }
            }
            foreach (var s in FarStretches)
                if (YardDistance(s.x, s.z) > 10) yield return new Vector4(s.x, s.z, 48 + 24 * Noise(s.x, s.z, 0.02f, 1310), Thickness(s.biome) * (0.8f + 0.4f * Noise(s.x, s.z, 0.03f, 1320)));
            foreach (var yard in Yards) yield return new Vector4(yard.At.x, yard.At.y, 75, 0.66f);
        }

        static void AddWays(List<float> heights)
        {
            void Place(Goal goal, float[] controls, float radius, float lift)
            {
                var yard = new Yard { Goal = goal, At = Vector2.MoveTowards(new Vector2(controls[0], controls[1]), new Vector2(controls[2], controls[3]), 13), Radius = radius, Lift = lift };
                float sum = 0;
                for (int i = 0; i < 9; i++) sum += Ground(yard.At.x + (i % 3 - 1) * radius * 0.7f, yard.At.y + (i / 3 - 1) * radius * 0.7f) / 9;
                yard.Height = sum + lift;
                Yards.Add(yard);
            }
            Place(Goal.Abbey, AbbeyControls, 24, 0);
            Place(Goal.Mine, MineControls, 23, 0);
            Place(Goal.Fort, FortControls, 25, 0);
            Place(Goal.Harbour, HarbourControls, 22, 0);
            YardOf(Goal.Harbour).Height = Lakes[0].Centre.y + 1.5f; // boats need water beside the jetty
            foreach (var controls in new[] { StemControls, EastControls, OldKingControls, AbbeyControls, MineControls, FortControls, HarbourControls }) AddWay(controls, heights);
        }

        /// Bends a way like a real trail and adds it. Near the roads that are there already it keeps to their height, so that junctions and crossings are level.
        static void AddWay(float[] controls, List<float> heights)
        {
            int from = Route.Count;
            float Away(Vector2 p, out int near)
            {
                float best = float.MaxValue;
                near = 0;
                for (int i = 0; i < from; i++) { float d = (Route[i] - p).sqrMagnitude; if (d < best) { best = d; near = i; } }
                return Mathf.Sqrt(best);
            }
            // Its ends lie exactly on the roads it meets.
            controls = (float[])controls.Clone();
            foreach (int end in new[] { 0, controls.Length - 2 })
                if (Away(new Vector2(controls[end], controls[end + 1]), out int meets) < 30) (controls[end], controls[end + 1]) = (Route[meets].x, Route[meets].y);
            var points = Wander(Curve(controls, 2, 2), p =>
            {
                float free = Smooth(14, 60, Away(p, out _));
                foreach (var yard in Yards) free *= Smooth(yard.Radius + 4, yard.Radius + 50, Vector2.Distance(yard.At, p));
                return free;
            });
            var held = new List<(int, int, float)>();
            var raw = new float[points.Count];
            for (int i = 0; i < raw.Length; i++)
            {
                raw[i] = Ground(points[i].x, points[i].y);
                if (Away(points[i], out int near) < 13) held.Add((i, i, heights[near]));
                foreach (var yard in Yards) if (Vector2.Distance(yard.At, points[i]) < yard.Radius) held.Add((i, i, yard.Height));
            }
            Route.AddRange(points);
            Ways.Add(new Way { From = from, To = Route.Count - 1 });
            heights.AddRange(Levelled(Evened(raw), held, from));
        }

        /// The way a point belongs to.
        public static Way WayOf(int point)
        {
            foreach (var way in Ways) if (point <= way.To) return way;
            return Ways[Ways.Count - 1];
        }

        static int[][] AllRoads()
        {
            // Follows a way from a point to its end, then goes on along the one it joins.
            int[] Follow(int start)
            {
                var all = new List<int>();
                for (int at = start; ;)
                {
                    var way = WayOf(at);
                    for (int i = at; i <= way.To; i++) all.Add(i);
                    if (way.From == 0) return all.ToArray();
                    at = Joins(way.To, way.From);
                }
            }
            // The next point of an earlier way that lies ahead.
            int Joins(int end, int before)
            {
                int best = 0;
                for (int i = 1; i < before; i++) if ((Route[i] - Route[end]).sqrMagnitude < (Route[best] - Route[end]).sqrMagnitude) best = i;
                return Mathf.Min(best + 1, WayOf(best).To);
            }
            var roads = new int[6][];
            roads[(int)Road.Forest] = Follow(0);
            var old = Ways[3];
            int leaves = Joins(old.From, old.From) - 1;
            roads[(int)Road.OldKing] = Enumerable.Range(0, leaves).Concat(Follow(old.From)).ToArray();
            roads[(int)Road.Abbey] = Follow(Ways[4].From);
            roads[(int)Road.Mine] = Follow(Ways[5].From);
            roads[(int)Road.Fort] = Follow(Ways[6].From);
            roads[(int)Road.Harbour] = Follow(Ways[7].From);
            return roads;
        }

        static List<int> open;
        /// All points of Route that lead through the wild, outside of walls and yards.
        public static List<int> Open => open ??= Enumerable.Range(0, Route.Count).Where(i => VillageDistance(Route[i].x, Route[i].y) > 12 && CastleDistance(Route[i].x, Route[i].y) > 14 && YardDistance(Route[i].x, Route[i].y) > 5).ToList();
        /// How much more road there is than the Forest road alone. Whatever is strewn along the roads needs so much more.
        public static float Longer => Open.Count / (float)Open.Count(i => i < Main);
        /// More of something, a little thinner than along one road.
        public static int More(int along) => Mathf.RoundToInt(along * (1 + (Longer - 1) * 0.85f));
        /// A random point of all roads in the wild.
        public static int AnyPoint() => Open[Random.Range(0, Open.Count)];

        /// Which roads lead over each point of Route, as a mask: bit n for Road n.
        public static int[] RoadsAt()
        {
            var masks = new int[Route.Count];
            for (int r = 0; r < Roads.Length; r++) foreach (int i in Roads[r]) masks[i] |= 1 << r;
            return masks;
        }
    }
}
