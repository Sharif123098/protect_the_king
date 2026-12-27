using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// Places along the second half of the wild path, from the dead forest to the castle's last outpost.
    /// They are anchored to map positions, so they stay in place when the path is redrawn a little.
    static class LandmarkBuilderB
    {
        const string Nature = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Nature/";
        const string Stones = "EA_Swamp_Stones_02a_PRE", DeadTree = "Trees/EA_Nature_Tree_12d_PRE";
        const float Cull = 0.035f;
        static Material wood, charcoal, steel, red, bone, dark;
        static GameObject tent;

        public static void Build(Transform parent)
        {
            Random.InitState(90817);
            wood = Kit.Load("Fences/big_fence").GetComponentInChildren<MeshRenderer>().sharedMaterial;
            charcoal = Paint("Charcoal", new Color(0.035f, 0.03f, 0.028f), 0.1f);
            steel = Paint("Steel", new Color(0.3f, 0.32f, 0.35f), 0.55f);
            red = Paint("Banner", new Color(0.32f, 0.03f, 0.03f), 0.05f);
            bone = Paint("Bone", new Color(0.55f, 0.5f, 0.4f), 0.15f);
            dark = Paint("Dark", Color.black, 0);
            // Two leaning cloth screens. The ridge runs along x, open at both ends.
            tent = Kit.Module("LandB_Tent", root =>
            {
                Kit.Put("Miscellaneous/Windbreaks/windbreak_expensive", root, new Vector3(0, 0, 1.15f)).rotation = Quaternion.Euler(-30, 0, 0);
                Kit.Put("Miscellaneous/Windbreaks/windbreak_expensive", root, new Vector3(0, 0, -1.15f)).rotation = Quaternion.Euler(-30, 180, 0);
                Kit.Put("Miscellaneous/carpet", root, Vector3.up * 0.03f, 90, 0.5f);
            }, true, 0.03f);

            Battlefield(parent);
            BurntFarm(parent);
            PilgrimsRest(parent);
            OldMine(parent);
            BorderFort(parent);
            GallowsHill(parent);
            Graveyard(parent);
            ShrineRow(parent);
            WolfDen(parent);
            FisherShack(parent);
            BanditCamp(parent);
            CollapsedWall(parent);
            Outpost(parent);
        }

        // ---------------------------------------------------------------- helpers

        static Material Paint(string name, Color color, float smoothness)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/" + (name == "Dark" ? "Unlit" : "Lit")));
            m.SetColor("_BaseColor", color);
            if (name != "Dark") m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, Kit.Generated + "/Materials/LandB_" + name + ".mat");
            return m;
        }

        static float Yaw(Vector2 direction) => Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        static float Some(float range) => Random.Range(-range, range);
        static Vector2 RightOf(Vector2 d) => new Vector2(d.y, -d.x);

        /// A block at a position relative to its parent.
        static Transform Block(Transform parent, Material material, Vector3 at, Vector3 size, Quaternion turn, PrimitiveType shape = PrimitiveType.Cube)
        {
            var block = GameObject.CreatePrimitive(shape).transform;
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.SetParent(parent, false);
            block.localPosition = at;
            block.localRotation = turn;
            block.localScale = size;
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            return block;
        }

        static void Burn(Transform piece)
        {
            foreach (var r in piece.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterials = Enumerable.Repeat(charcoal, r.sharedMaterials.Length).ToArray();
        }

        /// A landmark near the path. Its own coordinates: +z points to the path, +x to the right of that.
        class Site
        {
            public Transform Props, Lights;
            public Vector2 Centre;
            public float Facing, Side, PathHeight, Slope, Floor;
            public int Index;

            public Vector2 Flat(float x, float z)
            {
                float a = Facing * Mathf.Deg2Rad;
                return Centre + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * x + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * z;
            }

            public Vector3 At(float x, float z, float lift = 0)
            {
                var p = Flat(x, z);
                return new Vector3(p.x, Kit.GroundAt(p.x, p.y) + lift, p.y);
            }

            /// The same, but at a height above the levelled floor instead of the ground.
            public Vector3 Above(float x, float z, float height) { var p = Flat(x, z); return new Vector3(p.x, Floor + height, p.y); }

            public Transform Add(string piece, float x, float z, float yaw = 0, float scale = 1, float lift = 0) =>
                Kit.Put(piece, Props, At(x, z, lift), Facing + yaw, scale);

            public Transform AddAbove(string piece, float x, float z, float yaw, float height, float scale = 1) =>
                Kit.Put(piece, Props, Above(x, z, height), Facing + yaw, scale);

            /// Rocks, roots and trees of the nature pack, keeping only their most detailed version.
            public void AddNature(string piece, float x, float z, float yaw, float scale, float lift = 0)
            {
                var lods = Add(Nature + piece, x, z, yaw, scale, lift).GetComponentInChildren<LODGroup>().GetLODs();
                foreach (var r in lods.Skip(1).SelectMany(l => l.renderers))
                    if (r != null && !lods[0].renderers.Contains(r)) Object.DestroyImmediate(r.GetComponent<MeshFilter>());
            }

            /// Castle pieces reach from local x = -length to 0. This centres one on x, z and stands it on its lowest ground.
            public Transform Wall(string piece, float x, float z, float yaw, float length, float lift, float tilt = 0) =>
                WallAt(piece, Flat(x, z), Facing + yaw, length, lift, tilt);

            public Transform WallAt(string piece, Vector2 centre, float worldYaw, float length, float lift, float tilt = 0)
            {
                Vector3 along = Quaternion.Euler(0, worldYaw, 0) * Vector3.right, c = new Vector3(centre.x, 0, centre.y);
                float low = float.MaxValue;
                for (int i = -2; i <= 2; i++) { var q = c + along * (length / 4 * i); low = Mathf.Min(low, Kit.GroundAt(q.x, q.z)); }
                var t = Kit.Put(piece, Props, new Vector3(c.x, low + lift, c.z) + along * length / 2, worldYaw);
                t.Rotate(0, 0, tilt);
                return t;
            }

            /// Levels a circle to the floor of this site, and keeps trees out of it.
            public void Level(float x, float z, float radius, float blend = 5)
            {
                Kit.Flatten(Flat(x, z), radius, blend, Floor);
                Clear(x, z, radius + 0.5f);
            }

            public void Clear(float x, float z, float radius) { var p = Flat(x, z); Kit.Clearings.Add(new Vector3(p.x, p.y, radius)); }

            /// A narrow winding side trail from the path to the site. A ramp also evens out the ground below it.
            public void Trail(float toX, float toZ, bool ramp)
            {
                var from = new Vector2(Some(3), Mathf.Abs(Side) - 5);
                var to = new Vector2(toX, toZ);
                int steps = Mathf.CeilToInt(Vector2.Distance(from, to) / 2.2f);
                float bend = Random.Range(1.5f, 3) * (Random.value < 0.5f ? 1 : -1);
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    var p = Vector2.Lerp(from, to, t) + Vector2.right * Mathf.Sin(t * Mathf.PI * 1.6f) * bend * (1 - t);
                    if (ramp && t < 0.95f) Kit.Flatten(Flat(p.x, p.y), 1.2f, 3, Mathf.Lerp(PathHeight, Floor, t));
                    Clear(p.x, p.y, Random.Range(1.5f, 2.2f));
                }
            }

            /// A point beside the path itself: some path points further on, and metres to the right (negative: left) of its centre.
            public Vector3 Beside(int on, float right, float lift = 0)
            {
                int i = Mathf.Clamp(Index + on, WayOf(Index).From, WayOf(Index).To);
                var p = Route[i] + RightOf(PathDirection(i)) * right;
                return new Vector3(p.x, Kit.GroundAt(p.x, p.y) + lift, p.y);
            }

            public void ClearAt(Vector3 p, float radius) => Kit.Clearings.Add(new Vector3(p.x, p.z, radius));
            public float PathYaw(int on) => Yaw(PathDirection(Index + on));

            public void Fire(float x, float z, float size, float range, float intensity)
            {
                Add("Complex prefabs/Three firewoods", x, z, x * 31 + 20, size, 0.15f * size);
                Kit.Flame(Props, At(x, z, 0.65f * size), 0.34f * size);
                Kit.Flame(Props, At(x + 0.25f * size, z + 0.1f, 0.5f * size), 0.2f * size);
                Kit.PointLight(Lights, At(x, z, 1.4f), range, intensity);
            }

            /// A standing torch, about 1.8 m tall and slightly crooked.
            public void Torch(Vector3 at, bool light = true, float range = 17, float intensity = 18)
            {
                var torch = Kit.Put("Miscellaneous/torch", Props, at + Vector3.down * 0.1f, 0, 2);
                torch.Rotate(Some(4), 0, Some(4));
                Kit.Flame(Props, at + torch.up * 1.82f, 0.22f);
                if (light) Kit.PointLight(Lights, at + Vector3.up * 2.1f, range, intensity);
            }

            Transform Holder(Vector3 at, Quaternion turn)
            {
                var t = Kit.Group("Piece", Props, at);
                t.rotation = turn;
                return t;
            }

            public void Spear(Vector3 at, Quaternion turn, float length = 2.3f)
            {
                var t = Holder(at, turn);
                Block(t, wood, Vector3.up * length / 2, new Vector3(0.05f, length, 0.05f), Quaternion.identity);
                Block(t, steel, Vector3.up * (length + 0.1f), new Vector3(0.1f, 0.3f, 0.03f), Quaternion.identity);
            }

            /// Point down, as if stuck into the ground.
            public void Sword(Vector3 at, Quaternion turn)
            {
                var t = Holder(at, turn);
                Block(t, steel, Vector3.up * 0.3f, new Vector3(0.07f, 0.95f, 0.02f), Quaternion.identity);
                Block(t, steel, Vector3.up * 0.79f, new Vector3(0.32f, 0.05f, 0.05f), Quaternion.identity);
                Block(t, wood, Vector3.up * 0.92f, new Vector3(0.05f, 0.24f, 0.05f), Quaternion.identity);
            }

            public void Shield(Vector3 at, Quaternion turn, bool painted)
            {
                var t = Holder(at, turn);
                Block(t, painted ? red : wood, Vector3.zero, new Vector3(0.95f, 0.03f, 0.95f), Quaternion.identity, PrimitiveType.Cylinder);
                Block(t, steel, Vector3.up * 0.04f, new Vector3(0.28f, 0.05f, 0.28f), Quaternion.identity, PrimitiveType.Cylinder);
            }

            /// A torn banner on a leaning pole.
            public void Banner(Vector3 at, float yaw, float height, float lean)
            {
                var t = Holder(at + Vector3.down * 0.3f, Quaternion.Euler(lean, yaw, lean * 0.6f));
                Block(t, wood, Vector3.up * height / 2, new Vector3(0.09f, height, 0.09f), Quaternion.identity);
                Block(t, wood, new Vector3(0.45f, height - 0.15f, 0), new Vector3(1.1f, 0.06f, 0.06f), Quaternion.identity);
                Block(t, red, new Vector3(0.3f, height - 0.95f, 0), new Vector3(0.38f, 1.55f, 0.02f), Quaternion.identity);
                Block(t, red, new Vector3(0.68f, height - 0.68f, 0.02f), new Vector3(0.36f, 1f, 0.02f), Quaternion.Euler(0, 0, 4));
            }

            public void Cross(Vector3 at, float yaw, float height, float lean)
            {
                var t = Holder(at + Vector3.down * 0.25f, Quaternion.Euler(lean, yaw, lean * -0.7f));
                Block(t, wood, Vector3.up * height / 2, new Vector3(0.13f, height, 0.1f), Quaternion.identity);
                Block(t, wood, new Vector3(0, height * 0.72f, 0.02f), new Vector3(height * 0.52f, 0.12f, 0.09f), Quaternion.Euler(0, 0, lean * 0.4f));
            }

            public void Finish(string name) => Kit.Merge(Props, "LandB_" + name, true, Cull);
        }

        /// Anchored to the path point nearest to a map position. Side: metres right (negative: left) of the path centre.
        /// The floor follows the natural ground, but lies at most slope * side above or below the path.
        static Site MakeSite(string name, Transform parent, float x, float z, float side, float slope)
        {
            int i = NearestIndex(new Vector2(x, z));
            var right = RightOf(PathDirection(i));
            var s = new Site { Index = i, Side = side, PathHeight = PathHeights[i], Slope = slope, Centre = Route[i] + right * side, Facing = Yaw(side > 0 ? -right : right) };
            float sum = 0;
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) sum += s.At(a * 5, b * 5).y / 9;
            float reach = Mathf.Abs(side) * slope;
            s.Floor = Mathf.Clamp(sum, s.PathHeight - reach, s.PathHeight + reach);
            var place = Kit.Group(name, parent);
            s.Props = Kit.Group("Props", place, new Vector3(s.Centre.x, s.Floor, s.Centre.y));
            s.Lights = Kit.Group("Lights", place);
            return s;
        }

        // ---------------------------------------------------------------- places, in walking order

        /// The path crosses an old battlefield: nobody came back for the dead's things.
        static void Battlefield(Transform parent)
        {
            var s = MakeSite("Battlefield", parent, 1056, 1012, 0, 0);
            void Wagon(int on, float right, float yaw, float roll, float scale, float lift)
            {
                var p = s.Beside(on, right, lift);
                Kit.Put("Miscellaneous/wagon", s.Props, p, s.PathYaw(on) + yaw, scale).Rotate(0, 0, roll);
                s.ClearAt(p, 2.6f);
            }
            Wagon(-3, 6.2f, 70, 24, 1.4f, 0.3f);
            Wagon(8, -7.5f, 155, 88, 1.35f, 1.0f); // on its side
            Wagon(-11, -10, 20, -20, 1.2f, 0.2f);
            // Weapons lie in two clumps, with a few strays.
            var clumps = new[] { (on: -4, right: 7f, spread: 3.6f, count: 11), (on: 7, right: -6.8f, spread: 3.2f, count: 9), (on: 2, right: -11f, spread: 4f, count: 6), (on: -13, right: 6f, spread: 2.6f, count: 4) };
            foreach (var c in clumps)
            {
                s.ClearAt(s.Beside(c.on, c.right), c.spread);
                for (int k = 0; k < c.count; k++)
                {
                    float right = c.right + Some(c.spread);
                    right = Mathf.Sign(right) * Mathf.Max(4.4f, Mathf.Abs(right));
                    var p = s.Beside(c.on + Random.Range(-2, 3), right);
                    float yaw = Random.Range(0, 360), roll = Random.value;
                    if (roll < 0.28f) s.Spear(p + Vector3.down * 0.3f, Quaternion.Euler(Random.Range(8, 40), yaw, 0));
                    else if (roll < 0.42f) s.Spear(p + Vector3.up * 0.06f, Quaternion.Euler(88, yaw, 0), 2);
                    else if (roll < 0.66f) s.Sword(p, Quaternion.Euler(Some(24), yaw, Some(20)));
                    else if (roll < 0.9f) s.Shield(p + Vector3.up * 0.09f, Quaternion.Euler(Some(16), yaw, Some(10)), Random.value < 0.5f);
                    else s.Shield(p + Vector3.up * 0.36f, Quaternion.Euler(Random.Range(55, 75), yaw, 0), true);
                }
            }
            s.Banner(s.Beside(0, 9.5f), s.PathYaw(0) + 40, 4.2f, 13);
            Kit.Put("Miscellaneous/half_tree", s.Props, s.Beside(5, -10, 0.3f), 40, 0.8f);
            Kit.Put("Miscellaneous/Barrels/barrel.002", s.Props, s.Beside(-1, 5.4f, 0.5f), 35).Rotate(90, 0, 0);
            Kit.Put("Miscellaneous/Boxes/box.003", s.Props, s.Beside(-5, 5.2f, -0.15f), 70).Rotate(0, 0, 11);
            s.Torch(s.Beside(-2, 8.6f), true, 13, 9);
            s.Finish("Battlefield");
        }

        /// Burnt to the ground not long ago: the chimney stands and the last beams still glow.
        static void BurntFarm(Transform parent)
        {
            var s = MakeSite("Burnt Farm", parent, 1006, 927, 21, 0.14f);
            s.Level(0, -1, 9);
            s.Level(-9, -6, 5);
            s.Trail(2, 8, true);
            void Charred(string piece, float x, float z, float yaw, float lift, float tilt = 0, float scale = 1)
            {
                var t = s.Add(piece, x, z, yaw, scale, lift);
                t.Rotate(0, 0, tilt);
                Burn(t);
            }
            // House of about 9 x 6 m: two broken walls, a door frame, and empty air on the right.
            Charred("Walls/wood_wall.017", -3, -4, 0, -0.7f, 2);
            Charred("Walls/Sloped/wood_wall.007", 3.1f, -4.05f, 180, -0.4f);
            Charred("Walls/Sloped/wood_wall.008", -6, -1, 90, -0.6f);
            Charred("Walls/Doors/wood_wall_enter", -2.9f, 2, 3, -0.9f, -4);
            Charred("Columns/wood_column.001", 2.4f, 2.1f, 10, -1.6f, 5);
            Charred("Columns/wood_column.001", 4.8f, 2, 25, -2.7f, -3);
            Charred("Miscellaneous/tree", -0.6f, -1.2f, 38, 0.9f, 17, 0.55f);
            Charred("Miscellaneous/tree", 1.5f, 0.4f, -52, 0.35f, 5, 0.5f);
            Charred("Miscellaneous/Pile of planks/pile_of_planks", -3.4f, -1.6f, 40, 0.02f);
            s.Add("Castle walls/stone_half_wall", 7, -1.5f, 0, 0.7f, -0.1f);
            s.Add("Castle walls/stone_half_wall", 6.66f, -1.5f, 0, 0.42f, 4.05f);
            s.Add("Miscellaneous/furnace", 5, -1.5f, -90);
            // The barn: three stumps and a collapsed gable.
            Charred("Columns/wood_column.002", -11, -8.5f, 0, -0.9f, 7);
            Charred("Columns/wood_column.002", -7.4f, -9, 40, -2.2f, -4);
            Charred("Walls/Sloped/wood_wall.007", -10, -5.5f, -14, -1.3f, -7);
            Charred("Miscellaneous/wagon", 5.8f, 5.2f, 115, 0.25f, 22, 1.3f);
            s.Add("Miscellaneous/bucket", 1.2f, 5.6f, 0, 1, 0.12f).Rotate(80, 0, 0);
            foreach (var f in new[] { (x: -8.2f, z: 13.2f, yaw: 12f, lift: -0.1f), (x: -6.3f, z: 12.7f, yaw: -9f, lift: -0.25f), (x: 1.7f, z: 12.4f, yaw: 25f, lift: -0.15f) })
                s.Add("Fences/Small/fence.003", f.x, f.z, f.yaw, 1.15f, f.lift).Rotate(Some(9), 0, Some(6));
            foreach (var p in new[] { new Vector2(-1.4f, -0.8f), new Vector2(0.6f, -0.3f), new Vector2(-3.2f, -1.4f), new Vector2(1.4f, 0.7f) })
                Kit.Flame(s.Props, s.At(p.x, p.y, 0.2f), Random.Range(0.1f, 0.2f));
            Kit.PointLight(s.Lights, s.At(-0.5f, 0, 1), 11, 8);
            s.Finish("BurntFarm");
        }

        static void PilgrimsRest(Transform parent)
        {
            var s = MakeSite("Pilgrims Rest", parent, 1069, 833, -12.5f, 0.1f);
            s.Level(0, 0, 5.5f);
            s.Level(4.5f, -3.5f, 4);
            s.Fire(0, 0, 1.1f, 17, 18);
            s.Add("Chairs/Benches/bench.002", 0.7f, -3.1f, 9);
            s.Add("Chairs/Benches/bench", -3, 0.3f, 74);
            s.Add("Miscellaneous/trunk", 2.5f, 1.3f, 10, 0.75f, -0.1f);
            s.Add("Miscellaneous/half_tree", 2.9f, -0.4f, 160, 0.55f, 0.22f);
            s.Add("Miscellaneous/Wells/well.001", 6.4f, -4.4f, -35);
            s.Add("Miscellaneous/bucket", 4.4f, -2.7f, 0, 1.1f);
            s.Add("Miscellaneous/firewood_no_support", -3.6f, -3.4f, 40);
            s.Add("Tables/table.003", -4.6f, 2.8f, 21, 0.85f);
            s.Add("Miscellaneous/bag", -1.8f, -2.5f, 60, 0.7f);
            s.Add("Miscellaneous/basket", 1.7f, 2.6f, 15, 0.9f);
            // A sleeping place under one leaning screen.
            s.Add("Miscellaneous/Windbreaks/windbreak", 3.1f, -5.6f, 12, 1, 0.05f).Rotate(-38, 0, 0);
            s.Add("Miscellaneous/carpet", 3, -4.9f, 98, 0.45f, 0.03f);
            Kit.Lamp(s.Lights, s.At(-5.6f, 7.2f), s.Facing - 50);
            s.Finish("PilgrimsRest");
        }

        /// A tunnel mouth cut into the side of the gorge, right next to the path.
        static void OldMine(Transform parent)
        {
            var s = MakeSite("Old Mine", parent, 1213, 798, 11, 0);
            s.Floor = s.PathHeight + 0.25f;
            s.Level(0, 0, 4, 1.7f);
            s.Level(4, 2.4f, 2.6f, 2);
            void Beam(float x, float z, float y, Vector3 size, float roll) =>
                Block(s.Props, wood, s.Above(x, z, y) - s.Props.position, size, Quaternion.Euler(0, s.Facing, roll));
            // Two frames, one behind the other, and darkness.
            foreach (var f in new[] { (z: -2f, tilt: 3f), (z: -3.5f, tilt: -4f) })
            {
                Beam(-1.6f, f.z, 1.35f, new Vector3(0.36f, 3.3f, 0.36f), f.tilt);
                Beam(1.6f, f.z, 1.35f, new Vector3(0.36f, 3.3f, 0.36f), f.tilt * 0.5f);
                Beam(0.1f, f.z, 3.05f, new Vector3(4.3f, 0.38f, 0.42f), f.tilt * 0.8f);
            }
            Beam(-1.85f, -3.2f, 1.3f, new Vector3(0.1f, 3.2f, 2.8f), 0);
            Beam(1.85f, -3.2f, 1.3f, new Vector3(0.1f, 3.2f, 2.8f), 0);
            Beam(0, -3.3f, 3.28f, new Vector3(4.2f, 0.12f, 3), 0);
            Block(s.Props, dark, s.Above(0, -4.2f, 1.4f) - s.Props.position, new Vector3(3.7f, 3.6f, 0.1f), Quaternion.Euler(0, s.Facing, 0));
            Beam(-0.5f, -2.3f, 1.2f, new Vector3(2.9f, 0.22f, 0.05f), 28); // nailed shut once, then broken open
            // Rocks around and above the mouth.
            void Rock(float x, float z, float yaw, float scale, float height) =>
                s.AddNature(Stones, x, z, yaw, scale, Mathf.Min(0, s.Floor - s.At(x, z).y) + height);
            Rock(-5, -3, 20, 1.3f, -0.1f);
            Rock(-5, -4.4f, 40, 1.2f, 0.7f);
            Rock(5, -3, 165, 1.3f, -0.1f);
            Rock(4.8f, -4.5f, 205, 1.1f, 0.8f);
            s.AddNature(Stones, 0.4f, -3.9f, -85, 0.85f, s.Floor + 3.3f - s.At(0.4f, -3.9f).y);
            s.AddNature(Stones, -1.8f, 3.2f, 60, 0.6f, -0.1f);
            s.Add("Miscellaneous/wagon", 3.4f, 1.7f, 65, 1.15f, 0.2f).Rotate(0, 0, 18);
            s.Add("Miscellaneous/Pile of planks/pile_of_planks.002", -3.6f, 0.9f, 24);
            s.Add("Miscellaneous/basket", 2.1f, -0.7f, 40, 1.2f);
            s.Torch(s.At(-2.3f, -0.9f));
            s.Finish("OldMine");
        }

        /// The ruin at the high pass: part of a round wall on the edge of a drop, and the stump of its tower.
        static void BorderFort(Transform parent)
        {
            var s = MakeSite("Border Fort", parent, 1312, 1009, -18, 0.19f);
            s.Level(1.5f, -1, 9.5f, 7);
            s.Level(-12, -3, 6, 6);
            s.Trail(1, 7, true);
            // The pieces are quarter rings; a yaw of angle + 45 turns one to that angle.
            s.AddAbove("Castle walls/Tower/tower_destroyed", 1.5f, -1, 200 + 45, -0.3f);
            s.AddAbove("Castle walls/Tower/tower", 1.5f, -1, 290 + 45, -2.1f);
            s.AddAbove("Castle walls/Tower/tower.007", 1.5f, -1, 110 + 45, -1.2f);
            foreach (var q in new[] { (piece: "tower_small_enter", angle: 62, y: -0.2f), (piece: "tower_small", angle: 152, y: -0.2f), (piece: "tower_small", angle: 242, y: -0.2f),
                                      (piece: "tower_small_destroyed", angle: 332, y: -0.2f), (piece: "tower_small_destroyed", angle: 242, y: 5.8f) })
                s.AddAbove("Castle walls/Tower/" + q.piece, -12.2f, -3, q.angle + 45, q.y);
            // Fallen masonry.
            s.Add("Castle walls/stone_quarter_wall", 6.6f, 5, 35, 0.55f, -0.5f).Rotate(20, 0, 14);
            s.Add("Castle walls/stone_quarter_wall", -4.6f, 4.6f, -20, 0.4f, -0.2f).Rotate(-12, 0, 25);
            s.AddNature(Stones, 4.4f, 6.3f, 40, 0.9f, -0.1f);
            s.AddNature(Stones, -5.4f, 6, 160, 1.2f, -0.1f);
            s.AddNature(Stones, 3.8f, -4.8f, 70, 1.1f, -0.1f);
            s.Fire(1.6f, -2, 0.9f, 15, 14); // someone was here tonight
            s.Add("Miscellaneous/half_tree", -0.4f, -3.4f, 75, 0.45f, 0.18f);
            s.Add("Storage/crate", 4.7f, -2.4f, 60);
            s.Add("Miscellaneous/Boxes/box.004", 5.6f, -0.6f, 15);
            s.Add("Miscellaneous/rack_for_weapons_small", -2.8f, -5.3f, -20);
            s.Shield(s.At(4.5f, -1.4f, 0.4f), Quaternion.Euler(65, s.Facing, 0), true);
            s.Banner(s.At(6.2f, 2), s.Facing + 15, 5.5f, -6);
            s.Torch(s.At(-12.6f, -3.2f), true, 13, 12);
            s.Finish("BorderFort");
        }

        /// Seen from far below: gallows on a bare hilltop.
        static void GallowsHill(Transform parent)
        {
            var s = MakeSite("Gallows Hill", parent, 1230, 1088, -20, 1);
            s.Floor = s.At(2, -1).y; // the crown of the hill, not the average around it
            s.Level(0.5f, -0.5f, 3.4f, 6);
            s.Level(4.6f, -2, 2.2f, 5);
            s.Clear(-1, 5, 3.4f);
            s.Clear(1, 9.5f, 3);
            void Rope(float x, float z, float top, float length)
            {
                Block(s.Props, bone, s.Above(x, z, top - length / 2) - s.Props.position, new Vector3(0.04f, length, 0.04f), Quaternion.Euler(0, 20, 0));
                foreach (float side in new[] { -0.13f, 0.13f })
                    Block(s.Props, bone, s.Above(x + side, z, top - length - 0.17f) - s.Props.position, new Vector3(0.04f, 0.4f, 0.04f), Quaternion.Euler(0, s.Facing, side * -90));
            }
            s.AddAbove("Columns/wood_column.005", -2.1f, 0, 8, -1).Rotate(0, 0, 2);
            s.AddAbove("Columns/wood_column.005", 2, 0.3f, -5, -1.2f).Rotate(0, 0, -3);
            s.AddAbove("Miscellaneous/tree", 0, 0.15f, -3, 4.75f, 0.55f).Rotate(0, 0, 2);
            Rope(-0.8f, 0.1f, 4.6f, 1.5f);
            Rope(0.7f, 0.18f, 4.6f, 1.1f);
            // One post with an arm, and an iron cage below it.
            s.AddAbove("Wall Support/wood_column.008", 5, -2.6f, 35, -1.1f).Rotate(3, 0, 0);
            Vector2 arm = new Vector2(Mathf.Sin(35 * Mathf.Deg2Rad), Mathf.Cos(35 * Mathf.Deg2Rad)) * 2.8f;
            Block(s.Props, bone, s.Above(5 + arm.x, -2.6f + arm.y, 3.75f) - s.Props.position, new Vector3(0.05f, 1.5f, 0.05f), Quaternion.identity);
            s.AddAbove("Miscellaneous/cage", 5 + arm.x, -2.6f + arm.y, 17, 2.25f, 0.95f);
            s.Add("Miscellaneous/trunk", 0.6f, 0.4f, 0, 0.8f, -0.05f);
            s.AddNature(DeadTree, -5.5f, -3, 60, 0.75f, -0.4f);
            s.AddNature(Stones, -3.6f, 1.6f, 25, 0.8f, -0.2f);
            foreach (var p in new[] { new Vector2(-1.8f, 4.6f), new Vector2(0.4f, 6.1f), new Vector2(2.8f, 4.2f) })
                s.Cross(s.At(p.x, p.y), s.Facing + Some(25), Random.Range(0.9f, 1.5f), Some(14));
            s.Torch(s.At(-0.4f, 2), true, 15, 14);
            s.Finish("GallowsHill");
        }

        /// Overgrown graves in the dead forest, around what is left of a chapel.
        static void Graveyard(Transform parent)
        {
            var s = MakeSite("Dead Graveyard", parent, 1236, 1238, 18, 0.13f);
            s.Level(0, -1, 8.5f, 6);
            s.Level(-6.5f, 2, 4.5f);
            s.Level(6, -5, 5.5f);
            s.Trail(-1, 7, true);
            // Chapel: one arch still stands between broken walls.
            s.AddAbove("Castle walls/stone_half_gate.001", 5.2f, -8, 8, -0.4f);
            s.AddAbove("Castle walls/stone_half_wall", -0.7f, -7.2f, 8, -0.9f).Rotate(0, 0, 2);
            s.AddAbove("Castle walls/stone_quarter_wall", 8.1f, -8.4f, 8, -0.7f);
            s.AddAbove("Castle walls/stone_quarter_wall", 9, -4.4f, 95, -1.7f).Rotate(0, 0, -5);
            s.Add("Castle walls/stone_quarter_wall", 1.6f, -4.6f, 50, 0.45f, -0.3f).Rotate(15, 0, 22);
            s.AddNature(Stones, 6.4f, -4.7f, 20, 1, -0.1f);
            s.AddNature(Stones, -3, -8.2f, 110, 1.2f, -0.1f);
            s.Add("Miscellaneous/granite_panel", 4.5f, -5.2f, 14, 0.8f, 0.15f); // altar stone
            foreach (var p in new[] { new Vector2(4.2f, -5.1f), new Vector2(4.75f, -5.4f) }) Kit.Flame(s.Props, s.At(p.x, p.y, 0.42f), 0.09f);
            Kit.PointLight(s.Lights, s.At(4.4f, -5, 1.6f), 12, 9);
            // Graves: scattered, never closer than 1.5 m, leaning in all directions.
            var graves = new List<Vector2>();
            for (int k = 0; k < 160 && graves.Count < 21; k++)
            {
                var p = k % 3 == 0 ? new Vector2(-6.5f, 2) + Random.insideUnitCircle * 4.3f : new Vector2(-0.5f, 0.5f) + Vector2.Scale(Random.insideUnitCircle, new Vector2(8, 5.6f));
                bool trail = p.y > 2 && Mathf.Abs(p.x + 1) < 1.5f, chapel = p.y < -2.8f && p.x > -2.5f;
                if (trail || chapel || graves.Any(g => (g - p).sqrMagnitude < 2.3f)) continue;
                graves.Add(p);
                float yaw = Some(28), kind = Random.value;
                if (kind < 0.3f) { s.Cross(s.At(p.x, p.y), s.Facing + yaw, Random.Range(1f, 1.9f), Some(17)); continue; }
                var stone = s.Add("Miscellaneous/granite_panel", p.x, p.y, yaw, 1, kind > 0.88f ? 0.1f : Random.Range(0.15f, 0.5f));
                if (kind <= 0.88f) stone.Rotate(90 + Some(20), 0, Some(13)); // the others have fallen over
                stone.localScale = Vector3.Scale(stone.localScale, new Vector3(Random.Range(0.36f, 0.48f), 0.6f, Random.Range(0.5f, 0.72f)));
            }
            // What is left of the enclosure.
            s.Wall("Castle walls/Short/wall_short.002", -10.4f, 0.4f, 74, 6, -1.0f, 2);
            s.Wall("Castle walls/Short/wall_short.002", -7.5f, 6.2f, -17, 6, -1.3f);
            s.Wall("Castle walls/Short/wall_short.002", 7.2f, 4.4f, 24, 6, -0.9f, -2);
            s.Add("Columns/Stone/stone_column.001", -2.9f, 7.4f, 12, 0.7f, -1.2f).Rotate(5, 0, 7);
            s.AddNature(DeadTree, -4.2f, -5, 200, 0.85f, -0.2f);
            Kit.Flame(s.Props, s.At(-6.6f, 2.6f, 0.2f), 0.1f);
            Kit.PointLight(s.Lights, s.At(-6.4f, 2.9f, 1), 9, 5);
            s.Finish("Graveyard");
        }

        /// Small shrines left by travellers. Some are cared for, some have sunk.
        static void ShrineRow(Transform parent)
        {
            var s = MakeSite("Shrine Row", parent, 1305, 1272, 0, 0);
            void Shrine(int on, float right, float size, float sunk, float lean, bool lit, bool light)
            {
                var p = s.Beside(on, right, -sunk);
                var t = Kit.Group("Shrine", s.Props, p);
                Kit.Put("Miscellaneous/granite_panel", t, p + Vector3.up * 0.08f, 5, 0.62f);
                Kit.Put("Columns/Stone/stone_column.001", t, p + Vector3.down * 3, 0, 0.9f);
                Block(t, wood, new Vector3(0, 1.36f, 0), new Vector3(0.95f, 0.07f, 0.8f), Quaternion.identity);
                Block(t, wood, new Vector3(0, 1.72f, -0.32f), new Vector3(0.85f, 0.7f, 0.06f), Quaternion.identity);
                Block(t, wood, new Vector3(-0.3f, 2.2f, 0.02f), new Vector3(0.8f, 0.06f, 1f), Quaternion.Euler(0, 0, 38));
                Block(t, wood, new Vector3(0.3f, 2.2f, 0.02f), new Vector3(0.8f, 0.06f, 1f), Quaternion.Euler(0, 0, -38));
                if (lit) Kit.Flame(t, p + Vector3.up * 1.52f, 0.1f);
                var toPath = RightOf(PathDirection(s.Index + on)) * -Mathf.Sign(right);
                t.rotation = Quaternion.Euler(lean, Yaw(toPath) + Some(16), lean * -0.8f);
                t.localScale = Vector3.one * size;
                if (light) Kit.PointLight(s.Lights, p + new Vector3(toPath.x, 0, toPath.y) * 0.9f + Vector3.up * 1.9f, 10, 8);
                s.ClearAt(p, 1.7f);
            }
            Shrine(-10, 5.1f, 1.05f, 0.1f, 3, true, true);
            Shrine(-7, 5.9f, 0.8f, 0.5f, -11, false, false);
            Shrine(-1, -4.9f, 1.2f, 0.1f, 2, true, false);
            Shrine(3, 5.4f, 0.9f, 0.3f, 8, true, false);
            Shrine(11, -4.7f, 1, 0.1f, -4, true, true);
            Shrine(13, -6.6f, 0.75f, 0.7f, 15, false, false);
            Kit.Put("Chairs/Benches/bench.001", s.Props, s.Beside(1, -5.8f, -0.05f), s.PathYaw(1) + 96, 0.9f);
            Kit.Put("Miscellaneous/Vases/vase", s.Props, s.Beside(-9, 4.4f), 0, 0.5f);
            Kit.Put("Miscellaneous/Vases/vase.001", s.Props, s.Beside(4, 4.8f), 0, 0.55f);
            s.Finish("ShrineRow");
        }

        /// In a hollow behind a hump: from the path one sees only a gap in the trees and a faint glow.
        static void WolfDen(Transform parent)
        {
            var s = MakeSite("Wolf Den", parent, 1446, 1205, -29, 0.25f);
            s.Level(0, 0, 5, 7);
            s.Level(0, -6, 6, 7); // solid ground below the boulders
            s.Level(-4, 2.6f, 3);
            s.Trail(-1, 5, false);
            s.AddNature("EA_Environment_Nature_Root_2c_PRE", 0, -2.4f, 0, 1.15f, -0.2f);
            Block(s.Props, dark, s.Above(0, -4.4f, 0.8f) - s.Props.position, new Vector3(3, 2.2f, 0.2f), Quaternion.Euler(0, s.Facing, 0));
            s.AddNature(Stones, 0.2f, -6, 0, 3, -0.2f);
            s.AddNature(Stones, 0.8f, -5.8f, 160, 2.2f, 1.6f);
            s.AddNature(Stones, -5, -2.6f, 75, 2.2f, -0.2f);
            s.AddNature(Stones, 5.4f, -1.4f, -55, 2.6f, -0.3f);
            s.AddNature(Stones, 4.2f, 3.8f, 10, 1, -0.2f);
            s.Add("Miscellaneous/half_tree", 3.6f, 2.6f, 60, 0.9f, 0.2f);
            // Bones, and the pack of someone who did not get away.
            for (int k = 0; k < 13; k++)
            {
                var p = Random.insideUnitCircle * 2.6f;
                Block(s.Props, bone, s.At(p.x - 0.6f, p.y + 0.6f, 0.05f) - s.Props.position, new Vector3(0.07f, 0.06f, Random.Range(0.25f, 0.7f)), Quaternion.Euler(Some(12), Random.Range(0, 360), 0));
            }
            for (int k = 0; k < 4; k++) // ribs
                Block(s.Props, bone, s.At(-2.4f + k * 0.2f, 1.6f, 0.2f) - s.Props.position, new Vector3(0.04f, 0.55f, 0.06f), Quaternion.Euler(18 - k * 5, s.Facing, 0));
            s.Add("Miscellaneous/bag", -4.6f, 2.9f, 50, 0.8f, 0.2f).Rotate(80, 0, 0);
            s.Sword(s.At(-3.9f, 3.6f), Quaternion.Euler(20, 70, 8));
            Kit.Flame(s.Props, s.At(-3.6f, 2.3f, 0.12f), 0.1f);
            Kit.PointLight(s.Lights, s.At(-3.4f, 2.3f, 0.9f), 10, 7);
            s.Finish("WolfDen");
        }

        /// A hut on the bank with a deck on stilts; upstream the waterfall shows through the mist.
        static void FisherShack(Transform parent)
        {
            var s = MakeSite("Fisher Shack", parent, 1653, 1343, 13, 0.14f);
            s.Level(3.5f, 0, 5.2f, 3.5f);
            s.Clear(-1, 3, 3);
            s.Clear(2, -6, 6);
            s.Clear(9, -9, 5); // open view to the waterfall
            s.Clear(15, -15, 5);
            const float x = 4, tilt = 10;
            s.AddAbove("Walls/Doors/wood_wall_enter.002", x, 3, 180, -0.85f);
            s.AddAbove("Walls/Windows/wood_wall_window", x, -1, 0, -0.2f);
            foreach (float side in new[] { -2.95f, 2.95f })
            {
                var wall = s.AddAbove("Walls/wood_wall.016", x + side, 1, 90, -0.55f);
                wall.localScale = Vector3.Scale(wall.localScale, new Vector3(0.66f, 1, 1));
                wall.Rotate(0, 0, tilt);
            }
            var roof = s.AddAbove("Platforms/platform.004", x, 3.6f, 180, 3.14f);
            roof.localScale = Vector3.Scale(roof.localScale, new Vector3(1.15f, 1, 1.35f));
            roof.Rotate(-tilt, 0, 0);
            // Deck over the slope down to the river.
            for (int k = 0; k < 2; k++) s.AddAbove("Platforms/platform.005", x - 1, -1 - k * 3.98f, 180, 0.16f + k * 0.01f);
            foreach (var p in new[] { new Vector2(0.4f, -4.8f), new Vector2(5.6f, -5), new Vector2(0.5f, -8.6f), new Vector2(5.5f, -8.5f), new Vector2(3.1f, -8.6f) })
                s.AddAbove("Columns/wood_column.004", p.x, p.y, Some(8), -6);
            for (int k = 0; k < 3; k++) // railing on one side only
                s.AddAbove("Fences/Small/fence", 5.9f, -4.6f - k * 1.42f, 90, 0.2f);
            // Rods, net and catch.
            foreach (var r in new[] { new Vector2(1.2f, 205), new Vector2(1.9f, 176) })
                Block(s.Props, wood, s.Above(r.x, -9.3f, 1.2f) - s.Props.position, new Vector3(0.04f, 3.4f, 0.04f), Quaternion.Euler(0, s.Facing + r.y, 0) * Quaternion.Euler(52, 0, 0));
            s.AddAbove("Miscellaneous/Windbreaks/windbreak.002", 1.6f, -2.6f, 80, 0.2f, 0.75f);
            s.AddAbove("Miscellaneous/Barrels/barrel.003", 5, -2.2f, 30, 0.2f, 0.85f);
            s.AddAbove("Miscellaneous/basket", 3.6f, -7.3f, 10, 0.2f);
            s.AddAbove("Miscellaneous/bucket", 2.7f, -7.7f, 0, 0.2f);
            s.AddAbove("Chairs/chair", 1.7f, -8.1f, 200, 0.2f);
            s.Add("Miscellaneous/firewood", 0, 0.6f, 85, 0.9f);
            s.Add("Miscellaneous/half_tree", -1.4f, 3.2f, 20, 0.5f, 0.18f);
            Kit.Lamp(s.Lights, s.Above(4.9f, -8.2f, 0.18f), s.Facing + 160);
            Kit.Flame(s.Props, s.Above(5.6f, 0.4f, 0.95f), 0.1f);
            Kit.PointLight(s.Lights, s.Above(x + 0.4f, 0.8f, 1.7f), 8, 9); // shines out through door and window
            s.Finish("FisherShack");
        }

        /// High above the path behind a crooked palisade. Below it, a barricade forces the king to one side.
        static void BanditCamp(Transform parent)
        {
            var s = MakeSite("Bandit Camp", parent, 1519, 1433, -34, 0.3f);
            s.Level(0, 0, 11, 6);
            s.Level(-9, -3, 7.2f, 6);
            s.Trail(-1, 11, true);
            var line = new[] { new Vector2(-4, 10.3f), new Vector2(-10, 7.6f), new Vector2(-14.6f, 1), new Vector2(-13.8f, -6.6f), new Vector2(-7, -9.6f), new Vector2(2, -8.6f),
                               new Vector2(8.7f, -6.3f), new Vector2(10.6f, 1), new Vector2(7, 7.8f), new Vector2(2, 10.3f) };
            string[] panels = { "Fences/big_fence", "Fences/big_fence.001", "Fences/big_fence.002", "Fences/big_fence.003" };
            for (int i = 0; i < line.Length - 1; i++)
            {
                Vector2 a = line[i], b = line[i + 1], d = (b - a).normalized;
                int count = Mathf.RoundToInt(Vector2.Distance(a, b) / 2.7f);
                float step = Vector2.Distance(a, b) / count, yaw = Yaw(d) - 90;
                for (int k = 0; k < count; k++)
                {
                    if (i == 4 && k == 1) continue; // a gap nobody repaired
                    var p = a + d * ((k + 0.5f) * step);
                    s.AddAbove(panels[Random.Range(0, 4)], p.x, p.y, yaw + Some(5) + (Random.value < 0.5f ? 180 : 0), Random.Range(-0.7f, -0.1f)).Rotate(Some(5), 0, Some(5));
                }
            }
            void Tent(float x, float z, float yaw, float scale) => Kit.Place(tent, s.Lights, s.Above(x, z, 0), s.Facing + yaw, scale);
            Tent(-10, -5.4f, 28, 1.15f);
            Tent(-10.6f, 1.2f, 104, 1);
            Tent(4.4f, -4.4f, -22, 1.05f);
            // Lookout beside the gate, above the path.
            foreach (var p in new[] { new Vector2(4.1f, 5.1f), new Vector2(7, 5), new Vector2(4, 8.2f), new Vector2(6.9f, 8.1f) }) s.AddAbove("Columns/wood_column.004", p.x, p.y, 0, -2.2f);
            s.AddAbove("Platforms/platform.001", 7.1f, 4.7f, 0, 3.6f);
            var rail = s.AddAbove("Fences/Small/fence_half.003", 4.1f, 8.4f, 0, 3.65f);
            rail.localScale = Vector3.Scale(rail.localScale, new Vector3(2, 0.9f, 1));
            for (int k = 0; k < 9; k++) // ladder
                Block(s.Props, wood, s.Above(5.5f, 3.6f + k * 0.12f, 0.35f + k * 0.4f) - s.Props.position, new Vector3(0.7f, 0.06f, 0.06f), Quaternion.Euler(0, s.Facing, 0));
            foreach (float side in new[] { -0.35f, 0.35f })
                Block(s.Props, wood, s.Above(5.5f + side, 4.1f, 1.9f) - s.Props.position, new Vector3(0.08f, 4.1f, 0.08f), Quaternion.Euler(0, s.Facing, 0) * Quaternion.Euler(16.7f, 0, 0));
            s.Torch(s.Above(6.6f, 7.7f, 3.75f), true, 20, 20); // the glimpse from below
            s.Fire(-2.2f, -0.6f, 1.4f, 20, 22);
            s.Add("Miscellaneous/trunk", 0.4f, 0.3f, 20, 0.9f, -0.05f);
            s.Add("Miscellaneous/half_tree", -3.2f, -2.6f, 98, 0.6f, 0.22f);
            s.Add("Chairs/Benches/bench.001", -4.9f, 0.6f, 60);
            s.Add("Miscellaneous/cage", 8, -2.4f, 20, 1.5f);
            s.Add("Miscellaneous/cage", 7.9f, -0.1f, -12, 1.35f);
            s.Add("Miscellaneous/rack_for_weapons", -8, 5.8f, -28);
            s.Add("Storage/chest", -7.4f, -6.2f, 40);
            s.Add("Complex prefabs/Boxes", -1.5f, -6.4f, 15, 0.9f);
            s.Add("Miscellaneous/Barrels/barrel", 1.8f, -5.9f);
            s.Add("Tables/table", -5.2f, 4.5f, 66);
            s.Banner(s.At(-4.6f, 9), s.Facing + 170, 5, 5);
            Kit.PointLight(s.Lights, s.Above(-9.2f, -2, 2), 11, 7);
            s.Finish("BanditCamp");

            // The barricade: the right part of the path stays open.
            var low = Kit.Group("Barricade", s.Lights.parent, s.Beside(13, -5));
            void Bar(string piece, int on, float right, float yaw, float scale, float lift, Vector3 turn) =>
                Kit.Put(piece, low, s.Beside(on, right, lift), s.PathYaw(on) + yaw, scale).Rotate(turn);
            Bar("Fences/big_fence", 13, -4.5f, 6, 1, -0.5f, new Vector3(-8, 0, 3));
            Bar("Fences/big_fence.001", 13, -7.4f, -9, 1, -0.2f, new Vector3(5, 0, -5));
            Bar("Miscellaneous/Boxes/box.002", 12, -4.1f, 20, 1, -0.05f, Vector3.zero);
            Bar("Miscellaneous/Boxes/box.004", 12, -5.6f, -10, 1, -0.05f, Vector3.zero);
            Bar("Miscellaneous/Barrels/barrel.003", 14, -5, 0, 1, -0.05f, Vector3.zero);
            Bar("Miscellaneous/wagon", 14, 5.2f, 80, 1.3f, 0.25f, new Vector3(0, 0, 24));
            Bar("Miscellaneous/half_tree", 11, 6.6f, 30, 0.8f, 0.25f, Vector3.zero);
            s.ClearAt(s.Beside(13, -6), 3.2f);
            s.ClearAt(s.Beside(13, 5.4f), 2.6f);
            Kit.Merge(low, "LandB_Barricade", true, Cull);
        }

        /// An old border wall fell long ago. The path squeezes through the gap, about 5 m wide.
        static void CollapsedWall(Transform parent)
        {
            var s = MakeSite("Collapsed Wall", parent, 1407, 1455, 0, 0);
            var direction = PathDirection(s.Index);
            float yaw = Yaw(direction); // local x of a piece then points right of the path
            // side: from the path centre to the middle of the piece; bend: metres along the path, so the line is not straight.
            void Piece(string name, float side, float bend, float length, float lift, float turn, float tilt)
            {
                var c = Route[s.Index] + RightOf(direction) * side + direction * bend;
                s.WallAt("Castle walls/" + name, c, yaw + turn, length, lift, tilt);
                Kit.Clearings.Add(new Vector3(c.x, c.y, length / 2 + 1.2f));
            }
            Piece("stone_half_wall", -4.1f, 0.1f, 2.4f, -1, 4, 2);
            Piece("stone_quarter_wall", -6.7f, 0.2f, 3, -0.9f, 7, -4);
            Piece("stone_half_wall_bottom.001", -11.1f, 0.9f, 6, -1.5f, 10, 3);
            Piece("stone_wall", -18.6f, 2.8f, 6, -1.8f, 16, -2);
            Piece("stone_quarter_wall", 4.6f, -0.2f, 3, -1.7f, -5, -3);
            Piece("stone_half_wall_bottom.001", 9, -0.5f, 6, -0.6f, -3, 2);
            Piece("stone_wall", 14.9f, -0.6f, 6, -1.3f, 2, 0);
            Piece("stone_half_wall", 20.2f, 0.4f, 2.4f, -3, 14, 6);
            // Fallen blocks and rubble, clear of the path.
            foreach (var b in new[] { (on: 3, right: 6.4f, size: 0.45f), (on: -3, right: -7f, size: 0.5f), (on: 4, right: -10.5f, size: 0.35f) })
                Kit.Put("Castle walls/stone_quarter_wall", s.Props, s.Beside(b.on, b.right, -0.25f), b.right * 40, b.size).Rotate(14, 0, 21);
            foreach (var r in new[] { (on: 2, right: 5.6f, size: 0.7f), (on: -2, right: -6.2f, size: 0.8f), (on: -3, right: 9.5f, size: 1.1f) })
            {
                var p = s.Beside(r.on, r.right, -0.1f) - s.Props.position;
                var local = Quaternion.Euler(0, -s.Facing, 0) * p;
                s.AddNature(Stones, local.x, local.z, r.right * 50, r.size, -0.1f);
            }
            s.Torch(s.Beside(-2, 4.6f), true, 16, 16);
            s.Finish("CollapsedWall");
        }

        /// The castle's guards: the king is nearly safe.
        static void Outpost(Transform parent)
        {
            var s = MakeSite("Castle Outpost", parent, 1410, 1527, -14, 0.14f);
            s.Level(0, 0, 6);
            s.Level(6, -2, 4.6f);
            s.Level(-4.5f, 2, 3.4f);
            void Tent(float x, float z, float yaw, float scale) => Kit.Place(tent, s.Lights, s.Above(x, z, 0), s.Facing + yaw, scale);
            Tent(-3.4f, -3.5f, -40, 1);
            Tent(6.6f, -3.6f, 17, 1.2f);
            s.Fire(1, -0.6f, 1.15f, 18, 18);
            s.Add("Chairs/Benches/bench", 0.6f, -3.3f, 6);
            s.Add("Chairs/Benches/bench.003", 3.9f, 0.4f, 78, 0.8f);
            s.Add("Miscellaneous/rack_for_weapons", -5.5f, 2.3f, 35);
            s.Add("Miscellaneous/Barrels/barrel", 8.6f, 0.3f);
            s.Add("Miscellaneous/Barrels/barrel.001", 9.6f, -0.7f, 40, 0.9f);
            s.Add("Miscellaneous/Boxes/box.005", 2.4f, -5, 12);
            s.Add("Miscellaneous/firewood", -0.9f, -5, -15, 0.85f);
            s.Add("Tables/table.004", -2.3f, 1.9f, 100, 0.85f);
            for (int k = 0; k < 4; k++) s.Spear(s.At(-6.2f + k * 0.5f, 2.6f - k * 0.3f), Quaternion.Euler(Some(4) - 9, s.Facing + 35, Some(5)), 2.5f);
            s.Shield(s.At(3.2f, 1.9f, 0.45f), Quaternion.Euler(70, s.Facing + 20, 0), true);
            s.Banner(s.Beside(-4, -4.9f), s.PathYaw(-4) + 90, 5.2f, 2);
            s.Banner(s.Beside(5, 5.2f), s.PathYaw(5) - 75, 4.6f, -4);
            s.ClearAt(s.Beside(5, 5.2f), 2);
            s.Torch(s.Beside(-5, -4.4f));
            Kit.Lamp(s.Lights, s.Beside(8, -4.4f), s.PathYaw(8) + 10);
            s.Finish("Outpost");
        }
    }
}
