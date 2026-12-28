using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing.EditorTools
{
    /// Measures the castle as it stands: battlements, towers, stairs, and where the ward has room for people.
    static class CastleProbe
    {
        [BridgeCommand("castleprobe")]
        static string All()
        {
            var words = new StringBuilder();
            foreach (string part in new[] { "Castle walls/Short/wall_short.001", "Castle walls/Short/wall_short.002", "Castle walls/Tower/tower_floor", "Castle walls/Wall passage/wall_passage.002", "Stairs/stone_stairs" })
            {
                var go = Object.Instantiate(Kit.Load(part));
                foreach (var f in go.GetComponentsInChildren<MeshFilter>()) words.AppendLine(part + " " + f.name + " " + f.GetComponent<Renderer>().bounds.min.ToString("0.00") + " to " + f.GetComponent<Renderer>().bounds.max.ToString("0.00") + ", " + f.sharedMesh.vertexCount);
                Object.DestroyImmediate(go);
            }
            Kit.Ground = Terrain.activeTerrain;
            foreach (var side in new[] { Vector3.right, Vector3.left, Vector3.down }) // what stands around the place of the walk pictures
                foreach (var hit in Physics.RaycastAll(new Vector3(1705, 185.2f, 1692), side, 8))
                    words.AppendLine("beside the walk " + side + ": " + hit.collider.name + " of " + hit.collider.transform.root.name + " at " + hit.point.ToString("0.0") + ", top " + hit.collider.bounds.max.y.ToString("0.0") + ", placed " + hit.collider.transform.position.ToString("0.0"));
            foreach (string part in new[] { "001", "002" }) // the outline of the battlements
            {
                var mesh = Kit.Load("Castle walls/Short/wall_short." + part).GetComponentInChildren<MeshFilter>().sharedMesh;
                var go = Object.Instantiate(Kit.Load("Castle walls/Short/wall_short." + part));
                var body = go.GetComponentInChildren<MeshFilter>().gameObject.AddComponent<MeshCollider>(); body.sharedMesh = mesh;
                go.transform.position = Vector3.down * 500; Physics.SyncTransforms();
                words.Append("tops of " + part + ":"); for (float x = -5.9f; x < 0; x += 0.2f) words.Append(' ').Append(Physics.Raycast(new Vector3(x, -490, 0), Vector3.down, out var top, 20) ? (top.point.y + 500).ToString("0.0") : "-"); words.AppendLine();
                Object.DestroyImmediate(go);
            }
            var gate = Object.FindAnyObjectByType<CastleGate>();
            words.AppendLine("gate " + gate.transform.position.ToString("0.0") + " in " + gate.transform.forward.ToString("0.00"));
            var surface = Object.FindAnyObjectByType<NavMeshSurface>();
            var loaded = NavMesh.AddNavMeshData(surface.navMeshData);
            Physics.SyncTransforms();
            foreach (var t in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).Select(r => r.transform).Where(t => t.name.StartsWith("Castle_") && (t.name.Contains("Tower") || t.name.Contains("Stairs") || t.name.Contains("Gate"))).OrderBy(t => (t.position - gate.transform.position).sqrMagnitude))
            {
                var b = t.GetComponent<Renderer>().bounds;
                words.Append(t.name + " " + t.position.ToString("0.0") + " yaw " + t.eulerAngles.y.ToString("0") + " x" + t.localScale.x.ToString("0.00") + " top " + b.max.y.ToString("0.0") + " mesh " + t.GetComponent<MeshFilter>().sharedMesh.vertexCount);
                if (t.name.Contains("Tower"))
                {
                    if (Physics.Raycast(new Vector3(t.position.x, b.max.y + 5, t.position.z), Vector3.down, out var roof, 60)) words.Append(" roof " + roof.point.y.ToString("0.0") + " nav " + NavMesh.SamplePosition(roof.point, out _, 1.5f, NavMesh.AllAreas));
                    float wall = 0; Vector3 where = default;
                    for (int a = 0; a < 360; a += 10) // the highest walkable place right beside it
                        for (float d = 5; d < 12; d += 1)
                        {
                            Vector3 at = t.position + Quaternion.Euler(0, a, 0) * Vector3.forward * d;
                            for (float y = 5; y < 16; y += 1.5f) if (NavMesh.SamplePosition(at + Vector3.up * y, out var hit, 0.8f, NavMesh.AllAreas) && hit.position.y > wall && hit.position.y < roof.point.y - 1) { wall = hit.position.y; where = hit.position; }
                        }
                    words.Append(" walk " + where.ToString("0.0"));
                }
                words.AppendLine();
            }
            // Room in the wards.
            Vector3 way = gate.transform.forward, right = gate.transform.right;
            var road = EscortGround.PathOnGround().ToArray();
            words.AppendLine("room (metres free around / metres to the road of the carriage), x across, rows by depth:");
            words.Append("      "); for (float x = -72; x <= 72; x += 6) words.Append(x.ToString("0").PadLeft(6)); words.AppendLine();
            for (float z = 10; z < 260; z += 6)
            {
                words.Append(z.ToString("000") + ": ");
                for (float x = -72; x <= 72; x += 6)
                {
                    Vector3 at = gate.transform.position + way * z + right * x;
                    at.y = Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y;
                    if (!NavMesh.SamplePosition(at, out var hit, 1.2f, NavMesh.AllAreas)) { words.Append("   .  "); continue; }
                    float free = 0;
                    for (float r = 1; r < 14; r += 1) { bool ok = true; for (int a = 0; a < 360 && ok; a += 20) { Vector3 p = hit.position + Quaternion.Euler(0, a, 0) * Vector3.forward * r; ok = NavMesh.SamplePosition(p, out var h, 1.2f, NavMesh.AllAreas) && Walker.Flat(h.position - p).sqrMagnitude < 0.1f; } if (!ok) break; free = r; }
                    float off = 99; foreach (var p in road) off = Mathf.Min(off, Walker.Flat(p - at).magnitude);
                    words.Append((free.ToString("0") + "/" + off.ToString("0")).PadLeft(6));
                }
                words.AppendLine();
            }
            for (int d = 0; d < 300; d += 12) { Vector3 p = road[Mathf.Min(road.Length - 1, d)] - gate.transform.position; words.Append(Vector3.Dot(p, right).ToString("0") + "," + Vector3.Dot(p, way).ToString("0") + " "); }
            words.AppendLine();
            foreach (var t in Object.FindObjectsByType<Townsman>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID)) if (t.InCastle) { Vector3 p = t.transform.position - gate.transform.position; words.Append(t.Title + " " + Vector3.Dot(p, right).ToString("0") + "," + Vector3.Dot(p, way).ToString("0") + "; "); }
            words.AppendLine();
            foreach (var t in Object.FindObjectsByType<Sentry>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID)) { Vector3 p = t.transform.position - gate.transform.position; words.Append(t.Title + " " + Vector3.Dot(p, right).ToString("0") + "," + p.y.ToString("0") + "," + Vector3.Dot(p, way).ToString("0") + "; "); }
            loaded.Remove();
            var spots = Object.FindAnyObjectByType<CastleSpots>(FindObjectsInactive.Include);
            words.AppendLine();
            for (int i = 0; i < spots.Count; i++) { Vector3 p = spots[i].at - gate.transform.position; words.Append(spots[i].nook + " " + Vector3.Dot(p, right).ToString("0") + "," + Vector3.Dot(p, way).ToString("0") + "; "); }
            return words.ToString();
        }

        /// What is drawn around a place, and everything in the world whose material is missing.
        [BridgeCommand("castlelook")]
        static string Look()
        {
            var words = new StringBuilder();
            int bad = 0;
            foreach (var one in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mesh = one.GetComponent<MeshFilter>() != null ? one.GetComponent<MeshFilter>().sharedMesh : null;
                if (mesh != null && one.bounds.Contains(new Vector3(1706, 184.5f, 1692))) words.AppendLine("here: " + one.name + " in " + (one.transform.parent != null ? one.transform.parent.name : "-") + ", mesh " + mesh.name + " (" + UnityEditor.AssetDatabase.GetAssetPath(mesh) + "), top " + one.bounds.max.y.ToString("0.0") + ", at " + one.transform.position.ToString("0.0") + " yaw " + one.transform.eulerAngles.y.ToString("0"));
                bool missing = false;
                foreach (var m in one.sharedMaterials) if (m == null || m.shader == null || m.shader.name.Contains("Error")) missing = true;
                if (missing && bad++ < 12) words.AppendLine("no material: " + one.name + " in " + (one.transform.parent != null ? one.transform.parent.name : "-") + ", mesh " + (mesh != null ? mesh.name + " " + UnityEditor.AssetDatabase.GetAssetPath(mesh) : "none"));
            }
            var glow = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(Kit.Generated + "/Materials/Glow_Amber.mat");
            return words + "missing " + bad + ", glow " + (glow == null ? "none" : glow.shader.name + " " + glow.GetColor("_BaseColor"));
        }
    }
}
