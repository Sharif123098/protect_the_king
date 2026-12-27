using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// The workplaces of the castle: oven, shelf, wood, water, linen, horse shoes, stones and the king's table. On each lies what the people make and use up (TownStore), piece by piece.
    static partial class TownBuilder
    {
        /// A thing with goods on it, and a free place before it. pieces: where each lies, as seen from the thing.
        static Transform Station(Ware ware, string name, Vector3 wish, float wide, System.Func<Mesh> draw, (string name, System.Func<Mesh> draw)[] goods, (Vector3 at, float turn)[] pieces, Vector3? towards = null, float reach = 5, float before = 0.5f)
        {
            var thing = Prop(name, wish, wide, draw, false, towards ?? Nearest(wish), reach);
            if (thing == null) return null;
            if (!Stand(thing, wide + before, out var at)) { missing.Add("the way to " + name); return thing; }
            var parts = new List<GameObject>();
            for (int i = 0; i < pieces.Length; i++)
            {
                var one = goods[i % goods.Length];
                var mesh = Drawn(one.name, one.draw);
                var part = Child(thing, one.name);
                part.localPosition = pieces[i].at - Vector3.up * mesh.bounds.min.y;
                part.localRotation = Quaternion.Euler(0, pieces[i].turn, 0);
                Show(part.gameObject, mesh, looks[0]);
                parts.Add(part.gameObject);
            }
            thing.gameObject.AddComponent<TownStore>().Assign(ware, at, thing.position, parts.ToArray());
            Far(thing);
            return thing;
        }

        /// Free ground before it, else beside it or behind it.
        static bool Stand(Transform thing, float far, out Vector3 at)
        {
            foreach (float more in new[] { 0f, 0.15f, 0.35f })
                foreach (float turn in new[] { 0f, 20, -20, 40, -40, 70, -70, 110, -110, 180 })
                    if (Free(thing.position + Quaternion.Euler(0, turn, 0) * thing.forward * (far + more), 0, 0.6f, out at)) { taken.Add((at, 0.65f)); return true; }
            at = thing.position;
            return false;
        }

        /// Small things are not drawn from far away.
        static void Far(Transform thing)
        {
            var group = thing.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.022f, thing.GetComponentsInChildren<Renderer>(true)) });
            group.RecalculateBounds();
        }

        /// Somewhere without goods: a well, a door, the chapel.
        static void Endless(Ware ware, Vector3 wish, Vector3 look, float reach)
        {
            if (!Free(wish, reach, 0.7f, out var at)) { missing.Add(ware.ToString()); return; }
            taken.Add((at, 0.65f));
            Child(group, "Place " + ware).gameObject.AddComponent<TownStore>().Assign(ware, at, look, new GameObject[0]);
        }

        static (Vector3, float)[] Row(int many, System.Func<int, Vector3> at, System.Func<int, float> turn) => Enumerable.Range(0, many).Select(i => (at(i), turn(i))).ToArray();

        /// Kitchen, bakery, laundry and what belongs to the smithy, the stable and the wall.
        static void Workshops(int stop, int last)
        {
            var pot = group.Find("Cauldron");
            Vector3 kitchen = pot != null ? pot.position : Beside(stop - 22, 7.5f);
            var block = group.Find("Chopping Block");
            Vector3 wood = block != null ? block.position : Around(kitchen, 4);
            Vector3 hall = Module("Castle_GreatHall") is { } great ? great.position + Toward(great.position, Nearest(great.position)) * 6 : Beside(stop + 5, 7);

            var log = new (string, System.Func<Mesh>)[] { ("Split Log", SplitLog) };
            Station(Ware.Wood, "Wood Rack", wood + Toward(wood, kitchen) * -2.2f, 0.6f, () => Rack(1.5f), log, Row(10, i => V((i < 4 ? i - 1.5f : i < 7 ? i - 5 : i < 9 ? i - 7.5f : 0) * 0.2f, i < 4 ? 0.13f : i < 7 ? 0.29f : i < 9 ? 0.45f : 0.61f, i * 37 % 5 * 0.02f - 0.04f), i => i * 53 % 9 - 4));

            // The bakery
            var oven = Prop("Bread Oven", Around(kitchen, 5.5f), 0.85f, Oven, false, kitchen, 5);
            Vector3 bakery = oven != null ? oven.position : Around(kitchen, 5);
            Vector3 mouth = bakery;
            if (oven != null)
            {
                Stand(oven, 1.3f, out mouth);
                if (!Figure.Meshes.TryGetValue("Cooking Fire", out var fire) || fire == null) { fire = FigureBody.Glow("Cooking Fire", false, false); Figure.Meshes["Cooking Fire"] = fire; }
                var flame = Child(oven, "Fire");
                flame.localPosition = V(0, 0.72f, 0.42f);
                flame.localScale = V(0.55f, 0.34f, 0.4f);
                Show(flame.gameObject, fire, looks[1]);
                Far(oven);
            }
            Station(Ware.Fuel, "Wood Box", bakery + (oven != null ? oven.right * 1.7f : Vector3.right), 0.5f, () => Rack(1.1f), log, Row(6, i => V((i < 3 ? i - 1 : i < 5 ? i - 3.5f : 0) * 0.2f, i < 3 ? 0.13f : i < 5 ? 0.29f : 0.45f, i % 2 * 0.03f), i => i * 41 % 9 - 4), kitchen, 2.6f);
            var dough = Prop("Dough Table", bakery + (oven != null ? oven.forward * 2.4f - oven.right * 1.2f : Vector3.forward * 2), 0.6f, Dough, false, kitchen, 2.5f);
            Vector3 table = bakery;
            if (dough != null) { Stand(dough, 0.95f, out table); Far(dough); }
            var sack = new (string, System.Func<Mesh>)[] { ("Load Sack", () => LoadShape.Of(Cargo.Sack)) };
            Station(Ware.Meal, "Meal Pallet", (dough != null ? dough.position : bakery) - Toward(bakery, kitchen) * 0.8f, 0.45f, Pallet, sack, Row(4, i => i < 3 ? V(i == 2 ? 0 : i * 0.36f - 0.18f, 0.09f, i == 2 ? 0.2f : -0.12f) : V(0.01f, 0.4f, 0), i => i * 70), kitchen, 3);
            var loaf = new (string, System.Func<Mesh>)[] { ("Loaf", Loaf), ("Long Loaf", LongLoaf) };
            Station(Ware.Bread, "Bread Shelf", (dough != null ? dough.position : bakery) + Toward(bakery, kitchen) * 1.8f, 0.55f, Shelf, loaf, Row(9, i => V(i % 3 * 0.3f - 0.3f, 0.47f + i / 3 * 0.38f, 0.02f), i => i * 47 % 40 - 20), null, 3.5f);
            if (mouth != bakery && table != bakery) Make("Baker", Role.Worker, 4, Trade.Bake, Held.None, -1, new List<Vector3> { table, mouth }, new List<Vector3> { dough.position, oven.position }, false);
            else missing.Add("Baker");

            // The kitchen
            var bucket = new (string, System.Func<Mesh>)[] { ("Load Bucket", () => LoadShape.Of(Cargo.Bucket)) };
            Station(Ware.Water, "Water Barrel", Around(kitchen, 1.9f), 0.45f, Butt, bucket, Row(4, i => new[] { V(0.55f, 0, 0.1f), V(0.5f, 0, -0.27f), V(-0.55f, 0, 0.05f), V(-0.48f, 0, 0.38f) }[i], i => i * 80), kitchen, 2.5f, 0.55f);
            var bowl = new (string, System.Func<Mesh>)[] { ("Soup Bowl", Bowl) };
            Station(Ware.Soup, "Serving Board", Around(kitchen, 2.3f), 0.5f, () => Board(1.1f, 0.5f), bowl, Row(6, i => V(i % 3 * 0.32f - 0.32f, 0.78f, i / 3 * 0.24f - 0.12f), i => i * 61), kitchen, 3);
            void Helper(string name, Role role, int variant) { if (Free(Around(kitchen, 2.2f), 3, 0.8f, out var a) && Free(kitchen + Toward(kitchen, bakery) * 3, 3, 0.8f, out var b)) Make(name, role, variant, Trade.Help, Held.None, -1, new List<Vector3> { a, b }, new List<Vector3> { kitchen, kitchen }); else missing.Add(name); }
            Helper("Kitchen maid", Role.Villager, 3);
            Helper("Scullion", Role.Child, 1);
            var meal = new (string, System.Func<Mesh>)[] { ("Loaf", Loaf), ("Soup Bowl", Bowl), ("Long Loaf", LongLoaf), ("Soup Bowl", Bowl) };
            Station(Ware.Table, "King's Table", Beside(last - 11, -6.5f), 0.8f, Feast, meal, Row(8, i => V(i % 4 * 0.42f - 0.63f, 0.85f, i / 4 * 0.42f - 0.2f), i => i * 71 % 50), null, 5);

            // The laundry
            Vector3 well = Well(anchor);
            Endless(Ware.Well, well + Toward(well, kitchen) * 1.8f, well, 2.2f);
            var tub = Prop("Wash Tub", well + Quaternion.Euler(0, 70, 0) * Toward(well, anchor) * 4, 0.45f, Tub, false, well, 4);
            if (tub != null)
            {
                Stand(tub, 0.8f, out var washes);
                Far(tub);
                var cloth = new (string, System.Func<Mesh>)[] { ("Hung Sheet", () => Sheet(Ink.White, 0.62f)), ("Hung Shirt", () => Sheet(Ink.Pale, 0.44f)), ("Hung Cloak", () => Sheet(Ink.DeepBlue, 0.55f)) };
                // Its two posts stand far apart: both need free ground.
                Vector3 yard = tub.position + Toward(well, tub.position) * 2.6f, faces = tub.position;
                for (int i = 0; i < 60; i++)
                {
                    Vector3 wish = tub.position + Quaternion.Euler(0, i * 47, 0) * Vector3.forward * (2.4f + i * 0.06f), along = Vector3.Cross(Vector3.up, Toward(wish, tub.position));
                    if (!Free(wish, 0, 1.05f, out var middle) || !Free(middle + along * 1.5f, 0, 0.6f, out _) || !Free(middle - along * 1.5f, 0, 0.6f, out _) || !Free(middle + Toward(middle, tub.position), 0, 0.6f, out _)) continue;
                    yard = middle;
                    break;
                }
                var line = Station(Ware.Linen, "Washing Line", yard, 0.5f, Line, cloth, Row(5, i => V(i * 0.55f - 1.1f, 0, 0), i => 0), faces, 1.5f, 0.4f);
                if (line != null) foreach (int side in new[] { -1, 1 }) taken.Add((line.TransformPoint(side * 1.45f, 0, 0), 0.6f));
                var towards = line != null ? line.position : tub.position;
                if (line != null)
                {
                    // Cloths hang from the rope, they do not stand on the ground.
                    foreach (Transform part in line) part.localPosition = V(part.localPosition.x, 1.74f, 0);
                }
                Vector3 hangs = washes;
                if (line != null && Free(line.TransformPoint(0.55f, 0, -0.95f), 0.8f, 0.6f, out var place)) hangs = place;
                Make("Laundress", Role.Peasant, 1, Trade.Wash, Held.None, -1, new List<Vector3> { washes, hangs }, new List<Vector3> { tub.position, towards });
            }
            else missing.Add("Laundress");

            // Smithy and stable
            var shoe = new (string, System.Func<Mesh>)[] { ("Horse Shoe", Shoe) };
            var smith = people.FirstOrDefault(p => p.Title == "Smith");
            Vector3 forge = smith != null ? smith.Places[0] : anchor, board = forge;
            for (int i = 0; i < 90; i++) if (Free(forge + Quaternion.Euler(0, i * 50, 0) * Vector3.forward * (2.4f + i * 0.09f), 0, 0.9f, out var spot) && Free(spot + Toward(spot, Nearest(spot)) * 0.95f, 0, 0.6f, out _)) { board = spot; break; }
            if (smith != null) Station(Ware.Shoes, "Shoe Board", board, 0.4f, ShoeBoard, shoe, Row(8, i => V(i % 4 * 0.26f - 0.39f, i < 4 ? 1.12f : 0.72f, 0.075f), i => 0), null, 3);
            var master = people.FirstOrDefault(p => p.Title == "Stable boy") ?? people.FirstOrDefault(p => p.Title == "Groom");
            if (master != null) Station(Ware.Shod, "Shoeing Stand", Around(master.Places[0], 2.2f), 0.4f, Anvil, shoe, Row(5, i => V(-0.3f + i * 0.02f, 0.02f + i * 0.03f, 0.32f), i => i * 25), master.Places[0], 4);

            // Flour for the bakery, stones for the wall: brought by those who carry all day.
            void Ends(string title, Ware ware, string name, float wide, System.Func<Mesh> draw, (string, System.Func<Mesh>)[] goods, (Vector3, float)[] pieces, Vector3 near)
            {
                var thing = Station(ware, name, near, wide, draw, goods, pieces, null, 5);
                var who = people.FirstOrDefault(p => p.Title == title);
                if (thing != null && who != null && Stand(thing, wide + 0.5f, out var end)) who.Instead(1, end, thing.position);
            }
            var porter = people.FirstOrDefault(p => p.Title == "Porter");
            Ends("Porter", Ware.Flour, "Flour Pallet", 0.55f, Pallet, sack, Row(6, i => i < 4 ? V(i % 2 * 0.38f - 0.19f, 0.09f, i / 2 * 0.36f - 0.18f) : V(i == 4 ? -0.12f : 0.14f, 0.42f, i == 4 ? -0.05f : 0.08f), i => i * 65), porter != null ? porter.Places[1] : Beside(stop - 30, 8));
            var broken = Module("Castle_WallDamaged");
            var stone = new (string, System.Func<Mesh>)[] { ("Cut Stone", CutStone) };
            Ends("Mason", Ware.Stone, "Stone Sledge", 0.55f, Pallet, stone, Row(7, i => i < 4 ? V(i % 2 * 0.36f - 0.18f, 0.09f, i / 2 * 0.3f - 0.15f) : i < 6 ? V(i * 0.36f - 1.62f, 0.3f, 0.02f) : V(0.02f, 0.51f, 0), i => i * 37 % 14 - 7), broken != null ? broken.position + Toward(broken.position, Nearest(broken.position)) * 5.5f : Around(anchor, 14));

            Endless(Ware.Keep, hall, hall + Toward(anchor, hall) * 4, 5);
            var chapel = Module("Castle_Chapel");
            if (chapel != null) Endless(Ware.Chapel, chapel.position + Toward(chapel.position, Nearest(chapel.position)) * 7 + Vector3.right * 1.6f, chapel.position, 4);

            // What the others have beside them.
            void Beside_(string title, string name, float wide, System.Func<Mesh> draw)
            {
                var who = people.FirstOrDefault(p => p.InCastle && p.Title == title);
                if (who == null) return;
                var thing = Prop(name, Around(who.Places[0], 2.3f), wide, draw, false, who.Places[0], 3);
                if (thing != null) Far(thing);
            }
            Beside_("Dyer", "Dye Vats", 0.6f, Vats);
            Beside_("Rope maker", "Rope Coils", 0.4f, Coils);
            Beside_("Falconer", "Falcon Perch", 0.3f, Falcon);
            Beside_("Carter", "Wheel Stand", 0.5f, Wheel);
            Beside_("Hen wife", "Hen House", 0.6f, HenHouse);
        }

        // ---------------------------------------------------------------- Things

        static Mesh SplitLog()
        {
            var s = new Shape(true) { Tone = 0.08f };
            s.Rod(V(0, 0.08f, -0.26f), V(0, 0.08f, 0.26f), 0.085f, 0.08f, Ink.Bark, 7);
            foreach (int side in new[] { -1, 1 }) s.Rod(V(0, 0.08f, side * 0.26f), V(0, 0.08f, side * 0.266f), 0.072f, 0.07f, Ink.Straw, 7, -0.05f);
            return s.Finish("Split Log", null);
        }

        /// Two beams on the ground and a post at each corner, with logs between them.
        static Mesh Rack(float high)
        {
            var s = new Shape(true) { Tone = 0.06f };
            foreach (float z in new[] { -0.18f, 0.18f }) s.Box(V(0, 0.06f, z), V(1.02f, 0.1f, 0.09f), Ink.Wood);
            for (int i = 0; i < 4; i++) s.Rod(V(i % 2 * 0.98f - 0.49f, 0, i / 2 * 0.36f - 0.18f), V(i % 2 * 1.04f - 0.52f, high * 0.7f, i / 2 * 0.36f - 0.18f), 0.035f, 0.03f, Ink.Bark, 6, i * 0.03f);
            foreach (float x in new[] { -0.51f, 0.51f }) s.Rod(V(x, high * 0.62f, -0.2f), V(x, high * 0.62f, 0.2f), 0.022f, 0.022f, Ink.Rope, 5);
            for (int i = 0; i < 9; i++) s.Box(V(Mathf.Sin(i * 2.4f) * 0.55f, 0.012f, Mathf.Cos(i * 1.7f) * 0.42f), V(0.09f, 0.014f, 0.035f), Ink.Straw, Quaternion.Euler(0, i * 53, 0)); // chips
            return s.Finish("Wood Rack", null);
        }

        /// Clay over stones, with a mouth full of embers and a short chimney. The baker's peel leans on it.
        static Mesh Oven()
        {
            var s = new Shape(true) { Tone = 0.06f };
            s.Loft(14, Ink.Grey, new[] { new Ring(0, 0.8f), new Ring(0.3f, 0.78f), new Ring(0.6f, 0.76f) });
            for (int i = 0; i < 15; i++) { var way = Quaternion.Euler(0, i * 24, 0); s.Box(way * V(0, 0.16f + i % 2 * 0.24f, 0.77f), V(0.27f, 0.2f, 0.1f), i % 3 == 0 ? Ink.OldBone : Ink.Grey, way, i % 4 * 0.05f - 0.08f); }
            s.Loft(14, Ink.Rust, new[] { new Ring(0.6f, 0.72f), new Ring(0.8f, 0.72f), new Ring(1.05f, 0.6f), new Ring(1.25f, 0.38f), new Ring(1.34f, 0.12f) });
            s.Rod(V(0, 1.2f, -0.3f), V(0, 1.85f, -0.34f), 0.13f, 0.11f, Ink.Rust, 9, -0.06f);
            s.Rod(V(0, 1.82f, -0.34f), V(0, 1.86f, -0.34f), 0.14f, 0.14f, Ink.Umber, 9);
            for (int i = 0; i < 7; i++) { float a = Mathf.Lerp(-90, 90, i / 6f) * Mathf.Deg2Rad; s.Box(V(Mathf.Sin(a) * 0.3f, 0.68f + Mathf.Cos(a) * 0.29f, 0.7f), V(0.13f, 0.12f, 0.16f), i % 2 == 0 ? Ink.Grey : Ink.OldBone, Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg)); }
            s.Ball(V(0, 0.68f, 0.69f), V(0.25f, 0.24f, 0.03f), Ink.Black, 0, 10, 4);
            s.Ball(V(0, 0.67f, 0.7f), V(0.2f, 0.07f, 0.05f), Ink.EmberGlow, 0, 9, 3);
            s.Box(V(0, 0.62f, 0.8f), V(0.7f, 0.06f, 0.2f), Ink.OldBone);
            s.Rod(V(0.6f, 0, 0.72f), V(0.48f, 1.5f, 0.46f), 0.016f, 0.016f, Ink.Wood, 6);
            s.Box(V(0.465f, 1.68f, 0.43f), V(0.26f, 0.4f, 0.02f), Ink.Wood, Quaternion.Euler(-9, 0, 4), 0.06f);
            return s.Finish("Bread Oven", null);
        }

        static void Legs(Shape s, float wide, float deep, float high) { for (int i = 0; i < 4; i++) s.Rod(V((i % 2 * 2 - 1) * wide, 0, (i / 2 * 2 - 1) * deep), V((i % 2 * 2 - 1) * wide * 0.94f, high, (i / 2 * 2 - 1) * deep * 0.94f), 0.035f, 0.032f, Ink.Wood, 6); }

        static Mesh Dough()
        {
            var s = new Shape(true) { Tone = 0.08f };
            Legs(s, 0.52f, 0.26f, 0.8f);
            s.Box(V(0, 0.83f, 0), V(1.24f, 0.06f, 0.66f), Ink.Wood);
            s.Rod(V(0.02f, 0.861f, 0.02f), V(0.02f, 0.865f, 0.02f), 0.24f, 0.22f, Ink.White, 11);
            s.Ball(V(0, 0.87f, 0.04f), V(0.17f, 0.085f, 0.14f), Ink.Bone, -20, 10, 5, 0.1f);
            foreach (var (x, z) in new[] { (0.4f, 0.12f), (0.42f, -0.14f), (-0.4f, 0.16f) }) s.Ball(V(x, 0.875f, z), V(0.09f, 0.055f, 0.075f), Ink.Bone, -30, 8, 4, 0.06f);
            s.Rod(V(-0.46f, 0.89f, -0.18f), V(-0.14f, 0.89f, -0.22f), 0.03f, 0.03f, Ink.Straw, 8);
            return s.Finish("Dough Table", null);
        }

        static Mesh Pallet()
        {
            var s = new Shape(true) { Tone = 0.04f };
            foreach (float x in new[] { -0.32f, 0, 0.32f }) s.Box(V(x, 0.03f, 0), V(0.08f, 0.06f, 0.84f), Ink.Wood, null, -0.05f);
            for (int i = 0; i < 5; i++) s.Box(V(0, 0.075f, i * 0.18f - 0.36f), V(0.86f, 0.03f, 0.14f), Ink.Wood, Quaternion.Euler(0, i * 31 % 5 - 2, 0), i % 2 * 0.06f);
            return s.Finish("Meal Pallet", null);
        }

        static Mesh Shelf()
        {
            var s = new Shape(true) { Tone = 0.07f };
            foreach (float x in new[] { -0.52f, 0.52f }) { s.Box(V(x, 0.72f, 0), V(0.05f, 1.44f, 0.34f), Ink.Wood); }
            for (int i = 0; i < 3; i++) s.Box(V(0, 0.45f + i * 0.38f, 0.01f), V(1.02f, 0.035f, 0.36f), Ink.Wood, null, i * 0.03f);
            s.Box(V(0, 1.5f, 0.03f), V(1.24f, 0.04f, 0.52f), Ink.Straw, Quaternion.Euler(9, 0, 0), -0.1f);
            s.Box(V(0, 0.13f, 0), V(0.9f, 0.2f, 0.28f), Ink.Rope, null, -0.06f);
            return s.Finish("Bread Shelf", null);
        }

        static Mesh Loaf()
        {
            var s = new Shape(true) { Tone = 0.12f };
            s.Ball(V(0, 0.04f, 0), V(0.125f, 0.085f, 0.115f), Ink.Straw, -35, 10, 5, -0.12f);
            foreach (float turn in new[] { 0f, 90 }) s.Box(V(0, 0.122f, 0), V(0.13f, 0.012f, 0.016f), Ink.Cloth, Quaternion.Euler(0, turn, 0));
            return s.Finish("Loaf", null);
        }

        static Mesh LongLoaf()
        {
            var s = new Shape(true) { Tone = 0.12f };
            s.Ball(V(0, 0.035f, 0), V(0.075f, 0.065f, 0.16f), Ink.Brown, -35, 9, 6, 0.08f);
            for (int i = -1; i <= 1; i++) s.Box(V(0, 0.095f - Mathf.Abs(i) * 0.008f, i * 0.07f), V(0.07f, 0.012f, 0.014f), Ink.Cloth, Quaternion.Euler(0, 28, 0));
            return s.Finish("Long Loaf", null);
        }

        static Mesh Bowl()
        {
            var s = new Shape(true) { Tone = 0.1f };
            s.Loft(10, Ink.Wood, new[] { new Ring(0, 0.05f), new Ring(0.03f, 0.085f), new Ring(0.075f, 0.1f) });
            s.Rod(V(0, 0.07f, 0), V(0, 0.079f, 0), 0.088f, 0.086f, Ink.Gold, 10, -0.05f);
            foreach (var (x, z) in new[] { (0.03f, 0.02f), (-0.035f, 0.01f), (0.005f, -0.04f) }) s.Ball(V(x, 0.08f, z), V(0.016f, 0.01f, 0.014f), Ink.Red, -90, 5, 3);
            s.Rod(V(0.05f, 0.07f, -0.02f), V(0.15f, 0.13f, -0.05f), 0.007f, 0.006f, Ink.Straw, 5);
            return s.Finish("Soup Bowl", null);
        }

        static Mesh Board(float wide, float deep)
        {
            var s = new Shape(true) { Tone = 0.08f };
            foreach (float x in new[] { -0.36f, 0.36f }) { s.Rod(V(x, 0, -0.2f), V(x, 0.74f, 0.08f), 0.026f, 0.026f, Ink.Wood, 5); s.Rod(V(x, 0, 0.2f), V(x, 0.74f, -0.08f), 0.026f, 0.026f, Ink.Wood, 5); }
            s.Box(V(0, 0.76f, 0), V(wide, 0.04f, deep), Ink.Wood);
            return s.Finish("Serving Board", null);
        }

        static Mesh Butt()
        {
            var s = new Shape(true) { Tone = 0.08f };
            s.Loft(14, Ink.Wood, new[] { new Ring(0, 0.27f), new Ring(0.22f, 0.32f), new Ring(0.5f, 0.335f), new Ring(0.8f, 0.3f) }, true);
            foreach (float y in new[] { 0.12f, 0.62f }) s.Rod(V(0, y, 0), V(0, y + 0.05f, 0), 0.325f, 0.33f, Ink.Iron, 14);
            s.Rod(V(0, 0.7f, 0), V(0, 0.705f, 0), 0.295f, 0.295f, Ink.DeepBlue, 14, 0.12f);
            s.Rod(V(0.2f, 0.66f, 0.05f), V(0.36f, 0.98f, 0.12f), 0.012f, 0.012f, Ink.Wood, 5);
            return s.Finish("Water Barrel", null);
        }

        /// A cloth on it, candles that are not lit yet, and places for eight.
        static Mesh Feast()
        {
            var s = new Shape(true) { Tone = 0.08f };
            foreach (float x in new[] { -0.72f, 0.72f }) { s.Box(V(x, 0.4f, 0), V(0.1f, 0.78f, 0.5f), Ink.Wood); s.Box(V(x, 0.04f, 0), V(0.14f, 0.08f, 0.8f), Ink.Wood); }
            s.Box(V(0, 0.8f, 0), V(1.86f, 0.06f, 0.94f), Ink.Wood);
            s.Box(V(0, 0.836f, 0), V(1.88f, 0.014f, 0.5f), Ink.Crimson);
            foreach (int side in new[] { -1, 1 }) { s.Box(V(side * 0.943f, 0.7f, 0), V(0.012f, 0.28f, 0.5f), Ink.Crimson, null, -0.06f); s.Box(V(side * 0.946f, 0.575f, 0), V(0.014f, 0.03f, 0.5f), Ink.Gold); }
            foreach (float x in new[] { -0.42f, 0.42f }) { s.Rod(V(x, 0.84f, 0.02f), V(x, 0.99f, 0.02f), 0.05f, 0.014f, Ink.Gold, 8); s.Rod(V(x, 0.99f, 0.02f), V(x, 1.14f, 0.02f), 0.018f, 0.016f, Ink.Bone, 7); }
            s.Rod(V(0, 0.84f, 0.04f), V(0, 1, 0.04f), 0.06f, 0.04f, Ink.Steel, 9);
            return s.Finish("King's Table", null);
        }

        static Mesh Tub()
        {
            var s = new Shape(true) { Tone = 0.08f };
            s.Loft(14, Ink.Wood, new[] { new Ring(0.02f, 0.36f), new Ring(0.24f, 0.41f), new Ring(0.46f, 0.44f) }, true);
            foreach (float y in new[] { 0.1f, 0.36f }) s.Rod(V(0, y, 0), V(0, y + 0.04f, 0), 0.4f + y * 0.1f, 0.405f + y * 0.1f, Ink.Iron, 14);
            s.Rod(V(0, 0.37f, 0), V(0, 0.375f, 0), 0.42f, 0.42f, Ink.Blue, 14, 0.1f);
            for (int i = 0; i < 11; i++) s.Ball(V(Mathf.Sin(i * 2.4f) * 0.09f * Mathf.Sqrt(i), 0.38f, Mathf.Cos(i * 2.4f) * 0.09f * Mathf.Sqrt(i)), Vector3.one * (0.04f + i % 3 * 0.012f), Ink.White, 0, 7, 3, i % 2 * 0.06f);
            s.Box(V(0.1f, 0.55f, -0.24f), V(0.32f, 0.6f, 0.03f), Ink.Wood, Quaternion.Euler(18, 8, 0), 0.05f);
            for (int i = 0; i < 6; i++) s.Box(V(0.1f, 0.4f + i * 0.07f, -0.27f + i * 0.022f + 0.02f), V(0.28f, 0.02f, 0.03f), Ink.Wood, Quaternion.Euler(18, 8, 0), -0.1f);
            return s.Finish("Wash Tub", null);
        }

        static Mesh Line()
        {
            var s = new Shape(true) { Tone = 0.06f };
            foreach (int side in new[] { -1, 1 }) { s.Rod(V(side * 1.5f, 0, 0), V(side * 1.42f, 1.95f, 0), 0.045f, 0.035f, Ink.Wood, 6); s.Rod(V(side * 1.42f, 1.78f, -0.18f), V(side * 1.42f, 1.78f, 0.18f), 0.02f, 0.02f, Ink.Wood, 5); }
            for (int i = 0; i < 8; i++) { float a = i / 4f - 1, b = (i + 1) / 4f - 1; s.Rod(V(a * 1.42f, 1.74f + a * a * 0.05f, 0), V(b * 1.42f, 1.74f + b * b * 0.05f, 0), 0.008f, 0.008f, Ink.Rope, 4); }
            s.Loft(9, Ink.Rope, new[] { new Ring(0, 0.18f), new Ring(0.14f, 0.23f), new Ring(0.24f, 0.25f) }, true);
            return s.Finish("Washing Line", null);
        }

        /// Hangs down from its upper edge at height 0, in soft folds.
        static Mesh Sheet(Ink ink, float wide)
        {
            var s = new Shape(true) { Tone = 0.1f };
            const int Parts = 7;
            float high = wide * 1.5f;
            for (int i = 0; i < Parts; i++)
            {
                float x0 = (i / (float)Parts - 0.5f) * wide, x1 = ((i + 1) / (float)Parts - 0.5f) * wide, z0 = i % 2 * 0.05f, z1 = (i + 1) % 2 * 0.05f;
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 a = V(x0, 0.02f, z0 * 0.2f), b = V(x1, 0.02f, z1 * 0.2f), c = V(x1, -high + i % 3 * 0.02f, z1), d = V(x0, -high + (i + 2) % 3 * 0.02f, z0);
                    if (side > 0) s.Facet(Vector3.forward, ink, i % 2 * 0.1f - 0.05f, a, b, c, d); else s.Facet(Vector3.back, ink, i % 2 * -0.1f + 0.02f, a, b, c, d);
                }
            }
            return s.Finish("Hung Sheet", null);
        }

        static Mesh Shoe()
        {
            var s = new Shape(true) { Tone = 0.12f };
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-140, 140, i / 9f) * Mathf.Deg2Rad, b = Mathf.Lerp(-140, 140, (i + 1) / 9f) * Mathf.Deg2Rad;
                s.Rod(V(Mathf.Sin(a) * 0.07f, 0.085f + Mathf.Cos(a) * 0.085f, 0), V(Mathf.Sin(b) * 0.07f, 0.085f + Mathf.Cos(b) * 0.085f, 0), 0.014f, 0.014f, Ink.Steel, 5);
            }
            return s.Finish("Horse Shoe", null);
        }

        /// A board with nails for horse shoes, tongs and a hammer.
        static Mesh ShoeBoard()
        {
            var s = new Shape(true) { Tone = 0.06f };
            foreach (float x in new[] { -0.56f, 0.56f }) { s.Rod(V(x, 0, 0), V(x, 1.62f, 0), 0.04f, 0.035f, Ink.Wood, 6); s.Rod(V(x, 0.02f, -0.4f), V(x, 0.9f, 0), 0.025f, 0.025f, Ink.Wood, 5); }
            for (int i = 0; i < 3; i++) s.Box(V(0, 0.72f + i * 0.33f, 0.03f), V(1.2f, 0.29f, 0.035f), Ink.Wood, null, i % 2 * 0.07f - 0.04f);
            for (int i = 0; i < 8; i++) s.Rod(V(i % 4 * 0.26f - 0.39f, (i < 4 ? 1.12f : 0.72f) + 0.15f, 0.04f), V(i % 4 * 0.26f - 0.39f, (i < 4 ? 1.12f : 0.72f) + 0.16f, 0.1f), 0.008f, 0.008f, Ink.Iron, 4);
            s.Rod(V(0.5f, 1.48f, 0.07f), V(0.44f, 0.98f, 0.07f), 0.012f, 0.01f, Ink.Iron, 5);
            s.Rod(V(0.45f, 1.48f, 0.07f), V(0.51f, 0.98f, 0.07f), 0.012f, 0.01f, Ink.Iron, 5);
            return s.Finish("Shoe Board", null);
        }

        static Mesh Anvil()
        {
            var s = new Shape(true) { Tone = 0.06f };
            s.Loft(10, Ink.Bark, new[] { new Ring(0, 0.24f), new Ring(0.25f, 0.21f), new Ring(0.48f, 0.2f) });
            s.Box(V(0, 0.53f, 0), V(0.18f, 0.1f, 0.22f), Ink.Iron);
            s.Box(V(0, 0.63f, 0), V(0.15f, 0.1f, 0.42f), Ink.Iron, null, 0.08f);
            s.Rod(V(0, 0.64f, 0.2f), V(0, 0.66f, 0.42f), 0.05f, 0.01f, Ink.Iron, 7);
            s.Box(V(-0.3f, 0.01f, 0.32f), V(0.34f, 0.02f, 0.3f), Ink.Wood);
            return s.Finish("Shoeing Stand", null);
        }

        static Mesh CutStone()
        {
            var s = new Shape(true) { Tone = 0.06f };
            s.Box(V(0, 0.1f, 0), V(0.33f, 0.2f, 0.26f), Ink.Grey, null, 0.03f, 0.96f);
            s.Box(V(0.05f, 0.205f, -0.03f), V(0.12f, 0.012f, 0.1f), Ink.OldBone, Quaternion.Euler(0, 24, 0));
            return s.Finish("Cut Stone", null);
        }

        static Mesh Vats()
        {
            var s = new Shape(true) { Tone = 0.08f };
            foreach (var (x, z, ink) in new[] { (-0.42f, 0f, Ink.Blue), (0.42f, 0.1f, Ink.Crimson) })
            {
                s.At(V(x, 0, z));
                s.Loft(12, Ink.Wood, new[] { new Ring(0, 0.31f), new Ring(0.25f, 0.35f), new Ring(0.5f, 0.36f) }, true);
                s.Rod(V(0, 0.34f, 0), V(0, 0.385f, 0), 0.362f, 0.364f, Ink.Iron, 12);
                s.Rod(V(0, 0.42f, 0), V(0, 0.425f, 0), 0.33f, 0.33f, ink, 12, 0.05f);
                s.Rod(V(-0.1f, 0.3f, 0.02f), V(0.22f, 1.15f, 0.1f), 0.016f, 0.016f, Ink.Wood, 5);
                s.Box(V(0.3f, 0.42f, 0.14f), V(0.18f, 0.24f, 0.05f), ink, Quaternion.Euler(0, 25, -10), 0.12f);
            }
            return s.Finish("Dye Vats", null);
        }

        static Mesh Coils()
        {
            var s = new Shape(true) { Tone = 0.08f };
            foreach (var (x, z, many, r) in new[] { (0f, 0f, 5, 0.27f), (0.5f, 0.12f, 3, 0.21f) })
                for (int k = 0; k < many; k++)
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6, b = a + Mathf.PI / 6, y = 0.03f + k * 0.055f, out_ = r - k % 2 * 0.012f;
                        s.Rod(V(x + Mathf.Sin(a) * out_, y, z + Mathf.Cos(a) * out_), V(x + Mathf.Sin(b) * out_, y, z + Mathf.Cos(b) * out_), 0.03f, 0.03f, Ink.Rope, 5, k % 2 * 0.05f);
                    }
            return s.Finish("Rope Coils", null);
        }

        /// The falcon sleeps on her perch, with a hood over her eyes.
        static Mesh Falcon()
        {
            var s = new Shape(true) { Tone = 0.1f };
            s.Rod(V(0, 0, 0), V(0, 1.15f, 0), 0.04f, 0.03f, Ink.Wood, 6);
            for (int i = 0; i < 3; i++) { var way = Quaternion.Euler(0, i * 120, 0); s.Rod(way * V(0, 0.02f, 0.28f), V(0, 0.3f, 0), 0.022f, 0.022f, Ink.Wood, 5); }
            s.Rod(V(-0.3f, 1.16f, 0), V(0.3f, 1.16f, 0), 0.028f, 0.028f, Ink.Leather, 7);
            var lean = Quaternion.Euler(-14, 0, 0);
            s.Ball(V(0, 1.36f, 0), V(0.085f, 0.16f, 0.09f), Ink.OldBone, -90, 9, 6, 0, lean);
            foreach (int side in new[] { -1, 1 }) { s.Ball(V(side * 0.07f, 1.34f, -0.03f), V(0.03f, 0.17f, 0.075f), Ink.Umber, -90, 7, 6, 0.05f, lean); s.Rod(V(side * 0.035f, 1.18f, 0.02f), V(side * 0.035f, 1.25f, 0.01f), 0.014f, 0.018f, Ink.Gold, 5); }
            s.Box(V(0, 1.13f, -0.1f), V(0.07f, 0.2f, 0.02f), Ink.Umber, Quaternion.Euler(-12, 0, 0));
            s.Ball(V(0, 1.55f, 0.03f), V(0.06f, 0.062f, 0.066f), Ink.Leather, -90, 8, 5);
            s.Rod(V(0, 1.54f, 0.085f), V(0, 1.515f, 0.12f), 0.014f, 0.003f, Ink.Black, 5);
            s.Rod(V(0, 1.6f, 0.02f), V(0, 1.66f, 0), 0.012f, 0.02f, Ink.Crimson, 5);
            return s.Finish("Falcon Perch", null);
        }

        /// A wagon wheel on a block, with the tools and the pot of grease.
        static Mesh Wheel()
        {
            var s = new Shape(true) { Tone = 0.07f };
            const float R = 0.48f;
            Vector3 hub = V(0, 0.62f, 0);
            for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7, b = a + Mathf.PI / 7; Vector3 p = hub + V(Mathf.Sin(a), Mathf.Cos(a), 0) * R, q = hub + V(Mathf.Sin(b), Mathf.Cos(b), 0) * R; s.Rod(p, q, 0.042f, 0.042f, Ink.Wood, 6, i % 2 * 0.05f); if (i % 2 == 0) s.Rod(hub, p, 0.024f, 0.02f, Ink.Wood, 5); }
            s.Rod(hub - V(0, 0, 0.12f), hub + V(0, 0, 0.12f), 0.075f, 0.075f, Ink.Umber, 9);
            foreach (float x in new[] { -0.3f, 0.3f }) s.Box(V(x, 0.08f, 0), V(0.16f, 0.16f, 0.4f), Ink.Wood);
            foreach (float x in new[] { -0.6f, 0.6f }) s.Rod(V(x, 0, -0.12f), hub + V(x * 0.1f, 0.02f, -0.1f), 0.025f, 0.025f, Ink.Wood, 5);
            s.Loft(9, Ink.Iron, new[] { new Ring(0, 0.09f), new Ring(0.12f, 0.1f) });
            return s.Finish("Wheel Stand", null);
        }

        static Mesh HenHouse()
        {
            var s = new Shape(true) { Tone = 0.07f };
            Legs(s, 0.42f, 0.32f, 0.42f);
            s.Box(V(0, 0.7f, 0), V(0.98f, 0.58f, 0.78f), Ink.Wood);
            for (int i = 0; i < 5; i++) s.Box(V(i * 0.2f - 0.4f, 0.7f, 0.395f), V(0.015f, 0.56f, 0.01f), Ink.Umber);
            foreach (int side in new[] { -1, 1 }) s.Box(V(0, 1.1f, side * 0.24f), V(1.14f, 0.05f, 0.6f), Ink.Straw, Quaternion.Euler(side * 34, 0, 0), side * 0.06f);
            s.Box(V(0.16f, 0.62f, 0.4f), V(0.26f, 0.32f, 0.02f), Ink.Black);
            s.Box(V(0.16f, 0.23f, 0.68f), V(0.24f, 0.03f, 0.72f), Ink.Wood, Quaternion.Euler(37, 0, 0));
            for (int i = 0; i < 5; i++) s.Box(V(0.16f, 0.08f + i * 0.085f, 0.92f - i * 0.115f), V(0.24f, 0.02f, 0.03f), Ink.Umber, Quaternion.Euler(37, 0, 0));
            s.Ball(V(0.16f, 0.6f, 0.37f), V(0.09f, 0.08f, 0.06f), Ink.White, -90, 7, 5);
            s.Ball(V(0.16f, 0.71f, 0.42f), V(0.04f, 0.045f, 0.045f), Ink.White, -90, 6, 4);
            s.Rod(V(0.16f, 0.7f, 0.46f), V(0.16f, 0.69f, 0.49f), 0.012f, 0.002f, Ink.Gold, 4);
            return s.Finish("Hen House", null);
        }
    }
}
