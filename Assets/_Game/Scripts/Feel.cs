using UnityEngine;

namespace ProtectTheKing
{
    /// How a blow feels to the commander: the view shakes, and time holds its breath for a moment.
    public static class Feel
    {
        const float Held = 0.0573f; // the speed of time while it holds its breath; nobody else uses this number
        const float Slowed = 0.2973f; // and while it goes slowly
        static float trauma, stopUntil, slowUntil, seen, before = 1;
        static Keeper keeper;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { trauma = stopUntil = slowUntil = seen = 0; before = 1; keeper = null; }

        /// 0 to 1: a light touch to a heavy blow.
        public static void Shake(float strength) => trauma = Mathf.Min(1, Fade() + strength);

        /// Time nearly stands still for so many real seconds, at most a tenth. Only for the commander's own hits.
        public static void Stop(float seconds)
        {
            float now = Time.timeScale;
            if (now == 0 || now < 0.9f && now != Held) return; // paused, or the wheel is open
            if (keeper == null) { keeper = new GameObject("Held Breath").AddComponent<Keeper>(); }
            if (now != Held) before = now;
            stopUntil = Mathf.Max(stopUntil, Time.unscaledTime + Mathf.Min(seconds, 0.1f));
            Time.timeScale = Held;
        }

        /// Time goes slowly for a moment: the end of a fight.
        public static void Slow(float seconds)
        {
            float now = Time.timeScale;
            if (now < 0.9f && now != Held || slowUntil > Time.unscaledTime) return;
            if (keeper == null) { keeper = new GameObject("Held Breath").AddComponent<Keeper>(); }
            slowUntil = Time.unscaledTime + seconds;
            if (now == Held) return;
            before = now;
            Time.timeScale = Slowed;
        }

        /// Lets time go on. Whoever has changed it meanwhile keeps his way, and if he brings the held breath back later, it is let go again.
        sealed class Keeper : MonoBehaviour
        {
            void Update()
            {
                float now = Time.timeScale, real = Time.unscaledTime;
                if (now == Held && real >= stopUntil) Time.timeScale = real < slowUntil ? Slowed : before;
                else if (now == Slowed && real >= slowUntil) Time.timeScale = before;
            }
            void OnDisable() { if (Time.timeScale == Held || Time.timeScale == Slowed) Time.timeScale = before; }
        }

        static float Fade() { float now = Time.unscaledTime; trauma = Mathf.Max(0, trauma - Mathf.Max(0, now - seen) * 1.6f); seen = now; return trauma; }

        /// What PlayerMovement adds to the view in every frame.
        public static Quaternion Turn()
        {
            float t = Fade();
            if (t <= 0) return Quaternion.identity;
            float now = Time.unscaledTime * 24, much = t * t * 4;
            return Quaternion.Euler((Mathf.PerlinNoise(now, 1) - 0.5f) * much, (Mathf.PerlinNoise(now, 5) - 0.5f) * much, (Mathf.PerlinNoise(now, 9) - 0.5f) * much * 1.5f);
        }
    }
}
