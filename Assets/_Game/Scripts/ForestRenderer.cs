using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Draws the terrain's trees and big plants in a few large batches. Unity's own terrain trees cost far more processor time.
/// The terrain keeps the positions and the collision; its own tree prefabs are invisible.
[ExecuteAlways]
[RequireComponent(typeof(Terrain))]
public class ForestRenderer : MonoBehaviour
{
    [Tooltip("What to draw for each of the terrain's tree types, in the same order. Needs a LODGroup.")]
    [SerializeField] GameObject[] models = new GameObject[0];
    [Tooltip("The most a tree of each type leans, in degrees")]
    [SerializeField] float[] lean = new float[0];
    [Tooltip("While playing, trees are also never drawn beyond what the fog lets through")]
    [SerializeField] float fullDetail = 24, mediumDetail = 42, treeDistance = 300, plantDistance = 40, shadowDistance = 45;

    const float CellSize = 20;
    const int BatchLimit = 1000;

    class Cell
    {
        public Bounds bounds;
        public float x, z, radius; // for a quick first test
        public Matrix4x4[][] byModel;
    }

    class Batch
    {
        public Mesh mesh;
        public RenderParams settings;
        public Matrix4x4 offset;
        public Matrix4x4[] matrices = new Matrix4x4[128];
        public int count;
    }

    readonly List<Cell> cells = new List<Cell>();
    readonly Plane[] planes = new Plane[6];
    Batch[] batches; // model * 6 + detail level * 2 + (casts shadow ? 1 : 0)
    float[] heights;
    Terrain terrain;
    int builtCount;

    public void Assign(GameObject[] all, float[] leanDegrees)
    {
        models = all;
        lean = leanDegrees;
        Rebuild();
    }

    void OnEnable()
    {
        Rebuild();
        RenderPipelineManager.beginCameraRendering += Draw;
    }

    void OnDisable() { RenderPipelineManager.beginCameraRendering -= Draw; }

#if UNITY_EDITOR
    // Shows trees painted or removed with the terrain tools.
    void Update()
    {
        if (!Application.isPlaying && terrain != null && terrain.terrainData.treeInstanceCount != builtCount) Rebuild();
    }
#endif

    void Rebuild()
    {
        cells.Clear();
        batches = null;
        terrain = GetComponent<Terrain>();
        if (models.Length == 0 || terrain.terrainData == null) return;

        var created = new Batch[models.Length * 6];
        heights = new float[models.Length];
        for (int m = 0; m < models.Length; m++)
        {
            if (models[m] == null) return;
            var lods = models[m].GetComponent<LODGroup>().GetLODs();
            for (int level = 0; level < 3; level++)
            {
                var source = lods[Mathf.Min(level, lods.Length - 1)].renderers[0];
                var mesh = source.GetComponent<MeshFilter>().sharedMesh;
                if (level == 0) heights[m] = mesh.bounds.size.y;
                for (int shadow = 0; shadow < 2; shadow++)
                    created[m * 6 + level * 2 + shadow] = new Batch
                    {
                        mesh = mesh,
                        offset = models[m].transform.worldToLocalMatrix * source.transform.localToWorldMatrix,
                        settings = new RenderParams(source.sharedMaterial)
                        {
                            layer = gameObject.layer,
                            receiveShadows = true,
                            shadowCastingMode = shadow == 1 ? ShadowCastingMode.On : ShadowCastingMode.Off,
                            worldBounds = new Bounds(terrain.transform.position + terrain.terrainData.size / 2, terrain.terrainData.size * 1.2f)
                        }
                    };
            }
        }

        var data = terrain.terrainData;
        var trees = data.treeInstances;
        builtCount = trees.Length;
        var sorted = new Dictionary<Vector2Int, List<Matrix4x4>[]>();
        foreach (var tree in trees)
        {
            if (tree.prototypeIndex >= models.Length) continue;
            var position = Vector3.Scale(tree.position, data.size) + terrain.transform.position;
            var key = new Vector2Int(Mathf.FloorToInt(position.x / CellSize), Mathf.FloorToInt(position.z / CellSize));
            if (!sorted.TryGetValue(key, out var lists)) sorted[key] = lists = new List<Matrix4x4>[models.Length];
            var list = lists[tree.prototypeIndex] ?? (lists[tree.prototypeIndex] = new List<Matrix4x4>());
            var turn = Stand(ref position, tree, data.GetInterpolatedNormal(tree.position.x, tree.position.z));
            list.Add(Matrix4x4.TRS(position, turn, new Vector3(tree.widthScale, tree.heightScale, tree.widthScale)) *
                     created[tree.prototypeIndex * 6].offset);
        }
        foreach (var lists in sorted.Values)
        {
            var cell = new Cell { byModel = new Matrix4x4[models.Length][] };
            bool first = true;
            for (int m = 0; m < models.Length; m++)
            {
                if (lists[m] == null) continue;
                cell.byModel[m] = lists[m].ToArray();
                var mesh = created[m * 6].mesh.bounds;
                foreach (var matrix in cell.byModel[m])
                {
                    var box = new Bounds(matrix.MultiplyPoint3x4(mesh.center), Vector3.one * (mesh.size.magnitude * matrix.lossyScale.y));
                    if (first) cell.bounds = box; else cell.bounds.Encapsulate(box);
                    first = false;
                }
            }
            cell.x = cell.bounds.center.x;
            cell.z = cell.bounds.center.z;
            cell.radius = new Vector2(cell.bounds.extents.x, cell.bounds.extents.z).magnitude;
            cells.Add(cell);
        }
        batches = created;
    }

    /// Every tree leans its own way, always the same for the same place. Low plants follow the slope;
    /// trees grow upwards, but sink in a little there so that no root hangs in the air.
    Quaternion Stand(ref Vector3 position, TreeInstance tree, Vector3 normal)
    {
        uint h;
        unchecked
        {
            h = (uint)(Mathf.RoundToInt(position.x * 16) * 73856093 ^ Mathf.RoundToInt(position.z * 16) * 19349663);
            h = (h ^ (h >> 15)) * 2246822519u;
            h ^= h >> 13;
        }
        float direction = (h & 0xffff) / 65536f * Mathf.PI * 2, amount = (h >> 16) / 65536f;
        float most = tree.prototypeIndex < lean.Length ? lean[tree.prototypeIndex] : 0;
        // Most stand nearly straight, a few lean a lot.
        var turn = Quaternion.AngleAxis(most * amount * Mathf.Sqrt(amount), new Vector3(Mathf.Cos(direction), 0, Mathf.Sin(direction))) *
                   Quaternion.Euler(0, tree.rotation * Mathf.Rad2Deg, 0);
        if (heights[tree.prototypeIndex] < 5) return Quaternion.FromToRotation(Vector3.up, normal) * turn;
        float slope = Mathf.Sqrt(normal.x * normal.x + normal.z * normal.z) / Mathf.Max(0.3f, normal.y);
        position.y -= Mathf.Min(1.2f, slope * 0.7f * tree.widthScale);
        return turn;
    }

    void Draw(ScriptableRenderContext context, Camera camera)
    {
        if (batches == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection) return;
        if ((camera.cullingMask & (1 << gameObject.layer)) == 0) return;
        foreach (var batch in batches) batch.count = 0;

        // While editing, look further so the whole forest can be seen from above.
        float far = camera.cameraType == CameraType.SceneView ? 2900 : treeDistance;
        if (camera.cameraType != CameraType.SceneView) far = Mathf.Min(treeDistance, FogWeather.DistanceAt(RenderSettings.fogDensity));
        bool shadows = RenderSettings.sun != null && RenderSettings.sun.shadows != LightShadows.None;
        var eye = camera.transform.position;
        GeometryUtility.CalculateFrustumPlanes(camera, planes);
        foreach (var cell in cells)
        {
            float dx = cell.x - eye.x, dz = cell.z - eye.z, reach = far + cell.radius;
            if (dx * dx + dz * dz > reach * reach) continue;
            float distance = Mathf.Sqrt(cell.bounds.SqrDistance(eye));
            if (distance > far) continue;
            bool shadow = shadows && distance < shadowDistance;
            // Trees just outside the picture still throw shadows into it.
            if ((!shadows || distance > 25) && !GeometryUtility.TestPlanesAABB(planes, cell.bounds)) continue;
            int level = distance < fullDetail - CellSize / 2 ? 0 : distance < mediumDetail ? 1 : 2;
            for (int m = 0; m < cell.byModel.Length; m++)
            {
                var source = cell.byModel[m];
                bool plant = heights[m] < 5;
                if (source == null || plant && distance > plantDistance) continue;
                var batch = batches[m * 6 + level * 2 + (shadow && !plant ? 1 : 0)];
                if (batch.matrices.Length < batch.count + source.Length)
                    System.Array.Resize(ref batch.matrices, Mathf.Max(batch.matrices.Length * 2, batch.count + source.Length));
                System.Array.Copy(source, 0, batch.matrices, batch.count, source.Length);
                batch.count += source.Length;
            }
        }
        foreach (var batch in batches)
        {
            batch.settings.camera = camera;
            for (int start = 0; start < batch.count; start += BatchLimit)
                Graphics.RenderMeshInstanced(batch.settings, batch.mesh, 0, batch.matrices, Mathf.Min(BatchLimit, batch.count - start), start);
        }
    }
}
