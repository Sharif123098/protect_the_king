using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ProtectTheKing.EditorTools
{
    /// Places pack pieces and merges them into few, cheap meshes. Never edits the packs themselves.
    static class Kit
    {
        public const string Generated = "Assets/_Game/Generated";
        const string Fantasy = "Assets/Mega Fantasy Props Pack/Prefabs/";
        static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();
        static readonly Dictionary<Material, Material> Instanced = new Dictionary<Material, Material>();
        public static Terrain Ground;
        /// Every lamp in the world, so NightLights can switch off the distant ones.
        public static readonly List<Light> Lights = new List<Light>();
        /// Circles (x, z, radius) that trees and rocks must leave free.
        public static readonly List<Vector3> Clearings = new List<Vector3>();
        public static bool InClearing(float x, float z, float inset = 0)
        {
            foreach (var c in Clearings)
            {
                float dx = c.x - x, dz = c.y - z, r = c.z - inset;
                if (r > 0 && dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        static GameObject lampPrefab;
        static Material glow;
        static Mesh flameMesh;

        public static void Reset()
        {
            Prefabs.Clear();
            Instanced.Clear();
            Lights.Clear();
            Clearings.Clear();
            lampPrefab = null;
            glow = null;
            flameMesh = null;
            AssetDatabase.DeleteAsset(Generated);
            foreach (var folder in new[] { "Meshes", "Materials", "Prefabs" }) EnsureFolder(Generated + "/" + folder);
        }

        /// Saves only our generated files, so the art packs are never rewritten.
        public static void SaveGenerated()
        {
            foreach (var guid in AssetDatabase.FindAssets("", new[] { Generated })) AssetDatabase.SaveAssetIfDirty(new GUID(guid));
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        public static GameObject Load(string path)
        {
            if (Prefabs.TryGetValue(path, out var prefab)) return prefab;
            string full = path.StartsWith("Assets/") ? path : Fantasy + path;
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(full + ".prefab");
            if (prefab == null) throw new System.IO.FileNotFoundException("Missing prefab: " + full);
            return Prefabs[path] = prefab;
        }

        public static float GroundAt(float x, float z) => Ground.SampleHeight(new Vector3(x, 0, z));

        public static Transform Group(string name, Transform parent, Vector3 position = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = position;
            return t;
        }

        public static Transform Put(string path, Transform parent, Vector3 position, float yaw = 0, float scale = 1)
        {
            var go = Object.Instantiate(Load(path), position, Quaternion.Euler(0, yaw, 0), parent);
            go.name = Load(path).name;
            go.transform.localScale *= scale;
            return go.transform;
        }

        /// Same as Put, but standing on the terrain.
        public static Transform Drop(string path, Transform parent, float x, float z, float yaw = 0, float scale = 1, float lift = 0) =>
            Put(path, parent, new Vector3(x, GroundAt(x, z) + lift, z), yaw, scale);

        /// The castle's straight pieces run from local x = -6 to 0. This centres one on a point, running along a direction.
        public static Transform Straight(string path, Transform parent, Vector3 centre, Vector3 along, float stretch = 1, float length = 6)
        {
            var t = Object.Instantiate(Load(path), centre + along * (length * stretch / 2),
                Quaternion.LookRotation(Vector3.Cross(along, Vector3.up), Vector3.up), parent).transform;
            t.localScale = new Vector3(stretch, 1, 1);
            return t;
        }

        /// Merges everything under root into one mesh with one sub-mesh per material.
        public static void Merge(Transform root, string name, bool collider = true, float cullScreenHeight = 0.02f)
        {
            var mesh = Combine(root, out var materials);
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, Generated + "/Meshes/" + name + ".asset");
            for (int i = root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.GetChild(i).gameObject);

            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            if (collider) root.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            if (cullScreenHeight > 0)
            {
                var lod = root.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(cullScreenHeight, new Renderer[] { renderer }) });
                lod.RecalculateBounds();
            }
            GameObjectUtility.SetStaticEditorFlags(root.gameObject,
                StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        static Mesh Combine(Transform root, out Material[] materials)
        {
            var byMaterial = new Dictionary<Material, List<CombineInstance>>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || renderer == null) continue;
                var mats = renderer.sharedMaterials;
                for (int s = 0; s < filter.sharedMesh.subMeshCount; s++)
                {
                    var mat = mats[Mathf.Min(s, mats.Length - 1)];
                    if (mat == null) continue;
                    if (!byMaterial.TryGetValue(mat, out var list)) byMaterial[mat] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = s, transform = root.worldToLocalMatrix * filter.transform.localToWorldMatrix });
                }
            }

            // The index format has to be right before merging: changing it afterwards empties the mesh.
            var parts = byMaterial.Select(pair =>
            {
                var part = new Mesh { indexFormat = IndexFormat.UInt32 };
                part.CombineMeshes(pair.Value.ToArray(), true, true);
                part.uv2 = null;
                return new CombineInstance { mesh = part, transform = Matrix4x4.identity };
            }).ToArray();
            int vertices = parts.Sum(p => p.mesh.vertexCount);
            var mesh = new Mesh { indexFormat = vertices < 65000 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
            mesh.CombineMeshes(parts, false, false);
            foreach (var part in parts) Object.DestroyImmediate(part.mesh);
            mesh.RecalculateBounds();
            MeshUtility.Optimize(mesh);
            if (vertices == 0 || mesh.vertexCount == 0 || mesh.subMeshCount != byMaterial.Count)
                throw new System.InvalidOperationException("Merging " + root.name + " produced an empty or incomplete mesh");
            materials = byMaterial.Keys.ToArray();
            return mesh;
        }

        /// Turns a many-part prefab (such as a house) into a one-object prefab that instances can share.
        public static GameObject MergedPrefab(string path, string name) =>
            Module(name, root => Put(path, root, Vector3.zero));

        /// Builds something once around the origin, merges it, and saves it as a prefab to place many times.
        /// Repeating a module costs almost no memory or disk, unlike merging the same thing again.
        public static GameObject Module(string name, Action<Transform> build, bool collider = true, float cullScreenHeight = 0.015f)
        {
            var root = new GameObject(name).transform;
            build(root);
            Merge(root, name, collider, cullScreenHeight);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, Generated + "/Prefabs/" + name + ".prefab");
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        /// Places a prefab made by Module or MergedPrefab.
        public static Transform Place(GameObject prefab, Transform parent, Vector3 position, float yaw = 0, float scale = 1)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            if (scale != 1) go.transform.localScale = Vector3.one * scale;
            return go.transform;
        }

        /// A copy of a pack material with GPU instancing switched on.
        public static Material InstancedCopy(Material source)
        {
            if (Instanced.TryGetValue(source, out var copy)) return copy;
            copy = new Material(source) { enableInstancing = true };
            AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(Generated + "/Materials/" + source.name + ".mat"));
            return Instanced[source] = copy;
        }

        /// Levels the ground in a circle, for anything that needs a flat floor, and returns the height there.
        /// Never touches the ground within 3.5 m of the king's path. Without a height it uses the average of the spot.
        public static float Flatten(Vector2 centre, float radius, float blend = 5, float height = float.NaN)
        {
            var data = Ground.terrainData;
            float cell = data.size.x / (data.heightmapResolution - 1), reach = radius + blend;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((centre.x - reach) / cell)), z0 = Mathf.Max(0, Mathf.FloorToInt((centre.y - reach) / cell));
            int n = Mathf.CeilToInt(reach * 2 / cell) + 2;
            int w = Mathf.Min(n, data.heightmapResolution - x0), d = Mathf.Min(n, data.heightmapResolution - z0);
            if (float.IsNaN(height))
            {
                height = GroundAt(centre.x, centre.y) / 5;
                for (int i = 0; i < 4; i++) height += GroundAt(centre.x + (i % 2 * 2 - 1) * radius * 0.6f, centre.y + (i / 2 * 2 - 1) * radius * 0.6f) / 5;
            }
            var heights = data.GetHeights(x0, z0, w, d);
            for (int iz = 0; iz < d; iz++)
                for (int ix = 0; ix < w; ix++)
                {
                    float x = (x0 + ix) * cell, z = (z0 + iz) * cell, away = Vector2.Distance(new Vector2(x, z), centre);
                    float keep = Mathf.Max(WorldLayout.Smooth(radius, reach, away), 1 - WorldLayout.Smooth(3.5f, 6.5f, WorldLayout.PathDistance(x, z, out _)));
                    heights[iz, ix] = Mathf.Lerp(height / data.size.y, heights[iz, ix], keep);
                }
            data.SetHeights(x0, z0, heights);
            return height;
        }

        /// Warm light without shadows. Registered so that distant ones are switched off while playing.
        public static Light PointLight(Transform parent, Vector3 position, float range, float intensity)
        {
            var light = Group("Light", parent, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.58f, 0.24f);
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            Lights.Add(light);
            return light;
        }

        /// Bright orange material for flames; the bloom effect makes it glow.
        public static Material Glow
        {
            get
            {
                if (glow != null) return glow;
                glow = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                glow.SetColor("_BaseColor", new Color(2.6f, 0.72f, 0.1f));
                AssetDatabase.CreateAsset(glow, Generated + "/Materials/Glow.mat");
                return glow;
            }
        }

        /// A glowing block, for lit windows.
        public static Transform GlowBlock(Transform parent, Vector3 position)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.name = "Glow";
            block.SetParent(parent, false);
            block.position = position;
            block.GetComponent<MeshRenderer>().sharedMaterial = Glow;
            return block;
        }

        /// The flame of a lamp, torch or fire: three pointed tongues. Can be merged with other pieces.
        public static Transform Flame(Transform parent, Vector3 position, float size)
        {
            if (flameMesh == null) flameMesh = BuildFlame();
            var flame = Group("Flame", parent, position);
            flame.rotation = Quaternion.Euler(0, position.x * 97 + position.z * 53, 0);
            flame.localScale = new Vector3(size, size * 1.7f, size);
            flame.gameObject.AddComponent<MeshFilter>().sharedMesh = flameMesh;
            flame.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Glow;
            return flame;
        }

        static Mesh BuildFlame()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Tongue(Vector3 foot, float radius, float height, Vector3 lean)
            {
                const int sides = 5;
                int first = vertices.Count;
                vertices.Add(foot);
                vertices.Add(foot + Vector3.up * height + lean);
                for (int i = 0; i < sides; i++)
                    vertices.Add(foot + Vector3.up * height * 0.3f + Quaternion.Euler(0, i * 360f / sides, 0) * Vector3.forward * radius);
                for (int i = 0; i < sides; i++)
                {
                    int a = first + 2 + i, b = first + 2 + (i + 1) % sides;
                    triangles.AddRange(new[] { first + 1, a, b, first, b, a });
                }
            }
            Tongue(new Vector3(0, -0.5f, 0), 0.34f, 1.05f, new Vector3(0.06f, 0, 0.04f));
            Tongue(new Vector3(0.24f, -0.5f, 0.08f), 0.2f, 0.66f, new Vector3(0.12f, 0, 0));
            Tongue(new Vector3(-0.2f, -0.5f, -0.14f), 0.22f, 0.76f, new Vector3(-0.08f, 0, -0.08f));
            var mesh = new Mesh { name = "Flame", vertices = vertices.ToArray(), triangles = triangles.ToArray(), uv = new Vector2[vertices.Count] };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, Generated + "/Meshes/Flame.asset");
            return mesh;
        }

        /// A 3.2 m wooden lantern post, standing at position. With light = false it only glows.
        public static Transform Lamp(Transform parent, Vector3 position, float yaw, bool light = true)
        {
            if (lampPrefab == null)
                lampPrefab = Module("LampPost", root =>
                {
                    // Simple blocks: about 100 triangles instead of the 3,000 of the pack's carved post.
                    var wood = Load("Fences/big_fence").GetComponentInChildren<MeshRenderer>().sharedMaterial;
                    void Beam(Vector3 centre, Vector3 size, float tilt = 0)
                    {
                        var beam = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                        Object.DestroyImmediate(beam.GetComponent<Collider>());
                        beam.SetParent(root, false);
                        beam.localPosition = centre;
                        beam.localRotation = Quaternion.Euler(0, 0, tilt);
                        beam.localScale = size;
                        beam.GetComponent<MeshRenderer>().sharedMaterial = wood;
                    }
                    Beam(new Vector3(0, 1.5f, 0), new Vector3(0.16f, 3.2f, 0.16f));
                    Beam(new Vector3(0.32f, 2.95f, 0), new Vector3(0.8f, 0.1f, 0.1f));
                    Beam(new Vector3(0.24f, 2.7f, 0), new Vector3(0.55f, 0.07f, 0.07f), 45);
                    Beam(new Vector3(0.62f, 2.8f, 0), new Vector3(0.03f, 0.25f, 0.03f));
                    Beam(new Vector3(0.62f, 2.66f, 0), new Vector3(0.32f, 0.06f, 0.32f));
                    Beam(new Vector3(0.62f, 2.2f, 0), new Vector3(0.3f, 0.05f, 0.3f));
                    foreach (float x in new[] { -0.12f, 0.12f })
                        foreach (float z in new[] { -0.12f, 0.12f }) Beam(new Vector3(0.62f + x, 2.43f, z), new Vector3(0.03f, 0.44f, 0.03f));
                    Flame(root, new Vector3(0.62f, 2.42f, 0), 0.17f);
                }, false, 0.02f);
            var lamp = Place(lampPrefab, parent, position, yaw);
            if (light) PointLight(lamp, lamp.TransformPoint(new Vector3(0.62f, 2.3f, 0)), 20, 26);
            return lamp;
        }

        /// A burning wall torch (about 1.2 m tall) with its light.
        public static Transform Torch(Transform parent, Vector3 position, bool light = true)
        {
            var torch = Group("Torch", parent, position);
            Put("Miscellaneous/torch", torch, position, 0, 1.3f);
            Flame(torch, position + Vector3.up * 1.25f, 0.2f);
            if (light) PointLight(parent, position + Vector3.up * 1.4f, 20, 26);
            return torch;
        }
    }
}
