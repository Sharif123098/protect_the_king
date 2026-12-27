using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// Ground shape and ground textures.
    static class TerrainBuilder
    {
        const int HeightRes = 2049, SplatRes = 2048, TintRes = 512;
        const string Layers = "Assets/TerrainSampleAssets/TerrainLayers/";

        static float[,] planned;

        /// Unity sometimes drops the heights without an error, and the whole world was then built on flat ground.
        /// The file is still flat until it is saved, so it is written after every part: whatever loads it again then gets the right shape.
        public static void CheckShape(TerrainData data, string part)
        {
            if (!HoldsShape(data)) throw new System.InvalidOperationException("The ground lost its shape at " + part + ". Restart Unity and rebuild the world.");
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
        }

        /// Levelled building sites and bog pools change a few places; losing the shape changes nearly all.
        static bool HoldsShape(TerrainData data)
        {
            int off = 0;
            for (int iz = 0; iz < HeightRes; iz += 32)
                for (int ix = 0; ix < HeightRes; ix += 32)
                    if (Mathf.Abs(data.GetHeight(ix, iz) - planned[iz, ix] * Size.y) > 0.1f && ++off > 200) return false;
            return true;
        }

        public static Terrain Build(Transform parent)
        {
            var data = new TerrainData { heightmapResolution = HeightRes, alphamapResolution = SplatRes, baseMapResolution = 512 };
            data.size = Size;
            data.SetDetailResolution(2048, 32);
            AssetDatabase.CreateAsset(data, Kit.Generated + "/WorldTerrain.asset");

            var heights = new float[HeightRes, HeightRes];
            float cell = Size.x / (HeightRes - 1);
            Parallel.For(0, HeightRes, iz =>
            {
                for (int ix = 0; ix < HeightRes; ix++) heights[iz, ix] = Height(ix * cell, iz * cell) / Size.y;
            });
            data.SetHeights(0, 0, heights);
            planned = heights;
            for (int tries = 0; tries < 3 && !HoldsShape(data); tries++) data.SetHeights(0, 0, heights);
            CheckShape(data, "Terrain");

            // Four layers exactly: that is the most the terrain can draw in a single pass.
            data.terrainLayers = new[] { Layer("Grass_A", 3.7f), Layer("Grass_Moss", 5.3f), Layer("Muddy", 3.1f), Layer("Rock", 9) };
            var splat = new float[SplatRes, SplatRes, 4];
            Parallel.For(0, SplatRes, iz =>
            {
                for (int ix = 0; ix < SplatRes; ix++)
                {
                    float u = (ix + 0.5f) / SplatRes, v = (iz + 0.5f) / SplatRes, x = u * Size.x, z = v * Size.z;
                    float wobble = (Noise(x, z, 0.35f) - 0.5f) * 1.8f, path = PathDistance(x, z, out int index), half = PathHalfWidth(index);
                    float village = VillageDistance(x, z), castle = CastleDistance(x, z), water = WaterDistance(x, z);

                    // Trodden earth: broken up here and there, as if half overgrown.
                    float mud = (1 - Smooth(half, half + 1.8f, path + wobble)) * (0.6f + 0.4f * Smooth(0.3f, 0.5f, Noise(x, z, 0.09f, 61)));
                    if (village < 4)
                    {
                        mud = Mathf.Max(mud, 1 - Smooth(1.6f, 3.4f, LaneDistance(x, z) + wobble));
                        mud = Mathf.Max(mud, 1 - Smooth(17, 24, Vector2.Distance(new Vector2(x, z), Village) + wobble * 3));
                    }
                    mud = Mathf.Max(mud, 0.92f * (1 - Smooth(-9, 1, YardDistance(x, z) + wobble * 3)));
                    if (castle < 1) mud = Mathf.Max(mud, 0.75f * Smooth(0.4f, 0.62f, Noise(x, z, 0.045f, 60)));
                    mud = Mathf.Max(mud, 1 - Smooth(0.5f, 3.5f, water + wobble));
                    var biome = BiomeAt(x, z);
                    float bare = biome == Biome.Swamp ? 1 : biome == Biome.Burnt ? 0.95f : biome == Biome.Dead ? 0.8f : biome == Biome.Graves ? 0.6f : biome == Biome.Thicket ? 0.5f : 0.3f;
                    mud = Mathf.Max(mud, 0.9f * Smooth(0.66f - 0.14f * bare, 0.78f - 0.14f * bare, Noise(x, z, 0.03f, 62)) * bare);
                    int hx = Mathf.Clamp(Mathf.RoundToInt(x / cell), 1, HeightRes - 2), hz = Mathf.Clamp(Mathf.RoundToInt(z / cell), 1, HeightRes - 2);
                    float sx = (heights[hz, hx + 1] - heights[hz, hx - 1]) * Size.y / (2 * cell), sz = (heights[hz + 1, hx] - heights[hz - 1, hx]) * Size.y / (2 * cell);
                    float steep = Mathf.Atan(Mathf.Sqrt(sx * sx + sz * sz)) * Mathf.Rad2Deg + (Noise(x, z, 0.12f, 63) - 0.5f) * 12;
                    float rock = Smooth(32, 42, steep) * (1 - 0.6f * mud);
                    // Bare stone comes through the grass in rocky land, and old paving around the ruins.
                    float stony = biome == Biome.Rocky ? 0.85f : biome == Biome.Ruined ? 0.7f : 0;
                    if (stony > 0) rock = Mathf.Max(rock, stony * Smooth(0.54f, 0.66f, Noise(x, z, 0.055f, 64) + (Noise(x, z, 0.3f, 65) - 0.5f) * 0.2f) * (1 - 0.5f * mud));
                    float open = Mathf.Max(1 - Smooth(-4, 14, Mathf.Min(village, castle)), Smooth(0.45f, 0.7f, Noise(x, z, 0.02f, 20) + (biome == Biome.Meadow ? 0.3f : biome == Biome.Dead ? 0.12f : biome == Biome.Pine || biome == Biome.Thicket ? -0.12f : 0)));

                    float rest = (1 - rock) * (1 - mud);
                    splat[iz, ix, 0] = rest * open;
                    splat[iz, ix, 1] = rest * (1 - open);
                    splat[iz, ix, 2] = (1 - rock) * mud;
                    splat[iz, ix, 3] = rock;
                }
            });
            data.SetAlphamaps(0, 0, splat);

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.transform.SetParent(parent, false);
            var terrain = go.GetComponent<Terrain>();
            terrain.materialTemplate = GroundMaterial();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 8;
            terrain.basemapDistance = 55;
            terrain.shadowCastingMode = ShadowCastingMode.Off;
            terrain.reflectionProbeUsage = ReflectionProbeUsage.Off;
            terrain.treeDistance = 190;
            terrain.detailObjectDistance = 32;
            terrain.detailObjectDensity = 1;
            Kit.Ground = terrain;
            BuildEdges(parent);
            return terrain;
        }

        /// The colour of the ground, painted over the whole map: black ash here, green moss or pale dust there.
        static Material GroundMaterial()
        {
            var shader = Shader.Find("ProtectTheKing/Ground");
            if (shader == null) throw new System.InvalidOperationException("Missing shader ProtectTheKing/Ground");
            var colours = new Color32[TintRes * TintRes];
            Parallel.For(0, TintRes, iz =>
            {
                for (int ix = 0; ix < TintRes; ix++)
                {
                    var c = GroundTint((ix + 0.5f) * Size.x / TintRes, (iz + 0.5f) * Size.z / TintRes);
                    colours[iz * TintRes + ix] = new Color(c.r / 2, c.g / 2, c.b / 2, c.a);
                }
            });
            var map = new Texture2D(TintRes, TintRes, TextureFormat.RGBA32, false, true) { name = "GroundTint", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            map.SetPixels32(colours);
            map.Apply(false, false);
            AssetDatabase.CreateAsset(map, Kit.Generated + "/Materials/GroundTint.asset");
            var material = new Material(shader);
            material.SetTexture("_GroundTint", map);
            AssetDatabase.CreateAsset(material, Kit.Generated + "/Materials/Ground.mat");
            return material;
        }

        /// Copies a pack layer with larger tiles, so the ground does not look like a repeating grid.
        static TerrainLayer Layer(string name, float tile)
        {
            var source = AssetDatabase.LoadAssetAtPath<TerrainLayer>(Layers + name + "_TerrainLayer.terrainlayer");
            if (source == null) throw new System.IO.FileNotFoundException("Missing terrain layer " + name);
            var layer = Object.Instantiate(source);
            layer.tileSize = new Vector2(tile, tile);
            AssetDatabase.CreateAsset(layer, Kit.Generated + "/Materials/" + name + ".terrainlayer");
            return layer;
        }

        static void BuildEdges(Transform parent)
        {
            var root = Kit.Group("Map Edge Colliders", parent);
            void Wall(Vector3 centre, Vector3 size)
            {
                var box = Kit.Group("Edge", root, centre).gameObject.AddComponent<BoxCollider>();
                box.size = size;
            }
            Wall(new Vector3(2, 170, Size.z / 2), new Vector3(4, 500, Size.z));
            Wall(new Vector3(Size.x - 2, 170, Size.z / 2), new Vector3(4, 500, Size.z));
            Wall(new Vector3(Size.x / 2, 170, 2), new Vector3(Size.x, 500, 4));
            Wall(new Vector3(Size.x / 2, 170, Size.z - 2), new Vector3(Size.x, 500, 4));
        }
    }
}
