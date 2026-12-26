using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// A short-lived light on the ground where an order was given. Also makes the glow that marks a chosen guard.
    public sealed class OrderMarker : MonoBehaviour
    {
        const float Lasts = 3.5f;
        static Mesh shape;

        Material glow;
        Color colour;
        Transform follow;
        float age;

        public static OrderMarker Create()
        {
            if (shape == null) shape = GlowMesh(0.6f, 0.3f, 3.2f);
            var marker = new GameObject("Order Marker").AddComponent<OrderMarker>();
            marker.gameObject.AddComponent<MeshFilter>().sharedMesh = shape;
            var skin = marker.gameObject.AddComponent<MeshRenderer>();
            skin.sharedMaterial = marker.glow = GlowMaterial(Color.white);
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows = false;
            marker.gameObject.SetActive(false);
            return marker;
        }

        /// With a target the light stays at his feet while he moves.
        public void Show(Vector3 ground, Color tint, Transform target = null)
        {
            follow = target;
            colour = tint;
            age = 0;
            transform.position = ground;
            gameObject.SetActive(true);
            Paint();
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Lasts) { gameObject.SetActive(false); return; }
            if (follow != null) transform.position = follow.position;
            Paint();
        }

        void Paint()
        {
            float open = Mathf.Clamp01(age / 0.25f), size = Mathf.Lerp(1.7f, 1, open);
            transform.localScale = new Vector3(size, 1, size);
            colour.a = open * Mathf.Clamp01((Lasts - age) / 1.2f);
            glow.color = colour;
        }

        void OnDestroy() { if (glow != null) Destroy(glow); }

        /// Unlit and untouched by fog, so it stays readable where everything else fades.
        public static Material GlowMaterial(Color tint) =>
            new Material(Shader.Find("Sprites/Default")) { name = "Figure Glow", color = tint, renderQueue = 3040 };

        /// A soft ring on the ground with a low curtain of light, and a thin beam above it if asked for.
        public static Mesh GlowMesh(float radius, float curtain, float beam)
        {
            const int sides = 24;
            var spots = new List<Vector3>();
            var tints = new List<Color32>();
            var tris = new List<int>();

            void Band(float r0, float y0, byte a0, float r1, float y1, byte a1)
            {
                int first = spots.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i * Mathf.PI * 2 / sides;
                    var way = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    spots.Add(way * r0 + Vector3.up * y0); tints.Add(new Color32(255, 255, 255, a0));
                    spots.Add(way * r1 + Vector3.up * y1); tints.Add(new Color32(255, 255, 255, a1));
                    if (i == sides) continue;
                    int v = first + i * 2; // the shader draws both sides, so winding does not matter
                    tris.Add(v); tris.Add(v + 1); tris.Add(v + 2);
                    tris.Add(v + 2); tris.Add(v + 1); tris.Add(v + 3);
                }
            }

            Band(radius * 0.55f, 0.05f, 0, radius * 0.88f, 0.05f, 230);
            Band(radius * 0.88f, 0.05f, 230, radius, 0.05f, 230);
            Band(radius, 0.05f, 230, radius * 1.3f, 0.05f, 0);
            if (curtain > 0) Band(radius * 0.95f, 0.05f, 110, radius * 1.02f, curtain, 0);
            if (beam > 0) Band(0.05f, 0.05f, 170, 0.03f, beam, 0);

            var mesh = new Mesh { name = "Glow" };
            mesh.SetVertices(spots);
            mesh.SetColors(tints);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
