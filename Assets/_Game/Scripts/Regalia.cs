using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// What a champion wears: horns, thorns on its back, and a heart that glows through its hide. Made once, put onto the bones of whoever is one.
    sealed class Regalia
    {
        static readonly Mesh[] crowns = new Mesh[5], mantles = new Mesh[5];
        static Mesh ember;
        static Material haze;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { System.Array.Clear(crowns, 0, 5); System.Array.Clear(mantles, 0, 5); ember = null; haze = null; }

        readonly GameObject crown, mantle, heart;
        readonly Transform glow;
        float beat;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// While the world is loaded, so that nobody waits for it later.
        public static void Prepare() { for (int i = 0; i < 5; i++) Make((Kind)i); }

        static void Make(Kind kind)
        {
            if (crowns[(int)kind] != null) return;
            var s = new Shape(true);
            // k: how big the head is; y: how high the horns grow on it
            float k = kind == Kind.Rootfiend ? 2.6f : kind == Kind.Stalker ? 1.5f : 1, y = kind == Kind.Rootfiend ? 0.42f : kind == Kind.Wraith ? 0.17f : 0.15f;
            Ink horn = kind == Kind.Rootfiend ? Ink.DeadBark : kind == Kind.Wraith ? Ink.Antler : Ink.Claw, tip = kind == Kind.Wraith ? Ink.GhostGlow : Ink.EmberGlow;
            void Horn(Vector3 from, Vector3 way, Vector3 bend, float length, float thick)
            {
                Vector3 at = from;
                for (int i = 0; i < 5; i++)
                {
                    Vector3 next = at + (way + bend * (i * 0.25f)).normalized * (length * 0.2f);
                    s.Rod(at, next, thick * (1 - i * 0.17f), thick * (1 - (i + 1) * 0.17f), i == 4 ? tip : horn, 6, i * 0.04f);
                    at = next;
                }
            }
            s.Group = 1;
            for (int side = -1; side <= 1; side += 2)
            {
                Horn(V(side * 0.05f, y, 0) * k, V(side, 0.35f, -0.1f), V(-side * 0.25f, 0.9f, 0.35f), 0.42f * k, 0.026f * k);
                Horn(V(side * 0.045f, y - 0.02f, -0.05f) * k, V(side * 0.8f, 0.3f, -0.8f), V(0, 0.5f, 0.1f), 0.24f * k, 0.018f * k);
            }
            for (int i = 0; i < 5; i++) { float a = (i - 2) * 0.42f; Horn(V(Mathf.Sin(a) * 0.055f, y + 0.03f, Mathf.Cos(a) * 0.045f) * k, V(Mathf.Sin(a) * 0.4f, 1, 0.15f), V(0, 0, 0), (0.12f - 0.015f * Mathf.Abs(i - 2)) * k, 0.011f * k); }
            crowns[(int)kind] = s.Finish("Crown " + kind, null);

            s = new Shape(true) { Group = 1 };
            k = kind == Kind.Rootfiend ? 2.7f : kind == Kind.Stalker ? 1.35f : 1;
            float top = kind == Kind.Rootfiend ? 0.42f : 0.17f, wide = kind == Kind.Rootfiend ? 0.16f : 0.12f;
            for (int i = 0; i < 6; i++)
            {
                int side = i % 2 * 2 - 1;
                float up = top - i / 2 * 0.085f;
                Horn(V(side * (0.03f + 0.012f * i), up, -0.075f) * k, V(side * 0.35f, 0.5f, -1), V(0, 0.8f, 0.1f), (0.26f - 0.03f * i) * k, 0.02f * k);
            }
            if (kind != Kind.Wraith && kind != Kind.Rootfiend)
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 2; i++)
                    {
                        // Plates that somebody else has worn.
                        s.Ball(V(side * (wide + 0.055f + 0.03f * i), top + 0.02f - 0.045f * i, 0) * k, V(0.085f, 0.05f, 0.095f) * k, i == 0 ? Ink.Iron : Ink.Rust, 0, 9, 4, 0, Quaternion.Euler(0, 0, side * -(24 + 22 * i)));
                        Horn(V(side * (wide + 0.07f + 0.04f * i), top + 0.06f - 0.05f * i, 0) * k, V(side, 0.7f, 0), V(0, 0.5f, 0), 0.13f * k, 0.016f * k);
                    }
            mantles[(int)kind] = s.Finish("Mantle " + kind, null);
        }

        static GameObject Part(string name, Transform on, Mesh mesh, Material material)
        {
            var part = new GameObject(name);
            part.transform.SetParent(on, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var skin = part.AddComponent<MeshRenderer>();
            skin.sharedMaterial = material;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.lightProbeUsage = LightProbeUsage.Off;
            skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return part;
        }

        public Regalia(Kind kind, Transform head, Transform chest, Material skin)
        {
            Make(kind);
            crown = Part("Crown", head, crowns[(int)kind], skin);
            mantle = Part("Mantle", chest, mantles[(int)kind], skin);
            if (ember == null) { var s = new Shape(true); s.Ball(Vector3.zero, Vector3.one * 0.5f, Ink.EmberGlow, -90, 9, 6); ember = s.Finish("Heart", null); }
            if (haze == null) haze = OrderMarker.GlowMaterial(new Color(1, 0.42f, 0.12f, 0.5f));
            heart = Part("Heart", chest, ember, skin);
            glow = Part("Haze", heart.transform, Volley.Instance.Disc, haze).transform;
        }

        /// Puts the heart where it is this time. size: of the body round it, in metres.
        public void Seat(Transform bone, Vector3 at)
        {
            heart.transform.SetParent(bone, false);
            heart.transform.localPosition = at;
        }

        public void Show(bool on) { crown.SetActive(on); mantle.SetActive(on); heart.SetActive(on); }

        /// open: 0 only a glimmer in its hide, 1 it lies there for everybody to strike at.
        public void Beat(float open, float size, Transform eye)
        {
            beat += Time.deltaTime * (3 + 9 * open);
            heart.transform.localScale = Vector3.one * (size * (0.45f + 0.55f * open) * (1 + (0.06f + 0.14f * open) * Mathf.Sin(beat)));
            bool shines = open > 0.02f && eye != null;
            if (glow.gameObject.activeSelf != shines) glow.gameObject.SetActive(shines);
            if (!shines) return;
            glow.rotation = eye.rotation;
            glow.localScale = Vector3.one * (2.6f * open + 0.3f * Mathf.Sin(beat));
        }
    }
}
