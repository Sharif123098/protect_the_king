using UnityEngine;

namespace ProtectTheKing
{
    /// The carriage while nobody travels: it stands there dark, its horses wait at a rail, its coachman on the ground. Before a journey the horses are led up and harnessed one after the other, he climbs on his bench, and the lamps are lit.
    public sealed partial class Cart
    {
        readonly bool[] loose = new bool[2];
        readonly float[] drawnIn = { 1, 1 }; // how far a horse has come into its place at the shafts
        readonly Vector3[] cameFrom = new Vector3[2];
        readonly Quaternion[] turnedFrom = new Quaternion[2];
        bool onFoot;
        float lit = 1, litTo = 1, droop, climbs = -1;
        Vector3 bench;

        /// This horse is not before the carriage now.
        public bool Loose(int horse) => loose[horse];
        internal Horse HorseOf(int horse) => horses[horse];
        internal Figure Coachman => coachman;
        /// Both horses are in their places, or the engine is under steam, and the coachman sits.
        internal bool Ready => Pulled && (Steams || drawnIn[0] >= 1 && drawnIn[1] >= 1) && !onFoot;
        internal bool Lit => litTo > 0;

        /// It stands in the yard, without horses and without light.
        internal void Rests()
        {
            for (int i = 0; i < 2; i++) { loose[i] = true; drawnIn[i] = 0; }
            lit = litTo = 0;
            droop = Steams ? 0 : 1;
            onFoot = true;
            climbs = -1;
            hot = hotter = 0;
            if (coachman == null) return;
            coachman.GetUp();
            coachman.transform.localPosition = new Vector3(-CartBody.Side - 0.75f, 0, 1.2f);
            coachman.transform.localRotation = Quaternion.Euler(0, 90, 0);
        }

        /// A horse is put somewhere, or led there.
        internal void HorseAt(int horse, Vector3 place, Quaternion turn) { if (loose[horse]) horses[horse].transform.SetPositionAndRotation(place, turn); }

        /// Where a horse stands before the carriage.
        internal Vector3 HorsePlace(int horse) => shafts.TransformPoint(new Vector3((horse * 2 - 1) * CartBody.Apart, 0, CartBody.HorseAhead - CartBody.Hitch));

        /// It steps between the shafts from where it is.
        internal void Harness(int horse)
        {
            if (!loose[horse]) return;
            loose[horse] = false;
            drawnIn[horse] = 0;
            cameFrom[horse] = horses[horse].transform.position;
            turnedFrom[horse] = horses[horse].transform.rotation;
            Sounds.Play(Noise.Scrape, HorsePlace(horse) + Vector3.up, 0.6f);
        }

        /// The coachman gets up on his bench.
        internal void ClimbUp() { if (onFoot && climbs < 0) { climbs = 0; bench = coachman != null ? coachman.transform.localPosition : Vector3.zero; } }
        internal void LightUp() { if (litTo > 0) return; litTo = 1; Sounds.Play(Noise.FireUp, lamp.transform.position, 0.5f); }

        /// Everything at once: ready for the road.
        internal void HarnessNow()
        {
            if (Steams) FireNow(); else for (int i = 0; i < 2; i++) { loose[i] = false; drawnIn[i] = 1; }
            lit = litTo = 1;
            droop = 0;
            onFoot = false;
            climbs = -1;
            if (coachman == null) return;
            coachman.Rest();
            coachman.LookAhead();
            coachman.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Engine.Seat(coachman);
        }

        /// Every frame, before the horses are placed.
        void Outfit(float dt)
        {
            lit = Mathf.MoveTowards(lit, litTo, dt * 0.8f);
            droop = Mathf.MoveTowards(droop, loose[0] && loose[1] && !Steams ? 1 : 0, dt * 0.9f);
            for (int i = 0; i < 2; i++) if (!loose[i] && drawnIn[i] < 1) drawnIn[i] = Mathf.Min(1, drawnIn[i] + dt / 3.2f);
            if (climbs < 0 || coachman == null) return;
            climbs += dt / (Steams ? 4.5f : 2.6f);
            // To the front wheel, up over it, and round onto the bench.
            var man = coachman.transform;
            Vector3 foot = new Vector3(-CartBody.Side - 0.45f, 0, CartBody.CoachSeat.z + 0.35f), up = new Vector3(CartBody.CoachSeat.x - 0.1f, CartBody.Floor, CartBody.CoachSeat.z + 0.42f);
            if (Steams) ClimbCab(man, dt);
            else if (climbs < 0.5f) { man.localPosition = Vector3.Lerp(bench, foot, climbs * 2); Vector3 way = foot - bench; if (way.sqrMagnitude > 0.05f) man.localRotation = Quaternion.Slerp(man.localRotation, Quaternion.LookRotation(way), 1 - Mathf.Exp(-9 * dt)); }
            else { float k = Mathf.Clamp01(climbs * 2 - 1); man.localPosition = Vector3.Lerp(foot, up, k) + Vector3.up * (0.2f * Mathf.Sin(k * Mathf.PI)); man.localRotation = Quaternion.Slerp(man.localRotation, Quaternion.Euler(0, k < 0.6f ? 70 : 0, 0), 1 - Mathf.Exp(-7 * dt)); }
            if (climbs < 1) return;
            climbs = -1;
            onFoot = false;
            man.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            coachman.LookAhead();
            Engine.Seat(coachman);
            Sounds.Play(Noise.CartRoll, transform.position + Vector3.up, 0.4f);
        }

        /// True when that horse does not stand there yet: it is somewhere else, or on its last steps.
        bool Elsewhere(int horse, Vector3 at, Quaternion turned)
        {
            if (loose[horse]) return true;
            if (drawnIn[horse] >= 1) return false;
            float k = Mathf.SmoothStep(0, 1, drawnIn[horse]);
            horses[horse].transform.SetPositionAndRotation(Vector3.Lerp(cameFrom[horse], at, k), Quaternion.Slerp(turnedFrom[horse], turned, k));
            return true;
        }
    }
}
