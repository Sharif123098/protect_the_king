using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// What lies in the middle of a lair: the embers of a fire, something that was eaten, a hole, bones. No two lie alike. No lights: the embers only glow.
    static class LairRemains
    {
        static readonly Mesh[] made = new Mesh[10];
        static Material glow;
        static readonly Stack<GameObject> spare = new Stack<GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { spare.Clear(); System.Array.Clear(made, 0, made.Length); }

        public static GameObject Put(Ambushes.Lair lair)
        {
            if (Volley.Instance == null || lair.Temper == Ambushes.Temper.Roam || lair.Scene == Ambushes.Scene.Mist && Random.value < 0.5f) return null;
            int which = (int)lair.Scene * 2 + Random.Range(0, 2);
            var mesh = made[which] != null ? made[which] : made[which] = Make(which);
            GameObject one = null;
            while (one == null && spare.Count > 0) one = spare.Pop();
            if (one == null)
            {
                one = new GameObject("Remains");
                one.AddComponent<MeshFilter>();
                var skin = one.AddComponent<MeshRenderer>();
                skin.sharedMaterial = Ambushes.Stuff;
                var haze = new GameObject("Glow");
                haze.transform.SetParent(one.transform, false);
                haze.transform.localPosition = Vector3.up * 0.25f;
                haze.AddComponent<MeshFilter>().sharedMesh = Volley.Instance.Disc;
                var shine = haze.AddComponent<MeshRenderer>();
                if (glow == null) glow = OrderMarker.GlowMaterial(new Color(1, 0.36f, 0.1f, 0.085f));
                shine.sharedMaterial = glow;
                shine.shadowCastingMode = ShadowCastingMode.Off;
                shine.receiveShadows = false;
                skin.shadowCastingMode = ShadowCastingMode.Off;
                skin.receiveShadows = false;
            }
            one.GetComponent<MeshFilter>().sharedMesh = mesh;
            one.transform.GetChild(0).gameObject.SetActive(lair.Scene == Ambushes.Scene.Fire);
            Vector3 up = Physics.Raycast(lair.Place + Vector3.up, Vector3.down, out var ground, 3, 1, QueryTriggerInteraction.Ignore) ? ground.normal : Vector3.up;
            one.transform.SetPositionAndRotation(ground.collider != null ? ground.point : lair.Place, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            one.transform.localScale = Vector3.one * Random.Range(0.85f, 1.2f);
            one.SetActive(true);
            return one;
        }

        /// The embers breathe. Seen through the fog from further off than those who sit round them.
        public static void Flicker(Ambushes.Lair lair)
        {
            if (lair.Scene != Ambushes.Scene.Fire || Ambushes.Eye == null) return;
            var haze = lair.remains.transform.GetChild(0);
            haze.rotation = Ambushes.Eye.rotation;
            haze.localScale = Vector3.one * (0.5f + 0.25f * Mathf.PerlinNoise(Time.time * 1.3f, lair.At));
        }

        public static void Take(Ambushes.Lair lair)
        {
            if (lair.remains == null) return;
            lair.remains.SetActive(false);
            spare.Push(lair.remains);
            lair.remains = null;
        }

        static Mesh Make(int which)
        {
            var dice = new System.Random(which * 31 + 5);
            float R(float from, float to) => from + (to - from) * (float)dice.NextDouble();
            var s = new Shape(true);
            Vector3 Round(float angle, float far, float up) => new Vector3(Mathf.Sin(angle) * far, up, Mathf.Cos(angle) * far);
            void Bones(int many, float wide)
            {
                for (int i = 0; i < many; i++)
                {
                    Vector3 at = Round(R(0, 6.3f), R(0.1f, wide), R(0.02f, 0.05f)), way = Round(R(0, 6.3f), R(0.08f, 0.2f), R(-0.01f, 0.03f));
                    s.Rod(at - way, at + way, 0.016f, 0.02f, Ink.OldBone, 5);
                }
            }
            void Skull(Vector3 at)
            {
                s.Ball(at, new Vector3(0.075f, 0.085f, 0.095f), Ink.OldBone);
                s.Box(at + new Vector3(0, -0.075f, 0.05f), new Vector3(0.07f, 0.05f, 0.06f), Ink.OldBone);
                for (int i = -1; i < 2; i += 2) s.Ball(at + new Vector3(i * 0.032f, -0.005f, 0.08f), new Vector3(0.02f, 0.022f, 0.02f), Ink.Maw);
            }
            switch (which / 2)
            {
                case 0: // a fire that has burnt down
                    int logs = which == 0 ? 5 : 7;
                    for (int i = 0; i < logs; i++)
                    {
                        float a = i * 6.28f / logs + R(-0.3f, 0.3f);
                        s.Rod(Round(a, R(0.32f, 0.55f), 0.04f), Round(a + R(-0.3f, 0.3f), 0.04f, R(0.09f, 0.16f)), 0.05f, 0.03f, Ink.Night, 6);
                        s.Rod(Round(a, 0.2f, 0.07f), Round(a, 0.05f, 0.125f), 0.036f, 0.03f, Ink.EmberGlow, 5);
                    }
                    for (int i = 0; i < 12; i++) s.Ball(Round(R(0, 6.3f), R(0, 0.22f), 0.03f), Vector3.one * R(0.018f, 0.04f), i % 3 == 0 ? Ink.Night : Ink.EmberGlow);
                    if (which == 0) for (int i = 0; i < 9; i++) s.Ball(Round(i * 0.7f, R(0.6f, 0.72f), 0.05f), new Vector3(R(0.07f, 0.12f), R(0.05f, 0.09f), R(0.07f, 0.12f)), Ink.Grey);
                    else { Bones(5, 0.9f); Skull(new Vector3(0.7f, 0.08f, 0.2f)); }
                    break;
                case 1: // it was a deer, or a man
                    s.Ball(new Vector3(0, 0.13f, 0), new Vector3(0.2f, 0.15f, 0.42f), which == 2 ? Ink.Hide : Ink.PaleFlesh);
                    s.Ball(new Vector3(0.03f, 0.2f, 0.05f), new Vector3(0.14f, 0.1f, 0.3f), Ink.Gore);
                    for (int i = 0; i < 6; i++) for (int side = -1; side < 2; side += 2) { float z = -0.16f + i * 0.085f; s.Rod(new Vector3(side * 0.13f, 0.17f, z), new Vector3(side * 0.09f, 0.36f + R(-0.05f, 0.03f), z + 0.02f), 0.012f, 0.007f, Ink.OldBone, 4); }
                    for (int i = 0; i < 4; i++) s.Rod(new Vector3(i % 2 == 0 ? 0.15f : -0.12f, 0.1f, i < 2 ? 0.32f : -0.32f), new Vector3((i % 2 == 0 ? 0.5f : -0.45f) + R(-0.1f, 0.1f), 0.04f, (i < 2 ? 0.45f : -0.5f) + R(-0.1f, 0.1f)), 0.045f, 0.022f, which == 2 ? Ink.Hide : Ink.PaleFlesh, 6);
                    if (which == 2) { s.Ball(new Vector3(0.06f, 0.1f, 0.66f), new Vector3(0.07f, 0.07f, 0.13f), Ink.Hide); for (int i = -1; i < 2; i += 2) { s.Rod(new Vector3(0.06f + i * 0.05f, 0.14f, 0.6f), new Vector3(0.06f + i * 0.2f, 0.36f, 0.52f), 0.014f, 0.008f, Ink.Antler, 5); s.Rod(new Vector3(0.06f + i * 0.14f, 0.27f, 0.55f), new Vector3(0.06f + i * 0.1f, 0.4f, 0.62f), 0.01f, 0.004f, Ink.Antler, 4); } }
                    else { Skull(new Vector3(0.1f, 0.1f, 0.6f)); s.Box(new Vector3(-0.05f, 0.1f, -0.1f), new Vector3(0.3f, 0.12f, 0.3f), Ink.Rag); }
                    for (int i = 0; i < 7; i++) s.Ball(Round(R(0, 6.3f), R(0.3f, 0.8f), 0.012f), new Vector3(R(0.05f, 0.12f), 0.012f, R(0.05f, 0.12f)), Ink.Gore);
                    break;
                case 2: // where they sleep
                    for (int i = 0; i < 16; i++) { float a = i * 0.4f; s.Rod(Round(a, 0.85f, 0.03f), Round(a + R(0.4f, 0.8f), R(0.75f, 1), R(0.05f, 0.14f)), 0.02f, 0.01f, i % 3 == 0 ? Ink.DeadBark : Ink.Bark, 4); }
                    Bones(which == 4 ? 6 : 10, 0.8f);
                    if (which == 5) { Skull(new Vector3(0.2f, 0.08f, 0.3f)); Skull(new Vector3(-0.3f, 0.07f, 0.1f)); }
                    break;
                case 3: // what they dig
                    s.Ball(new Vector3(0, 0, 0), new Vector3(0.55f, 0.03f, 0.4f), Ink.Night);
                    for (int i = 0; i < 18; i++) { float a = R(-0.4f, 3.6f); s.Ball(Round(a, R(0.5f, 0.85f), R(0.02f, 0.1f)), new Vector3(R(0.08f, 0.2f), R(0.06f, 0.14f), R(0.08f, 0.2f)), Ink.Umber); }
                    if (which == 6) s.Rod(new Vector3(-0.1f, -0.02f, -0.1f), new Vector3(0.06f, 0.3f, 0.02f), 0.032f, 0.02f, Ink.PaleFlesh, 6); else Skull(new Vector3(0.1f, 0.05f, 0.05f));
                    break;
                default: // a sign for others: skulls on a stake
                    s.Rod(new Vector3(0, -0.1f, 0), new Vector3(0.08f, 1.55f, 0.05f), 0.035f, 0.022f, Ink.DeadBark, 6);
                    Skull(new Vector3(0.08f, 1.6f, 0.07f));
                    if (which == 9) { s.Rod(new Vector3(-0.4f, 1.12f, 0), new Vector3(0.42f, 1.2f, 0.06f), 0.02f, 0.014f, Ink.DeadBark, 5); Skull(new Vector3(-0.36f, 0.98f, 0.04f)); }
                    Bones(4, 0.6f);
                    break;
            }
            return s.Finish("Remains " + which, null);
        }
    }
}
