using UnityEngine;

namespace ProtectTheKing
{
    /// What the player has fixed to the carriage does its work: wheels and springs, blades on the hubs, a crossbow, a bell, a healer's chest. The numbers stand in Goods, CartFittings shows how it looks.
    public sealed partial class Cart
    {
        internal const float LampReach = 12, BoltEvery = 7, BoltReach = 28, BellReach = 16; // metres and seconds
        const float BiteEvery = 0.9f, Near = 9, BoltSpeed = 52;

        float burns = 4, firm, shakes = 1, swift = 1, even, nextBite, nextMend, nextBolt, nextLook, nextRing, toll;
        int tolls;
        bool told;
        Goods hubs, roof, aboard;
        CartFittings fittings;
        internal static int Cuts, Bolts, Mended; // for tests
        Threat aimsAt;

        /// Takes over what is worn now.
        void Fit()
        {
            fittings = CartFittings.On(body);
            fittings.Dress();
            Choose();
            Goods wheel = Purse.Worn(Shelf.Wheels), spring = Purse.Worn(Shelf.Springs);
            hubs = Purse.Worn(Shelf.Hubs); roof = Purse.Worn(Shelf.Roof); aboard = Purse.Worn(Shelf.Aboard);
            firm = wheel.Firm;
            shakes = wheel.Shakes * spring.Shakes;
            swift = wheel.Swift;
            even = spring.Even;
            aimsAt = null;
        }

        /// How fast it rolls on ground that leaves this share of its speed. Springs help, and an engine, which does not get tired on a hill.
        internal float Rolls(float ground) => swift * (ground < 1 ? Mathf.Lerp(ground, 1, 1 - (1 - even) * (1 - pull.Climbs)) : ground);

        /// How long a man at this place needs for a blow, as a share of the usual: the colours on the roof make him braver.
        internal static float Cheers(Vector3 at) => Instance == null || Instance.roof == null || Instance.roof.Heart == 0 || !Instance.Carries || (at - Instance.transform.position).sqrMagnitude > 12 * 12 ? 1 : 1 / (1 + Instance.roof.Heart);

        /// Every frame.
        void Work(float dt)
        {
            if (hubs == null || !Carries || Journey.Over) return;
            float now = Time.time;
            if (hubs.Bite > 0 && now >= nextBite) { nextBite = now + BiteEvery; Cut(); }
            if (aboard.Mend > 0 && now >= nextMend) { nextMend = now + 1; Mend(); }
            if (aboard.Rings) Bell(now);
            if (roof.Bolt > 0) Crossbow(now, dt);
        }

        /// Whoever claws at the walls or holds a wheel stands among the blades.
        void Cut()
        {
            float bite = hubs.Bite * (speed > 0.6f ? hubs.Rolling : 1);
            Vector3 here = transform.position;
            for (int i = Threat.All.Count - 1; i >= 0; i--)
            {
                var t = Threat.All[i];
                Vector3 off = t.Position - here;
                if (!t.ScaresKing || t.Hidden || off.sqrMagnitude > 30 || Mathf.Abs(off.y) > 1.6f || Off(transform, t.Position, CartBody.Side, CartBody.Rear - 0.9f, CartBody.Front + 0.8f) > 1 + t.Girth * 0.5f) continue;
                Vector3 local = transform.InverseTransformPoint(t.Position), wheel = transform.TransformPoint(new Vector3(local.x > 0 ? CartBody.Half : -CartBody.Half, 0.6f, local.z > 0 ? CartBody.Front : CartBody.Rear));
                t.TakeHit(bite, wheel);
                Cuts++;
                Sounds.Play(Noise.Slash, wheel, 0.6f);
            }
        }

        /// The healer's chest is open to everybody who walks beside it while nothing happens.
        void Mend()
        {
            if (Guard.Danger) return;
            Vector3 here = transform.position;
            for (int i = Life.All.Count - 1; i >= 0; i--)
            {
                var one = Life.All[i];
                if (one.Who != Who.King && one.Standing && one.Share < 1 && (one.Position - here).sqrMagnitude < Near * Near) { one.Heal(one.Full * aboard.Mend); Mended++; }
            }
        }

        /// Three strokes when danger comes near, and again now and then while it lasts.
        void Bell(float now)
        {
            if (tolls > 0 && now >= toll) { tolls--; toll = now + 0.42f; Sounds.Play(Noise.Bell, body.TransformPoint(CartFittings.BellAt), 1.6f); }
            if (!Guard.Danger) { told = false; return; }
            if (now < nextRing || Threat.Nearest(transform.position, 34, true) == null) return;
            nextRing = now + Random.Range(15f, 22f);
            tolls = 3;
            toll = now;
            if (!told) { told = true; Guard.Wake(); }
            for (int i = Creature.All.Count - 1; i >= 0; i--) { var one = Creature.All[i]; if ((one.Position - transform.position).sqrMagnitude < BellReach * BellReach) one.Startle(transform.position); }
        }

        /// It turns to the nearest attacker that nobody of ours stands before, and shoots when it points at him.
        void Crossbow(float now, float dt)
        {
            var bow = fittings.Bow;
            if (bow == null) return;
            if (now >= nextLook) { nextLook = now + 0.5f; aimsAt = Guard.Danger && !onFoot ? Target(bow.position) : null; }
            bool aims = aimsAt != null && aimsAt.Alive;
            Vector3 at = aims ? aimsAt.Position + Vector3.up * Mathf.Clamp(aimsAt.Girth * 1.6f, 0.45f, 1.4f) : default, from = bow.position;
            var to = aims ? Quaternion.LookRotation(at - from, body.up) : body.rotation;
            bow.rotation = Quaternion.RotateTowards(bow.rotation, to, 75 * dt);
            if (!aims || now < nextBolt || Quaternion.Angle(bow.rotation, to) > 4 || Volley.Instance == null) return;
            nextBolt = now + BoltEvery * Random.Range(0.85f, 1.15f);
            Volley.Instance.Bolt(from + bow.forward * 0.6f, Volley.Aim(from, at + Random.insideUnitSphere * 0.25f, BoltSpeed), roof.Bolt);
            Bolts++;
            bow.rotation *= Quaternion.Euler(-9, 0, 0); // it kicks
        }

        Threat Target(Vector3 from)
        {
            Threat best = null;
            float least = BoltReach * BoltReach;
            foreach (var t in Threat.All)
            {
                if (!t.ScaresKing || t.Hidden) continue;
                Vector3 way = t.Position - from, local = transform.InverseTransformDirection(way);
                float far = way.sqrMagnitude;
                if (far >= least || far < 9 || Mathf.Abs(Mathf.Atan2(local.x, local.z)) > 2 || !FreeLine(from, t.Position)) continue; // not over its own roof
                least = far;
                best = t;
            }
            return best;
        }

        /// From up there it shoots over the heads of the men: only those whom the bolt would meet lower than their hats are in the way.
        static bool FreeLine(Vector3 from, Vector3 to)
        {
            Vector3 way = Walker.Flat(to - from);
            float far = way.magnitude;
            if (far < 1) return false;
            way /= far;
            foreach (var one in Life.All)
            {
                if (one.Who == Who.King) continue;
                Vector3 off = Walker.Flat(one.Position - from);
                float along = Vector3.Dot(off, way);
                if (along > 0 && along < far + 0.4f && (off - way * along).sqrMagnitude < 0.3f && Mathf.Lerp(from.y, to.y + 0.6f, along / far) < one.Position.y + 1.95f) return false;
            }
            return true;
        }

        /// For tests.
        internal string TellMods() => "cuts " + Cuts + ", bolts " + Bolts + ", mended " + Mended + ", firm " + firm + ", shakes " + shakes + ", swift " + swift + ", even " + even + ", lamp " + lamp.intensity.ToString("0.0") + " over " + lamp.range.ToString("0.0") + " m, speed " + speed.ToString("0.00") + ", bite " + (hubs != null ? hubs.Bite : 0) + ", aims at " + (aimsAt != null ? aimsAt.name + " " + (aimsAt.Position - transform.position).magnitude.ToString("0") + " m" : "nobody") + ", next bolt in " + (nextBolt - Time.time).ToString("0.0");
    }
}
