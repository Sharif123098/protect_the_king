using UnityEngine;

namespace ProtectTheKing
{
    /// What is seen and heard when the king has done his errand: the bell swings, the gate of the mine goes up, the beacon burns, the signal lantern turns, lanterns light up in the village.
    /// Sleeps until then, and again whenever nobody is near.
    public sealed class DestinationWork : Destination
    {
        const float Near = 130; // metres from the eye

        [SerializeField] Transform moving, turning; // bell, bars, flames or lantern head; the wheel of the mine
        [SerializeField] GameObject lit; // everything that shines only afterwards
        [SerializeField] Light sweep;
        [SerializeField] float lift = 3.7f;

        bool done;
        float began, nextLook, nextRing, heard;
        int swings;
        Vector3 rest;
        Quaternion stands;

        /// For the builder.
        public void Give(Transform moves, Transform turns, GameObject shines, Light beam) { moving = moves; turning = turns; lit = shines; sweep = beam; }

        void Awake()
        {
            if (moving != null) { rest = moving.localPosition; stands = moving.localRotation; }
            if (done) return;
            if (lit != null) lit.SetActive(false);
            enabled = Game.Homeward && Campaign.Goal == goal && Campaign.Now.Works;
        }

        void Start() { if (Game.Homeward && Campaign.Goal == goal && Campaign.Now.Works) Fulfil(true); }

        public override void Fulfil(bool atOnce)
        {
            if (done) return;
            done = true;
            enabled = true;
            began = atOnce ? Time.time - 60 : Time.time;
            nextRing = atOnce ? Time.time + 6 : Time.time;
            nextLook = 0;
            swings = 0;
            if (lit != null && goal != Goal.Village) lit.SetActive(true);
            if (lit != null && goal == Goal.Village) { lit.SetActive(true); foreach (Transform one in lit.transform) one.gameObject.SetActive(atOnce); }
            if (atOnce) return;
            switch (goal)
            {
                case Goal.Mine: Sounds.Play(Noise.Scrape, work, 2.4f); break;
                case Goal.Fort: Sounds.Play(Noise.FireUp, work, 2.6f); break;
                case Goal.Harbour: Sounds.Play(Noise.FireUp, work, 1.6f); break;
            }
        }

        void Update()
        {
            float now = Time.time;
            if (!done) { enabled = false; return; }
            if (now >= nextLook)
            {
                nextLook = now + 0.7f;
                var eye = Camera.main;
                bool close = eye == null || (eye.transform.position - work).sqrMagnitude < Near * Near;
                if (sweep != null) sweep.enabled = close;
                if (!close) { nextLook = now + 2; return; }
                heard = now + 1;
            }
            if (now > heard) return;
            float t = now - began;
            if (t < 14) NightLights.Relight(work, 80); // nothing puts the lamps out while everybody looks
            switch (goal)
            {
                case Goal.Abbey: Ring(now); break;
                case Goal.Mine: Open(t); break;
                case Goal.Fort: Burn(t, now); break;
                case Goal.Harbour: Sweep(t); break;
                case Goal.Village: Lanterns(t); break;
            }
        }

        /// Somebody pulls the rope himself: one stroke, and a swing as wide as he has brought it.
        internal void Tug(float share)
        {
            if (goal != Goal.Abbey || moving == null) return;
            tugged = Time.time;
            pulled = share;
            nextRing = Time.time + 30;
            enabled = true;
            Sounds.Play(Noise.Bell, work, 1.4f + 1.4f * share);
        }

        float tugged = -99, pulled;

        /// The bell swings for a while, comes to rest, and rings again after a minute or so.
        void Ring(float now)
        {
            const float Swing = 2.5f, Lasts = 24;
            float t = now - nextRing, since = now - tugged;
            if (moving != null && since < 5) { moving.localRotation = stands * Quaternion.Euler(Mathf.Sin(since * Mathf.PI * 2 / Swing) * 34 * pulled * (1 - since / 5), 0, 0); return; }
            if (moving == null || t < 0) return;
            if (t > Lasts + 8) { nextRing = now + Random.Range(40, 75f); swings = 0; moving.localRotation = stands; return; }
            float wide = 38 * Mathf.SmoothStep(0, 1, t / 3) * (1 - Mathf.SmoothStep(0, 1, (t - Lasts) / 8));
            moving.localRotation = stands * Quaternion.Euler(Mathf.Sin(t * Mathf.PI * 2 / Swing) * wide, 0, 0);
            // The clapper strikes shortly after each turn.
            int count = Mathf.FloorToInt((t - Swing * 0.3f) / (Swing / 2));
            if (count <= swings || wide < 12) return;
            swings = count;
            Sounds.Play(Noise.Bell, work, count % 2 == 0 ? 2.8f : 2.2f);
        }

        /// The bars go up in jerks, as men turn the winch.
        void Open(float t)
        {
            const float Lasts = 4.2f;
            float up = Mathf.Clamp01(t / Lasts);
            if (moving != null) moving.localPosition = rest + Vector3.up * lift * Mathf.Clamp01(up + 0.035f * Mathf.Sin(up * Mathf.PI * 14) * (1 - up));
            if (turning != null && t < Lasts + 3) turning.localRotation = Quaternion.Euler(t * 70 - Mathf.Max(0, t - Lasts) * 12 * (t - Lasts), 0, 0);
            if (up < 1 && t > 1.4f * (swings + 1)) { swings++; Sounds.Play(Noise.Scrape, work, 2); }
        }

        void Burn(float t, float now)
        {
            if (moving == null) return;
            float grown = Mathf.SmoothStep(0.12f, 1, t / 2.6f), flutter = Mathf.PerlinNoise(now * 5.2f, 3) - 0.5f;
            moving.localScale = new Vector3(grown * (1 - flutter * 0.16f), grown * (1 + flutter * 0.42f), grown * (1 - flutter * 0.16f));
            moving.localRotation = stands * Quaternion.Euler((Mathf.PerlinNoise(now * 1.7f, 9) - 0.5f) * 16, 0, (Mathf.PerlinNoise(9, now * 1.9f) - 0.5f) * 16);
        }

        /// To and fro over the water.
        void Sweep(float t)
        {
            if (moving != null) moving.localRotation = stands * Quaternion.Euler(0, Mathf.Sin(t * 0.32f) * 52, 0);
        }

        /// One lantern after the other.
        void Lanterns(float t)
        {
            if (lit == null) return;
            int all = lit.transform.childCount;
            for (; swings < all && t > swings * 0.45f; swings++)
            {
                var one = lit.transform.GetChild(swings).gameObject;
                if (one.activeSelf) continue;
                one.SetActive(true);
                Sounds.Play(Noise.Chime, one.transform.position, 0.35f);
            }
            if (swings >= all) enabled = false;
        }
    }
}
