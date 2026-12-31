using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// What a creature wears so that nobody knows it. Moss: leaves and beards of moss on its back. Man: helmet, cloak and torch of a soldier. Earth: only the colour of the ground. Thief: a torch that is not its own.
    enum Costume { None, Moss, Man, Earth, Thief }

    /// Parts on the bones of a body and another colour of its hide. Meshes and materials are made once for all, and put on again and again.
    sealed class Disguise
    {
        static readonly Mesh[] meshes = new Mesh[4]; // mantle and crest of moss, helmet, cloak
        static Mesh torch;
        static readonly Material[] hides = new Material[4];
        static Material glow, warm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { System.Array.Clear(meshes, 0, meshes.Length); System.Array.Clear(hides, 0, hides.Length); torch = null; glow = warm = null; }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// While the world is loaded, so that nobody waits for it later.
        public static void Prepare()
        {
            if (meshes[0] != null) return;
            var dice = new System.Random(77);
            float R(float from, float to) => from + (to - from) * (float)dice.NextDouble();
            // Leaves on its back: small faces that stand off in all directions.
            void Leaf(Shape s, Vector3 at, Vector3 way, float long_, float wide, Ink ink)
            {
                Vector3 side = Vector3.Cross(way, V(R(-1, 1), R(-0.3f, 1), R(-1, 1))).normalized * wide, tip = at + way.normalized * long_, middle = Vector3.Lerp(at, tip, 0.45f);
                Vector3 up = Vector3.Cross(side, way).normalized;
                foreach (int face in new[] { 1, -1 }) s.Facet(up * face, ink, R(-0.12f, 0.12f), at, middle + side, tip, middle - side);
            }
            var s = new Shape(true) { Group = 1 };
            for (int i = 0; i < 34; i++)
            {
                float across = R(-0.15f, 0.15f), up = R(-0.2f, 0.24f);
                Leaf(s, V(across, up, -0.075f), V(across * 2.4f, R(-0.7f, 0.5f), R(-1, -0.25f)), R(0.09f, 0.2f), R(0.02f, 0.045f), i % 3 == 0 ? Ink.DeepMoss : i % 5 == 0 ? Ink.Lichen : Ink.Moss);
            }
            for (int i = 0; i < 7; i++) s.Rod(V(R(-0.13f, 0.13f), R(-0.1f, 0.2f), -0.07f), V(R(-0.3f, 0.3f), R(0, 0.35f), R(-0.4f, -0.2f)), 0.01f, 0.003f, Ink.DeadBark, 4);
            meshes[0] = s.Finish("Moss Mantle", null);
            s = new Shape(true) { Group = 1 };
            for (int i = 0; i < 14; i++) Leaf(s, V(R(-0.05f, 0.05f), R(0.13f, 0.2f), R(-0.08f, 0.02f)), V(R(-1, 1), R(0.1f, 1), R(-1.2f, 0)), R(0.07f, 0.15f), R(0.015f, 0.035f), i % 2 == 0 ? Ink.DeepMoss : Ink.Moss);
            meshes[1] = s.Finish("Moss Crest", null);

            // An iron hat with a wide brim, as the men wear them, but dented and rusty.
            s = new Shape(true) { Group = 1 };
            s.Loft(12, Ink.Iron, new[] { new Ring(0.13f, 0.165f, 0.175f, 0.17f, 0, -0.1f), new Ring(0.142f, 0.15f, 0.16f, 0.155f), new Ring(0.155f, 0.088f, 0.105f, 0.12f, 0, -0.1f), new Ring(0.21f, 0.082f, 0.095f, 0.112f), new Ring(0.255f, 0.05f, 0.055f, 0.07f, 0, 0.05f), new Ring(0.272f, 0.001f, 0.001f, 0.001f) }, true);
            s.Rod(V(0.02f, 0.15f, 0.1f), V(0.05f, 0.22f, 0.07f), 0.012f, 0.006f, Ink.Rust, 4);
            meshes[2] = s.Finish("False Helmet", null);
            s = new Shape(true) { Group = 1 };
            for (int side = -1; side <= 1; side += 2) s.Ball(V(side * 0.15f, 0.19f, -0.01f), V(0.085f, 0.05f, 0.1f), Ink.Leather, 0, 8, 3, 0, Quaternion.Euler(0, 0, side * -22));
            s.Cloth(V(0, 0.24f, -0.11f), 0.42f, 0.78f, 6, 6, (u, v) => new Vector2(0.03f * Mathf.Sin(u * 9), -0.05f * v - 0.03f * Mathf.Sin(u * 11 + v * 3)), (u, v) => (v > 0.86f && Mathf.Sin(u * 31) > 0 ? Ink.DarkRag : Ink.DeepRed, -0.12f * v));
            meshes[3] = s.Finish("False Cloak", null);

            s = new Shape(true) { Group = 1 };
            s.Rod(V(0, -0.2f, 0), V(0, 0.4f, 0), 0.016f, 0.022f, Ink.Wood, 6);
            s.Ball(V(0, 0.44f, 0), V(0.05f, 0.075f, 0.05f), Ink.Night, -90, 7, 4);
            s.Ball(V(0, 0.53f, 0), V(0.045f, 0.1f, 0.045f), Ink.SapGlow, -90, 7, 5, 0.2f);
            torch = s.Finish("False Torch", null);
        }

        static Material Hide(Costume what, Material plain)
        {
            ref var hide = ref hides[(int)what];
            if (hide == null) { hide = new Material(plain) { name = "Hide " + what }; hide.SetColor("_BaseColor", what == Costume.Moss ? new Color(0.5f, 0.62f, 0.4f) : what == Costume.Earth ? new Color(0.62f, 0.48f, 0.36f) : new Color(0.9f, 0.86f, 0.8f)); }
            return hide;
        }

        readonly SkinnedMeshRenderer skin;
        readonly Material plain;
        readonly GameObject top, back, brand;
        readonly Transform hand;
        Light light;
        Transform haze;
        Costume worn;
        float seed;

        static GameObject Part(string name, Transform on, Mesh mesh, Material material)
        {
            var part = new GameObject(name);
            part.transform.SetParent(on, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = part.AddComponent<MeshRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.lightProbeUsage = LightProbeUsage.Off;
            look.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return part;
        }

        public Disguise(SkinnedMeshRenderer skin, Transform head, Transform chest, Transform hand)
        {
            Prepare();
            this.skin = skin;
            this.hand = hand;
            plain = skin.sharedMaterial;
            top = Part("Disguise Head", head, meshes[1], plain);
            back = Part("Disguise Back", chest, meshes[0], plain);
            brand = Part("Disguise Torch", hand, torch, plain);
            seed = Random.value * 50;
        }

        /// It passes for a soldier.
        public bool Man => worn == Costume.Man;

        public void Wear(Costume what)
        {
            worn = what;
            skin.sharedMaterial = what == Costume.None || what == Costume.Thief ? plain : Hide(what, plain);
            bool parts = what == Costume.Moss || what == Costume.Man, burns = what == Costume.Man || what == Costume.Thief;
            top.SetActive(parts);
            back.SetActive(parts);
            brand.SetActive(burns);
            if (parts)
            {
                top.GetComponent<MeshFilter>().sharedMesh = meshes[what == Costume.Moss ? 1 : 2];
                back.GetComponent<MeshFilter>().sharedMesh = meshes[what == Costume.Moss ? 0 : 3];
            }
            if (!burns) return;
            // The thief runs on its hands: it has the torch between its teeth.
            brand.transform.SetParent(what == Costume.Thief ? top.transform.parent : hand, false);
            brand.transform.localPosition = what == Costume.Thief ? V(0, 0.06f, 0.17f) : Vector3.zero;
            if (light == null) Kindle();
            light.color = what == Costume.Man ? new Color(0.8f, 0.78f, 0.3f) : new Color(1, 0.53f, 0.2f); // the false one is a little too green: that is how one knows it
            haze.GetComponent<MeshRenderer>().sharedMaterial = what == Costume.Man ? glow : warm;
        }

        void Kindle()
        {
            light = new GameObject("False Light").AddComponent<Light>();
            light.transform.SetParent(brand.transform, false);
            light.transform.localPosition = Vector3.up * 0.75f;
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.range = 11;
            glow = glow != null ? glow : OrderMarker.GlowMaterial(new Color(0.85f, 0.75f, 0.25f, 0.16f));
            warm = warm != null ? warm : OrderMarker.GlowMaterial(new Color(1, 0.55f, 0.2f, 0.2f));
            haze = Part("False Glow", brand.transform, Volley.Instance.Disc, glow).transform;
            haze.localPosition = Vector3.up * 0.55f;
        }

        /// The torch goes out.
        public void Quench() { if (brand.activeSelf) brand.SetActive(false); }
        public bool Burns => brand.activeSelf;
        public Vector3 Flame => brand.transform.position + brand.transform.up * 0.55f;

        /// What the body does not draw needs no hat either. And the torch stands upright whatever the hand does.
        public void Follow(bool hidden, Transform eye)
        {
            if (worn == Costume.None || worn == Costume.Earth) return;
            bool shows = !hidden;
            if (worn != Costume.Thief && top.activeSelf != shows) { top.SetActive(shows); back.SetActive(shows); }
            if (!brand.activeSelf) return;
            brand.transform.rotation = Quaternion.Slerp(Quaternion.identity, hand.rotation, 0.12f);
            float left = NightLights.Left(brand.transform.position), flame = 0.8f + 0.3f * Mathf.PerlinNoise(Time.time * 3.1f, seed); // it burns too calmly
            light.intensity = 7 * flame * left;
            if (eye == null) return;
            haze.rotation = eye.rotation;
            haze.localScale = Vector3.one * (1.1f * flame * left);
        }
    }

    /// Boughs over the road and mounds that run through the ground. Everything is made once and used again.
    static class TrickProps
    {
        public const float LimbLong = 6, PerchAt = 4.55f; // metres of the bough as it is drawn; where on it one lurks
        static Mesh limb, mound, noose;
        static ParticleSystem leaves;
        static readonly Stack<GameObject> spareLimbs = new Stack<GameObject>(), spareMounds = new Stack<GameObject>(), spareNooses = new Stack<GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { limb = mound = noose = null; leaves = null; spareNooses.Clear(); spareLimbs.Clear(); spareMounds.Clear(); }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Prepare()
        {
            if (limb != null) return;
            var dice = new System.Random(19);
            float R(float from, float to) => from + (to - from) * (float)dice.NextDouble();
            var s = new Shape(true) { Group = 1 };
            Vector3[] big = { V(0, -0.55f, -0.35f), V(0.04f, -0.12f, 0.6f), V(0.1f, 0.03f, 1.7f), V(-0.2f, 0.02f, 3.1f), V(-0.27f, -0.02f, 4.6f), V(-0.12f, 0.1f, 6) }, other = { V(0.1f, 0.02f, 1.7f), V(0.27f, 0.03f, 3), V(0.3f, -0.02f, 4.5f), V(0.52f, 0.08f, 5.6f) };
            float[] thick = { 0.24f, 0.19f, 0.155f, 0.115f, 0.085f, 0.03f }, thin = { 0.12f, 0.1f, 0.075f, 0.025f };
            for (int i = 1; i < big.Length; i++) { s.Rod(big[i - 1], big[i], thick[i - 1], thick[i], Ink.Bark, 7, -0.06f); s.Ball(big[i], Vector3.one * thick[i], Ink.Bark, -90, 7, 4, -0.06f); }
            for (int i = 1; i < other.Length; i++) { s.Rod(other[i - 1], other[i], thin[i - 1], thin[i], Ink.DeadBark, 6); s.Ball(other[i], Vector3.one * thin[i], Ink.DeadBark, -90, 6, 4); }
            void Leaf(Vector3 at, Vector3 way, float far, float wide, Ink ink)
            {
                Vector3 side = Vector3.Cross(way, V(R(-1, 1), 0.4f, R(-1, 1))).normalized * wide, tip = at + way.normalized * far, middle = Vector3.Lerp(at, tip, 0.5f), up = Vector3.Cross(side, way).normalized;
                foreach (int face in new[] { 1, -1 }) s.Facet(up * face, ink, R(-0.15f, 0.1f), at, middle + side, tip, middle - side);
            }
            for (int i = 0; i < 15; i++)
            {
                // Twigs with leaves, and beards of moss that hang down.
                bool first = i % 3 != 0;
                var line = first ? big : other;
                int k = first ? 2 + i % 4 : 1 + i % 3;
                Vector3 from = Vector3.Lerp(line[k - 1], line[k], R(0.1f, 0.95f)), way = V(R(-1, 1), R(-0.35f, 0.75f), R(-0.1f, 1)).normalized, end = from + way * R(0.45f, 1.05f);
                s.Rod(from, end, 0.022f, 0.006f, Ink.DeadBark, 4);
                for (int j = 0; j < 6; j++) Leaf(Vector3.Lerp(from, end, 0.35f + j * 0.13f), way + V(R(-1, 1), R(-0.8f, 0.4f), R(-1, 1)), R(0.13f, 0.24f), R(0.03f, 0.055f), j % 2 == 0 ? Ink.DeepMoss : Ink.Moss);
                Vector3 hang = Vector3.Lerp(line[k - 1], line[k], R(0, 1)) + V(0, -0.05f, 0);
                float deep = R(0.25f, 0.75f), wide2 = R(0.02f, 0.05f), turn = R(0, 3.1f);
                Vector3 off = V(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * wide2;
                foreach (int face in new[] { 1, -1 }) s.Facet(Vector3.Cross(off, Vector3.up) * face, Ink.DeepMoss, -0.1f, hang - off, hang + off, hang + V(R(-0.05f, 0.05f), -deep, R(-0.05f, 0.05f)));
            }
            limb = s.Finish("Bough", null);

            s = new Shape(true) { Group = 1 };
            s.Ball(V(0, -0.02f, 0), V(0.42f, 0.2f, 0.5f), Ink.Umber, 0, 10, 4, -0.1f);
            for (int i = 0; i < 16; i++) { float a = R(0, 6.3f), far = R(0.15f, 0.55f); s.Ball(V(Mathf.Sin(a) * far, 0.19f - far * 0.28f, Mathf.Cos(a) * far), V(R(0.05f, 0.12f), R(0.04f, 0.08f), R(0.05f, 0.12f)), i % 4 == 0 ? Ink.DarkHide : Ink.Umber, -90, 5, 3, R(-0.2f, 0.1f), Quaternion.Euler(R(0, 90), R(0, 90), 0)); }
            for (int i = 0; i < 5; i++) { float a = R(0, 6.3f); s.Rod(V(Mathf.Sin(a) * 0.2f, 0.1f, Mathf.Cos(a) * 0.2f), V(Mathf.Sin(a) * 0.5f, R(0.12f, 0.3f), Mathf.Cos(a) * 0.5f), 0.016f, 0.005f, Ink.DeadBark, 4); }
            for (int i = 0; i < 9; i++) { float a = i * 0.7f + R(-0.2f, 0.2f), far = R(0.3f, 0.46f); s.Rod(V(Mathf.Sin(a) * 0.08f, 0.2f, Mathf.Cos(a) * 0.08f), V(Mathf.Sin(a + 0.25f) * far, 0.2f - far * 0.24f, Mathf.Cos(a + 0.25f) * far), 0.02f, 0.007f, Ink.SapGlow, 4); } // it shines out of the cracks: that is how one sees it at night
            mound = s.Finish("Mound", null);

            // From the bough down to the neck, with a noose round it.
            s = new Shape(true) { Group = 1 };
            s.Rod(V(0, 0.12f, 0), V(0, -1.05f, 0), 0.014f, 0.014f, Ink.Rope, 5);
            s.Rod(V(-0.09f, 0.1f, 0), V(0.09f, 0.1f, 0), 0.05f, 0.05f, Ink.Rope, 6);
            for (int i = 0; i < 4; i++) s.Ball(V(0, -0.86f - i * 0.045f, 0), V(0.032f, 0.024f, 0.032f), Ink.Rope, -90, 6, 3);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, b = a + Mathf.PI / 4; s.Rod(V(Mathf.Sin(a) * 0.09f, -1.05f - 0.03f * Mathf.Cos(a), Mathf.Cos(a) * 0.09f), V(Mathf.Sin(b) * 0.09f, -1.05f - 0.03f * Mathf.Cos(b), Mathf.Cos(b) * 0.09f), 0.015f, 0.015f, Ink.Rope, 4); }
            noose = s.Finish("Noose", null);
        }

        static GameObject Take(Stack<GameObject> spare, string name, Mesh mesh)
        {
            Prepare();
            GameObject one = null;
            while (one == null && spare.Count > 0) one = spare.Pop();
            if (one == null)
            {
                one = new GameObject(name);
                one.AddComponent<MeshFilter>().sharedMesh = mesh;
                var look = one.AddComponent<MeshRenderer>();
                look.sharedMaterial = Ambushes.Stuff;
                look.shadowCastingMode = ShadowCastingMode.Off;
                look.receiveShadows = false;
                look.lightProbeUsage = LightProbeUsage.Off;
                look.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            one.SetActive(true);
            return one;
        }

        public static GameObject Limb(Vector3 foot, Vector3 perch)
        {
            Prepare();
            var one = Take(spareLimbs, "Bough", limb);
            Vector3 way = perch - foot;
            one.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(way));
            float k = way.magnitude / PerchAt;
            one.transform.localScale = new Vector3(1, 1, k);
            return one;
        }

        public static void Away(ref GameObject one, bool isLimb)
        {
            if (one == null) return;
            one.SetActive(false);
            (isLimb ? spareLimbs : spareMounds).Push(one);
            one = null;
        }

        public static GameObject Mound() { Prepare(); return Take(spareMounds, "Mound", mound); }

        public static GameObject Noose() { Prepare(); return Take(spareNooses, "Noose", noose); }
        public static void PutNoose(ref GameObject one) { if (one == null) return; one.SetActive(false); spareNooses.Push(one); one = null; }

        /// Some leaves come down, slowly: whoever looks up now knows why.
        public static void Leaves(Vector3 from, int many)
        {
            if (Ambushes.Stuff == null) return;
            if (leaves == null)
            {
                leaves = GraveEarth.Make(Ambushes.Stuff, Ink.Moss, 40, "Falling Leaves");
                var main = leaves.main;
                main.gravityModifier = 0.05f;
                main.startSize3D = main.startRotation3D = true;
            }
            var one = new ParticleSystem.EmitParams();
            for (int i = 0; i < many; i++)
            {
                one.position = from + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.2f, 0.1f), Random.Range(-0.5f, 0.5f));
                one.velocity = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.9f, -0.4f), Random.Range(-0.4f, 0.4f));
                one.startSize3D = new Vector3(Random.Range(0.07f, 0.13f), 0.008f, Random.Range(0.05f, 0.09f));
                one.startLifetime = Random.Range(2.5f, 4f);
                one.rotation3D = Random.insideUnitSphere * 180;
                one.angularVelocity3D = Random.insideUnitSphere * 220;
                leaves.Emit(one, 1);
            }
        }
    }
}
