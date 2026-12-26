using UnityEngine;

namespace ProtectTheKing
{
    /// Clods of earth that fly when something comes out of the ground. One small particle system for all graves.
    static class GraveEarth
    {
        const int Clods = 14, Most = 60;
        static ParticleSystem earth;

        public static void Burst(Vector3 place, CreatureBody body)
        {
            if (earth == null) earth = Make(body.Skin, Ink.Umber, Most, "Grave Earth");
            var one = new ParticleSystem.EmitParams();
            for (int wave = 0; wave < 2; wave++)
                for (int i = 0; i < Clods; i++)
                {
                    Vector2 off = Random.insideUnitCircle * 0.4f;
                    one.position = place + new Vector3(off.x, 0.03f, off.y);
                    one.velocity = new Vector3(off.x * 2.4f, Random.Range(1.2f, 3.1f) * (wave == 0 ? 0.8f : 1), off.y * 2.4f);
                    one.startSize = Random.Range(0.03f, 0.1f);
                    one.startLifetime = Random.Range(0.5f, 0.8f);
                    one.rotation3D = Random.insideUnitSphere * 180;
                    earth.Emit(one, 1);
                }
        }

        internal static ParticleSystem Make(Material material, Ink ink, int most, string name)
        {
            var made = new GameObject(name).AddComponent<ParticleSystem>();
            made.Stop();
            var main = made.main;
            main.playOnAwake = false; main.loop = false; main.maxParticles = most; main.gravityModifier = 1; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = made.emission; emission.enabled = false;
            var shape = made.shape; shape.enabled = false;
            var skin = made.GetComponent<ParticleSystemRenderer>();
            skin.renderMode = ParticleSystemRenderMode.Mesh;
            skin.mesh = Clod((int)ink);
            skin.sharedMaterial = material;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows = false;
            return made;
        }

        /// Eight faces in one colour, out of the creatures' palette.
        static Mesh Clod(int ink)
        {
            var corners = new[] { Vector3.up * 0.4f, Vector3.right * 0.6f, Vector3.forward * 0.5f, Vector3.left * 0.55f, Vector3.back * 0.6f, Vector3.down * 0.45f };
            var spots = new Vector3[24]; var normals = new Vector3[24]; var uvs = new Vector2[24]; var tris = new int[24];
            for (int f = 0; f < 8; f++)
            {
                int a = 1 + f % 4, b = 1 + (f + 1) % 4;
                bool top = f < 4;
                spots[f * 3] = corners[top ? 0 : 5]; spots[f * 3 + 1] = corners[top ? b : a]; spots[f * 3 + 2] = corners[top ? a : b];
                Vector3 n = Vector3.Cross(spots[f * 3 + 1] - spots[f * 3], spots[f * 3 + 2] - spots[f * 3]).normalized;
                bool inward = Vector3.Dot(n, spots[f * 3] + spots[f * 3 + 1] + spots[f * 3 + 2]) < 0;
                for (int i = 0; i < 3; i++)
                {
                    normals[f * 3 + i] = inward ? -n : n;
                    uvs[f * 3 + i] = new Vector2((ink % Shape.Across + 0.5f) / Shape.Across, (ink / Shape.Across + 0.45f) / Shape.Up);
                    tris[f * 3 + i] = f * 3 + (inward && i > 0 ? 3 - i : i);
                }
            }
            return new Mesh { name = "Clod", vertices = spots, normals = normals, uv = uvs, triangles = tris };
        }
    }
}
