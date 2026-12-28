using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// The small places of the yard: each has its own things, its own light and its own people. They look for free ground by themselves.
    static partial class LodgeBuilder
    {
        static readonly (string name, float wide, System.Action<Room> draw)[] corners_ =
        {
            ("Market", 5.2f, YardPlaces.Market), ("Garden Tavern", 4.6f, YardPlaces.Tavern), ("Puppets", 4.4f, YardPlaces.Puppets), ("Skittles", 4.2f, YardPlaces.Skittles), ("Kitchen Garden", 4.3f, YardPlaces.Garden),
            ("Wrestlers", 4, YardPlaces.Wrestlers), ("Roast", 4, YardPlaces.Roast), ("Washing Day", 3.9f, YardPlaces.Washing), ("Animals", 4.2f, YardPlaces.Animals), ("Playground", 4.1f, YardPlaces.Playground),
            ("Dance", 4.1f, YardPlaces.Dance), ("Juggler", 3.8f, YardPlaces.Juggler), ("Fortune Teller", 3.5f, YardPlaces.Fortune), ("Broken Cart", 3.7f, YardPlaces.Cartwright), ("Mason", 3.3f, YardPlaces.Mason), ("Fish and Pots", 4.2f, YardPlaces.Traders),
            ("Barber", 3, YardPlaces.Barber), ("Shrine", 3, YardPlaces.Shrine), ("Pumpkins", 3.1f, YardPlaces.Pumpkins), ("Painter", 2.9f, YardPlaces.Painter), ("Bees", 2.9f, YardPlaces.Bees), ("Chess", 2.8f, YardPlaces.Chess), ("Firewood", 3, YardPlaces.Firewood), ("Nap", 2.8f, YardPlaces.Nap)
        };

        static void Yard()
        {
            Physics.SyncTransforms();
            var on = new GameObject("Yard").transform;
            on.SetParent(root, false);
            var dice = new System.Random(41);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);

            // What is already there: seen things, spots of the castle's own people, feasts, doors.
            var busy = new List<(Vector2 at, float wide)>();
            var spots = Object.FindFirstObjectByType<CastleSpots>(FindObjectsInactive.Include);
            Displace(spots);
            for (int i = 0; i < spots.Count; i++) if (spots[i].nook != Nook.Outside) busy.Add((new Vector2(spots[i].at.x, spots[i].at.z), spots[i].nook == Nook.Walk ? 0.4f : 1));
            var revels = new SerializedObject(Object.FindFirstObjectByType<Revels>(FindObjectsInactive.Include)).FindProperty("sites");
            for (int i = 0; i < revels.arraySize; i++) { var p = ((Transform)revels.GetArrayElementAtIndex(i).objectReferenceValue).position; busy.Add((new Vector2(p.x, p.z), 7.5f)); }
            foreach (var door in doors) busy.Add((new Vector2(door.x, door.z), 2));
            foreach (var one in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (one.transform.IsChildOf(root)) continue;
                var b = one.bounds; float size = Mathf.Max(b.extents.x, b.extents.z);
                if (size > 6 || CastleDistance(b.center.x, b.center.z) > 0 || b.min.y > Kit.GroundAt(b.center.x, b.center.z) + 3) continue;
                busy.Add((new Vector2(b.center.x, b.center.z), size));
            }
            bool Fits(Vector2 p, float wide, float slope, float road)
            {
                if (CastleDistance(p.x, p.y) > -(wide + 2.5f) || PathDistance(p.x, p.y, out _) < wide + road) return false;
                foreach (var (at, w) in busy) if ((at - p).sqrMagnitude < (w + wide) * (w + wide)) return false;
                float ground = Kit.GroundAt(p.x, p.y), low = ground, high = ground;
                for (int k = 0; k < 8; k++) { float g = Kit.GroundAt(p.x + Mathf.Sin(k * 0.785f) * wide, p.y + Mathf.Cos(k * 0.785f) * wide); low = Mathf.Min(low, g); high = Mathf.Max(high, g); }
                if (high - low > slope * wide * 2) return false;
                var foot = V(p.x, ground, p.y);
                if (!NavMesh.SamplePosition(foot, out var hit, 0.6f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - ground) > 0.5f) return false;
                foreach (var body in Physics.OverlapCapsule(foot + Vector3.up * (high - ground + wide + 0.25f), foot + Vector3.up * (wide + 3.5f), wide + 0.3f, ~4, QueryTriggerInteraction.Ignore)) if (!(body is TerrainCollider)) return false;
                foreach (var body in Physics.OverlapBox(foot + Vector3.up * (high - ground + 1.4f), V(wide * 0.75f, 1, wide * 0.75f), Quaternion.identity, ~4, QueryTriggerInteraction.Ignore)) if (!(body is TerrainCollider)) return false;
                return true;
            }

            var free = new List<Vector2>();
            for (float x = 1425; x < 1712; x += 2.6f) for (float z = 1560; z < 1838; z += 2.6f) { var p = new Vector2(x + R(-1, 1), z + R(-1, 1)); if (Fits(p, 2.7f, 0.09f, 3)) free.Add(p); }
            var placed = new List<Vector2>(); int which = 0, plants = 0;
            var data = Kit.Ground.terrainData; Vector3 zero = Kit.Ground.transform.position; var trees = data.treeInstances.ToList();
            void Weed(Vector2 p, float wide) { plants += trees.RemoveAll(t => (new Vector2(zero.x + t.position.x * data.size.x, zero.z + t.position.z * data.size.z) - p).sqrMagnitude < wide * wide); }
            foreach (var (name, wide, draw) in corners_)
            {
                which++;
                // Rather far from the others, but not in the remotest corner.
                Vector2 best = default; float most = -1;
                foreach (var p in free)
                {
                    float near = placed.Count == 0 ? 30 : Mathf.Min(38, placed.Min(o => (o - p).magnitude)), worth = near + R(0, 9) - Mathf.Max(0, PathDistance(p.x, p.y, out _) - 34) * 0.4f;
                    if (worth > most && Fits(p, wide, 0.09f, 3)) { most = worth; best = p; }
                }
                if (most < 0) { told.Append("\nNO PLACE for ").Append(name); continue; }
                busy.Add((best, wide + 1.3f)); placed.Add(best); Weed(best, wide);
                // It opens to where people come from: the road.
                var foot = V(best.x, Kit.GroundAt(best.x, best.y), best.y); Vector2 to = default; float least = 9999;
                foreach (var p in Route) { float d = (p - best).sqrMagnitude; if (d < least) { least = d; to = p; } }
                var go = new GameObject(name).transform; go.SetParent(on, false);
                go.SetPositionAndRotation(foot, Quaternion.Euler(0, Mathf.Atan2(to.x - best.x, to.y - best.y) * Mathf.Rad2Deg + R(-25, 25), 0));
                var r = new Room { W = wide * 2, H = 9, X0 = -wide, X1 = wide, B = -wide, haunt = Haunt_(name), dice = new System.Random(which * 13), n = which * 3, ambient = new Color(0.21f, 0.2f, 0.22f) };
                draw(r);
                float Up(Vector3 p) { var w = go.TransformPoint(p); return Kit.GroundAt(w.x, w.z) - foot.y; }
                r.s.Lift(Up);
                var walls = new Solids();
                foreach (var (middle, size, turn) in r.solid) walls.Box(middle + Vector3.up * Up(middle), size, turn);
                for (int i = 0; i < r.lamps.Count; i++) { var l = r.lamps[i]; l.at += Vector3.up * Up(l.at); r.lamps[i] = l; }
                for (int i = 0; i < r.seats.Count; i++) { var seat = r.seats[i]; seat.at += Vector3.up * Up(seat.at); if (seat.other != Vector3.zero) seat.other += Vector3.up * Up(seat.other); r.seats[i] = seat; }
                for (int i = 0; i < r.sleepers.Count; i++) { var b = r.sleepers[i]; b.center += Vector3.up * Up(b.center); r.sleepers[i] = b; }
                Thing("Things", Bake(r, "Yard " + name), painted, go, Vector3.zero);
                Hold(walls, "Yard " + name + " Walls", go, false);
                Settle(r, go, 32, false, null, null, V(0, 0, 0));
                var ring = go.gameObject.AddComponent<NavMeshObstacle>(); ring.shape = NavMeshObstacleShape.Capsule; ring.radius = wide - 0.2f; ring.height = 4; ring.carving = true;
                told.Append("\n").Append(name).Append(" at ").Append(foot.ToString("0.0")).Append(", seats ").Append(r.seats.Count);
            }
            // Between them, small things that somebody left: a puddle, a barrow, barrels, a post with a cloth.
            int small = 0;
            foreach (var p in free.OrderBy(p => Noise(p.x, p.y)).ToList())
            {
                if (small >= 46) break;
                if (!Fits(p, 1.25f, 0.12f, 2.2f)) continue;
                small++; busy.Add((p, 4.2f)); Weed(p, 1.2f);
                var foot = V(p.x, Kit.GroundAt(p.x, p.y), p.y);
                var go = new GameObject("Left Things").transform; go.SetParent(on, false); go.SetPositionAndRotation(foot, Quaternion.Euler(0, R(0, 360), 0));
                var r = new Room { W = 2, H = 9, X0 = -1, X1 = 1, B = -1, dice = new System.Random(small * 7), n = small * 5, ambient = new Color(0.24f, 0.23f, 0.25f) };
                YardPlaces.Small(r, small);
                float Up(Vector3 q) { var w = go.TransformPoint(q); return Kit.GroundAt(w.x, w.z) - foot.y; }
                r.s.Lift(Up);
                var walls = new Solids(); foreach (var (middle, size, turn) in r.solid) walls.Box(middle + Vector3.up * Up(middle), size, turn);
                Thing("Things", Bake(r, "Yard Small " + small), painted, go, Vector3.zero); Hold(walls, "Yard Small " + small + " Walls", go, false);
                if (r.solid.Count > 0) { var ring = go.gameObject.AddComponent<NavMeshObstacle>(); ring.shape = NavMeshObstacleShape.Capsule; ring.radius = 1; ring.height = 3; ring.carving = true; }
            }
            data.SetTreeInstances(trees.ToArray(), false); EditorUtility.SetDirty(data);
            told.Append("\nyard: free ").Append(free.Count).Append(", places ").Append(placed.Count).Append(", small ").Append(small).Append(", plants away ").Append(plants);
        }

        static HouseHaunt Haunt_(string name)
        {
            switch (name)
            {
                case "Market": case "Fish and Pots": return HouseHaunt.Market;
                case "Garden Tavern": case "Roast": return HouseHaunt.Tavern;
                case "Kitchen Garden": case "Bees": case "Pumpkins": return HouseHaunt.Garden;
                case "Skittles": case "Playground": case "Wrestlers": return HouseHaunt.Play;
                case "Puppets": case "Juggler": return HouseHaunt.Show;
                case "Dance": return HouseHaunt.Dance;
                case "Washing Day": return HouseHaunt.Laundry;
                case "Animals": return HouseHaunt.Barn;
                case "Broken Cart": case "Mason": return HouseHaunt.Workshop;
                case "Shrine": return HouseHaunt.Chapel;
                case "Painter": return HouseHaunt.Painter;
                default: return HouseHaunt.Yard;
            }
        }

        /// Spots that would lie in a house now move before its front.
        static void Displace(CastleSpots spots)
        {
            var kept = new SerializedObject(spots); var list = kept.FindProperty("spots"); int moved = 0;
            for (int i = 0; i < list.arraySize; i++)
            {
                var at = list.GetArrayElementAtIndex(i).FindPropertyRelative("at"); var look = list.GetArrayElementAtIndex(i).FindPropertyRelative("look");
                if ((Nook)list.GetArrayElementAtIndex(i).FindPropertyRelative("nook").enumValueIndex == Nook.Outside) continue;
                foreach (var (edge, a, b) in strips)
                {
                    Edge(edge, out var from, out var along, out var inward, out _);
                    float x = Vector3.Dot(at.vector3Value - from, along), z = Vector3.Dot(at.vector3Value - from, inward);
                    if (x < a - 0.6f || x > b + 0.6f || z < -1 || z > Back + Front + 0.8f) continue;
                    Vector3 way = inward * (Back + Front + 1.6f - z), to = at.vector3Value + way; to.y = Kit.GroundAt(to.x, to.z);
                    at.vector3Value = to; look.vector3Value += way; moved++;
                    break;
                }
            }
            kept.ApplyModifiedPropertiesWithoutUndo();
            told.Append("\nspots moved before the houses: ").Append(moved);
        }
    }

    /// What stands at each of them. The middle is at 0, z looks to the road.
    static class YardPlaces
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        const Role Man = Role.Villager, Woman = Role.Peasant, Smith = Role.Worker, Kid = Role.Child, Old = Role.Elder;

        // ---- Parts

        static void Post(Room r, float x, float z, float high, float thick = 0.09f) { r.s.Box(V(x, high / 2 - 0.15f, z), V(thick, high + 0.3f, thick), Ink.Bark, null, r.Odd()); r.Hard(V(x, high / 2, z), V(0.12f, high, 0.12f)); }
        /// A lantern on a post with an arm towards yaw.
        static void Lamp(Room r, float x, float z, float yaw, Ink ink, Color light, float strong = 1.3f) { Post(r, x, z, 2.7f); var way = Room.Yaw(yaw) * V(0, 0, 0.45f); r.s.Box(V(x, 2.6f, z) + way / 2, V(0.06f, 0.06f, 0.5f), Ink.Bark, Room.Yaw(yaw)); r.Lantern(x + way.x, 2.0f, z + way.z, ink, light, strong); }
        /// A rope with lights or small flags between two heads of posts.
        static void Garland(Room r, Vector3 a, Vector3 b, bool lights, int many = 9)
        {
            Vector3 last = a;
            for (int i = 1; i <= many; i++)
            {
                float t = i / (float)many; Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.4f; r.s.Rod(last, p, 0.008f, 0.008f, Ink.Rope, 3); last = p;
                if (i == many) break;
                var ink = i % 4 == 0 ? Ink.Crimson : i % 4 == 1 ? Ink.Gold : i % 4 == 2 ? Ink.Blue : Ink.Moss;
                if (lights) r.s.Ball(p - Vector3.up * 0.09f, V(0.06f, 0.08f, 0.06f), ink, -90, 7, 5, 0.35f); else r.s.Box(p - Vector3.up * 0.11f, V(0.16f, 0.16f, 0.012f), ink, Quaternion.LookRotation(Vector3.Cross(b - a, Vector3.up)) * Quaternion.Euler(0, 0, 45));
            }
            if (lights) r.Lamp((a + b) / 2 - Vector3.up * 0.6f, Room.Candle, 0.9f, 6, 0.1f);
        }
        static void Rope(Room r, Vector3 a, Vector3 b) => r.s.Rod(a, b, 0.014f, 0.014f, Ink.Rope, 4);
        /// A table with a striped roof; he who sells stands behind it.
        static void Stall(Room r, float x, float z, float yaw, Ink a, Ink b, string of)
        {
            var t = Room.Yaw(yaw); var at = V(x, 0, z); Vector3 P(float u, float y, float w) => at + t * V(u, y, w);
            var table = P(0, 0, 0.1f); r.Table(table.x, table.z, 2.1f, 0.85f, yaw, 0.82f);
            foreach (int i in new[] { -1, 1 }) { var p = P(i * 1.15f, 0, 0.55f); Post(r, p.x, p.z, 2.15f); p = P(i * 1.15f, 0, -1.15f); Post(r, p.x, p.z, 2.6f); }
            for (int i = 0; i < 8; i++) { var tilt = t * Quaternion.Euler(14.5f, 0, 0); r.s.Box(P(-1.23f + (i + 0.5f) * 0.3075f, 2.42f, -0.28f), V(0.31f, 0.03f, 2.15f), i % 2 == 0 ? a : b, tilt); r.s.Box(P(-1.23f + (i + 0.5f) * 0.3075f, 2.05f, 0.76f), V(0.29f, 0.24f, 0.02f), i % 2 == 0 ? a : b, t); }
            for (int i = 0; i < 7; i++)
            {
                var p = P(-0.85f + i * 0.28f, 0.82f, 0.1f + (i % 2 - 0.5f) * 0.36f);
                switch (of)
                {
                    case "green": r.s.Ball(p + Vector3.up * 0.09f, V(0.12f, 0.1f, 0.12f), i % 3 == 0 ? Ink.Moss : i % 3 == 1 ? Ink.Crimson : Ink.Rust, -90, 8, 5, r.Odd()); r.s.Ball(p + t * V(0.12f, 0.06f, 0.1f), V(0.07f, 0.07f, 0.07f), i % 2 == 0 ? Ink.Gold : Ink.Crimson, -90, 6, 4); break;
                    case "cloth": r.s.Box(p + Vector3.up * 0.09f, V(0.25f, 0.17f, 0.4f), i % 4 == 0 ? Ink.Violet : i % 4 == 1 ? Ink.Gold : i % 4 == 2 ? Ink.Blue : Ink.Crimson, t, r.Odd()); break;
                    case "fish": r.s.Ball(p + Vector3.up * 0.04f, V(0.06f, 0.04f, 0.18f), Ink.Steel, -90, 7, 4, r.Odd(), t * Quaternion.Euler(0, 20 + i * 9, 0)); r.s.Box(p + t * Quaternion.Euler(0, 20 + i * 9, 0) * V(0, 0.04f, -0.2f), V(0.1f, 0.02f, 0.07f), Ink.Steel, t * Quaternion.Euler(0, 20 + i * 9, 0)); break;
                    case "pots": r.Jug(p.x, p.y, p.z, i % 3 == 0 ? Ink.Rust : i % 3 == 1 ? Ink.DeepBlue : Ink.Moss); break;
                    default: if (i % 2 == 0) r.Loaf(p.x, p.y, p.z, i * 50); else r.Cheese(p.x, p.y, p.z); break;
                }
            }
            var light = P(0.55f, 1.62f, 0.35f); r.Lantern(light.x, light.y, light.z, Ink.Gold, Room.Candle, 1.2f);
        }
        static void Log(Room r, float x, float z, float long_, float yaw) { var way = Room.Yaw(yaw) * V(long_ / 2, 0, 0); r.s.Rod(V(x, 0.24f, z) - way, V(x, 0.24f, z) + way, 0.23f, 0.21f, Ink.Bark, 9); foreach (int a in new[] { -1, 1 }) r.s.Rod(V(x, 0.24f, z) + way * a, V(x, 0.24f, z) + way * (a * 1.012f), 0.2f, 0.2f, Ink.Straw, 9); r.Hard(V(x, 0.23f, z), V(long_, 0.46f, 0.4f), Room.Yaw(yaw)); }
        /// A beast that lies or stands; it breathes.
        static void Beast(Room r, float x, float z, float yaw, Ink hide, float k, bool lies, bool horns)
        {
            var t = Room.Yaw(yaw); var at = V(x, 0, z); float up = (lies ? 0.2f : 0.42f) * k; Vector3 P(float a, float b, float c) => at + t * V(a * k, 0, c * k) + Vector3.up * (up + b * k);
            r.s.Ball(P(0, 0.06f, 0), V(0.21f, 0.22f, 0.4f) * k, hide, -90, 11, 7, 0, t); r.s.Ball(P(0, 0.17f, 0.45f), V(0.12f, 0.13f, 0.17f) * k, hide, -90, 9, 6, 0.03f, t); r.s.Rod(P(0, 0.12f, 0.58f), P(0, 0.1f, 0.67f), 0.065f * k, 0.055f * k, horns ? hide : Ink.Skin, 7);
            foreach (int a in new[] { -1, 1 })
            {
                r.s.Ball(P(a * 0.11f, 0.28f, 0.4f), V(0.05f, 0.07f, 0.02f) * k, hide, -90, 6, 4, -0.05f, t); r.s.Ball(P(a * 0.08f, 0.21f, 0.57f), Vector3.one * 0.016f * k, Ink.Black, -90, 5, 3);
                if (horns) r.s.Rod(P(a * 0.05f, 0.28f, 0.42f), P(a * 0.1f, 0.46f, 0.32f), 0.022f * k, 0.006f * k, Ink.Bone, 5);
                foreach (int b in new[] { -1, 1 }) if (lies) r.s.Rod(P(a * 0.18f, -0.1f, b * 0.24f), P(a * 0.24f, -0.15f, b * 0.24f + 0.16f), 0.05f * k, 0.035f * k, hide, 6, -0.05f); else r.s.Rod(P(a * 0.12f, -0.05f, b * 0.24f), V(P(a * 0.12f, 0, b * 0.25f).x, 0, P(a * 0.12f, 0, b * 0.25f).z), 0.055f * k, 0.035f * k, hide, 6, -0.05f);
            }
            r.sleepers.Add(new Bounds(P(0, 0.2f, 0), V(0.5f, 0.3f, 0.5f) * k)); r.Hard(V(x, up, z), V(0.45f, up * 2 + 0.2f, 0.9f) * k, t);
        }
        static void Hen(Room r, float x, float z, float yaw, Ink ink) { var t = Room.Yaw(yaw); var at = V(x, 0, z); r.s.Ball(at + t * V(0, 0.17f, 0), V(0.085f, 0.09f, 0.13f), ink, -90, 8, 5, 0, t); r.s.Ball(at + t * V(0, 0.29f, 0.1f), V(0.045f, 0.055f, 0.05f), ink, -90, 7, 5, 0.03f, t); r.s.Box(at + t * V(0, 0.35f, 0.1f), V(0.012f, 0.05f, 0.06f), Ink.Crimson, t); r.s.Rod(at + t * V(0, 0.285f, 0.14f), at + t * V(0, 0.275f, 0.185f), 0.014f, 0.003f, Ink.Gold, 4); r.s.Box(at + t * V(0, 0.25f, -0.13f), V(0.03f, 0.13f, 0.08f), ink, t * Quaternion.Euler(-25, 0, 0), -0.06f); foreach (int a in new[] { -1, 1 }) r.s.Rod(at + t * V(a * 0.035f, 0, 0.01f), at + t * V(a * 0.035f, 0.1f, 0), 0.008f, 0.01f, Ink.Gold, 4); }
        /// A cat that sleeps, rolled up.
        static void Cat(Room r, float x, float y, float z, Ink ink) { for (int i = 0; i < 7; i++) { float a = i * 40 * Mathf.Deg2Rad; r.s.Ball(V(x + Mathf.Sin(a) * 0.12f, y + 0.07f, z + Mathf.Cos(a) * 0.12f), V(0.085f, 0.075f, 0.085f) * (1.05f - i * 0.05f), ink, -90, 7, 5, i % 2 * 0.03f); } r.s.Ball(V(x + 0.03f, y + 0.12f, z + 0.13f), V(0.06f, 0.055f, 0.06f), ink, -90, 7, 5, 0.04f); foreach (int a in new[] { -1, 1 }) r.s.Rod(V(x + 0.03f + a * 0.03f, y + 0.16f, z + 0.13f), V(x + 0.03f + a * 0.036f, y + 0.205f, z + 0.13f), 0.018f, 0.003f, ink, 4); r.sleepers.Add(new Bounds(V(x, y + 0.14f, z), V(0.4f, 0.12f, 0.4f))); }
        static void Fence(Room r, Vector3 a, Vector3 b) { int many = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 1.1f)); for (int i = 0; i <= many; i++) { var p = Vector3.Lerp(a, b, i / (float)many); r.s.Box(p + Vector3.up * 0.4f, V(0.09f, 1, 0.09f), Ink.Bark, null, r.Odd()); } foreach (float up in new[] { 0.4f, 0.75f }) r.s.Box((a + b) / 2 + Vector3.up * up, V(0.05f, 0.09f, (b - a).magnitude), r.Plank(), Quaternion.LookRotation(b - a), r.Odd()); r.Hard((a + b) / 2 + Vector3.up * 0.45f, V(0.1f, 0.9f, (b - a).magnitude), Quaternion.LookRotation(b - a)); }
        static void Fire(Room r, float x, float z, float strong = 1.9f) { for (int i = 0; i < 9; i++) { var p = V(x, 0.07f, z) + Room.Yaw(i * 40) * V(0, 0, 0.48f); r.s.Ball(p, V(0.15f, 0.12f, 0.13f), i % 2 == 0 ? Ink.Grey : Ink.Cloth, -90, 7, 5, r.Odd()); } for (int i = 0; i < 5; i++) { var way = Room.Yaw(i * 72) * V(0, 0, 0.36f); r.s.Rod(V(x, 0.05f, z) + way, V(x, 0.34f, z) - way * 0.15f, 0.05f, 0.04f, Ink.Bark, 5); } for (int i = 0; i < 7; i++) r.Flame(V(x, 0.3f + i % 3 * 0.13f, z) + Room.Yaw(i * 51) * V(0, 0, 0.13f), 0.15f); r.Lamp(V(x, 0.9f, z), Room.Fire, strong, 8, 1); r.Hard(V(x, 0.3f, z), V(0.9f, 0.6f, 0.9f)); }
        static void Pumpkin(Room r, float x, float y, float z, float k, float yaw, bool face)
        {
            var t = Room.Yaw(yaw); var at = V(x, y + 0.19f * k, z);
            for (int i = 0; i < 7; i++) r.s.Ball(at + t * Room.Yaw(i * 51.4f) * V(0, 0, 0.11f * k), V(0.11f, 0.19f, 0.13f) * k, Ink.Rust, -90, 7, 5, 0.12f + i % 2 * 0.05f, t * Room.Yaw(i * 51.4f)); r.s.Rod(at + Vector3.up * 0.16f * k, at + V(0.03f, 0.28f, 0) * k, 0.03f * k, 0.02f * k, Ink.DeepMoss, 5);
            if (!face) return;
            foreach (int a in new[] { -1, 1 }) r.s.Box(at + t * V(a * 0.08f * k, 0.05f * k, 0.232f * k), V(0.055f, 0.055f, 0.03f) * k, Ink.EmberGlow, t * Quaternion.Euler(0, 0, 45)); for (int i = 0; i < 5; i++) r.s.Box(at + t * V((i - 2) * 0.045f * k, (-0.06f - (i % 2) * 0.025f) * k, 0.236f * k), V(0.045f, 0.045f, 0.03f) * k, Ink.EmberGlow, t * Quaternion.Euler(0, 0, 45)); r.Lamp(at + t * V(0, 0, 0.5f), Room.Fire, 0.6f, 2.6f, 0.8f);
        }

        // ---- Places

        public static void Market(Room r)
        {
            Stall(r, -2.6f, -1.7f, 8, Ink.Crimson, Ink.White, "green"); Stall(r, 0.9f, -2.3f, -4, Ink.Blue, Ink.Straw, "cloth"); Stall(r, 3.6f, 0.4f, -78, Ink.Moss, Ink.Bone, "bread");
            r.Who(HouseDeed.Tell, Woman, -2.75f, -2.55f, 8); r.Who(HouseDeed.Chat, Man, 0.9f, -3.1f, -4); r.Who(HouseDeed.Tell, Old, 4.35f, 0.3f, -78);
            r.Who(HouseDeed.Argue, Woman, -2.2f, -0.55f, 190, 0, Held.Basket); r.Who(HouseDeed.Chat, Woman, 0.6f, -1.1f, 182, 0, Held.Basket); r.Who(HouseDeed.Listen, Kid, 1.5f, -1.05f, 200); r.Who(HouseDeed.Bread, Smith, 2.45f, 0.9f, 100, 0, Held.Bread);
            r.Who(HouseDeed.Stroll, Woman, -3.6f, 1.6f, 90, 0, Held.Basket, V(3, 0, 2.6f)); r.Basket(-3.9f, -0.9f, Ink.Crimson); r.Basket(-3.6f, -0.4f, Ink.Gold, 0, 0.8f); r.Sack(-0.7f, -2.6f); r.Crate(2.6f, -2.6f, 0.6f, 12); r.Barrel(4.2f, 2.2f, 0.9f); r.Crate(3.6f, 2.5f, 0.5f, 33); r.Fruit(3.6f, 0.5f, 2.5f); r.food = V(2.95f, 0.8f, 0.5f);
        }
        public static void Traders(Room r)
        {
            Stall(r, -1.7f, -1.2f, 22, Ink.DeepBlue, Ink.Bone, "fish"); Stall(r, 1.9f, -1.3f, -20, Ink.Violet, Ink.Gold, "pots");
            r.Who(HouseDeed.Chop, Smith, -2.05f, -2.0f, 22); r.Who(HouseDeed.Tell, Woman, 2.2f, -2.1f, -20); r.Who(HouseDeed.Grumble, Man, -1.1f, 0.2f, 205); r.Who(HouseDeed.Chat, Old, 1.5f, 0f, 165); r.Who(HouseDeed.Chat, Woman, 2.6f, 0.4f, 215, 0, Held.Basket);
            Cat(r, -0.2f, 0, -0.7f, Ink.Grey); r.Barrel(-3.3f, -0.6f, 0.9f); r.Barrel(-3.2f, 0.35f, 0.75f); for (int i = 0; i < 5; i++) r.Jug(3.3f + i % 2 * 0.3f, 0, -0.5f + i * 0.28f, i % 2 == 0 ? Ink.Rust : Ink.Cloth);
        }
        public static void Tavern(Room r)
        {
            r.Meal(-1.7f, 0.9f, 2.3f, 12, 0.85f, null, true, (HouseDeed.Merry, Man), (HouseDeed.Drink, Smith), (HouseDeed.Eat, Woman), (HouseDeed.Merry, Smith)); r.Meal(1.8f, 0.5f, 2.3f, -20, 0.85f, Ink.Moss, true, (HouseDeed.Feast, Man), (HouseDeed.Eat, Kid), (HouseDeed.Merry, Woman), (HouseDeed.Eat, Man));
            r.Barrel(-1.6f, -3.1f, 1.1f, true, 0); r.Barrel(-0.6f, -3.1f, 1.1f, true, 0); r.Barrel(-1.1f, -3.1f, 1, true, 0, 0.75f); r.Table(0.9f, -2.7f, 1.7f, 0.6f, 0, 0.95f); for (int i = 0; i < 4; i++) r.Mug(0.35f + i * 0.33f, 0.95f, -2.6f - i % 2 * 0.14f);
            r.Who(HouseDeed.Stroll, Woman, 1.2f, -1.9f, 270, 0, Held.Bottle, V(-3.6f, 0, -1.1f)); r.Who(HouseDeed.Chat, Man, 0.8f, -3.35f, 0); r.Who(HouseDeed.Drink, Old, 2.1f, -2.1f, 240);
            foreach (var (x, z) in new[] { (-3.7f, -1.9f), (3.6f, -1.8f), (-3.5f, 2.6f), (3.5f, 2.5f) }) Post(r, x, z, 2.9f);
            Garland(r, V(-3.7f, 2.9f, -1.9f), V(3.5f, 2.9f, 2.5f), true, 13); Garland(r, V(3.6f, 2.9f, -1.8f), V(-3.5f, 2.9f, 2.6f), true, 13); Garland(r, V(-3.7f, 2.9f, -1.9f), V(3.6f, 2.9f, -1.8f), false, 14); r.Lamp(V(-1, 1.5f, -2.3f), Room.Warm, 1, 5);
        }
        public static void Puppets(Room r)
        {
            // The little stage with curtain and three puppets.
            r.Box(0, 0.65f, -2.9f, 2.2f, 1.3f, 0.7f, Ink.DeepRed); foreach (int a in new[] { -1, 1 }) { r.Box(a * 1.05f, 1.9f, -2.9f, 0.12f, 1.3f, 0.7f, Ink.Gold); r.Box(a * 0.82f, 1.95f, -2.68f, 0.4f, 1.15f, 0.06f, Ink.Crimson); } for (int i = 0; i < 7; i++) r.s.Box(V(-1.05f + i * 0.35f, 2.55f, -2.6f), V(0.34f, 0.3f, 0.1f), i % 2 == 0 ? Ink.Gold : Ink.Crimson); r.Box(0, 1.9f, -3.2f, 2, 1.2f, 0.05f, Ink.DeepBlue); r.s.Ball(V(0.45f, 2.2f, -3.16f), V(0.13f, 0.13f, 0.02f), Ink.Gold, -90, 9, 5, 0.2f);
            foreach (var (x, body, head) in new[] { (-0.4f, Ink.Blue, Ink.Skin), (0.1f, Ink.Crimson, Ink.Skin), (0.5f, Ink.Moss, Ink.DeepMoss) }) { r.s.Rod(V(x, 1.28f, -2.85f), V(x, 1.62f, -2.85f), 0.13f, 0.06f, body, 7); r.s.Ball(V(x, 1.72f, -2.85f), V(0.08f, 0.1f, 0.08f), head, -90, 8, 6); foreach (int a in new[] { -1, 1 }) r.s.Rod(V(x, 1.55f, -2.85f), V(x + a * 0.17f, 1.64f, -2.75f), 0.025f, 0.02f, body, 5); } r.s.Rod(V(0.1f, 1.8f, -2.85f), V(0.1f, 1.88f, -2.85f), 0.07f, 0.09f, Ink.Gold, 6);
            r.Hard(V(0, 1.2f, -2.95f), V(2.3f, 2.4f, 0.8f)); r.Lamp(V(0, 2.1f, -2.0f), Room.Rose, 1.4f, 6, 0.3f); r.Lamp(V(0, 0.5f, -2.0f), Room.Candle, 0.8f, 4, 0.5f);
            for (int row = 0; row < 2; row++) { float z = -0.5f + row * 1.25f; r.Bench(0, z, 3 + row * 0.5f, 180); for (int i = 0; i < 3 + row; i++) { float x = (i - 1 - row * 0.5f) * 0.95f; r.Who(i % 2 == row ? HouseDeed.Merry : HouseDeed.Listen, row == 0 || i == 1 ? Kid : i == 0 ? Woman : Man, x, z, 180, 0.46f); } }
            r.Who(HouseDeed.Tell, Old, 1.6f, -2.3f, 20); r.Who(HouseDeed.Clap, Woman, -2.7f, 0.9f, 140); Lamp(r, 2.9f, -1.2f, 200, Ink.Crimson, Room.Rose); r.Who(HouseDeed.Cheer, Kid, 2.6f, 0.6f, 215);
        }
        public static void Skittles(Room r)
        {
            r.Box(0, 0.02f, 0, 1.3f, 0.05f, 6, Ink.Wood); for (int i = 0; i < 9; i++) { float x = (i % 3 - 1) * 0.3f, z = -2.4f + i / 3 * 0.28f; if (i == 4) { r.s.Rod(V(x - 0.1f, 0.1f, z), V(x + 0.25f, 0.1f, z + 0.1f), 0.06f, 0.035f, Ink.Bone, 7); continue; } r.s.Rod(V(x, 0.04f, z), V(x, 0.3f, z), 0.06f, 0.035f, Ink.Bone, 7); r.s.Ball(V(x, 0.35f, z), Vector3.one * 0.045f, Ink.Crimson, -90, 6, 4); }
            r.s.Ball(V(0.15f, 0.16f, 0.3f), Vector3.one * 0.12f, Ink.Umber, -90, 9, 6); r.s.Ball(V(0.95f, 0.12f, 2.6f), Vector3.one * 0.12f, Ink.DeepRed, -90, 9, 6);
            r.Who(HouseDeed.Cheer, Man, 0.1f, 2.6f, 180); r.Who(HouseDeed.Grumble, Smith, -1.2f, 1.6f, 150); r.Who(HouseDeed.Argue, Man, 1.35f, 0.6f, 280); r.Who(HouseDeed.Argue, Woman, 1.3f, 1.55f, 215); r.Who(HouseDeed.Watch, Kid, -1.15f, -1.4f, 120);
            r.Bench(-2.6f, 0.2f, 2, 90); r.Who(HouseDeed.Merry, Old, -2.6f, -0.35f, 90, 0.46f); r.Who(HouseDeed.Feast, Man, -2.6f, 0.6f, 90, 0.46f); Lamp(r, 1.9f, -2.3f, 270, Ink.Gold, Room.Candle); Lamp(r, -1.9f, 2.7f, 90, Ink.Blue, Room.Cold, 1); r.Barrel(2.8f, 0.4f, 0.9f); r.Mug(2.8f, 0.81f, 0.4f);
        }
        public static void Garden(Room r)
        {
            for (int k = 0; k < 4; k++)
            {
                float x = -2.4f + k * 1.6f; r.Box(x, 0.1f, 0, 1.1f, 0.24f, 3.6f, Ink.Umber); r.Box(x, 0.2f, 0, 0.96f, 0.1f, 3.46f, Ink.Black, 0, 0.1f); r.Hard(V(x, 0.12f, 0), V(1.1f, 0.24f, 3.6f));
                for (int i = 0; i < 12; i++) { var p = V(x + (i % 2 - 0.5f) * 0.5f, 0.27f, -1.5f + i / 2 * 0.58f); if (k == 0) r.s.Ball(p + Vector3.up * 0.07f, V(0.17f, 0.13f, 0.17f), Ink.Moss, -90, 7, 5, r.Odd() + 0.05f); else if (k == 1) { r.s.Rod(p, p + V(0.03f, 0.55f, 0), 0.012f, 0.008f, Ink.DeepMoss, 4); foreach (float h in new[] { 0.25f, 0.42f }) r.s.Ball(p + V(0.06f, h, 0.04f), Vector3.one * 0.05f, Ink.Crimson, -90, 6, 4, 0.05f); r.s.Ball(p + V(0, 0.35f, 0), V(0.12f, 0.18f, 0.12f), Ink.Moss, -90, 6, 4); } else if (k == 2) for (int j = 0; j < 4; j++) r.s.Rod(p, p + Quaternion.Euler(-60, j * 90 + i * 20, 0) * V(0, 0, 0.3f), 0.02f, 0.006f, Ink.DeepMoss, 3, 0.08f); else { r.s.Rod(p, p + Vector3.up * 0.4f, 0.01f, 0.008f, Ink.DeepMoss, 3); r.s.Ball(p + Vector3.up * 0.44f, V(0.09f, 0.05f, 0.09f), i % 3 == 0 ? Ink.Violet : i % 3 == 1 ? Ink.Gold : Ink.White, -90, 7, 4, 0.05f); } }
            }
            // The scarecrow.
            Post(r, 0, -2.7f, 1.6f, 0.07f); r.s.Rod(V(-0.6f, 1.25f, -2.7f), V(0.6f, 1.25f, -2.7f), 0.025f, 0.025f, Ink.Bark, 5); r.s.Rod(V(0, 0.65f, -2.7f), V(0, 1.35f, -2.7f), 0.24f, 0.16f, Ink.DeepBlue, 9); foreach (int a in new[] { -1, 1 }) r.s.Rod(V(a * 0.12f, 1.27f, -2.7f), V(a * 0.52f, 1.22f, -2.7f), 0.08f, 0.09f, Ink.DeepBlue, 7); r.s.Ball(V(0, 1.55f, -2.7f), V(0.14f, 0.16f, 0.14f), Ink.Sack, -90, 9, 6); r.s.Rod(V(0, 1.64f, -2.7f), V(0, 1.67f, -2.7f), 0.3f, 0.28f, Ink.Straw, 11); r.s.Rod(V(0, 1.67f, -2.7f), V(0, 1.85f, -2.7f), 0.14f, 0.09f, Ink.Straw, 9);
            r.Who(HouseDeed.Tend, Woman, -1.6f, 0.4f, 270); r.Who(HouseDeed.Tend, Man, 1.6f, -0.6f, 90); r.Who(HouseDeed.Chat, Old, 0.2f, 2.6f, 60); r.Who(HouseDeed.Chat, Woman, 1.2f, 3, 250, 0, Held.Basket); Fence(r, V(-3.4f, 0, -2.6f), V(-3.4f, 0, 2.2f)); Fence(r, V(3.3f, 0, -2.4f), V(3.3f, 0, 2)); Lamp(r, -0.05f, 2.15f, 200, Ink.Gold, Room.Candle, 1.4f); r.Basket(1.9f, 2.4f, Ink.Crimson); Lamp(r, -2.9f, -2.9f, 60, Ink.Moss, Room.Green, 0.9f);
        }
        public static void Wrestlers(Room r)
        {
            r.s.Rod(V(0, -0.1f, 0), V(0, 0.03f, 0), 1.75f, 1.7f, Ink.Straw, 16, -0.05f);
            for (int i = 0; i < 8; i++) { if (i == 0) continue; var a = Room.Yaw(i * 45) * V(0, 0, 2); var b = Room.Yaw(i * 45 + 45) * V(0, 0, 2); r.s.Box(a + Vector3.up * 0.45f, V(0.09f, 1.1f, 0.09f), Ink.Bark, null, r.Odd()); if (i < 7) foreach (float h in new[] { 0.5f, 0.85f }) Rope(r, a + Vector3.up * h, b + Vector3.up * h); }
            r.Who(HouseDeed.Wrestle, Smith, 0, -0.36f, 0, 0, Held.None, V(0, 1.05f, 0)); r.Who(HouseDeed.Wrestle, Man, 0, 0.36f, 180, 0, Held.None, V(0, 1.05f, 0));
            r.Who(HouseDeed.Cheer, Man, -2.6f, 0.2f, 92); r.Who(HouseDeed.Clap, Woman, -2.2f, -1.7f, 50); r.Who(HouseDeed.Cheer, Kid, 2.5f, -0.7f, 285); r.Who(HouseDeed.Merry, Woman, 2.3f, 1.4f, 240); r.Who(HouseDeed.Grumble, Old, -1.7f, 2.4f, 145); r.Who(HouseDeed.Cheer, Smith, 0.6f, -2.7f, 350);
            Lamp(r, -3.1f, -1.2f, 80, Ink.Crimson, Room.Warm, 1.6f); Lamp(r, 3, 0.5f, 270, Ink.Gold, Room.Candle, 1.4f); r.Barrel(3, -2.1f, 0.9f); r.Barrel(2.2f, -2.7f, 0.8f);
        }
        public static void Roast(Room r)
        {
            Fire(r, 0, 0, 2.2f); foreach (int a in new[] { -1, 1 }) { Post(r, a * 0.95f, 0, 1.15f, 0.08f); } r.s.Rod(V(-1.25f, 1.12f, 0), V(1.25f, 1.12f, 0), 0.02f, 0.02f, Ink.Iron, 5); r.s.Rod(V(1.25f, 1.12f, 0), V(1.25f, 0.9f, 0), 0.02f, 0.02f, Ink.Iron, 5);
            r.s.Ball(V(0, 1.12f, 0), V(0.52f, 0.21f, 0.22f), Ink.Rust, -90, 11, 7, 0.08f); r.s.Ball(V(-0.58f, 1.16f, 0), V(0.18f, 0.13f, 0.14f), Ink.Rust, -90, 9, 6, 0.05f); foreach (float x in new[] { -0.3f, 0.32f }) foreach (int a in new[] { -1, 1 }) r.s.Rod(V(x, 1.04f, a * 0.12f), V(x + 0.08f, 0.88f, a * 0.17f), 0.05f, 0.03f, Ink.Rust, 6);
            r.Who(HouseDeed.Stir, Smith, 1.45f, 0.55f, 235, 0, Held.Ladle); Log(r, 0.1f, -2.1f, 2.3f, 0); r.Who(HouseDeed.Merry, Man, -0.4f, -2.1f, 0, 0.47f); r.Who(HouseDeed.Bread, Kid, 0.55f, -2.1f, 0, 0.47f, Held.Bread); Log(r, -2.4f, 0.3f, 2, 80); r.Who(HouseDeed.Feast, Man, -2.4f, 0.75f, 85, 0.47f); r.Who(HouseDeed.Eat, Woman, -2.4f, -0.15f, 85, 0.47f);
            r.Who(HouseDeed.Warm, Old, 0.2f, 1.7f, 180); r.Table(2.7f, -1.1f, 1.6f, 0.8f, 70); r.Roast(2.65f, 0.74f, -1.4f); r.Loaf(2.8f, 0.74f, -0.7f, 30); r.food = V(2.7f, 0.8f, -1); r.Barrel(2.4f, -2.7f, 1); r.Mug(2.4f, 0.9f, -2.7f); Beast(r, -1.5f, 2.2f, 130, Ink.Umber, 0.75f, true, false);
        }
        public static void Washing(Room r)
        {
            foreach (var (z, a, b) in new[] { (-2.4f, -2.6f, 2.4f), (-1.2f, -2.9f, 2.1f) }) { Post(r, a, z, 2.15f); Post(r, b, z, 2.15f); r.Line(a, b, z, 2.1f); }
            r.Tub(-0.9f, 1.3f, 0.62f, Ink.Blue, true); r.Tub(0.8f, 1.5f, 0.5f, Ink.Blue, false); r.Who(HouseDeed.Knead, Woman, -0.9f, 2.25f, 180); r.Who(HouseDeed.Stir, Woman, 1.65f, 1.7f, 255, 0, Held.Staff); r.Who(HouseDeed.Tend, Woman, -0.2f, -0.5f, 180); r.Basket(0.6f, -0.35f, Ink.White, 0, 1.2f); r.Basket(-2, 1.6f, Ink.Crimson, 0, 1);
            var c = V(2.35f, 0, -0.2f); r.Who(HouseDeed.Chase, Kid, c.x, c.z - 0.65f, 0, 0, Held.None, c); r.Who(HouseDeed.Chase, Kid, c.x, c.z + 0.65f, 0, 0, Held.None, c); Lamp(r, -2.9f, 0.4f, 90, Ink.Blue, Room.Cold, 1.4f); Lamp(r, 0.2f, 3, 180, Ink.Gold, Room.Candle, 1.3f); r.Who(HouseDeed.Grumble, Old, -2.2f, 2.5f, 120);
        }
        public static void Animals(Room r)
        {
            Fence(r, V(-3, 0, -3), V(3, 0, -3)); Fence(r, V(-3, 0, -3), V(-3, 0, 1)); Fence(r, V(3, 0, -3), V(3, 0, 1)); Fence(r, V(-3, 0, 1), V(-0.6f, 0, 1)); Fence(r, V(0.6f, 0, 1), V(3, 0, 1));
            Beast(r, -1.9f, -1.7f, 60, Ink.Skin, 1, true, false); Beast(r, -1.3f, -0.4f, 200, Ink.Skin, 0.8f, false, false); Beast(r, -2.2f, -0.5f, 120, Ink.Skin, 0.55f, true, false); Beast(r, 1.8f, -1.9f, 330, Ink.White, 1, false, true); Beast(r, 2.1f, -0.4f, 250, Ink.Grey, 0.95f, true, true); Beast(r, 0.4f, -2.2f, 20, Ink.Bone, 1.05f, true, false);
            r.Box(0.4f, 0.2f, -0.7f, 1.3f, 0.3f, 0.45f, Ink.Umber, 15); r.Box(0.4f, 0.33f, -0.7f, 1.15f, 0.06f, 0.33f, Ink.Straw, 15, 0.05f); r.Hay(1.1f, -2.5f, 1.4f, 0.6f, 0.8f);
            for (int i = 0; i < 6; i++) Hen(r, -2.2f + i * 0.75f, 1.75f + i * 7 % 4 * 0.33f, i * 77, i % 3 == 0 ? Ink.White : i % 3 == 1 ? Ink.Rust : Ink.Umber); r.Who(HouseDeed.Tend, Kid, -0.6f, 3.1f, 200); r.Who(HouseDeed.Fork, Man, 0.6f, -1.55f, 65, 0, Held.Pitchfork); r.Who(HouseDeed.Watch, Kid, 1.7f, 1.5f, 185); r.Who(HouseDeed.Tell, Old, 2.5f, 1.65f, 215); Lamp(r, -3.2f, 1.7f, 130, Ink.Gold, Room.Candle, 1.4f); Lamp(r, 3.3f, -1.4f, 270, Ink.Gold, Room.Warm, 1.3f);
        }
        public static void Playground(Room r)
        {
            // A pole with ribbons that children run round, hopscotch, a rocking horse.
            Post(r, -1.4f, -0.8f, 3.2f, 0.12f); r.s.Ball(V(-1.4f, 3.3f, -0.8f), Vector3.one * 0.14f, Ink.Gold, -90, 9, 6); for (int i = 0; i < 8; i++) { var way = Room.Yaw(i * 45) * V(0, 0, 1); Vector3 last = V(-1.4f, 3.1f, -0.8f); for (int k = 1; k <= 5; k++) { var p = V(-1.4f, 3.1f - k * 0.34f - 0.05f * Mathf.Sin(k), -0.8f) + way * (k * 0.13f + 0.07f * Mathf.Sin(k * 1.4f + i)); r.s.Box((p + last) / 2, V(0.06f, (p - last).magnitude + 0.02f, 0.012f), i % 4 == 0 ? Ink.Crimson : i % 4 == 1 ? Ink.Gold : i % 4 == 2 ? Ink.Blue : Ink.Moss, Quaternion.FromToRotation(Vector3.up, last - p), 0.05f); last = p; } }
            var c = V(-1.4f, 0, -0.8f); for (int i = 0; i < 3; i++) { var p = c + Room.Yaw(i * 120) * V(0, 0, 1.25f); r.Who(HouseDeed.Chase, Kid, p.x, p.z, 0, 0, Held.None, c); }
            for (int i = 0; i < 7; i++) r.Box(1.6f + (i == 2 || i == 5 ? 0 : i % 2 == 0 ? 0 : 0), 0.015f, -1.8f + i * 0.5f, i == 2 || i == 5 ? 0.95f : 0.46f, 0.02f, 0.46f, i % 2 == 0 ? Ink.White : Ink.Sack, 0, -0.1f); r.Who(HouseDeed.Jig, Kid, 1.6f, 0.6f, 180); r.Who(HouseDeed.Clap, Kid, 2.6f, -0.6f, 270); r.ToyHorse(0.4f, 2.4f, 200, Ink.Crimson); r.Blocks(-1.6f, 2.1f);
            r.Bench(2.9f, 1.8f, 1.7f, 240); r.Who(HouseDeed.Knit, Woman, 3.1f, 1.45f, 240, 0.46f); r.Who(HouseDeed.Merry, Woman, 2.7f, 2.15f, 240, 0.46f); Lamp(r, 2.6f, -2.4f, 310, Ink.Violet, Room.Violet, 1.2f); Lamp(r, -3.1f, 1.4f, 100, Ink.Gold, Room.Candle, 1.5f);
        }
        public static void Dance(Room r)
        {
            r.Box(0, 0.12f, -2.8f, 2.8f, 0.26f, 1.3f, Ink.Wood); r.Hard(V(0, 0.12f, -2.8f), V(2.8f, 0.26f, 1.3f)); r.Who(HouseDeed.Fiddle, Man, -0.8f, -2.7f, 10); r.Who(HouseDeed.Drum, Smith, 0.1f, -2.8f, 0); r.Who(HouseDeed.Flute, Woman, 0.95f, -2.7f, 350);
            r.Who(HouseDeed.Jig, Woman, -0.9f, 0.1f, 100); r.Who(HouseDeed.Jig, Man, 0.1f, 0.3f, 265); r.Who(HouseDeed.Jig, Kid, 1.3f, -0.3f, 230); r.Who(HouseDeed.Jig, Woman, 0.5f, 1.6f, 190); r.Who(HouseDeed.Clap, Old, -2.7f, 0.5f, 100); r.Who(HouseDeed.Clap, Woman, 2.6f, 1, 255);
            foreach (var (x, z) in new[] { (-3.2f, -1.8f), (3.2f, -1.7f), (-2.6f, 2.5f), (2.8f, 2.5f) }) Post(r, x, z, 2.9f); Garland(r, V(-3.2f, 2.9f, -1.8f), V(3.2f, 2.9f, -1.7f), true, 12); Garland(r, V(-3.2f, 2.9f, -1.8f), V(-2.6f, 2.9f, 2.5f), true, 9); Garland(r, V(3.2f, 2.9f, -1.7f), V(2.8f, 2.9f, 2.5f), true, 9); r.Lamp(V(0, 2, 0.4f), Room.Rose, 1, 5, 0.1f); r.Barrel(-2.9f, 1.7f, 0.9f); r.Mug(-2.9f, 0.8f, 1.7f);
        }
        public static void Juggler(Room r)
        {
            r.Crate(0, -1.4f, 0.9f, 8); r.Rug(0, 0.1f, 2.6f, 1.8f, Ink.Violet, Ink.Gold); r.Who(HouseDeed.Juggle, Man, 0, 0, 0); r.Who(HouseDeed.Lute, Woman, -1.5f, -1.2f, 25); r.Who(HouseDeed.Cheer, Kid, -1.2f, 2.3f, 150); r.Who(HouseDeed.Clap, Man, 0.1f, 2.7f, 180); r.Who(HouseDeed.Merry, Woman, 1.3f, 2.3f, 210); r.Who(HouseDeed.Watch, Kid, 2.3f, 1.2f, 245);
            r.Basket(0.9f, 1.2f, Ink.Gold, 0, 0.7f); Lamp(r, 1.9f, -1.6f, 300, Ink.Violet, Room.Violet, 1.5f); Lamp(r, -2.6f, 0.3f, 80, Ink.Gold, Room.Candle, 1.6f); r.Chest(0.95f, -2, 180, false);
        }
        public static void Fortune(Room r)
        {
            for (int i = 0; i < 14; i++) { float a = 100 + i * 200 / 13f + 0; var foot = V(0, 0, -0.8f) + Room.Yaw(a) * V(0, 0, 1.9f); var next = V(0, 0, -0.8f) + Room.Yaw(a + 15.4f) * V(0, 0, 1.9f); var top = V(0, 3.1f, -0.8f); for (int k = 0; k < 6; k++) { float t0 = k / 6f, t1 = (k + 1) / 6f; Vector3 p = (Vector3.Lerp(foot, top, t0) + Vector3.Lerp(foot, top, t1) + Vector3.Lerp(next, top, t0) + Vector3.Lerp(next, top, t1)) / 4; r.s.Box(p, V(0.55f * (1 - t0) + 0.05f, 0.62f, 0.025f), i % 2 == 0 ? Ink.Violet : Ink.DeepBlue, Quaternion.LookRotation(Room.Yaw(a + 7.7f) * Vector3.forward) * Quaternion.Euler(-32, 0, 0), r.Odd()); } }
            foreach (float a in new[] { 110f, 150, 180, 215, 260 }) r.Hard(V(0, 1.2f, -0.8f) + Room.Yaw(a) * V(0, 0, 1.45f), V(1.3f, 2.4f, 0.3f), Room.Yaw(a)); r.s.Ball(V(0, 3.15f, -0.8f), Vector3.one * 0.1f, Ink.Gold, -90, 8, 6);
            r.Table(0, -0.35f, 1, 0.75f, 0, 0.74f, Ink.DeepRed); r.s.Ball(V(0, 0.9f, -0.35f), Vector3.one * 0.14f, Ink.GhostGlow, -90, 11, 8, 0.1f); r.s.Rod(V(0, 0.74f, -0.35f), V(0, 0.79f, -0.35f), 0.11f, 0.08f, Ink.Gold, 9); r.Lamp(V(0, 1.25f, -0.3f), Room.Violet, 1.6f, 5, 0.6f); r.Candles(-0.38f, 0.74f, -0.45f, 0.5f);
            r.Stool(0, -1.05f); r.Who(HouseDeed.Cards, Woman, 0, -1.05f, 0, 0.46f); r.Stool(0, 0.4f); r.Who(HouseDeed.Listen, Man, 0, 0.4f, 180, 0.46f); r.Who(HouseDeed.Chat, Woman, 1.7f, 1.5f, 300); r.Who(HouseDeed.Chat, Kid, 0.95f, 2.1f, 130); Lamp(r, -1.9f, 1.4f, 120, Ink.Violet, Room.Violet, 1.2f); Cat(r, 0.95f, 0, 0.3f, Ink.Black);
        }
        public static void Cartwright(Room r)
        {
            var tilt = Quaternion.Euler(0, 0, -9); r.s.Box(V(0, 0.72f, -0.6f), V(2.7f, 0.1f, 1.25f), Ink.Wood, tilt); foreach (int a in new[] { -1, 1 }) r.s.Box(V(0, 0.98f, -0.6f + a * 0.6f), V(2.7f, 0.45f, 0.06f), Ink.Umber, tilt); r.s.Rod(V(1.2f, 0.5f, -0.6f), V(2.7f, 0.12f, -0.6f), 0.05f, 0.04f, Ink.Bark, 6); r.Wheel(V(-0.7f, 0.55f, 0.15f), Quaternion.identity, 0.52f); r.Wheel(V(-0.7f, 0.55f, -1.35f), Quaternion.identity, 0.52f); r.Wheel(V(2.05f, 0.05f, 1.3f), Quaternion.Euler(90, 0, 0), 0.5f); r.Hard(V(0, 0.7f, -0.6f), V(2.7f, 1.2f, 1.4f)); r.Box(0.9f, 0.22f, -0.6f, 0.5f, 0.42f, 0.5f, Ink.Grey);
            r.Who(HouseDeed.Hammer, Smith, 0.7f, 0.75f, 185, 0, Held.Hammer); r.Who(HouseDeed.Argue, Man, -1.4f, 1.6f, 80); r.Who(HouseDeed.Argue, Woman, -0.4f, 1.75f, 265); r.Who(HouseDeed.Watch, Kid, 2.7f, 0.4f, 270); r.Sack(-1.9f, 0.5f); r.Sack(-2.3f, 0, 0.9f, Ink.Leather); r.Crate(-2.4f, -1.2f, 0.65f, 20); for (int i = 0; i < 9; i++) r.s.Ball(V(1.5f + i % 3 * 0.17f, 0.07f, -1.7f + i / 3 * 0.18f), Vector3.one * 0.07f, i % 2 == 0 ? Ink.Crimson : Ink.Gold, -90, 6, 4); Lamp(r, 1.7f, -1.4f + 3.6f, 220, Ink.Gold, Room.Warm, 1.6f); Lamp(r, -2.9f, 0.7f, 90, Ink.Gold, Room.Candle, 1.1f);
        }
        public static void Mason(Room r)
        {
            r.Box(0, 0.25f, -0.5f, 1.1f, 0.5f, 1.1f, Ink.Grey); r.s.Rod(V(0, 0.5f, -0.5f), V(0, 1.25f, -0.5f), 0.42f, 0.25f, Ink.Pale, 11); r.s.Rod(V(0, 1.25f, -0.5f), V(0, 1.75f, -0.5f), 0.25f, 0.33f, Ink.Pale, 11); foreach (int a in new[] { -1, 1 }) r.s.Rod(V(a * 0.32f, 1.7f, -0.5f), V(a * 0.1f, 1.3f, -0.2f), 0.09f, 0.07f, Ink.Pale, 7); r.s.Rod(V(0, 1.4f, -0.17f), V(0, 0.5f, -0.1f), 0.03f, 0.025f, Ink.Pale, 5); r.s.Ball(V(0, 1.97f, -0.5f), V(0.15f, 0.19f, 0.16f), Ink.Pale, -90, 10, 7); r.s.Rod(V(0, 2.08f, -0.5f), V(0, 2.2f, -0.5f), 0.15f, 0.18f, Ink.Pale, 8); r.Hard(V(0, 1, -0.5f), V(1, 2, 1));
            r.Who(HouseDeed.Hammer, Smith, 0.95f, -0.3f, 262, 0, Held.Hammer); r.Who(HouseDeed.Sweep, Kid, -1.2f, 0.6f, 60, 0, Held.Broom); r.Who(HouseDeed.Listen, Man, 0.4f, 1.8f, 190); for (int i = 0; i < 5; i++) { float x = -2.2f + i % 3 * 0.62f; r.Box(x, 0.2f + i / 3 * 0.4f, -1.7f, 0.58f, 0.38f, 0.45f, i % 2 == 0 ? Ink.Grey : Ink.Pale, r.R(-6, 6)); } r.Hard(V(-1.6f, 0.4f, -1.7f), V(1.9f, 0.8f, 0.5f)); for (int i = 0; i < 12; i++) r.s.Ball(V(r.R(-1.3f, 1.3f), 0.03f, r.R(-1, 0.9f)), Vector3.one * r.R(0.03f, 0.07f), Ink.Pale, -90, 5, 3); Lamp(r, 1.9f, 0.9f, 235, Ink.White, Room.Candle, 1.1f);
        }
        public static void Barber(Room r)
        {
            r.Chair(0, 0, 0, Ink.Crimson, true, 1.1f); r.Who(HouseDeed.Listen, Man, 0, 0.02f, 0, 0.46f); r.Who(HouseDeed.Tend, Smith, 0.62f, 0.05f, 268); r.Table(-1.2f, -0.6f, 1, 0.55f, 70); r.Bowl(-1.2f, 0.74f, -0.4f, Ink.White); r.Jug(-1.15f, 0.74f, -0.85f, Ink.DeepBlue); for (int i = 0; i < 6; i++) { r.s.Rod(V(1.5f, i * 0.4f, -1.1f), V(1.5f, i * 0.4f + 0.4f, -1.1f), 0.08f, 0.08f, i % 2 == 0 ? Ink.Crimson : Ink.White, 9, 0.05f); } r.Hard(V(1.5f, 1.2f, -1.1f), V(0.2f, 2.4f, 0.2f)); r.s.Ball(V(1.5f, 2.47f, -1.1f), Vector3.one * 0.13f, Ink.Gold, -90, 9, 6, 0.2f); r.Lamp(V(1.2f, 2.1f, -0.7f), Room.Candle, 1.5f, 6);
            r.Bench(-1.9f, 1.1f, 1.6f, 110); r.Who(HouseDeed.Merry, Old, -1.75f, 0.75f, 110, 0.46f); r.Who(HouseDeed.Grumble, Man, -2.05f, 1.45f, 110, 0.46f); r.Who(HouseDeed.Merry, Kid, 1.4f, 1.6f, 220); Lamp(r, -0.7f, -1.7f, 20, Ink.Gold, Room.Candle, 1.4f);
        }
        public static void Shrine(Room r)
        {
            for (int i = 0; i < 3; i++) r.Box(0, 0.08f + i * 0.16f, -1.3f - i * 0.12f, 2.6f - i * 0.45f, 0.17f, 1.5f - i * 0.25f, i % 2 == 0 ? Ink.Grey : Ink.Cloth); r.Box(0, 1.35f, -1.75f, 1.1f, 1.8f, 0.4f, Ink.Grey); r.Box(0, 1.35f, -1.53f, 0.75f, 1.35f, 0.05f, Ink.DeepBlue); foreach (int a in new[] { -1, 1 }) r.s.Box(V(a * 0.36f, 2.42f, -1.75f), V(0.95f, 0.12f, 0.7f), Ink.Umber, Quaternion.Euler(0, 0, -a * 30)); r.s.Rod(V(0, 0.72f, -1.42f), V(0, 1.45f, -1.42f), 0.2f, 0.11f, Ink.White, 9); r.s.Ball(V(0, 1.58f, -1.42f), V(0.09f, 0.11f, 0.09f), Ink.White, -90, 9, 6); for (int i = 0; i < 9; i++) { var p = V(0, 1.6f, -1.49f) + Quaternion.Euler(0, 0, i * 40) * V(0, 0.2f, 0); r.s.Ball(p, Vector3.one * 0.025f, Ink.Gold, -90, 5, 4, 0.2f); }
            r.Hard(V(0, 1, -1.6f), V(2.5f, 2, 1.1f)); for (int i = 0; i < 9; i++) { float x = -1.1f + i * 0.275f, z = -0.62f + i % 2 * 0.09f, h = 0.12f + i * 7 % 4 * 0.05f; r.s.Rod(V(x, 0.05f, z), V(x, 0.17f + h, z), 0.03f, 0.028f, Ink.Bone, 6, 0.1f); r.Flame(V(x, 0.2f + h, z), 0.025f); } r.Lamp(V(0, 0.6f, -0.2f), Room.Candle, 1.4f, 5.5f, 0.5f); r.Lamp(V(0, 1.7f, -0.9f), Room.Cold, 0.9f, 4, 0); r.Plant(-1.7f, -1.2f, 1.1f); r.Plant(1.7f, -1.1f, 1);
            r.Who(HouseDeed.Pray, Woman, -0.5f, 0.6f, 176); r.Who(HouseDeed.Pray, Old, 0.6f, 0.75f, 188); r.Who(HouseDeed.Watch, Man, 1.6f, 1.6f, 215);
        }
        public static void Pumpkins(Room r)
        {
            for (int i = 0; i < 9; i++) Pumpkin(r, -1.4f + i % 4 * 0.48f, i > 6 ? 0.33f : 0, -1.5f + i / 4 * 0.45f - (i > 6 ? 0.25f : 0), 0.9f + i * 5 % 4 * 0.12f, i * 60, false); r.Hard(V(-0.6f, 0.25f, -1.2f), V(2, 0.5f, 1.3f)); Pumpkin(r, 1.2f, 0, -1.1f, 1.35f, 10, true); Pumpkin(r, 1.85f, 0, -0.5f, 1.05f, -20, true); Pumpkin(r, -2.1f, 0, -0.4f, 1.2f, 30, true); r.Hard(V(1.45f, 0.25f, -0.85f), V(1, 0.5f, 0.9f));
            r.Table(0, 0.45f, 1.6f, 0.75f, 0, 0.7f); Pumpkin(r, -0.35f, 0.7f, 0.45f, 0.9f, 0, true); Pumpkin(r, 0.4f, 0.7f, 0.4f, 0.8f, 180, true); r.Who(HouseDeed.Chop, Woman, 0.4f, 1.2f, 180); r.Who(HouseDeed.Tend, Kid, -0.5f, 1.15f, 175); r.Who(HouseDeed.Merry, Kid, 1.6f, 0.9f, 240); Lamp(r, -1.5f, 1.7f, 140, Ink.Gold, Room.Warm, 1.3f); r.Hay(-2, -1.7f, 1, 0.5f, 0.8f);
        }
        public static void Painter(Room r)
        {
            r.Easel(-0.4f, 0, 60); r.Who(HouseDeed.Paint, Man, 0.22f, 0.4f, 240); r.Stool(-1.7f, -0.9f); r.Who(HouseDeed.Knit, Woman, -1.7f, -0.9f, 60, 0.46f); r.Who(HouseDeed.Watch, Old, 1.3f, 1, 245); r.Plant(-2.2f, -0.1f, 1); Lamp(r, 0.7f, -1.4f, 300, Ink.White, Room.Candle, 1.9f); r.Crate(1.4f, -0.4f, 0.5f, 20); for (int i = 0; i < 4; i++) r.Jug(1.25f + i % 2 * 0.25f, 0.5f, -0.5f + i / 2 * 0.22f, i == 0 ? Ink.Crimson : i == 1 ? Ink.Gold : i == 2 ? Ink.Blue : Ink.Moss);
        }
        public static void Bees(Room r)
        {
            for (int i = 0; i < 4; i++) { float x = -1.5f + i, z = -1.3f + i % 2 * 0.25f; r.Box(x, 0.28f, z, 0.6f, 0.08f, 0.6f, Ink.Wood); foreach (int a in new[] { -1, 1 }) r.Box(x + a * 0.22f, 0.13f, z, 0.08f, 0.28f, 0.5f, Ink.Bark); r.s.At(V(x, 0.32f, z)); r.s.Loft(11, Ink.Straw, new[] { new Ring(0, 0.26f), new Ring(0.1f, 0.28f), new Ring(0.13f, 0.265f), new Ring(0.24f, 0.26f), new Ring(0.27f, 0.235f), new Ring(0.37f, 0.2f), new Ring(0.4f, 0.16f), new Ring(0.48f, 0.05f), new Ring(0.5f, 0.01f) }); r.s.AtFeet(); r.s.Box(V(x, 0.38f, z + 0.27f), V(0.09f, 0.06f, 0.03f), Ink.Black); r.Hard(V(x, 0.4f, z), V(0.55f, 0.8f, 0.55f)); for (int k = 0; k < 5; k++) r.s.Ball(V(x + r.R(-0.3f, 0.3f), r.R(0.45f, 1.05f), z + r.R(0.3f, 0.6f)), Vector3.one * 0.014f, Ink.Gold, -90, 4, 3); }
            r.Who(HouseDeed.Tend, Old, -0.5f, 0, 180); r.Who(HouseDeed.Bread, Kid, 1.1f, 0.9f, 235, 0, Held.Bread); r.Table(1.7f, -0.2f, 1.1f, 0.6f, 90); for (int i = 0; i < 4; i++) r.Jug(1.7f, 0.74f, -0.55f + i * 0.24f, Ink.Gold); Lamp(r, -1.9f, 0.9f, 130, Ink.Gold, Room.Candle, 1.5f); for (int i = 0; i < 10; i++) { var p = V(-0.8f + i * 0.2f, 0, 1.7f + i % 3 * 0.17f); r.s.Rod(p, p + Vector3.up * 0.32f, 0.01f, 0.008f, Ink.DeepMoss, 3); r.s.Ball(p + Vector3.up * 0.35f, V(0.07f, 0.05f, 0.07f), i % 3 == 0 ? Ink.Violet : i % 3 == 1 ? Ink.White : Ink.Crimson, -90, 6, 4, 0.06f); }
        }
        public static void Chess(Room r)
        {
            r.Table(0, 0, 0.8f, 0.8f); for (int i = 0; i < 16; i++) r.Box(-0.21f + i % 4 * 0.14f, 0.75f, -0.21f + i / 4 * 0.14f, 0.135f, 0.015f, 0.135f, (i + i / 4) % 2 == 0 ? Ink.Bone : Ink.Umber); for (int i = 0; i < 7; i++) { var p = V(-0.21f + i * 5 % 4 * 0.14f, 0.755f, -0.21f + i * 3 % 4 * 0.14f); r.s.Rod(p, p + Vector3.up * 0.1f, 0.03f, 0.015f, i % 2 == 0 ? Ink.White : Ink.Black, 6); }
            r.Stool(0, -0.75f); r.Stool(0, 0.75f); r.Who(HouseDeed.Listen, Old, 0, -0.75f, 0, 0.46f); r.Who(HouseDeed.Cards, Man, 0, 0.75f, 180, 0.46f); r.Who(HouseDeed.Argue, Man, 1.25f, 0.45f, 255); r.Who(HouseDeed.Watch, Woman, -1.2f, -0.3f, 85); Lamp(r, 0.95f, -0.75f, 315, Ink.Moss, Room.Green, 1.2f); r.Lamp(V(0, 1.6f, 0), Room.Candle, 1, 4); r.Barrel(-1.5f, 1.2f, 0.9f); Cat(r, -1.5f, 0.81f, 1.2f, Ink.Rust);
        }
        public static void Firewood(Room r)
        {
            for (int j = 0; j < 4; j++) for (int i = 0; i < 8 - j; i++) { float x = -1.7f + (i + j * 0.5f) * 0.27f, y = 0.13f + j * 0.23f; r.s.Rod(V(x, y, -1.8f), V(x, y, -0.9f), 0.13f, 0.12f, i * 3 % 4 == 0 ? Ink.Umber : Ink.Bark, 7); r.s.Rod(V(x, y, -0.9f), V(x, y, -0.89f), 0.11f, 0.11f, Ink.Straw, 7, r.Odd()); } r.Hard(V(-0.75f, 0.5f, -1.35f), V(2.2f, 1, 0.95f)); r.s.Rod(V(0.9f, 0, 0.3f), V(0.9f, 0.45f, 0.3f), 0.27f, 0.25f, Ink.Bark, 10); r.Hard(V(0.9f, 0.22f, 0.3f), V(0.45f, 0.45f, 0.45f));
            r.Who(HouseDeed.Chop, Smith, 0.9f, 1.15f, 180, 0, Held.Axe); r.Who(HouseDeed.Tend, Kid, -0.6f, 0, 180); for (int i = 0; i < 9; i++) { var p = V(0.9f + r.R(-0.9f, 0.9f), 0.05f, 0.2f + r.R(-0.7f, 0.7f)); r.s.Rod(p, p + Room.Yaw(i * 70) * V(0, 0, 0.4f), 0.05f, 0.045f, Ink.Wood, 4); } Lamp(r, 1.9f, -0.9f, 300, Ink.Gold, Room.Warm, 1.5f); Log(r, -1.6f, 1.2f, 1.5f, 30); r.Who(HouseDeed.Bread, Man, -1.6f, 1.2f, 30, 0.47f, Held.Bread);
        }
        public static void Nap(Room r)
        {
            r.Hay(-0.4f, -0.6f, 3, 0.95f, 2); Beast(r, 1.6f, 0.5f, 300, Ink.Umber, 0.8f, true, false); r.Bench(-0.2f, 1.1f, 1.7f, 10); r.Who(HouseDeed.Cuddle, Man, -0.42f, 1.1f, 10, 0.46f); r.Who(HouseDeed.Cuddle, Woman, 0.02f, 1.02f, 10, 0.46f); Lamp(r, -1.8f, 0.9f, 80, Ink.Crimson, Room.Rose, 1.3f); Cat(r, 0.1f, 0.85f, -0.5f, Ink.White); r.s.Rod(V(1.2f, 0, -0.7f), V(0.6f, 1.45f, -0.45f), 0.02f, 0.02f, Ink.Wood, 5); r.Who(HouseDeed.Lute, Old, 1.7f, 1.7f, 235);
        }

        // ---- Things between the places

        public static void Small(Room r, int which)
        {
            r.Lamp(V(0.6f, 1.6f, 0.8f), Room.Candle, 0.35f, 4, 0);
            switch (which % 9)
            {
                case 0: r.Barrel(-0.4f, 0); r.Barrel(0.4f, 0.1f, 0.85f); r.Barrel(0.05f, 0.75f, 0.8f, true, 60); break;
                case 1: case 5: Puddle(r); break;
                case 2: r.Crate(-0.3f, 0, 0.7f, 10); r.Crate(0.5f, 0.2f, 0.5f, 40); r.Sack(0.1f, 0.75f, 0.9f); Hen(r, -0.3f, -0.8f, 70, Ink.White); break;
                case 3: // a barrow
                    r.s.Box(V(0, 0.48f, 0), V(0.7f, 0.08f, 1), Ink.Wood, Quaternion.Euler(-6, 0, 0)); foreach (int a in new[] { -1, 1 }) { r.s.Box(V(a * 0.35f, 0.6f, 0), V(0.05f, 0.28f, 1), Ink.Umber, Quaternion.Euler(-6, 0, 0)); r.s.Rod(V(a * 0.3f, 0.45f, -0.4f), V(a * 0.33f, 0.62f, -1.1f), 0.03f, 0.025f, Ink.Bark, 5); r.s.Rod(V(a * 0.28f, 0.45f, -0.35f), V(a * 0.3f, 0, -0.45f), 0.03f, 0.03f, Ink.Bark, 5); } r.Wheel(V(0, 0.27f, 0.62f), Quaternion.Euler(0, 90, 0), 0.25f); r.s.Ball(V(0, 0.55f, 0), V(0.3f, 0.2f, 0.42f), Ink.Straw, 0, 9, 5); r.Hard(V(0, 0.5f, 0), V(0.75f, 0.8f, 1.2f)); break;
                case 4: Post(r, 0, 0, 3.4f, 0.11f); r.s.Rod(V(-0.5f, 3.3f, 0.09f), V(0.5f, 3.3f, 0.09f), 0.025f, 0.025f, Ink.Gold, 5); r.Cloth(0, 3.28f, 0.8f, 1.7f, which % 2 == 0 ? Ink.Crimson : Ink.DeepBlue, Ink.Gold, 0.1f); r.Lamp(V(0, 2.2f, 1), Room.Candle, 0.7f, 4); Pumpkin(r, 0.35f, 0, 0.3f, 1, 20, true); break;
                case 6: r.Hay(0, 0, 1.7f, 0.7f, 1.4f); r.s.Rod(V(0.5f, 0, 0.7f), V(0.15f, 1.5f, 0.1f), 0.02f, 0.02f, Ink.Wood, 5); break;
                case 7: r.Bench(0, 0, 1.6f, 0); Cat(r, 0.4f, 0.46f, 0, which % 2 == 0 ? Ink.Rust : Ink.Grey); r.Plant(-1, 0, 0.9f); r.Plant(1, 0.05f, 0.8f); break;
                default: r.s.Rod(V(-0.6f, 0.2f, 0), V(0.7f, 0.2f, 0.1f), 0.2f, 0.19f, Ink.Bark, 9); r.Hard(V(0, 0.2f, 0), V(1.3f, 0.4f, 0.4f)); for (int i = 0; i < 7; i++) { var p = V(-0.7f + i * 0.2f, 0, 0.38f + i % 3 * 0.1f); r.s.Rod(p, p + Vector3.up * 0.13f, 0.02f, 0.016f, Ink.Bone, 5); r.s.Ball(p + Vector3.up * 0.13f, V(0.07f, 0.05f, 0.07f), Ink.Crimson, 0, 8, 4, 0.05f); } break;
            }
        }
        static void Puddle(Room r)
        {
            for (int i = 0; i < 4; i++) { var p = V(r.R(-0.45f, 0.45f), 0, r.R(-0.45f, 0.45f)); float a = r.R(0.35f, 0.7f); r.s.Rod(p, p + Vector3.up * (0.035f + i * 0.002f), a, a * 0.97f, Ink.DeepBlue, 14, 0.06f); }
            for (int i = 0; i < 9; i++) r.s.Ball(V(r.R(-1, 1), 0.02f, r.R(-1, 1)), V(0.08f, 0.05f, 0.07f), Ink.Grey, -90, 6, 4, r.Odd());
            r.s.Rod(V(0.7f, 0, 0.8f), V(0.7f, 0.3f, 0.8f), 0.13f, 0.17f, Ink.Wood, 9);
        }
    }
}
