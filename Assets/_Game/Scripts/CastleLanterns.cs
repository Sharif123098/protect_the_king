using UnityEngine;

namespace ProtectTheKing
{
    /// Lanterns of many colours all over the castle. They shine by their paint; real light comes from a few lamps that are always at the lanterns nearest to the eye.
    public sealed class CastleLanterns : MonoBehaviour
    {
        const float Reach = 34;

        [SerializeField] Vector3[] places = new Vector3[0];
        [SerializeField] Color[] colours = new Color[0];
        [SerializeField] float[] strengths = new float[0]; // 1 a lantern, more for a whole string of them
        [SerializeField] Light[] lamps = new Light[0];

        int outside = -1;
        int[] at;
        float[] bright;
        NightLights.FarGlow[] glows;
        float looksAt;

        public void Assign(Vector3[] where, Color[] what, float[] strong, Light[] few) { places = where; colours = what; strengths = strong; lamps = few; }

        /// Lamps inside of houses: lit like the others when they are near, but no glow of them is seen from afar. Before Start.
        public void More(Vector3[] where, Color[] what, float strong)
        {
            outside = places.Length; int all = outside + where.Length;
            System.Array.Resize(ref places, all); System.Array.Resize(ref colours, all); System.Array.Resize(ref strengths, all);
            for (int i = outside; i < all; i++) { places[i] = where[i - outside]; colours[i] = what[i - outside]; strengths[i] = strong; }
        }

        void Start()
        {
            int most = Controls.Touch ? Mathf.Min(2, lamps.Length) : lamps.Length;
            if (most < lamps.Length) System.Array.Resize(ref lamps, most);
            at = new int[most]; bright = new float[most];
            for (int i = 0; i < most; i++) at[i] = -1;
            glows = new NightLights.FarGlow[outside < 0 ? places.Length : outside];
            for (int i = 0; i < glows.Length; i++) glows[i] = new NightLights.FarGlow { place = places[i], radius = 0.9f + 0.7f * strengths[i], bright = 0.15f, colour = colours[i] };
        }

        void OnDisable() { if (glows != null) foreach (var one in glows) NightLights.Far.Remove(one); }

        void Update()
        {
            if (Ambushes.Eye == null) return;
            if (Time.time >= looksAt) { looksAt = Time.time + 0.4f; Look(Ambushes.Eye.position); }
            for (int i = 0; i < lamps.Length; i++)
            {
                bool shines = at[i] >= 0;
                float to = shines ? strengths[at[i]] * 5.5f * NightLights.Left(places[at[i]]) : 0;
                bright[i] = Mathf.MoveTowards(bright[i], to, Time.deltaTime * 9);
                if (lamps[i].enabled != bright[i] > 0.01f) lamps[i].enabled = bright[i] > 0.01f;
                if (lamps[i].enabled) lamps[i].intensity = bright[i];
            }
        }

        void Look(Vector3 eye)
        {
            for (int g = 0; g < glows.Length; g++)
            {
                bool near = (places[g] - eye).sqrMagnitude < 50 * 50, was = glows[g].bright > 0 && NightLights.Far.Contains(glows[g]);
                if (near && !was) NightLights.Far.Add(glows[g]); else if (!near && was) NightLights.Far.Remove(glows[g]);
            }
            // Who is no longer among the nearest goes dark first and is moved then.
            float limit = Reach * Reach;
            for (int i = 0; i < lamps.Length; i++) if (at[i] >= 0 && Rank(at[i], eye, limit) >= lamps.Length) at[i] = -1;
            for (int i = 0; i < lamps.Length; i++)
            {
                if (at[i] >= 0 || bright[i] > 0.01f) continue;
                int best = -1;
                float least = limit;
                for (int k = 0; k < places.Length; k++) { float far = Away(k, eye); if (far >= least || System.Array.IndexOf(at, k) >= 0) continue; least = far; best = k; }
                if (best < 0) return;
                at[i] = best;
                lamps[i].transform.position = places[best];
                lamps[i].color = colours[best];
                lamps[i].range = 9 + 4 * strengths[best];
            }
        }

        float Away(int k, Vector3 eye) => (places[k] - eye).sqrMagnitude / strengths[k];
        /// How many are nearer; a little patience, so that no lamp jumps to and fro.
        int Rank(int which, Vector3 eye, float limit) { float mine = Away(which, eye) * 0.8f; if (mine > limit) return 999; int n = 0; for (int k = 0; k < places.Length; k++) if (k != which && Away(k, eye) < mine) n++; return n; }
    }
}
