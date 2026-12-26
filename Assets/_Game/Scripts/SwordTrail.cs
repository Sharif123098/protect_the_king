using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// The faint streak that a fast blade leaves in the eye. Lives in the space of the eye, so walking and turning do not smear it.
    sealed class SwordTrail
    {
        const int Steps = 14;
        /// How long it is seen, in seconds, its colour and how strong it is: another for every stroke.
        public float Lasts = 0.11f, Strength = 0.16f;
        public Color Tint = new Color(0.85f, 0.72f, 0.58f);

        readonly Vector3[] roots = new Vector3[Steps], tips = new Vector3[Steps];
        readonly float[] ages = new float[Steps];
        readonly List<Vector3> spots = new List<Vector3>(Steps * 2);
        readonly List<Color> colours = new List<Color>(Steps * 2);
        readonly Mesh mesh;
        readonly Material material;
        readonly MeshRenderer skin;
        int count;

        public SwordTrail(Transform sword)
        {
            mesh = new Mesh { name = "Sword Trail" };
            mesh.MarkDynamic();
            var tris = new int[(Steps - 1) * 6];
            for (int i = 0; i < Steps * 2; i++) { spots.Add(Vector3.zero); colours.Add(Color.clear); }
            for (int i = 0; i < Steps - 1; i++)
            {
                int v = i * 2, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v + 2; tris[t + 4] = v + 1; tris[t + 5] = v + 3;
            }
            mesh.SetVertices(spots);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(new Vector3(0, 0, 1), Vector3.one * 6);
            var trail = new GameObject("Trail");
            trail.transform.SetParent(sword, false);
            trail.AddComponent<MeshFilter>().sharedMesh = mesh;
            skin = trail.AddComponent<MeshRenderer>();
            skin.sharedMaterial = material = OrderMarker.GlowMaterial(Color.white);
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.enabled = false;
        }

        public void Follow(Transform hand, bool cuts, float dt)
        {
            int kept = 0;
            for (int i = 0; i < count; i++) if ((ages[i] += dt) < Lasts) kept = i + 1;
            count = kept;
            if (cuts)
            {
                count = Mathf.Min(count + 1, Steps);
                for (int i = count - 1; i > 0; i--) { roots[i] = roots[i - 1]; tips[i] = tips[i - 1]; ages[i] = ages[i - 1]; }
                Vector3 at = hand.localPosition, blade = hand.localRotation * Vector3.forward;
                roots[0] = at + blade * 0.35f;
                tips[0] = at + blade * 0.87f;
                ages[0] = 0;
            }
            bool shows = count > 1;
            if (skin.enabled != shows) skin.enabled = shows;
            if (!shows) return;
            for (int i = 0; i < Steps; i++)
            {
                int k = Mathf.Min(i, count - 1);
                float left = 1 - ages[k] / Lasts;
                var colour = Tint;
                colour.a = i < count ? Strength * left * left : 0;
                spots[i * 2] = roots[k];
                spots[i * 2 + 1] = tips[k];
                colours[i * 2 + 1] = colour;
                colour.a = 0;
                colours[i * 2] = colour;
            }
            mesh.SetVertices(spots);
            mesh.SetColors(colours);
        }

        public void Destroy() { Object.Destroy(mesh); Object.Destroy(material); }
    }
}
