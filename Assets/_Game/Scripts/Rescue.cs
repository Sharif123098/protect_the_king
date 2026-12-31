using UnityEngine;

namespace ProtectTheKing
{
    /// The commander gives a fallen guard a healing potion by holding E beside him. When he has none left, he is asked what to do (PotionScreen).
    public sealed class Rescue : MonoBehaviour
    {
        const float Reach = 2.4f, Seconds = 1.5f, Asks = 0.4f;

        public static Rescue Instance { get; private set; }
        /// The fallen guard beside the commander, or null.
        public Guard Near { get; private set; }

        float nextLook, poured;
        int potions = -1;
        string asked;
        bool waits; // until the key is let go

        void Awake() => Instance = this;
        void Start() { WorkHands.Prepare(); WoundedCall.Make(gameObject); gameObject.AddComponent<BrewBelt>(); }

        void Update()
        {
            Guard.Bandage();
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.15f;
                var before = Near;
                Near = FindNear();
                if (Near != before) { poured = 0; potions = -1; }
                if (Near != null && potions != Purse.Potions)
                {
                    potions = Purse.Potions;
                    asked = Controls.TellHold(Act.Use, potions > 0 ? "give " + Near.Title + " a healing potion (" + potions + " left)" : "help " + Near.Title + " (no potion left)");
                }
            }
            bool held = Controls.Held(Act.Use);
            if (!held) waits = false;
            if (Near == null || PotionScreen.Now != null) { poured = 0; return; }
            float needs = Purse.Potions > 0 ? Seconds : Asks;
            if (!Prompts.Offer(asked, Mathf.Clamp01(poured / needs), 5) || !held || waits) { poured = 0; return; }
            if (poured <= 0 && Purse.Potions > 0) Sounds.Play(Noise.Drink, Near.Mouth, 0.8f);
            poured += Time.deltaTime;
            if (Purse.Potions > 0) WorkHands.Pour(Near.Mouth, poured / needs);
            if (poured < needs) return;
            poured = 0;
            waits = true;
            if (Purse.Use(Brew.Healing)) Near.Cure(); else PotionScreen.Ask(Brew.Healing, Near);
        }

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
