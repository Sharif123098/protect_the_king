using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing.EditorTools
{
    /// Puts the creatures of the jungle into the world, asleep, for Ambushes to wake.
    static class CreatureBuilder
    {
        const string Looks = EscortGround.Folder + "/Creatures";
        /// Kind and variant of each. No more than twenty-four are ever awake (Ambushes).
        static readonly (Kind kind, int variant)[] Pool =
        {
            (Kind.Thief, 0), (Kind.Thief, 1), (Kind.Thief, 2), (Kind.Thief, 3), (Kind.Thief, 4), (Kind.Thief, 5), (Kind.Thief, 6), (Kind.Thief, 7), (Kind.Thief, 8), (Kind.Thief, 9), (Kind.Thief, 10), (Kind.Thief, 11),
            (Kind.Stalker, 0), (Kind.Stalker, 1), (Kind.Stalker, 0), (Kind.Rootfiend, 0), (Kind.Rootfiend, 1), (Kind.Wraith, 0),
            (Kind.Zombie, 0), (Kind.Zombie, 1), (Kind.Zombie, 2), (Kind.Zombie, 3), (Kind.Zombie, 4), (Kind.Zombie, 5), (Kind.Zombie, 6), (Kind.Zombie, 7), (Kind.Zombie, 8), (Kind.Zombie, 9)
        };

        /// The walkable ground is loaded while this runs.
        public static string Fill(Transform escort, Vector3[] points, bool realWorld)
        {
            var palette = MakeLooks();
            var jungle = new GameObject("Jungle").transform;
            jungle.SetParent(escort, false);
            var creatures = Pool.Select(p => Make(jungle, p.kind, p.variant, palette)).ToArray();
            var hideouts = FindHideouts(points, realWorld ? Forest() : Things());
            jungle.gameObject.AddComponent<Ambushes>().Assign(hideouts, creatures, realWorld ? WorldLayout.Roads.Select(r => Wild(r.Select(i => points[i]).ToArray())).ToArray() : new[] { new Vector2(0, 0.95f) });
            AssetDatabase.StartAssetEditing(); // all in one go, that is much faster
            try { foreach (var mesh in CreatureBody.Meshes.Values.Distinct()) AssetDatabase.CreateAsset(mesh, Looks + "/" + mesh.name + ".asset"); }
            finally { AssetDatabase.StopAssetEditing(); }
            return creatures.Length + " creatures asleep, " + hideouts.Length + " hideouts" + "";
        }

        static Creature Make(Transform parent, Kind kind, int variant, Material[] palette)
        {
            ref readonly var nature = ref Nature.Of(kind);
            var go = new GameObject(nature.title);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.AddComponent<Threat>().Setup(nature.title, nature.health, true, nature.girth);
            var body = go.AddComponent<CreatureBody>();
            body.Setup(kind, variant);
            body.Build(palette);
            if (kind != Kind.Wraith) // that one glides
            {
                go.AddComponent<NavMeshAgent>().enabled = false; // Walker switches it on when it wakes.
                go.AddComponent<Walker>().Setup(nature.radius, nature.height, nature.acceleration, nature.turning);
            }
            return go.AddComponent<Creature>();
        }

        // ---- Where they may hide

        /// From where to where the path leads through the forest, as parts of the whole way.
        static Vector2 Wild(Vector3[] points)
        {
            int from = System.Array.FindIndex(points, p => WorldLayout.VillageDistance(p.x, p.z) > 25 && WorldLayout.YardDistance(p.x, p.z) > 14), to = System.Array.FindLastIndex(points, p => WorldLayout.CastleDistance(p.x, p.z) > 20);
            return new Vector2(from, to) / points.Length;
        }

        /// Trees and big plants of the terrain.
        static IEnumerable<Vector3> Forest()
        {
            var ground = Terrain.activeTerrain;
            var data = ground.terrainData;
            foreach (var tree in data.treeInstances) yield return Vector3.Scale(tree.position, data.size) + ground.transform.position;
        }

        /// In a small test world: whatever is not flat ground.
        static IEnumerable<Vector3> Things() =>
            Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.bounds.extents.x < 3).Select(r => r.bounds.center - Vector3.up * r.bounds.extents.y);

        /// Walkable places right behind a trunk or a bush, seen from the path, and from where one can run to it. Dense spots first, a few for every stretch of 8 m.
        static Ambushes.Hideout[] FindHideouts(Vector3[] points, IEnumerable<Vector3> plants)
        {
            const float Cell = 8;
            const int Stretch = 4, Best = 5; // points of the path, places kept on each side
            Vector2Int Key(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
            var onPath = points.Select((p, i) => (p, i)).ToLookup(x => Key(x.p), x => x.i);
            int Nearest(Vector3 p, out float distance)
            {
                int best = -1;
                distance = 22;
                var key = Key(p);
                for (int x = -3; x <= 3; x++)
                    for (int z = -3; z <= 3; z++)
                        foreach (int i in onPath[key + new Vector2Int(x, z)])
                        {
                            float d = Walker.Flat(points[i] - p).magnitude;
                            if (d < distance) { distance = d; best = i; }
                        }
                return best;
            }

            var near = new List<(Vector3 foot, int at, float away)>();
            foreach (var foot in plants)
            {
                int at = Nearest(foot, out float away);
                if (at >= 0 && away > 2.5f) near.Add((foot, at, away));
            }
            var thicket = near.ToLookup(n => Key(n.foot), n => n.foot);
            var found = new List<(Ambushes.Hideout hideout, int dense)>();
            var route = new NavMeshPath();
            foreach (var (foot, at, away) in near)
            {
                Vector3 outward = Walker.Flat(foot - points[at]).normalized;
                if (!NavMesh.SamplePosition(foot + outward * 1.1f, out var hit, 1.2f, NavMesh.AllAreas)) continue;
                int dense = 0;
                var key = Key(hit.position);
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                        dense += thicket[key + new Vector2Int(x, z)].Count(p => (p - hit.position).sqrMagnitude < 16);
                var way = points[Mathf.Min(at + 2, points.Length - 1)] - points[Mathf.Max(at - 2, 0)];
                float off = Walker.Flat(hit.position - points[at]).magnitude * (Vector3.Dot(outward, new Vector3(way.z, 0, -way.x)) >= 0 ? 1 : -1);
                found.Add((new Ambushes.Hideout { place = hit.position, at = at, off = off }, dense));
            }
            bool Reaches(Ambushes.Hideout h)
            {
                if (!NavMesh.SamplePosition(points[h.at], out var start, 3, NavMesh.AllAreas) || !NavMesh.CalculatePath(h.place, start.position, NavMesh.AllAreas, route) || route.status != NavMeshPathStatus.PathComplete) return false;
                float length = 0;
                for (int i = 1; i < route.corners.Length; i++) length += Vector3.Distance(route.corners[i - 1], route.corners[i]);
                return length < Mathf.Abs(h.off) * 1.7f + 5;
            }
            return found.GroupBy(f => (f.hideout.at / Stretch, f.hideout.off > 0))
                .SelectMany(g => g.OrderByDescending(f => f.dense).Select(f => f.hideout).Where(Reaches).Take(Best))
                .OrderBy(h => h.at).ToArray();
        }

        static Material[] MakeLooks()
        {
            AssetDatabase.DeleteAsset(Looks);
            Kit.EnsureFolder(Looks);
            CreatureBody.Meshes.Clear();
            var palette = CreatureBody.MakePalette(out var textures);
            foreach (var texture in textures) AssetDatabase.CreateAsset(texture, Looks + "/" + texture.name + ".asset");
            foreach (var material in palette) AssetDatabase.CreateAsset(material, Looks + "/" + (material == palette[2] ? "CreatureEyes" : material.name) + ".mat");
            return palette;
        }
    }
}
