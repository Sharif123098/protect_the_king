using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// All bridges, and the places along the first half of the wild path: some on the road, some hidden in the forest.
    static class LandmarkBuilderA
    {
        const string Nature = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Nature/";
        const string Rock = "EA_Swamp_Stones_02a_PRE", Slab = "Miscellaneous/granite_panel", Stump = "Miscellaneous/trunk";
        // Thin square columns that Bar stretches to any length.
        const string Grey = "Columns/wood_column.001", Pale = "Columns/wood_column.002", Dark = "Columns/wood_column.003", Stone = "Columns/Stone/stone_column.001";
        const string Deck = "Miscellaneous/Bridges/wood_bridge.001";
        const float Cull = 0.035f;

        public static void Build(Transform parent)
        {
            Random.InitState(9127);
            var bridges = Kit.Group("Bridges", parent);
            for (int i = 0; i < Bridges.Count; i++) BuildBridge(bridges, Bridges[i], i);

            // Two leaning cloth screens. The ridge runs along x, open at both ends.
            var tent = Kit.Module("LandA_Tent", root =>
            {
                Kit.Put("Miscellaneous/Windbreaks/windbreak_expensive", root, new Vector3(0, 0, 1.15f)).rotation = Quaternion.Euler(-30, 0, 0);
                Kit.Put("Miscellaneous/Windbreaks/windbreak_expensive.002", root, new Vector3(0, 0, -1.15f)).rotation = Quaternion.Euler(-30, 180, 0);
                Kit.Put("Miscellaneous/carpet", root, Vector3.up * 0.03f, 90, 0.5f);
            }, true, 0.03f);

            var places = Kit.Group("Places A", parent);
            MerchantWagon(places);
            Woodcutter(places);
            Lookout(places);
            HuntersHut(places);
            Cages(places);
            TollGate(places);
            LeaningTower(places);
            TornCamp(places, tent);
            SunkenCircle(places);
            HermitsHut(places);
            OldArch(places);
            WishingWell(places);
            LakeShrine(places);
        }

        // ---------------------------------------------------------------- tools

        static Vector2 RightOf(Vector2 direction) => new Vector2(direction.y, -direction.x);
        /// Yaw that turns local +z to a direction.
        static float Yaw(Vector2 direction) => Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        /// Yaw that turns local +x to a direction (lamp heads, fences).
        static float YawX(Vector2 direction) => Yaw(direction) - 90;
        static Vector3 Flat(Vector2 v) => new Vector3(v.x, 0, v.y);

        /// A beam from a to b: w wide, h thick (measured towards "up").
        static Transform Bar(Transform parent, string piece, Vector3 a, Vector3 b, float w, float h, Vector3? up = null)
        {
            var size = piece == Stone ? new Vector3(0.68f, 4.81f, 0.61f) : new Vector3(0.42f, 3.6f, 0.42f);
            Vector3 along = b - a, normal = Vector3.ProjectOnPlane(up ?? Vector3.up, along);
            if (normal.sqrMagnitude < 0.01f) normal = Vector3.ProjectOnPlane(Vector3.forward, along);
            var t = Kit.Put(piece, parent, a);
            t.rotation = Quaternion.LookRotation(normal.normalized, along.normalized);
            t.localScale = Vector3.Scale(t.localScale, new Vector3(w / size.x, along.magnitude / size.y, h / size.z));
            return t;
        }

        /// A plank floor from a to b, walkable on top.
        static Transform Planks(Transform parent, Vector3 a, Vector3 b, float width, float thickness = 0.4f)
        {
            var t = Kit.Put(Deck, parent, a);
            t.rotation = Quaternion.LookRotation(b - a);
            t.localScale = Vector3.Scale(t.localScale, new Vector3(width / 5.26f, thickness, Vector3.Distance(a, b) / 8));
            return t;
        }

        /// A place in the forest. Its own coordinates: +z points to the path, +x to the right of that.
        class Site
        {
            public Transform Props, Lights;
            public Vector2 Centre;
            public float Facing, PathHeight;

            public Vector2 Spot(float x, float z)
            {
                float a = Facing * Mathf.Deg2Rad;
                return Centre + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * x + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * z;
            }

            /// Standing on the ground.
            public Vector3 At(float x, float z, float lift = 0) { var p = Spot(x, z); return new Vector3(p.x, Kit.GroundAt(p.x, p.y) + lift, p.y); }
            /// At a fixed height above the sea.
            public Vector3 Level(float x, float z, float y) { var p = Spot(x, z); return new Vector3(p.x, y, p.y); }

            public Transform Add(string piece, float x, float z, float yaw = 0, float scale = 1, float lift = 0) => Kit.Put(piece, Props, At(x, z, lift), Facing + yaw, scale);

            /// Rocks, roots and trees of the nature pack, keeping only their most detailed version.
            public void AddNature(string piece, float x, float z, float yaw, float scale, float lift = 0)
            {
                var lods = Add(Nature + piece, x, z, yaw, scale, lift).GetComponentInChildren<LODGroup>().GetLODs();
                foreach (var r in lods.Skip(1).SelectMany(l => l.renderers))
                    if (r != null && !lods[0].renderers.Contains(r)) Object.DestroyImmediate(r.GetComponent<MeshFilter>());
            }

            public Site Clear(float x, float z, float radius)
            {
                var p = Spot(x, z);
                Kit.Clearings.Add(new Vector3(p.x, p.y, radius));
                return this;
            }

            /// A narrow winding way with odd things beside it. Anything closer than 3 m to the path is left out.
            public void Trail(float x0, float z0, float x1, float z1, float scale, params string[] pieces)
            {
                Vector2 a = new Vector2(x0, z0), b = new Vector2(x1, z1), side = RightOf((b - a).normalized);
                float length = Vector2.Distance(a, b), seed = x0 * 7 + z0 * 3 + Centre.x;
                for (float d = 0, next = 1.5f; d < length; d += 1.8f)
                {
                    var p = Vector2.Lerp(a, b, d / length) + side * ((Noise(d, seed, 0.13f) - 0.5f) * 7 * Mathf.Sin(d / length * Mathf.PI));
                    Clear(p.x, p.y, Random.Range(1.5f, 2.3f));
                    if (d < next) continue;
                    next = d + Random.Range(1.5f, 6.5f);
                    var q = p + side * (Random.Range(1.1f, 1.8f) * (Random.value < 0.65f ? 1 : -1));
                    var w = Spot(q.x, q.y);
                    if (PathDistance(w.x, w.y, out _) < 3) continue;
                    Add(pieces[Random.Range(0, pieces.Length)], q.x, q.y, Random.Range(0, 360), scale * Random.Range(0.6f, 1.25f), -0.08f).Rotate(Random.Range(-14, 14), 0, Random.Range(-14, 14));
                }
            }

            public void Finish(string name) => Kit.Merge(Props, "LandA_" + name, true, Cull);
        }

        /// Beside the path point nearest to x, z. Side is the distance from the path centre: right of the walking direction is positive.
        /// Height is measured from the path there; without it the ground is levelled at its own average; radius 0 leaves it as it is.
        static Site MakeSite(string name, Transform parent, float x, float z, float side, float radius, float blend, float height = float.NaN)
        {
            int i = NearestIndex(new Vector2(x, z));
            var right = RightOf(PathDirection(i));
            var c = Route[i] + right * side;
            if (radius > 0) Kit.Flatten(c, radius, blend, height + PathHeights[i]);
            var place = Kit.Group(name, parent);
            return new Site
            {
                Centre = c, Facing = Yaw(-right * Mathf.Sign(side)), PathHeight = PathHeights[i],
                Props = Kit.Group("Props", place, new Vector3(c.x, Kit.GroundAt(c.x, c.y), c.y)), Lights = Kit.Group("Lights", place)
            };
        }

        // ---------------------------------------------------------------- bridges

        /// The point some metres further along the path (or back, below 0), and the direction there.
        static Vector2 Along(int index, float metres, out Vector2 direction)
        {
            int step = metres < 0 ? -1 : 1, i = index;
            float left = Mathf.Abs(metres);
            var way = WayOf(index);
            while (i + step > way.From && i + step < way.To && Vector2.Distance(Route[i], Route[i + step]) < left) { left -= Vector2.Distance(Route[i], Route[i + step]); i += step; }
            direction = PathDirection(i);
            return Vector2.MoveTowards(Route[i], Route[i + step], left);
        }

        static void BuildBridge(Transform parent, Bridge b, int number)
        {
            // From firm ground to firm ground, plus 1.5 m of overlap. The path is level there.
            float Bank(int sign)
            {
                float s = b.HalfSpan;
                bool Firm()
                {
                    var p = Along(b.RouteIndex, s * sign, out var d);
                    return new[] { -2f, 0, 2 }.All(o => Kit.GroundAt(p.x + d.y * o, p.y - d.x * o) > b.Deck - 0.08f);
                }
                while (s < b.HalfSpan + 2.3f && !Firm()) s += 0.4f;
                return (s + 1.5f) * sign;
            }
            float from = Bank(-1), to = Bank(1);
            // s metres along the path, side metres to the right, up metres above the deck.
            Vector3 P(float s, float side, float up) { var p = Along(b.RouteIndex, s, out var d) + RightOf(d) * side; return new Vector3(p.x, b.Deck + up, p.y); }
            float Bed(Vector3 p) => Kit.GroundAt(p.x, p.z) - 1.2f;

            var place = Kit.Group("Bridge " + (number + 1), parent, P(0, 0, 0));
            var deck = Kit.Group("Deck", place, P(0, 0, 0));
            int style = number % 3;
            int sections = Mathf.CeilToInt((to - from) / 4);
            float part = (to - from) / sections;

            if (style != 1)
                for (int k = 0; k < sections; k++)
                {
                    // Sections overlap a little, so the outside of a bend has no gap.
                    Vector3 a = P(from + k * part, 0, k % 2 * 0.008f - 0.005f), c = P(from + (k + 1) * part, 0, k % 2 * 0.008f - 0.005f), d = (c - a).normalized * 0.2f;
                    Planks(deck, a - d, c + d, style == 2 ? 6.3f : 5.3f, 1);
                    if (style == 0)
                        foreach (float side in new[] { -1.8f, 1.9f }) Bar(deck, Dark, P(from + k * part, side, -0.55f), P(from + (k + 1) * part, side, -0.55f), 0.32f, 0.36f);
                }

            if (style == 0) SturdyRails();
            else if (style == 1) CrookedDeck();
            else StonePiers();
            Kit.Merge(deck, "LandA_Bridge" + (number + 1), true, 0.03f);

            for (float s = from; s <= to; s += 5) { var p = P(s, 0, 0); Kit.Clearings.Add(new Vector3(p.x, p.z, 5)); }
            // One lamp, at a different end each time.
            var foot = P(number % 2 == 0 ? from - 0.5f : to + 0.7f, number == 1 ? -3.3f : 3.5f, 0);
            Along(b.RouteIndex, from, out var way);
            foot.y = Kit.GroundAt(foot.x, foot.z);
            Kit.Lamp(place, foot, YawX(RightOf(way) * (number == 1 ? 1 : -1)));

            // Heavy posts every few metres with cross braces, and closed railings.
            void SturdyRails()
            {
                foreach (float side in new[] { -2.5f, 2.5f })
                    for (float s = from + 0.8f; s + 1.5f < to; s += 1.47f)
                    {
                        Vector3 a = P(s, side, 0), c = P(s + 1.5f, side, 0);
                        Kit.Put("Fences/Small/fence.003", deck, a, YawX(new Vector2(c.x - a.x, c.z - a.z)));
                    }
                for (float s = -b.HalfSpan + 1.5f; s < b.HalfSpan; s += 4.6f)
                {
                    Vector3 l = P(s, -2.2f, -0.35f), r = P(s, 2.2f, -0.35f);
                    foreach (var top in new[] { l, r }) Bar(deck, Dark, new Vector3(top.x, Bed(top), top.z), top, 0.46f, 0.46f);
                    Bar(deck, Dark, P(s, -2.9f, -0.8f), P(s, 2.9f, -0.8f), 0.34f, 0.34f);
                    Bar(deck, Dark, l + Vector3.down * 2.6f, r + Vector3.down * 0.7f, 0.2f, 0.2f);
                }
            }

            // Every plank lies a little differently. The middle 3 m are always whole.
            void CrookedDeck()
            {
                for (float s = from; s < to; s += 0.4f)
                {
                    float left = -Random.Range(2.25f, 2.75f), right = Random.Range(2.25f, 2.75f), up = Random.Range(-0.065f, -0.035f), skew = Random.Range(-0.05f, 0.05f);
                    bool inside = s > from + 3 && s < to - 3;
                    if (inside && Random.value < 0.13f) left = -Random.Range(1.5f, 1.8f);
                    else if (inside && Random.value < 0.12f)
                    {
                        right = Random.Range(1.5f, 1.8f);
                        if (Random.value < 0.6f) Bar(deck, Pale, P(s, right + 0.1f, -0.2f), P(s + 0.2f, right + 0.6f, -1.3f), 0.3f, 0.07f); // the broken end hangs down
                    }
                    Bar(deck, Random.value < 0.25f ? Pale : Grey, P(s - skew, left, up), P(s + skew, right, up + Random.Range(-0.015f, 0.015f)), 0.37f, 0.14f);
                }
                foreach (float side in new[] { -1.4f, 0.1f, 1.3f })
                    for (int k = 0; k < sections; k++) Bar(deck, Dark, P(from + k * part, side, -0.32f), P(from + (k + 1) * part + 0.2f, side, -0.32f), 0.26f, 0.3f);
                for (float s = -b.HalfSpan + 1; s < b.HalfSpan; s += Random.Range(3.1f, 5.2f))
                    foreach (float side in new[] { -1.9f, 1.9f })
                    {
                        Vector3 top = P(s + Random.Range(-0.3f, 0.3f), side, -0.2f), low = P(s, side * Random.Range(1.05f, 1.5f), 0);
                        low.y = Bed(low);
                        Bar(deck, Grey, low, top, 0.34f, 0.34f);
                    }
                foreach (float side in new[] { -2.45f, 2.45f })
                {
                    Vector3 before = Vector3.zero;
                    for (float s = from + 0.6f; s < to; s += Random.Range(1.6f, 2.6f))
                    {
                        Vector3 low = P(s, side, -0.35f), top = P(s + Random.Range(-0.2f, 0.2f), side + Random.Range(0, 0.25f) * Mathf.Sign(side), Random.Range(0.75f, 1.15f));
                        Bar(deck, Grey, low, top, 0.14f, 0.14f);
                        if (before != Vector3.zero && Random.value < 0.58f)
                        {
                            Bar(deck, Pale, before + Vector3.down * 0.1f, top + Vector3.down * Random.Range(0.08f, 0.4f), 0.07f, 0.12f);
                            if (Random.value < 0.5f) Bar(deck, Grey, before + Vector3.down * 0.55f, top + Vector3.down * 0.55f, 0.06f, 0.1f);
                        }
                        before = top;
                    }
                }
            }

            // Thick piers standing in the river, and low parapets that have lost some stones.
            void StonePiers()
            {
                foreach (float at in new[] { -0.62f, -0.05f, 0.58f })
                {
                    var top = P(b.HalfSpan * at, 0, -0.34f);
                    Along(b.RouteIndex, b.HalfSpan * at, out var d);
                    var pier = Kit.Put("Miscellaneous/Bridges/stone_bridge_column", deck, top, Yaw(d));
                    pier.localScale = Vector3.Scale(pier.localScale, new Vector3(1.62f, 1, 0.66f));
                }
                foreach (float side in new[] { -2.8f, 2.8f })
                    for (int k = 0; k < sections; k++)
                    {
                        Vector3 a = P(from + k * part, side, 0), c = P(from + (k + 1) * part, side, 0), along = (c - a).normalized;
                        float height = Random.value < 0.25f ? 0.35f : Random.Range(0.82f, 0.98f);
                        Kit.Straight("Castle walls/Short/wall_short.002", deck, (a + c) / 2 + Vector3.up * (height - 2), along, (Vector3.Distance(a, c) + 0.12f) / 6);
                    }
            }
        }

        // ---------------------------------------------------------------- places, in walking order

        /// Right beside the road, just after the village: a merchant who did not get far.
        static void MerchantWagon(Transform parent)
        {
            var s = MakeSite("Merchant Wagon", parent, 576, 540, -6.6f, 4, 4, 0);
            s.Clear(0, 0, 4).Clear(3.4f, 1.6f, 2.6f).Clear(-3.2f, -1.6f, 2.3f);
            s.Add("Miscellaneous/wagon", 0.6f, -0.4f, 68, 1.55f, 1.2f).Rotate(0, 0, 97);
            s.Add("Miscellaneous/Windbreaks/windbreak.002", 2.5f, -1.8f, 24, 1.1f, 0.12f).Rotate(78, 0, 0); // torn cover
            s.Add("Miscellaneous/Boxes/box.004", -1.9f, 1, 22);
            s.Add("Miscellaneous/Boxes/box.001", 3.6f, 1.3f, 50, 0.85f, 0.25f).Rotate(0, 0, 38);
            s.Add("Miscellaneous/Barrels/barrel.001", -3.4f, -1.2f, 35, 1, 0.55f).Rotate(90, 0, 0);
            s.Add("Miscellaneous/Barrels/barrel", 5.2f, 10.8f, 110, 0.95f, 0.52f).Rotate(90, 0, 0); // rolled over the road
            s.Add("Miscellaneous/bag", 1.8f, 2.1f, 15, 1, 0.22f).Rotate(80, 0, 0);
            s.Add("Miscellaneous/spice_bag", -1.1f, 2.4f, 70);
            s.Add("Storage/chest", -0.4f, -2.9f, 150);
            s.Add("Miscellaneous/basket", 4.3f, 2.9f, 0, 1, 0.3f).Rotate(95, 0, 20);
            s.Add("Miscellaneous/Vases/vase.001", 3.2f, 2.9f, 0, 0.8f, 0.2f).Rotate(88, 40, 0);
            Kit.Flame(s.Props, s.At(-0.9f, 1.8f, 0.2f), 0.13f); // the lantern still burns in the dirt
            Kit.PointLight(s.Lights, s.At(-0.9f, 1.9f, 0.7f), 11, 7);
            s.Finish("MerchantWagon");
        }

        /// Behind the first trees. Old stumps lead to it.
        static void Woodcutter(Transform parent)
        {
            var s = MakeSite("Woodcutter Camp", parent, 537, 584, 27, 8.5f, 7);
            s.Clear(-1, -3, 7.5f).Clear(5.5f, 2, 5).Clear(-6.5f, 3, 4.4f).Clear(2, 6, 3.5f);
            // Log pile, partly rolled down.
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < 3 - row; k++)
                    s.Add("Miscellaneous/tree", -1 + (row + k) % 2 * 0.6f, -7 + k + row * 0.5f, 3, 1, 0.45f + row * 0.86f);
            s.Add("Miscellaneous/tree", 1.6f, -2.9f, 21, 0.9f, 0.4f);
            s.Add("Miscellaneous/sawing_wood", 3.4f, 1.3f, 38);
            s.Add("Miscellaneous/firewood", -5.8f, 0.2f, 74);
            s.Add("Miscellaneous/firewood_no_support", -4.1f, 3, 130);
            s.Add("Miscellaneous/Pile of planks/pile_of_planks.001", 7, -1, 12);
            s.Add("Miscellaneous/Pile of planks/pile_of_planks", 7.1f, -1.1f, 19, 1, 0.22f);
            // Lean-to with a bed.
            s.Add("Miscellaneous/Windbreaks/windbreak.003", -7.5f, 4.6f, -60).Rotate(-32, 0, 0);
            s.Add("Miscellaneous/carpet", -6.6f, 4.9f, 28, 0.45f, 0.03f);
            Bar(s.Props, Dark, s.At(-1.6f, 1.2f, 0.75f), s.At(-1.2f, 1.3f, 1.55f), 0.07f, 0.07f); // axe handle
            s.Add(Stump, -1.6f, 1.2f, 0, 1.1f, -0.08f);
            foreach (var p in new[] { new Vector2(0.6f, 5.4f), new Vector2(6.2f, 5.6f), new Vector2(9, 2.2f), new Vector2(3.9f, 7.6f) })
                s.Add(Stump, p.x, p.y, Random.Range(0, 360), Random.Range(0.7f, 1.35f), -0.12f);
            Kit.Torch(s.Lights, s.At(0.9f, 3.1f));
            s.Trail(2, 8, -3, 27, 0.6f, Stump);
            s.Finish("Woodcutter");
        }

        /// A platform on the hill above the bend; its torch is seen from far below.
        static void Lookout(Transform parent)
        {
            var s = MakeSite("Lookout", parent, 403, 790, -21, 6.5f, 6);
            s.Clear(0, 0, 5).Clear(6.5f, -0.6f, 4).Clear(-1, 6, 4).Clear(0.5f, 11, 3.2f); // open towards the valley
            const float high = 3.3f;
            float y = s.At(0, 0).y + high;
            Kit.Flatten(s.Spot(7.5f, -0.7f), 3.5f, 4, y - high); // the foot of the ramp
            Kit.Put("Platforms/platform.005", s.Props, s.Level(0, -2, y - 0.09f), s.Facing);
            foreach (var p in new[] { new Vector2(-2.7f, -1.7f), new Vector2(2.7f, -1.7f), new Vector2(-2.7f, 1.7f), new Vector2(2.7f, 1.7f) })
            {
                bool front = p.x < 0;
                Bar(s.Props, Dark, s.At(p.x * 1.08f, p.y * 1.1f, -0.8f), s.Level(p.x, p.y, y + (front ? 2.5f : -0.1f)), 0.3f, 0.3f);
            }
            Bar(s.Props, Dark, s.At(-2.9f, -1.8f, 0.4f), s.Level(2.7f, -1.7f, y - 0.4f), 0.16f, 0.16f);
            Bar(s.Props, Dark, s.At(2.9f, 1.8f, 0.4f), s.Level(-2.7f, 1.7f, y - 0.4f), 0.16f, 0.16f);
            // Rails on three sides, one broken; a small roof over the watchman's corner.
            for (int k = 0; k < 4; k++) Kit.Put(k == 2 ? "Fences/Small/fence_half.001" : "Fences/Small/fence.003", s.Props, s.Level(-2.9f + k * 1.47f, 1.9f, y), s.Facing);
            for (int k = 0; k < 4; k++) if (k != 3) Kit.Put("Fences/Small/fence.003", s.Props, s.Level(-2.9f + k * 1.47f, -1.9f, y), s.Facing);
            for (int k = 0; k < 2; k++) Kit.Put("Fences/Small/fence.003", s.Props, s.Level(-2.95f, -1.4f + k * 1.47f, y), s.Facing - 90);
            foreach (float z in new[] { -1.5f, 1.5f }) Bar(s.Props, Grey, s.Level(-0.7f, z, y), s.Level(-0.75f, z, y + 2.7f), 0.13f, 0.13f);
            var roof = Kit.Put("Miscellaneous/Pile of planks/pile_of_planks.002", s.Props, s.Level(-2.1f, 0, y + 2.45f), s.Facing, 1.35f);
            roof.Rotate(0, 0, 9);
            // The ramp is gentle enough to walk up.
            Planks(s.Props, s.At(9.6f, -0.9f, -0.1f), s.Level(2.9f, -0.5f, y - 0.02f), 1.5f, 0.3f);
            s.Add("Miscellaneous/firewood", 0.6f, -0.6f, 20);
            s.Add("Miscellaneous/Barrels/barrel.003", -1.6f, 0.7f);
            s.Add("Miscellaneous/half_tree", 5.5f, 4, 100, 0.9f, 0.3f);
            Kit.Put("Chairs/chair", s.Props, s.Level(-1.6f, 0.6f, y), s.Facing + 20);
            Kit.Put("Miscellaneous/bucket", s.Props, s.Level(-2.2f, -1, y));
            Kit.Torch(s.Lights, s.Level(2.4f, 1.6f, y));
            s.Finish("Lookout");
        }

        /// The path runs around this knoll. The hut looks down on both sides of the bend.
        static void HuntersHut(Transform parent)
        {
            var s = MakeSite("Hunters Hut", parent, 620, 801, 19.5f, 8.5f, 7);
            s.Clear(-2.5f, -1.5f, 7.2f).Clear(4.5f, -1.5f, 6.4f).Clear(6.5f, 4, 4).Clear(-6, 4, 3);
            Kit.Place(Kit.MergedPrefab("Houses/House.001", "LandA_Hut"), s.Props.parent, s.At(-0.8f, -2, 0.05f), s.Facing);
            Kit.PointLight(s.Lights, s.At(-0.8f, -2, 1.9f), 9, 8); // light in the windows
            s.Add("Miscellaneous/rack_for_weapons", -4.6f, 3.8f, 22);
            s.Add("Miscellaneous/cage", -7.4f, 2.4f, 35, 1.2f);
            s.Add("Miscellaneous/firewood", 8.2f, -1.7f, 84);
            s.Add("Miscellaneous/Barrels/barrel.004", 5.6f, 2.9f);
            s.Add("Chairs/Benches/bench", 4.4f, 6, -28);
            s.Add(Stump, 2.2f, 6.6f, 0, 0.75f);
            // Skins drying in the wind.
            s.Add("Miscellaneous/Windbreaks/windbreak.002", -2.4f, 6.3f, -14, 0.8f);
            s.Add("Fences/Small/fence.001", 7.4f, 4.6f, -52);
            s.Add("Fences/Small/fence_half.000", 8.4f, 5.8f, -40, 1, -0.1f).Rotate(9, 0, 0);
            Kit.Torch(s.Lights, s.At(6.7f, 3.6f));
            s.Trail(3, 8.5f, 6, 18, 0.45f, Slab, Slab, Stump);
            s.Finish("HutYard");
        }

        /// A fork in the road. One way only leads to more cages.
        static void Cages(Transform parent)
        {
            var s = MakeSite("Hanging Cages", parent, 668, 714, -8.4f, 3.6f, 4, 0);
            s.Clear(0, 0, 3.8f).Clear(3, 2.6f, 2.8f).Clear(-2.6f, 15, 2.6f);
            // The post's arm reaches 3.2 m out along local z, at about 5.6 m.
            void Gallows(float x, float z, float yaw, float sunk, float bottom, float size, string post)
            {
                Vector3 foot = s.At(x, z, -sunk), arm = Quaternion.Euler(0, s.Facing + yaw, 0) * Vector3.forward;
                Kit.Put(post, s.Props, foot, s.Facing + yaw);
                Vector3 low = foot + arm * 2.85f + Vector3.up * (sunk + bottom);
                Kit.Put("Miscellaneous/cage", s.Props, low, s.Facing + yaw + 25, size).Rotate(4, 0, -5);
                Bar(s.Props, Dark, low + Vector3.up * 0.8f * size, foot + arm * 2.85f + Vector3.up * 5.5f, 0.05f, 0.05f); // chain
            }
            Gallows(0.4f, 0.2f, 14, 0.2f, 2.9f, 1.35f, "Wall Support/wood_column.009");
            Gallows(-2.6f, 15.6f, 205, 1.1f, 1.5f, 1.2f, "Wall Support/wood_column.007");
            Gallows(-6, -13, -70, 0.5f, 2.2f, 1.5f, "Wall Support/wood_column.007");
            s.Add("Miscellaneous/cage", 2.7f, 0.2f, 60, 1.3f, 0.6f).Rotate(0, 0, 97); // one fell down
            // Signpost: every board points another way.
            Bar(s.Props, Grey, s.At(-3.6f, 4.2f, -0.5f), s.At(-3.45f, 4.25f, 2.9f), 0.17f, 0.17f);
            Vector3 sign = s.At(-3.5f, 4.2f, 2.6f);
            foreach (float yaw in new[] { -78f, 35, 170 })
            {
                var d = Quaternion.Euler(Random.Range(-8, 12), s.Facing + yaw, 0) * Vector3.forward;
                Bar(s.Props, Pale, sign - d * 0.25f, sign + d * 1.05f, 0.05f, 0.24f);
                sign += Vector3.down * 0.38f;
            }
            s.Trail(-3, -1, -9, -21, 1, "Fences/Small/fence_half.003", "Fences/Small/fence.004", "Fences/Small/fence_half.004");
            Kit.Lamp(s.Lights, s.At(4.2f, 4.7f), s.Facing - 90);
            s.Finish("Cages");
        }

        /// Logs close the left half of the road; the bar over the right half stands open.
        static void TollGate(Transform parent)
        {
            var s = MakeSite("Toll Gate", parent, 770, 691, -6, 4.5f, 4, 0); // path centre is at z = 6
            s.Clear(0, -1, 4.4f).Clear(4, -2, 3.6f).Clear(-0.5f, 9.6f, 2.4f);
            for (int k = 0; k < 4; k++) s.Add("Miscellaneous/half_tree", Random.Range(-0.06f, 0.06f), 3.3f - k * 0.17f, Random.Range(-2, 2), k == 3 ? 0.8f : 0.95f, 0.35f + k * 0.58f);
            foreach (var p in new[] { new Vector2(-0.52f, 2.7f), new Vector2(0.54f, 2.4f), new Vector2(-0.5f, -1.7f), new Vector2(0.52f, -1.9f) })
                Bar(s.Props, Dark, s.At(p.x, p.y, -0.6f), s.At(p.x * 1.15f, p.y, Random.Range(2.3f, 3)), 0.24f, 0.24f);
            s.Add("Fences/big_fence.001", 0.1f, -4, -87, 1, -0.3f).Rotate(0, 0, 4);
            s.Add("Fences/big_fence.002", 0.5f, -6.5f, -72, 0.95f, -0.7f).Rotate(7, 0, -6);
            // The raised bar: steep, so it stays high above the road.
            Vector3 pivot = s.At(0, 9.6f, 1.1f), up = (s.Level(0, 8.6f, 1.95f) - s.Level(0, 9.6f, 0)).normalized;
            Bar(s.Props, Dark, s.At(0.3f, 9.6f, -0.6f), s.At(0.3f, 9.6f, 1.6f), 0.3f, 0.3f);
            Bar(s.Props, Dark, s.At(-0.3f, 9.6f, -0.6f), s.At(-0.3f, 9.6f, 1.5f), 0.3f, 0.3f);
            Bar(s.Props, Pale, pivot - up * 0.95f, pivot + up * 5.6f, 0.17f, 0.17f);
            s.Add("Miscellaneous/Boxes/box.003", -1.7f, 10.6f, 30);
            // The collector's booth, empty.
            foreach (var p in new[] { new Vector2(2.7f, -3.9f), new Vector2(5.5f, -3.9f), new Vector2(2.7f, -0.9f), new Vector2(5.5f, -0.9f) })
                Bar(s.Props, Grey, s.At(p.x, p.y, -0.4f), s.Level(p.x, p.y, s.PathHeight + (p.y < -2 ? 2.1f : 2.75f)), 0.18f, 0.18f);
            var roof = Kit.Put("Platforms/platform.002", s.Props, s.Level(5.7f, -4.4f, s.PathHeight + 2.12f), s.Facing);
            roof.Rotate(-11, 0, 0);
            s.Add("Miscellaneous/Windbreaks/windbreak.002", 4.1f, -3.9f, 0, 0.92f);
            s.Add("Tables/table.002", 4, -1.6f, 88, 0.75f);
            s.Add("Chairs/chair.002", 4.5f, -2.9f, 25);
            s.Add("Storage/crate.001", 2, 0.9f, 70);
            Kit.Lamp(s.Lights, s.At(1.8f, 1.7f), s.Facing - 60);
            s.Finish("TollGate");
        }

        /// The slope below it gave way: a round tower that leans out over the river valley.
        static void LeaningTower(Transform parent)
        {
            var s = MakeSite("Leaning Tower", parent, 849, 880, -16, 5.5f, 5);
            s.Clear(0, 0.5f, 6.2f).Clear(4.5f, 4.6f, 3.4f).Clear(-3.6f, -4.5f, 3.6f);
            var lean = Kit.Group("Lean", s.Props, s.At(0, 0, -0.8f));
            void Ring(string piece, float yaw, float y) => Kit.Put("Castle walls/Tower/" + piece, lean, lean.position + Vector3.up * y, s.Facing + yaw);
            Ring("tower_small_enter", 45, 0.2f);
            for (int q = 1; q < 4; q++) Ring("tower_small", 45 + q * 90, 0);
            Ring("tower_small_destroyed", 135, 6);
            Ring("tower_small_destroyed", 225, 6);
            lean.rotation = Quaternion.AngleAxis(-7.5f, s.Level(1, 0, 0) - s.Level(0, 0, 0)); // away from the path
            // Beams that somebody put up to hold it.
            Bar(s.Props, Dark, s.At(-2.6f, -8.8f, -0.8f), s.Level(-1.2f, -4.9f, lean.position.y + 5), 0.36f, 0.36f);
            Bar(s.Props, Dark, s.At(2.2f, -9.4f, -0.8f), s.Level(1.6f, -4.8f, lean.position.y + 4.2f), 0.36f, 0.36f);
            s.Add("Castle walls/stone_quarter_wall", 7.4f, 3.4f, 40, 0.62f, -0.5f).Rotate(24, 0, 12);
            s.Add("Castle walls/stone_quarter_wall", -5.4f, 5, -70, 0.4f, -0.3f).Rotate(-15, 0, 28);
            s.AddNature(Rock, 5.6f, -1.6f, 40, 1.3f, -0.1f);
            s.AddNature(Rock, -5.8f, 1.6f, 120, 1.7f, -0.2f);
            s.Add("Miscellaneous/Boxes/box.002", 1.6f, 1, 30, 0.9f);
            Kit.Torch(s.Lights, s.At(-1.6f, -0.8f));
            s.Trail(3.5f, 6.5f, 5, 14, 0.4f, Slab);
            s.Finish("LeaningTower");
        }

        /// Whatever came here at night did not come for the gold.
        static void TornCamp(Transform parent, GameObject tent)
        {
            var s = MakeSite("Torn Camp", parent, 778, 954, 13.5f, 6, 6);
            s.Clear(-1.5f, -1, 5.2f).Clear(4.2f, 1.5f, 3.8f).Clear(-5, 3.4f, 2.8f).Clear(3, -5, 3);
            Kit.Place(tent, s.Props.parent, s.At(-4.4f, -2.4f), s.Facing - 38);
            s.Add("Miscellaneous/Windbreaks/windbreak_expensive.003", 3.4f, -4.4f, 64, 1, 0.12f).Rotate(82, 0, 0); // this tent was pulled down
            s.Add("Miscellaneous/Windbreaks/windbreak_expensive.001", 5.2f, -2.8f, 118, 1, -0.2f).Rotate(-52, 0, 14);
            s.Add("Miscellaneous/carpet", 4.4f, -0.6f, 20, 0.45f, 0.04f);
            // Embers.
            s.Add("Complex prefabs/Three firewoods", 0, 0, 20, 0.8f, 0.08f);
            Kit.Flame(s.Props, s.At(0.05f, 0, 0.3f), 0.13f);
            Kit.PointLight(s.Lights, s.At(0, 0, 0.9f), 10, 5);
            s.Add(Stump, 1.9f, 1.1f, 10, 0.8f);
            s.Add(Stump, -1.8f, 1.7f, 50, 0.75f, 0.35f).Rotate(88, 0, 0);
            s.Add("Miscellaneous/half_tree", -2, -4.8f, 118, 0.75f, 0.25f);
            s.Add("Miscellaneous/rack_for_weapons", 4.4f, 3.2f, 60, 1, 0.3f).Rotate(80, 0, 0);
            s.Add("Miscellaneous/cage", -5.4f, 3.6f, 15, 1.25f, 0.9f).Rotate(0, 0, 160);
            s.Add("Storage/chest", 1.4f, -3, 200);
            s.Add("Miscellaneous/bag", -2.8f, 3.6f, 40, 1, 0.2f).Rotate(84, 0, 0);
            s.Add("Miscellaneous/cauldron", 0.9f, 3, 0, 0.6f, 0.4f).Rotate(75, 0, 30);
            s.Add("Miscellaneous/Boxes/box.005", 6.4f, 1.6f, 35, 0.9f, 0.1f).Rotate(0, 0, 14);
            s.Finish("TornCamp");
        }

        /// Deep in the swamp hollow, eight metres below the road. Only the candles show through the fog.
        static void SunkenCircle(Transform parent)
        {
            var s = MakeSite("Sunken Circle", parent, 573, 1056, -26, 7, 6);
            s.Clear(-1, -1, 6.6f).Clear(4.4f, 2.4f, 4.4f).Clear(-4, 5, 3.6f);
            // Angle, distance, height above ground, tilt. Unequal on purpose.
            foreach (var v in new[] { new Vector4(8, 5.2f, 2.7f, 5), new Vector4(37, 6.1f, 3.6f, -9), new Vector4(84, 5.5f, 1.2f, 3), new Vector4(121, 6.6f, 3.1f, 12), new Vector4(158, 5, 4.1f, -4),
                                      new Vector4(203, 6.3f, 2.2f, 16), new Vector4(236, 5.4f, 3.4f, -7), new Vector4(301, 6, 0.7f, 6), new Vector4(327, 5.1f, 3, -13) })
            {
                float a = v.x * Mathf.Deg2Rad, x = Mathf.Sin(a) * v.y, z = Mathf.Cos(a) * v.y;
                var stone = s.Add(Stone, x, z, v.x + Random.Range(-20, 20), 1, v.z - 4.7f * 0.9f);
                stone.localScale = Vector3.Scale(stone.localScale, new Vector3(Random.Range(1.5f, 2.3f), 0.9f, Random.Range(1.1f, 1.6f)));
                stone.Rotate(v.w, 0, v.w * 0.6f);
            }
            // Two lie where they fell.
            Bar(s.Props, Stone, s.At(-5.6f, 0.4f, 0.1f), s.At(-2.4f, 2.6f, 0.35f), 1.2f, 0.75f);
            Bar(s.Props, Stone, s.At(3.2f, 2.2f, 0.15f), s.At(5.9f, 4.8f, 0), 1.1f, 0.8f);
            for (int k = 0; k < 3; k++) s.Add(Slab, 0.6f, -0.5f, k * 17, 1.25f - k * 0.22f, 0.08f + k * 0.31f);
            foreach (var p in new[] { new Vector2(0.2f, -0.2f), new Vector2(1.05f, -0.4f), new Vector2(0.55f, -0.95f) }) Kit.Flame(s.Props, s.At(p.x, p.y, 0.95f), 0.08f);
            Kit.PointLight(s.Lights, s.At(0.6f, -0.4f, 1.9f), 15, 13);
            s.AddNature(Rock, 5.4f, -5.6f, 30, 1.7f, -0.2f);
            s.AddNature("EA_Swamp_Grass_02e_PRE", -5.2f, -4.6f, 80, 0.8f);
            s.Trail(2, 8, 5, 23, 0.6f, Slab, Slab, Stump);
            s.Finish("SunkenCircle");
        }

        /// A boggy hollow beside the road. A crooked plank walk leads to a hut on posts.
        static void HermitsHut(Transform parent)
        {
            var s = MakeSite("Hermits Hut", parent, 560, 1116, -25, 8, 9, -3.2f);
            var wet = s.Spot(0, 12);
            Kit.Flatten(wet, 4.5f, 5, s.PathHeight - 2.2f); // a boggy hollow, all the way to the road
            s.Clear(0, -1, 5).Clear(1, 3, 4.6f).Clear(-3.4f, 1.6f, 3);
            float y = s.PathHeight + 0.4f;
            void Post(float x, float z, float top, float lean = 0.3f, float width = 0.32f) =>
                Bar(s.Props, Random.value < 0.5f ? Grey : Dark, s.At(x + Random.Range(-lean, lean), z + Random.Range(-lean, lean), -0.9f), s.Level(x, z, top), width, width);

            // Floor: x -3..3, z -3..5. The hut stands on the back half.
            Kit.Put("Platforms/platform.005", s.Props, s.Level(0, -3, y - 0.09f), s.Facing);
            Kit.Put("Platforms/platform.004", s.Props, s.Level(0.15f, 0.95f, y - 0.1f), s.Facing + 1.5f);
            foreach (var p in new[] { new Vector2(-2.6f, -2.6f), new Vector2(0.2f, -2.5f), new Vector2(2.6f, -2.7f), new Vector2(-2.7f, 0.9f), new Vector2(2.6f, 1), new Vector2(-2.3f, 4.5f), new Vector2(2.6f, 4.4f) })
                Post(p.x, p.y, y - 0.12f, 0.5f);
            void Wall(string piece, float x, float z, float yaw, float length)
            {
                var wall = Kit.Put("Walls/" + piece, s.Props, s.Level(x, z, y + 0.05f), s.Facing + yaw);
                wall.localScale = Vector3.Scale(wall.localScale, new Vector3(length / 6.15f, 0.62f, 0.7f));
            }
            Wall("Doors/wood_wall_enter.002", 0, 0.8f, 0, 5.4f);
            Wall("wood_wall.019", 0, -2.7f, 180, 5.4f);
            Wall("Windows/wood_wall_window.002", 2.65f, -0.95f, 90, 3.5f);
            Wall("wood_wall.017", -2.65f, -0.95f, 90, 3.5f);
            // Two roof slopes from the ridge (along x), and boards that close the gables.
            float eaves = y + 2.5f, ridge = eaves + 1.35f;
            foreach (float side in new[] { -1f, 1 })
            {
                Vector3 top = s.Level(0.1f * side, -0.95f, ridge + 0.1f), low = s.Level(0.1f * side, -0.95f + side * 2.45f, eaves - 0.35f);
                var slope = Kit.Put("Platforms/platform.004", s.Props, top);
                slope.rotation = Quaternion.LookRotation(low - top);
                slope.localScale = Vector3.Scale(slope.localScale, new Vector3(1.04f, 0.7f, Vector3.Distance(top, low) / 4));
                for (float z = -1.5f; z <= 1.5f; z += 0.5f)
                    Bar(s.Props, Dark, s.Level(2.62f * side, -0.95f + z, eaves - 0.2f), s.Level(2.62f * side, -0.95f + z, ridge - 0.05f - Mathf.Abs(z) * 0.76f), 0.48f, 0.1f, s.Level(1, 0, 0) - s.Level(0, 0, 0));
            }
            // The walk, from the road to the porch.
            Vector3[] walk = { s.Level(0.6f, 21.4f, s.PathHeight + 0.06f), s.Level(-1.1f, 16.6f, y - 0.2f), s.Level(1.5f, 10.9f, y - 0.05f), s.Level(0.4f, 4.8f, y) };
            for (int k = 0; k < 3; k++)
            {
                Vector3 d = (walk[k + 1] - walk[k]).normalized, side = Vector3.Cross(Vector3.up, d) * 0.85f;
                Planks(s.Props, walk[k] - (k == 0 ? Vector3.zero : d * 0.3f), walk[k + 1] + d * 0.35f, 1.9f, 0.35f);
                for (float t = k == 0 ? 0.45f : 0.02f; t < 0.99f; t += Random.Range(0.36f, 0.5f))
                    foreach (int e in new[] { -1, 1 })
                    {
                        Vector3 p = Vector3.Lerp(walk[k], walk[k + 1], t) + side * e, foot = p + side * (e * Random.Range(0.05f, 0.4f));
                        foot.y = Kit.GroundAt(foot.x, foot.z) - 0.8f;
                        if (foot.y < p.y - 0.2f) Bar(s.Props, Grey, foot, p + Vector3.up * (e < 0 ? Random.Range(0.7f, 1.1f) : -0.05f), 0.16f, 0.16f);
                    }
                Bar(s.Props, Pale, walk[k] - side + Vector3.up * 0.72f, walk[k + 1] - side + Vector3.up * (k == 1 ? 0.35f : 0.75f), 0.06f, 0.08f);
                for (float t = 0.2f; t < 1; t += 0.4f) { var c = Vector3.Lerp(walk[k], walk[k + 1], t); Kit.Clearings.Add(new Vector3(c.x, c.z, 1.9f)); }
            }
            // Porch.
            Kit.Put("Miscellaneous/cauldron", s.Props, s.Level(-1.9f, 2.7f, y), 0, 0.75f);
            Kit.Put("Miscellaneous/Vases/vase.002", s.Props, s.Level(2.4f, 1.6f, y), 0, 0.8f);
            Kit.Put("Miscellaneous/Vases/vase.001", s.Props, s.Level(2.1f, 2.2f, y), 0, 0.6f);
            Kit.Put("Miscellaneous/basket", s.Props, s.Level(2.2f, 3.4f, y), 40, 0.8f);
            Kit.Put("Chairs/chair.004", s.Props, s.Level(-0.9f, 3.6f, y), s.Facing + 200);
            Kit.PointLight(s.Lights, s.Level(0, -1, y + 1.7f), 11, 10); // inside
            Kit.Lamp(s.Lights, s.At(2, 20.8f), s.Facing + 180);
            s.Finish("HermitsHut");
        }

        /// The road goes under what is left of an old aqueduct: 5 m wide and 5 m high inside.
        static void OldArch(Transform parent)
        {
            int i = NearestIndex(new Vector2(613, 1219));
            var dir = PathDirection(i);
            Vector3 along = Flat(dir), across = Flat(RightOf(dir)), p = new Vector3(Route[i].x, PathHeights[i], Route[i].y);
            var arch = Kit.Group("Old Arch", parent, p);
            const float inner = 2.6f, spring = 2.5f;
            // Ring of thick stones, none quite in line.
            const int stones = 11;
            for (int k = 0; k < stones; k++)
            {
                float a = (k + 0.5f) * Mathf.PI / stones, shift = Random.Range(-0.12f, 0.12f);
                Vector3 outward = across * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a), c = p + Vector3.up * spring + outward * (inner + 0.47f + Random.Range(0, 0.1f)) + along * shift;
                Bar(arch, Stone, c - along * 0.78f, c + along * 0.78f, 0.96f, 0.94f, outward);
            }
            foreach (float side in new[] { -1f, 1 })
            {
                var pier = Kit.Straight("Castle walls/stone_quarter_wall", arch, p + across * (side * (inner + 0.95f)) + Vector3.up * (spring - 3), across, 1.9f / 3, 3);
                pier.localScale = Vector3.Scale(pier.localScale, new Vector3(1, 1, 0.68f));
            }
            // The wall beside it: high on one side, nearly gone on the other.
            Vector3 Beside(float offset, float lift) { var q = p + across * offset; q.y = Kit.GroundAt(q.x, q.z) + lift; return q; }
            Kit.Straight("Castle walls/stone_half_wall", arch, Beside(5.6f, -1.2f), across, 1, 2.4f).localScale = new Vector3(1, 1, 0.6f);
            Kit.Straight("Castle walls/stone_quarter_wall", arch, Beside(8.1f, -0.9f), across, 1, 3).localScale = new Vector3(1, 1, 0.58f);
            Kit.Straight("Castle walls/stone_quarter_wall", arch, Beside(-6.2f, -1.7f), across, 1, 3).localScale = new Vector3(1, 1, 0.6f);
            Kit.Straight("Castle walls/stone_quarter_wall", arch, Beside(-13.6f, -0.8f), (across + along * 0.2f).normalized, 0.8f, 3).localScale = new Vector3(0.8f, 1, 0.6f);
            // Fallen stones, clear of the road.
            for (int k = 0; k < 13; k++)
            {
                float side = (Random.value < 0.75f ? -1 : 1) * Random.Range(4.3f, 11.5f);
                var q = p + across * side + along * Random.Range(-4.6f, 5);
                if (PathDistance(q.x, q.z, out _) < 3.7f) continue;
                q.y = Kit.GroundAt(q.x, q.z) + Random.Range(0, 0.3f);
                var d = Quaternion.Euler(Random.Range(-25, 25), Random.Range(0, 360), 0) * Vector3.forward * Random.Range(0.3f, 0.75f);
                Bar(arch, Stone, q - d, q + d, Random.Range(0.6f, 1), Random.Range(0.5f, 0.95f));
            }
            Kit.Merge(arch, "LandA_OldArch", true, Cull);
            foreach (var c in new[] { new Vector3(0, 0, 4.4f), new Vector3(6.2f, 0.6f, 3.6f), new Vector3(-6.5f, -0.5f, 4), new Vector3(-11.8f, 0.8f, 3.2f) })
            {
                var q = p + across * c.x + along * c.y;
                Kit.Clearings.Add(new Vector3(q.x, q.z, c.z));
            }
        }

        /// On a shelf high above the road, with slabs as steps. Somebody still brings gifts.
        static void WishingWell(Transform parent)
        {
            var s = MakeSite("Wishing Well", parent, 820, 1157, -28, 5, 6);
            s.Clear(0.4f, -0.4f, 4.4f).Clear(-2.8f, 2.4f, 3).Clear(3, 3, 2.6f);
            s.Add("Miscellaneous/Wells/well.001", 0.3f, -0.8f, -28, 1, -0.1f);
            s.Add("Miscellaneous/bucket", 2.4f, 0.8f, 0, 1.1f, 0.2f).Rotate(90, 30, 0);
            s.Add("Chairs/Benches/bench.001", -3.5f, 1.4f, 62);
            foreach (var v in new[] { new Vector3(-1.6f, 1.6f, 0.7f), new Vector3(-1, 2, 0.45f), new Vector3(-2.1f, 1, 0.5f) }) s.Add("Miscellaneous/Vases/vase", v.x, v.y, v.z * 300, v.z);
            s.Add("Miscellaneous/basket", 1.4f, 2, 60, 0.7f);
            s.Add("Fences/Small/fence.004", 3.2f, -3.4f, -55);
            s.Add("Fences/Small/fence_half.004", 4.1f, -2.1f, -70, 1, -0.1f).Rotate(12, 0, 0);
            s.Add("Fences/Small/fence.004", -3.1f, -3.6f, 200, 1, -0.2f).Rotate(-8, 0, 0);
            Kit.Flame(s.Props, s.At(-1.4f, 1.1f, 0.14f), 0.09f);
            Kit.Flame(s.Props, s.At(-0.6f, 1.5f, 0.12f), 0.07f);
            Kit.PointLight(s.Lights, s.At(-1.3f, 1.8f, 1.3f), 13, 10);
            s.AddNature(Rock, 4.6f, 0.6f, 200, 1.2f, -0.2f);
            s.AddNature("Trees/EA_Nature_Tree_12d_PRE", -4.6f, -2.4f, 130, 0.85f, -0.1f);
            s.Trail(1, 4.5f, -5, 25, 0.62f, Slab);
            s.Finish("WishingWell");
        }

        /// A terrace over the lake. Between its two pillars one looks straight at the waterfall.
        static void LakeShrine(Transform parent)
        {
            var s = MakeSite("Lake Shrine", parent, 960, 1160, -10.5f, 4.2f, 4, -0.7f);
            s.Clear(0, 0, 4.6f).Clear(-0.5f, 4.5f, 3).Clear(1, -5.5f, 4.5f).Clear(-1, -11, 5); // the view stays open
            s.Add(Slab, 0, -0.6f, 0, 2, 0);
            s.Add(Slab, 0.05f, -0.9f, 3, 1.45f, 0.3f);
            // One pillar is broken off; its top lies beside it.
            s.Add(Stone, -2, -2.4f, 5, 1, -0.4f).Rotate(0, 0, 3);
            s.Add(Stone, 1.9f, -2.5f, 14, 1, -2.6f).Rotate(-3, 0, -4);
            Bar(s.Props, Stone, s.At(2.5f, -0.8f, 0.25f), s.At(3.4f, 1.6f, 0.25f), 0.66f, 0.6f);
            // Altar with candles.
            s.Add(Slab, 0, -1.5f, 6, 0.52f, 0.62f);
            s.Add(Slab, 0, -1.5f, -9, 0.46f, 0.8f);
            foreach (var v in new[] { new Vector3(-0.28f, -1.4f, 0.08f), new Vector3(0.1f, -1.65f, 0.1f), new Vector3(0.3f, -1.35f, 0.07f) }) Kit.Flame(s.Props, s.At(v.x, v.y, 1.02f), v.z);
            Kit.PointLight(s.Lights, s.At(0, -1, 2.1f), 13, 11);
            s.Add("Miscellaneous/Vases/vase.001", 0.9f, -1.7f, 0, 0.55f, 0.45f);
            s.Add("Chairs/Benches/bench.001", -2.7f, 1.7f, 158);
            // Uneven slabs down from the road.
            foreach (var v in new[] { new Vector3(0.3f, 3.2f, 0.75f), new Vector3(-0.4f, 4.7f, 0.6f), new Vector3(0.2f, 6.2f, 0.68f) }) s.Add(Slab, v.x, v.y, v.z * 170, v.z, -0.06f);
            s.AddNature(Rock, 4.6f, -1.8f, 75, 1.1f, -0.2f);
            s.Finish("LakeShrine");
        }
    }
}
