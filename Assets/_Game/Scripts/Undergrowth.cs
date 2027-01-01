using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// Makes the jungle dense beside the roads: between the trees of the terrain grow thickets, fern, brush and young trees, and boughs reach out over the travellers.
    /// Low beside the road, so that the carriage is free and an enemy in a fight is seen; higher than a man only farther off, where they close the view.
    /// Nothing of it can be bumped into, and nothing is stored: ForestRenderer asks for one cell of the land at a time, shortly before the fog lets anybody see it. The same cell is always the same.
    static class Undergrowth
    {
        /// What grows: a model of the terrain in a colour, or a shape (model below 0) ; how high it is at size 1, and whether it may be left out far away.
        internal struct Sort { public int model; public Color32 paint; public float high; }
        const int Fern = 0, Sedge = 1, Thorns = 2, Thicket = 3, GoldBush = 4, Brush = 5, YoungFir = 6, Hazel = 7, Drape = 8, Shrub = 9, GoldShrub = 10;
        static Sort Is(Growth shape, float high) => new Sort { model = -1 - (int)shape, high = high };
        internal static readonly Sort[] Sorts =
        {
            Is(Growth.Fern, 0.95f), Is(Growth.Sedge, 1.5f), Is(Growth.Thorns, 1.6f), Is(Growth.Thicket, 2), Is(Growth.GoldBush, 2), Is(Growth.Brush, 1.4f), Is(Growth.YoungFir, 3.1f), Is(Growth.Hazel, 5), Is(Growth.Drape, 7),
            new Sort { model = 12, paint = new Color32(140, 170, 120, 255), high = 0.9f }, new Sort { model = 12, paint = new Color32(215, 180, 90, 255), high = 0.9f }
        };

        /// One of the plants of a wood: how often, and its size.
        struct Plant { public int sort; public float share, least, most; }
        static Plant P(int sort, float share, float least, float most) => new Plant { sort = sort, share = share, least = least, most = most };
        /// For each Wood what stands low and what stands high. The shares of a line are about 1 together.
        static readonly Plant[][] low =
        {
            new[] { P(Thicket, 0.42f, 0.55f, 1), P(Fern, 0.36f, 1, 1.6f), P(Shrub, 0.12f, 1.1f, 1.7f), P(Brush, 0.1f, 0.8f, 1.3f) },
            new[] { P(YoungFir, 0.42f, 0.4f, 0.7f), P(Fern, 0.32f, 0.9f, 1.4f), P(Brush, 0.26f, 0.9f, 1.4f) },
            new[] { P(GoldBush, 0.5f, 0.5f, 0.95f), P(GoldShrub, 0.26f, 1.1f, 1.7f), P(Fern, 0.24f, 0.8f, 1.3f) },
            new[] { P(Fern, 0.72f, 1.1f, 1.8f), P(Thicket, 0.28f, 0.5f, 0.9f) },
            new[] { P(Brush, 0.72f, 0.9f, 1.6f), P(GoldBush, 0.14f, 0.4f, 0.7f), P(GoldShrub, 0.14f, 1, 1.5f) },
            new[] { P(Fern, 0.42f, 1, 1.6f), P(Thicket, 0.48f, 0.55f, 1), P(Brush, 0.1f, 0.8f, 1.2f) },
            new[] { P(Thorns, 0.4f, 0.5f, 0.9f), P(Brush, 0.45f, 0.9f, 1.5f), P(Thicket, 0.15f, 0.45f, 0.8f) },
            new[] { P(Sedge, 0.4f, 0.7f, 1.1f), P(Thicket, 0.36f, 0.5f, 0.9f), P(Fern, 0.24f, 0.9f, 1.4f) }
        };
        static readonly Plant[][] tall =
        {
            new[] { P(Thicket, 0.52f, 0.9f, 1.5f), P(Hazel, 0.38f, 0.7f, 1.15f), P(YoungFir, 0.1f, 0.7f, 1.3f) },
            new[] { P(YoungFir, 0.78f, 0.7f, 1.6f), P(Brush, 0.12f, 1, 1.6f), P(Thicket, 0.1f, 0.7f, 1.1f) },
            new[] { P(GoldBush, 0.72f, 0.8f, 1.4f), P(Hazel, 0.2f, 0.7f, 1.1f), P(YoungFir, 0.08f, 0.6f, 1.1f) },
            new[] { P(Thicket, 0.46f, 0.9f, 1.4f), P(Hazel, 0.38f, 0.7f, 1.2f), P(Fern, 0.16f, 1.2f, 1.7f) },
            new[] { P(Brush, 0.9f, 1.1f, 2), P(GoldBush, 0.1f, 0.6f, 1) },
            new[] { P(Thicket, 0.66f, 0.9f, 1.6f), P(Hazel, 0.34f, 0.8f, 1.2f) },
            new[] { P(Thorns, 0.45f, 1, 1.7f), P(Brush, 0.55f, 1, 1.8f) },
            new[] { P(Thicket, 0.5f, 0.8f, 1.4f), P(Hazel, 0.24f, 0.7f, 1.1f), P(Sedge, 0.26f, 1, 1.5f) }
        };

        /// Metres from the middle of a road where the first of it grows, up to where it stays below the belt, from where it may be higher than a man, and where it ends.
        const float First = 4.3f, Belt = 10, Free = 13.5f, Last = 31;
        /// As near to a trunk it has to be: glades, yards and banks stay open as they were laid out.
        const float ByTrunk = 11;

        // The points of all roads in squares, to find the next one quickly.
        const float Square = 40; const int Squares = 52;
        static readonly List<Vector3>[] roads = new List<Vector3>[Squares * Squares];
        static readonly List<Vector3> around = new List<Vector3>();
        static readonly Collider[] hits = new Collider[4];

        internal static void Begin()
        {
            for (int i = 0; i < roads.Length; i++) roads[i]?.Clear();
            var path = RoyalPath.Instance;
            if (path == null || path.Everything.Length < 1500) return; // the menu, or a small test world
            foreach (var p in path.Everything) { int i = At(p.x, p.z); if (i >= 0) (roads[i] ??= new List<Vector3>()).Add(p); }
        }
        static int At(float x, float z) { int a = (int)(x / Square), b = (int)(z / Square); return x < 0 || z < 0 || a >= Squares || b >= Squares ? -1 : b * Squares + a; }

        static uint state;
        static float Dice() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return (state & 0xffffff) / 16777216f; }

        static float Road(float x, float z, out Vector3 next)
        {
            float best = float.MaxValue; next = default;
            for (int i = 0; i < around.Count; i++) { float dx = around[i].x - x, dz = around[i].z - z, d = dx * dx + dz * dz; if (d < best) { best = d; next = around[i]; } }
            return Mathf.Sqrt(best);
        }

        /// Whether something stands there that was built, or a rock: all but the ground itself.
        static bool Built(Vector3 at)
        {
            int many = Physics.OverlapCapsuleNonAlloc(at + Vector3.up * 1.1f, at + Vector3.up * 1.7f, 0.55f, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < many; i++) if (!(hits[i] is TerrainCollider)) return true;
            return false;
        }

        /// Fills one cell: for each of Sorts the places go into its list. trunks: its trees, w is their height in metres.
        internal static void Fill(float left, float front, float size, List<Vector4> trunks, Terrain land, List<Matrix4x4>[] into)
        {
            if (trunks.Count < 2) return;
            around.Clear();
            float reach = Last + 2;
            for (float z = front - reach; z < front + size + reach + Square; z += Square)
                for (float x = left - reach; x < left + size + reach + Square; x += Square)
                {
                    int i = At(x, z);
                    if (i < 0 || roads[i] == null) continue;
                    foreach (var p in roads[i]) if (p.x > left - reach && p.x < left + size + reach && p.z > front - reach && p.z < front + size + reach) around.Add(p);
                }
            if (around.Count == 0) return;
            state = (uint)((int)left * 73856093 ^ (int)front * 19349663) * 2654435761u | 1;
            var data = land.terrainData; var zero = land.transform.position;

            foreach (var trunk in trunks)
            {
                float chance = Dice(), turn = Dice(), wide = Dice();
                if (trunk.w < 8.5f || chance > 0.5f) continue;
                float off = Road(trunk.x, trunk.z, out var next);
                if (off < 4.5f || off > 10.5f || RealmPainter.Gone(trunk, chance * 2)) continue;
                into[Drape].Add(Matrix4x4.TRS(trunk, Quaternion.Euler(0, Mathf.Atan2(next.x - trunk.x, next.z - trunk.z) * Mathf.Rad2Deg + (turn - 0.5f) * 80, 0), Vector3.one * Mathf.Lerp(0.92f, 1.25f, wide)));
            }

            const int across = 12; float step = size / across;
            for (int i = 0; i < across * across; i++)
            {
                float x = left + (i % across + Dice()) * step, z = front + (i / across + Dice()) * step, grows = Dice(), which = Dice(), big = Dice(), turn = Dice(), other = Dice();
                float off = Road(x, z, out _);
                if (off < First || off > Last) continue;
                bool high = off > Free || off > Belt && other < Mathf.InverseLerp(Belt, Free, off);
                // Thickets and gaps between them, not one even carpet.
                float clump = Mathf.Lerp(0.5f, 1.4f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 0.62f, Mathf.PerlinNoise(x * 0.13f + 40, z * 0.13f + 11))));
                float many = (high ? 0.5f : 0.95f) * Mathf.Lerp(0.65f, 1, Mathf.InverseLerp(First, 6.5f, off)) * (1 - 0.7f * Mathf.InverseLerp(23, Last, off));
                if (grows > many * clump) continue;
                float trunk = float.MaxValue;
                for (int k = 0; k < trunks.Count; k++) { float dx = trunks[k].x - x, dz = trunks[k].z - z; trunk = Mathf.Min(trunk, dx * dx + dz * dz); }
                if (trunk > ByTrunk * ByTrunk || trunk < 0.5f) continue;
                var at = new Vector3(x, 0, z);
                if (RealmPainter.Gone(at, other)) continue;
                at.y = land.SampleHeight(at) + zero.y;
                // Only where one can walk: not in water, on rocks, nor in a house.
                if (!NavMesh.SamplePosition(at, out var ground, 0.7f, NavMesh.AllAreas) || (ground.position - at).sqrMagnitude > 0.3f) continue;
                if (Built(at)) continue;
                var plants = (high ? tall : low)[(int)Woods.Of(at)];
                var one = plants[plants.Length - 1];
                foreach (var p in plants) { which -= p.share; if (which <= 0) { one = p; break; } }
                float wide = Mathf.Lerp(one.least, one.most, big) * Mathf.Lerp(0.9f, 1.25f, other), much = wide;
                if (off < Free) much = Mathf.Min(much, Mathf.Lerp(1.05f, 2, Mathf.InverseLerp(Belt, Free, off)) / Sorts[one.sort].high); // kept low it stays broad
                var normal = data.GetInterpolatedNormal((x - zero.x) / data.size.x, (z - zero.z) / data.size.z);
                into[one.sort].Add(Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, normal, high ? 0.4f : 1)) * Quaternion.Euler(0, turn * 360, 0), new Vector3(wide, much, wide)));
            }
        }
    }
}
