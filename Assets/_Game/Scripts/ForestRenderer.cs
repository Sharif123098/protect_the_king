using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Draws the terrain's trees and big plants in a few large batches. Unity's own terrain trees cost far more processor time.
/// The terrain keeps the positions, the colours and the collision; its own tree prefabs are invisible.
/// Trees of one kind and colour go into one batch, so the builder uses only a few colours in one place.
/// While playing, the woods of Woods draw other models on the same trunks, some of them shapes made in code.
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

    const float CellSize = 14;
    const int BatchLimit = 1000;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Crown = Shader.PropertyToID("_DetailNormalMapScale");

    class Cell
    {
        public Bounds bounds;
        public float x, z, radius; // for a quick first test
        public Group[] groups;
        public int left, front; // which cell of the land it is
        public readonly List<Vector4> trunks = new List<Vector4>(); // foot and height of its trees
        public bool full; // the undergrowth is in
    }

    /// Trees of one sort (a model in one colour) in a cell.
    struct Group { public int sort; public bool plant; public Matrix4x4[] all; }

    /// What a tree of the terrain has become. model below 0: a shape made in code, -1 - its Growth.
    struct Sapling { public int model; public Color32 colour; public float wide, high, turn; public bool plant; }

    class Batch
    {
        public Mesh mesh;
        public RenderParams settings;
        public Matrix4x4 offset;
        public Matrix4x4[] matrices = new Matrix4x4[16];
        public int count;
        public int shape = -1; // made when the eye comes near: Growth * 2, + 1 for the simple one
    }

    readonly List<Cell> cells = new List<Cell>();
    readonly Plane[] planes = new Plane[6];
    Batch[] batches; // sort * 6 + detail level * 2 + (casts shadow ? 1 : 0)
    readonly List<Batch> used = new List<Batch>(); // those of the last picture: of hundreds only a few dozen are ever in sight
    readonly List<Cell> near = new List<Cell>(); // the cells one could see from where the eye was lately
    Vector3 nearFrom;
    float nearFar = -1;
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

    void OnDisable() { RenderPipelineManager.beginCameraRendering -= Draw; Forget(); }

    // ---- Shapes made in code

    Material own;
    bool wants;
    readonly Dictionary<int, Mesh> shapes = new Dictionary<int, Mesh>();

    void Forget()
    {
        foreach (var shape in shapes.Values) Destroy(shape);
        shapes.Clear();
        if (own != null) Destroy(own);
        own = null;
    }

    Mesh Shape(int which)
    {
        if (!shapes.TryGetValue(which, out var shape)) shapes[which] = shape = ProtectTheKing.RealmShape.Make((ProtectTheKing.Growth)(which / 2), which % 2 == 1);
        return shape;
    }

    readonly Queue<Cell> bare = new Queue<Cell>(); // these still need their undergrowth
    readonly List<Matrix4x4>[] sprouts = System.Array.ConvertAll(ProtectTheKing.Undergrowth.Sorts, _ => new List<Matrix4x4>());
    int[] modelOf = new int[0]; // of each sort
    readonly Dictionary<Vector2Int, Cell> at = new Dictionary<Vector2Int, Cell>();
    internal GameObject[] Models => models;

    /// Everything hard that stands within so many metres of a place, see Solids.
    internal int Near(Vector3 place, float within, ProtectTheKing.Solids.Solid[] into)
    {
        int count = 0, left = Mathf.FloorToInt((place.x - within) / CellSize), right = Mathf.FloorToInt((place.x + within) / CellSize), front = Mathf.FloorToInt((place.z - within) / CellSize), back = Mathf.FloorToInt((place.z + within) / CellSize);
        for (int x = left; x <= right; x++)
            for (int z = front; z <= back; z++)
            {
                if (!at.TryGetValue(new Vector2Int(x, z), out var cell)) continue;
                foreach (var group in cell.groups)
                {
                    int model = modelOf[group.sort];
                    if (!ProtectTheKing.Solids.Hard(model)) continue;
                    var own = batches[group.sort * 6].offset.inverse;
                    foreach (var one in group.all)
                    {
                        float dx = one.m03 - place.x, dz = one.m23 - place.z;
                        if (dx * dx + dz * dz > (within + 2) * (within + 2)) continue; // a model may lie beside its own middle
                        var stands = one * own;
                        dx = stands.m03 - place.x; dz = stands.m23 - place.z;
                        if (dx * dx + dz * dz > within * within || !ProtectTheKing.Solids.Make(model, stands, out var solid)) continue;
                        into[count++] = solid;
                        if (count == into.Length) return count;
                    }
                }
            }
        return count;
    }

    int[] sortOf; // what Undergrowth calls a sort is this one here

    /// The thickets between the trees of a cell, made when the eye comes near for the first time.
    void Grow(Cell cell)
    {
        cell.full = true;
        ProtectTheKing.Undergrowth.Fill(cell.left * CellSize, cell.front * CellSize, CellSize, cell.trunks, terrain, sprouts);
        int more = 0;
        foreach (var list in sprouts) if (list.Count > 0) more++;
        if (more == 0) return;
        int n = cell.groups.Length;
        System.Array.Resize(ref cell.groups, n + more);
        for (int s = 0; s < sprouts.Length; s++)
        {
            var list = sprouts[s];
            if (list.Count == 0) continue;
            float high = ProtectTheKing.Undergrowth.Sorts[s].high;
            foreach (var one in list) { var size = one.lossyScale * high; cell.bounds.Encapsulate(new Bounds(one.GetColumn(3) + new Vector4(0, size.y / 2), new Vector3(size.x * 1.4f + 1, size.y, size.z * 1.4f + 1))); }
            int sort = sortOf[s]; var offset = batches[sort * 6].offset;
            for (int i = 0; i < list.Count; i++) list[i] *= offset;
            cell.groups[n++] = new Group { sort = sort, plant = high < 1.55f, all = list.ToArray() };
            list.Clear();
        }
        Middle(cell);
        wants = true;
    }

    static void Middle(Cell cell)
    {
        cell.x = cell.bounds.center.x;
        cell.z = cell.bounds.center.z;
        cell.radius = new Vector2(cell.bounds.extents.x, cell.bounds.extents.z).magnitude;
    }

    /// A little in each frame, while what is made is still deep in the fog: the undergrowth of two cells, and one shape.
    void LateUpdate()
    {
        for (int i = 0; i < 2 && bare.Count > 0; i++) Grow(bare.Dequeue());
        if (own == null || !wants) return;
        foreach (var cell in near)
            foreach (var group in cell.groups)
                for (int k = group.sort * 6; k < group.sort * 6 + 6; k += 2)
                    if (batches[k].shape >= 0 && batches[k].mesh == null) { batches[k].mesh = batches[k + 1].mesh = Shape(batches[k].shape); return; }
        wants = false;
    }

#if UNITY_EDITOR
    // Shows trees painted or removed with the terrain tools.
    void Update()
    {
        if (!Application.isPlaying && terrain != null && terrain.terrainData.treeInstanceCount != builtCount) Rebuild();
    }
#endif

    void Rebuild()
    {
        cells.Clear(); at.Clear();
        near.Clear(); used.Clear(); bare.Clear();
        nearFar = -1;
        batches = null;
        terrain = GetComponent<Terrain>();
        if (models.Length == 0 || terrain.terrainData == null) return;

        heights = new float[models.Length];
        var lods = new LOD[models.Length][];
        for (int m = 0; m < models.Length; m++)
        {
            if (models[m] == null) return;
            lods[m] = models[m].GetComponent<LODGroup>().GetLODs();
            heights[m] = lods[m][0].renderers[0].GetComponent<MeshFilter>().sharedMesh.bounds.size.y;
        }
        var created = new List<Batch>();
        var sorts = new Dictionary<(int model, int colour), int>();
        var kinds = new List<int>();
        var everywhere = new Bounds(terrain.transform.position + terrain.terrainData.size / 2, terrain.terrainData.size * 1.2f);
        int SortOf(int m, Color32 colour)
        {
            var key = (m, m < 0 ? 0 : colour.r << 16 | colour.g << 8 | colour.b);
            if (sorts.TryGetValue(key, out int sort)) return sort;
            sorts[key] = sort = sorts.Count;
            kinds.Add(m);
            if (m < 0)
            {
                var look = new RenderParams(Stuff()) { layer = gameObject.layer, receiveShadows = false, shadowCastingMode = ShadowCastingMode.Off, worldBounds = everywhere };
                for (int k = 0; k < 6; k++) created.Add(new Batch { shape = (-1 - m) * 2 + (k < 2 ? 0 : 1), offset = Matrix4x4.identity, settings = look });
                return sort;
            }
            for (int level = 0; level < 3; level++)
            {
                var source = lods[m][Mathf.Min(level, lods[m].Length - 1)].renderers[0];
                MaterialPropertyBlock tint = null;
                if (key.Item2 != 0xffffff)
                {
                    tint = new MaterialPropertyBlock();
                    var own = source.sharedMaterial.GetColor(BaseColor);
                    tint.SetColor(BaseColor, new Color(own.r * colour.r / 170f, own.g * colour.g / 170f, own.b * colour.b / 170f, own.a)); // 170 = unchanged, so trees can also be paler
                }
                // Crowns of leaves are ragged at the edge, see the shader Land.
                if (models[m].name.Contains("Tree_") && !models[m].name.Contains("Root")) { tint ??= new MaterialPropertyBlock(); tint.SetFloat(Crown, 2); }
                for (int shadow = 0; shadow < 2; shadow++)
                    created.Add(new Batch
                    {
                        mesh = source.GetComponent<MeshFilter>().sharedMesh,
                        offset = models[m].transform.worldToLocalMatrix * source.transform.localToWorldMatrix,
                        settings = new RenderParams(source.sharedMaterial)
                        {
                            layer = gameObject.layer,
                            matProps = tint,
                            receiveShadows = true,
                            shadowCastingMode = shadow == 1 ? ShadowCastingMode.On : ShadowCastingMode.Off,
                            worldBounds = everywhere
                        }
                    });
            }
            return sort;
        }

        var data = terrain.terrainData;
        var trees = data.treeInstances;
        builtCount = trees.Length;
        var sorted = new Dictionary<Vector2Int, Dictionary<int, List<Matrix4x4>>>();
        // In some realms other things stand where the trees are, on the same trunks.
        bool playing = Application.isPlaying;
        var trunk = System.Array.ConvertAll(models, m => m.name.Contains("Snag") || m.name.Contains("Tree_") && !m.name.Contains("Root"));
        if (playing) { ProtectTheKing.RealmPainter.Begin(); ProtectTheKing.Undergrowth.Begin(); }
        var feet = new Dictionary<Vector2Int, List<Vector4>>();
        foreach (var tree in trees)
        {
            if (tree.prototypeIndex >= models.Length) continue;
            var position = Vector3.Scale(tree.position, data.size) + terrain.transform.position;
            if (playing && ProtectTheKing.RealmPainter.Takes(position, trunk[tree.prototypeIndex], tree.widthScale, tree.heightScale, tree.rotation)) continue;
            var sapling = new Sapling { model = tree.prototypeIndex, colour = tree.color, wide = tree.widthScale, high = tree.heightScale, turn = tree.rotation };
            if (playing)
            {
                if (!ProtectTheKing.Woods.Turn(position, trunk[tree.prototypeIndex], ref sapling.model, ref sapling.colour, ref sapling.wide, ref sapling.high, out var shape)) continue;
                if (shape != null) sapling.model = -1 - (int)shape.Value;
            }
            sapling.plant = sapling.model < 0 ? !trunk[tree.prototypeIndex] : heights[sapling.model] < 5;
            var key = new Vector2Int(Mathf.FloorToInt(position.x / CellSize), Mathf.FloorToInt(position.z / CellSize));
            if (!sorted.TryGetValue(key, out var lists)) sorted[key] = lists = new Dictionary<int, List<Matrix4x4>>();
            if (playing && trunk[tree.prototypeIndex])
            {
                if (!feet.TryGetValue(key, out var some)) feet[key] = some = new List<Vector4>();
                // A tree with a crown of its own shape needs no more boughs.
                some.Add(new Vector4(position.x, position.y, position.z, sapling.model < 0 ? 0 : heights[sapling.model] * sapling.high));
            }
            int sort = SortOf(sapling.model, sapling.colour);
            if (!lists.TryGetValue(sort, out var list)) lists[sort] = list = new List<Matrix4x4>();
            var turn = Stand(ref position, sapling, data.GetInterpolatedNormal(tree.position.x, tree.position.z));
            list.Add(Matrix4x4.TRS(position, turn, new Vector3(sapling.wide, sapling.high, sapling.wide)) *
                     created[sort * 6].offset);
        }
        sortOf = playing ? System.Array.ConvertAll(ProtectTheKing.Undergrowth.Sorts, s => SortOf(s.model, s.paint)) : null;
        foreach (var (key, lists) in sorted)
        {
            var cell = new Cell { groups = new Group[lists.Count], left = key.x, front = key.y, full = !playing };
            if (feet.TryGetValue(key, out var some)) cell.trunks.AddRange(some);
            int n = 0;
            foreach (var (sort, list) in lists)
            {
                cell.groups[n] = new Group { sort = sort, plant = kinds[sort] < 0 ? ProtectTheKing.RealmShape.Low((ProtectTheKing.Growth)(-1 - kinds[sort])) : heights[kinds[sort]] < 5, all = list.ToArray() };
                var mesh = kinds[sort] < 0 ? ProtectTheKing.RealmShape.Measure((ProtectTheKing.Growth)(-1 - kinds[sort])) : created[sort * 6].mesh.bounds;
                foreach (var matrix in list)
                {
                    // As wide as it is when turned, and a little more because it leans: a box too wide draws much that nobody sees.
                    var scale = matrix.lossyScale; float high = mesh.size.y * scale.y, wide = new Vector2(mesh.size.x, mesh.size.z).magnitude * Mathf.Max(scale.x, scale.z) + high * 0.2f;
                    var box = new Bounds(matrix.MultiplyPoint3x4(mesh.center), new Vector3(wide, high * 1.1f + wide * 0.1f, wide));
                    if (n == 0 && matrix == list[0]) cell.bounds = box; else cell.bounds.Encapsulate(box);
                }
                n++;
            }
            Middle(cell);
            cells.Add(cell);
            at[key] = cell;
        }
        batches = created.ToArray();
        modelOf = kinds.ToArray();
    }

    /// Every tree leans its own way, always the same for the same place. Low plants follow the slope;
    /// trees grow upwards, but sink in a little there so that no root hangs in the air.
    Quaternion Stand(ref Vector3 position, Sapling tree, Vector3 normal)
    {
        uint h;
        unchecked
        {
            h = (uint)(Mathf.RoundToInt(position.x * 16) * 73856093 ^ Mathf.RoundToInt(position.z * 16) * 19349663);
            h = (h ^ (h >> 15)) * 2246822519u;
            h ^= h >> 13;
        }
        float direction = (h & 0xffff) / 65536f * Mathf.PI * 2, amount = (h >> 16) / 65536f;
        float most = tree.model < 0 ? tree.plant ? 0 : 5 : tree.model < lean.Length ? lean[tree.model] : 0;
        // Most stand nearly straight, a few lean a lot.
        var turn = Quaternion.AngleAxis(most * amount * Mathf.Sqrt(amount), new Vector3(Mathf.Cos(direction), 0, Mathf.Sin(direction))) *
                   Quaternion.Euler(0, tree.turn * Mathf.Rad2Deg, 0);
        if (tree.plant) return Quaternion.FromToRotation(Vector3.up, normal) * turn;
        float slope = Mathf.Sqrt(normal.x * normal.x + normal.z * normal.z) / Mathf.Max(0.3f, normal.y);
        position.y -= Mathf.Min(1.2f, slope * 0.7f * tree.wide);
        return turn;
    }

    /// The saved material of the realms, painted with bark. A build throws away what no saved material uses, and a phone would draw nothing.
    Material Stuff()
    {
        if (own != null) return own;
        own = new Material(Resources.Load<Material>("RealmStuff")) { name = "Woods", enableInstancing = true, hideFlags = HideFlags.HideAndDontSave };
        own.SetTexture("_GrainMap", ProtectTheKing.Grain.Map);
        own.SetFloat("_Slice", (float)ProtectTheKing.Stuff.Bark);
        return own;
    }

    /// Of ten thousand cells only some dozens lie near enough. They are looked for anew after a few steps, or when the fog lifts.
    void Gather(Vector3 eye, float far)
    {
        const float Step = 9;
        if (nearFar >= far && nearFar < far * 1.6f + 40 && (eye - nearFrom).sqrMagnitude < Step * Step) return;
        nearFrom = eye; nearFar = far * 1.15f + 8;
        near.Clear();
        wants = true;
        foreach (var cell in cells)
        {
            float dx = cell.x - eye.x, dz = cell.z - eye.z, reach = nearFar + Step + cell.radius;
            if (dx * dx + dz * dz > reach * reach) continue;
            near.Add(cell);
            if (!cell.full) { cell.full = true; bare.Enqueue(cell); }
        }
    }

    void Draw(ScriptableRenderContext context, Camera camera)
    {
        if (batches == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection) return;
        if ((camera.cullingMask & (1 << gameObject.layer)) == 0) return;
        foreach (var batch in used) batch.count = 0;
        used.Clear();

        // While editing, look further so the whole forest can be seen from above.
        float far = camera.cameraType == CameraType.SceneView ? 2900 : treeDistance;
        if (camera.cameraType != CameraType.SceneView) far = Mathf.Min(treeDistance, FogWeather.DistanceAt(RenderSettings.fogDensity));
        bool shadows = RenderSettings.sun != null && RenderSettings.sun.shadows != LightShadows.None;
        var eye = camera.transform.position;
        GeometryUtility.CalculateFrustumPlanes(camera, planes);
        float low = Mathf.Min(plantDistance * 0.7f, far * 0.7f); // of what is low the fog leaves nothing to see farther away
        Gather(eye, far);
        foreach (var cell in near)
        {
            float dx = cell.x - eye.x, dz = cell.z - eye.z, reach = far + cell.radius;
            if (dx * dx + dz * dz > reach * reach) continue;
            float distance = Mathf.Sqrt(cell.bounds.SqrDistance(eye));
            if (distance > far) continue;
            bool shadow = shadows && distance < shadowDistance;
            // Trees just outside the picture still throw shadows into it.
            if ((!shadows || distance > 25) && !GeometryUtility.TestPlanesAABB(planes, cell.bounds)) continue;
            int level = distance < fullDetail - CellSize ? 0 : distance < Mathf.Min(mediumDetail, far * 0.55f) ? 1 : 2;
            foreach (var group in cell.groups)
            {
                if (group.plant && distance > low) continue;
                var source = group.all;
                var batch = batches[group.sort * 6 + level * 2 + (shadow && !group.plant ? 1 : 0)];
                if (batch.count == 0) used.Add(batch);
                if (batch.matrices.Length < batch.count + source.Length)
                    System.Array.Resize(ref batch.matrices, Mathf.Max(batch.matrices.Length * 2, batch.count + source.Length));
                System.Array.Copy(source, 0, batch.matrices, batch.count, source.Length);
                batch.count += source.Length;
            }
        }
        foreach (var batch in used)
        {
            if (batch.shape >= 0 && batch.mesh == null) batch.mesh = Shape(batch.shape); // set down right before it
            batch.settings.camera = camera;
            for (int start = 0; start < batch.count; start += BatchLimit)
                Graphics.RenderMeshInstanced(batch.settings, batch.mesh, 0, batch.matrices, Mathf.Min(BatchLimit, batch.count - start), start);
        }
    }
}
