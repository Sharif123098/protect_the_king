using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// A man who is badly hurt: he goes down on one knee, holds his side and calls. The commander tosses him a potion, he catches it, drinks, and gets his strength back sip by sip.
    public sealed partial class Guard
    {
        /// Below this share of his health a man needs help.
        internal const float Grave = 0.3f;
        const float Sips = 2.2f, Raises = 0.55f;

        static readonly string[] moans = { "I'm hurt... badly...", "Captain... I can't go on like this...", "It won't stop bleeding...", "Help... I need help here...", "My side... it got my side..." };

        float drinksAt, drinksTill, nextMoan;
        bool sunkDown;

        /// He stands, but not for long.
        internal bool Ailing => !down && Life != null && Life.Standing && Life.Share < Grave && drinksTill <= 0;
        /// Where a flask is thrown to: to his hands, or beside him on the ground.
        internal Vector3 CatchesAt => down ? Mouth + Vector3.up * 0.1f : figure != null ? figure.Chest(new Vector3(-0.12f, 0.05f, 0.34f)) : Position + Vector3.up * 1.3f;

        /// While nothing is upon him he kneels and holds his wound. When the others go on he drags himself after them. True while he is down.
        bool Sags(King king)
        {
            float now = Time.time;
            bool drinks = drinksTill > 0;
            if (!drinks && (!Ailing || rides || seated)) { Unsag(); return false; }
            if (Ailing && now >= nextMoan)
            {
                if (nextMoan > 0 && now > nextMoan - 1) Speech.Say(this, moans[Random.Range(0, moans.Length)], 0.6f);
                nextMoan = now + Random.Range(13f, 24f);
            }
            float left = king == null || Order != Order.ProtectKing ? 0 : Walker.Flat(Post - Position).magnitude;
            if (!drinks && (Threat.Nearest(Position, 5.5f, true) != null || left > (sunkDown ? 13 : 7))) { Unsag(); return false; }
            if (!sunkDown) { sunkDown = true; if (opponent != null) EndFight(); }
            if (figure != null) figure.Sinks = true;
            resting = false;
            walker.Stop();
            Say(drinks ? "Drinking" : "Badly hurt");
            return true;
        }

        void Unsag()
        {
            if (!sunkDown) return;
            sunkDown = false;
            if (figure != null) figure.Sinks = false;
        }

        /// He has caught it.
        internal void Receive()
        {
            if (down) { Cure(); return; }
            if (figure == null || rides) { Life.Heal(Life.Full); Thank(Cue.Lifted, 0.8f); return; }
            drinksAt = Time.time + Raises;
            drinksTill = drinksAt + Sips;
            landsAt = 0;
            nextBlow = Mathf.Max(nextBlow, drinksTill);
            figure.Play(Gesture.Quaff);
        }

        /// The draught does its work while he drinks.
        void Drinks(float now)
        {
            if (drinksTill <= 0 || now < drinksAt) return;
            Life.Heal(Life.Full * 0.85f / Sips * Time.deltaTime);
            if (now < drinksTill) return;
            drinksTill = 0;
            Life.Heal(Life.Full);
            winded = 0;
            Unsag();
            Thank(Cue.Lifted, 0.5f);
        }

        /// The one who needs the commander most, near enough to throw him something. passed: those he has been asked about already, and until when.
        internal static Guard Worst(Vector3 from, float reach, Dictionary<Guard, float> passed)
        {
            Guard worst = null;
            float least = float.MaxValue, now = Time.time;
            for (int k = 0; k < 2; k++)
                foreach (var g in k == 0 ? Fallen : All)
                {
                    if (k == 1 && !g.Ailing || passed.TryGetValue(g, out float until) && now < until) continue;
                    if (k == 0 && now < g.fellAt + 1.6f) continue; // he has not even come to rest
                    float far = (g.Position - from).magnitude;
                    if (far > reach) continue;
                    float worth = k * 0.4f + g.Life.Share + far * 0.006f;
                    if (worth < least) { least = worth; worst = g; }
                }
            return worst;
        }
    }
}
