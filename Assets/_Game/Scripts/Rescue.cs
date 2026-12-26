using UnityEngine;

namespace ProtectTheKing
{
    /// The commander helps a fallen guard up by holding E beside him.
    public sealed class Rescue : MonoBehaviour
    {
        const float Reach = 2.4f, Seconds = 3;

        public static Rescue Instance { get; private set; }
        /// The fallen guard beside the commander, or null.
        public Guard Near { get; private set; }

        float nextLook;
        string asked;

        void Awake() => Instance = this;

        void Update()
        {
            Guard.Bandage();
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.15f;
                var before = Near;
                Near = FindNear();
                if (Near != null && Near != before) asked = Controls.TellHold(Act.Use, "help " + Near.Title + " up");
            }
            if (Near != null && Prompts.Offer(asked, Mathf.Clamp01(Near.Helped), 5) && Controls.Held(Act.Use)) Lift(Near, Time.deltaTime);
        }

        public static void Lift(Guard fallen, float seconds) => fallen.Help(seconds / Seconds, true);

        static Guard FindNear()
        {
            var commander = Commander.Instance;
            if (commander == null || Journey.Over) return null;
            Vector3 feet = commander.transform.position + Vector3.down;
            Guard best = null;
            float closest = Reach * Reach;
            foreach (var guard in Guard.Fallen)
            {
                float d = (guard.Middle - feet).sqrMagnitude;
                if (d < closest) { closest = d; best = guard; }
            }
            return best;
        }
    }
}
