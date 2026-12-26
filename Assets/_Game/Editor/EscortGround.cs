using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// Bakes the walkable ground for the characters: only a strip along the king's path, so it stays small.
    static class EscortGround
    {
        public const string Folder = "Assets/_Game/Characters";
        const string AssetPath = Folder + "/WalkableGround.asset";
        const float Reach = 42;
        const int NotWalkable = 1, Chunk = 64;

        public static NavMeshData Bake()
        {
            Physics.SyncTransforms();
            var meshes = new List<Mesh>();
            var sources = new List<NavMeshBuildSource>();
            AddGround(sources, meshes);
            int ground = sources.Count;
            AddColliders(sources);
            int solid = sources.Count - ground;
            AddTrees(sources);

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.4f;
            settings.agentHeight = 1.8f;
            settings.agentSlope = 45;
            settings.agentClimb = 0.4f;
            settings.minRegionArea = 12;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.16f;
            settings.overrideTileSize = true;
            settings.tileSize = 256;
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(Size / 2, Size + Vector3.up * 40), Vector3.zero, Quaternion.identity);
            foreach (var mesh in meshes) Object.DestroyImmediate(mesh);
            if (data == null) throw new System.InvalidOperationException("The walkable ground could not be baked.");
            data.name = "WalkableGround";
            Kit.EnsureFolder(Folder);
            AssetDatabase.DeleteAsset(AssetPath);
            AssetDatabase.CreateAsset(data, AssetPath);
            Debug.Log("Walkable ground from " + ground + " ground pieces, " + solid + " solid things, " + (sources.Count - ground - solid) + " trees");
            return data;
        }

        /// The path as it lies on the ground, bridges and floors included.
        public static Vector3[] PathOnGround()
        {
            Physics.SyncTransforms();
            return Route.Select(p =>
            {
                float y = Kit.GroundAt(p.x, p.y);
                if (Physics.Raycast(new Vector3(p.x, y + 5, p.y), Vector3.down, out var hit, 12, ~0, QueryTriggerInteraction.Ignore)) y = hit.point.y;
                return new Vector3(p.x, y, p.y);
            }).ToArray();
        }

        static void AddGround(List<NavMeshBuildSource> sources, List<Mesh> meshes)
        {
            var data = Kit.Ground.terrainData;
            int res = data.heightmapResolution, cells = res - 1;
            float step = Size.x / cells;
            var heights = data.GetHeights(0, 0, res, res);
            for (int cz = 0; cz < cells; cz += Chunk)
                for (int cx = 0; cx < cells; cx += Chunk)
                {
                    if (PathDistance((cx + Chunk / 2) * step, (cz + Chunk / 2) * step, out _) > Reach + Chunk * step * 0.75f) continue;
                    var points = new List<Vector3>();
                    var triangles = new List<int>();
                    for (int z = 0; z <= Chunk; z++)
                        for (int x = 0; x <= Chunk; x++)
                            points.Add(new Vector3((cx + x) * step, heights[cz + z, cx + x] * Size.y, (cz + z) * step));
                    for (int z = 0; z < Chunk; z++)
                        for (int x = 0; x < Chunk; x++)
                        {
                            float wx = (cx + x + 0.5f) * step, wz = (cz + z + 0.5f) * step;
                            if (PathDistance(wx, wz, out _) > Reach || WaterDistance(wx, wz) < 0) continue;
                            int a = z * (Chunk + 1) + x, b = a + Chunk + 1;
                            triangles.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
                        }
                    if (triangles.Count == 0) continue;
                    var mesh = new Mesh();
                    mesh.SetVertices(points);
                    mesh.SetTriangles(triangles, 0);
                    meshes.Add(mesh);
                    sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = mesh, transform = Matrix4x4.identity });
                }
        }

        static void AddColliders(List<NavMeshBuildSource> sources)
        {
            var found = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(new Bounds(Size / 2, Size + Vector3.up * 200), ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), found);
            foreach (var source in found)
            {
                var c = source.component as Collider;
                if (c == null || c is TerrainCollider || c.isTrigger || c is CharacterController || c.transform.root.CompareTag("Player")) continue;
                if (c.transform.parent != null && c.transform.parent.name == "Map Edge Colliders") continue;
                var near = c.bounds;
                float size = new Vector2(near.extents.x, near.extents.z).magnitude;
                if (PathDistance(Mathf.Clamp(near.center.x, 0, Size.x), Mathf.Clamp(near.center.z, 0, Size.z), out _) > Reach + size) continue;
                sources.Add(source);
            }
        }

        static void AddTrees(List<NavMeshBuildSource> sources)
        {
            var data = Kit.Ground.terrainData;
            var trunks = data.treePrototypes.Select(p => p.prefab != null ? p.prefab.GetComponentInChildren<CapsuleCollider>() : null).ToArray();
            foreach (var tree in data.treeInstances)
            {
                var trunk = trunks[tree.prototypeIndex];
                var foot = Vector3.Scale(tree.position, Size);
                if (trunk == null || PathDistance(foot.x, foot.z, out _) > Reach + 2) continue;
                float radius = trunk.radius * tree.widthScale, height = Mathf.Max(trunk.height * tree.heightScale, radius * 2);
                var centre = foot + new Vector3(0, trunk.center.y * tree.heightScale, 0);
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Capsule, area = NotWalkable,
                    size = new Vector3(radius * 2, height, radius * 2), transform = Matrix4x4.Translate(centre)
                });
            }
        }

        /// How well the baked ground covers the path. Used by the checks.
        public static string Report()
        {
            var points = PathOnGround();
            int off = 0, cut = 0;
            var log = new System.Text.StringBuilder();
            var path = new NavMeshPath();
            bool Find(Vector3 p, out NavMeshHit hit) => NavMesh.SamplePosition(p, out hit, 2, NavMesh.AllAreas);
            for (int i = 0; i < points.Length; i++)
                if (!Find(points[i], out _)) { off++; if (off < 12) log.AppendLine("no walkable ground at " + i + " " + points[i]); }
            for (int i = 0; i + 40 < points.Length; i += 40)
            {
                int next = Mathf.Min(i + 40, points.Length - 1);
                bool whole = Find(points[i], out var a) && Find(points[next], out var b) && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
                float length = 0;
                if (whole) for (int k = 1; k < path.corners.Length; k++) length += Vector3.Distance(path.corners[k - 1], path.corners[k]);
                if (!whole || length > 130) { cut++; log.AppendLine((whole ? "long way round " + length.ToString("0") + " m" : "cut off") + " between " + i + " " + points[i] + " and " + next + " " + points[next]); }
            }
            return "walkable ground: " + points.Length + " path points, off the ground " + off + ", broken stretches " + cut + "\n" + log;
        }
    }
}
