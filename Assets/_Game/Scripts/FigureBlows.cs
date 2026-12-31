using UnityEngine;

namespace ProtectTheKing
{
    /// Blows, parries and weariness that are made up anew each time out of what is really there: where the enemy stands, how tall it is, from which side the blade comes and how strong the man still is.
    sealed partial class FigureMotion
    {
        /// One way to swing: wound up, swung through, and what the body does with it.
        readonly struct Key
        {
            public readonly float plane, turn, bow;
            public readonly Arm wind, on;
            public Key(float plane, Arm wind, Arm on, float turn, float bow) { this.plane = plane; this.wind = wind; this.on = on; this.turn = turn; this.bow = bow; }
        }

        // From the left (-90) over his head (0) to the right (90) and up from below (140). Whatever lies between is mixed from its neighbours.
        static readonly Key[] blades =
        {
            new Key(-90, new Arm(-0.18f, 0.18f, 0.22f, 0.8f, -0.4f, 0.5f, -0.88f, 0.4f, -0.2f), new Arm(0.48f, 0.03f, 0.2f, 0.8f, -0.7f, -0.4f, 0.98f, 0, -0.08f), 42, 6),
            new Key(-42, new Arm(-0.12f, 0.42f, 0.12f, 0.9f, 0, 0.4f, -0.55f, 0.7f, -0.45f), new Arm(0.38f, -0.3f, 0.3f, 0.8f, -0.6f, -0.5f, 0.75f, -0.6f, 0.3f), 32, 12),
            new Key(5, new Arm(0.21f, 0.5f, -0.02f, 1, 0.2f, 0.2f, 0.1f, 0.6f, -0.8f), new Arm(-0.08f, -0.28f, 0.42f, 0.8f, -0.8f, -0.2f, -0.12f, -0.75f, 0.65f), -26, 15),
            new Key(48, new Arm(0.4f, 0.4f, -0.08f, 1, 0, -0.2f, 0.45f, 0.75f, -0.6f), new Arm(-0.2f, -0.24f, 0.36f, 0.7f, -0.8f, 0, -0.6f, -0.6f, 0.45f), -38, 12),
            new Key(90, new Arm(0.48f, 0.22f, -0.14f, 1, -0.2f, -0.6f, 0.7f, 0.5f, -0.5f), new Arm(-0.25f, -0.1f, 0.32f, 0.6f, -0.8f, 0.2f, -0.98f, -0.2f, 0.15f), -46, 6),
            new Key(140, new Arm(0.42f, -0.4f, -0.08f, 0.9f, 0, -0.8f, 0.5f, -0.75f, -0.25f), new Arm(-0.17f, 0.38f, 0.32f, 0.7f, -0.4f, 0.3f, -0.45f, 0.88f, 0.1f), -38, -3)
        };
        // Spear and halberd: chopped down, or swung round like a staff.
        static readonly Key[] poles =
        {
            new Key(5, new Arm(0.2f, 0.36f, 0.04f, 1, 0.1f, 0, 0.12f, 0.85f, -0.45f), new Arm(0.06f, -0.2f, 0.3f, 0.9f, -0.7f, -0.3f, -0.08f, -0.35f, 1), -24, 14),
            new Key(90, new Arm(0.4f, 0.08f, -0.05f, 1, -0.2f, -0.6f, 0.88f, 0.19f, 0.25f), new Arm(-0.05f, -0.02f, 0.31f, 0.8f, -0.8f, 0, -0.85f, -0.07f, 0.5f), -48, 5)
        };
        static readonly Arm meets = new Arm(0.1f, 0.09f, 0.54f, 0.8f, -0.8f, 0, 0, 0.1f, 1);

        bool cuts, stabs, fakes, wards;
        int met; // 1: the blade has met something, -1: only air
        float plane, tBack, tLands, tOut, force = 1, joltHard = 1, worn, wardLift, wardSide;
        Vector3 cutAt, wardAt, wardWay = Vector3.forward;
        Spring wardPush;

        /// 0 to 1: out of breath or badly hurt. Everything gets lower, slower and heavier.
        public float Worn;
        /// 0 to 1: how much he guards the place where it hurts.
        public float Hurts;
        /// 0 to 1: down on one knee, for as long as it is set.
        public float Kneels;
        /// He holds his side while he kneels.
        public bool Holds;
        float kneels;

        /// Winds up for a blow at a place in the world. plane: from which side it comes, see above; stab: straight at it, plane is then how high he holds it, 0 to 1. lands: seconds until it is there. strong: 1 is usual. fake: he does not mean it.
        public void Strike(Vector3 at, float plane, bool stab, float lands, float strong, bool fake)
        {
            tLands = lands;
            tBack = lands * Next(0.5f, 0.6f);
            tOut = lands + Next(0.16f, 0.24f) * (1 + 0.5f * worn);
            Begin((int)Gesture.Attack, fake ? lands + Next(0.25f, 0.45f) : tOut + Next(0.32f, 0.55f) * (1 + 0.5f * worn));
            cuts = true;
            stabs = stab; fakes = fake; this.plane = plane; force = strong;
            cutAt = at;
            met = 0;
        }

        /// The enemy moves while the blade is on its way.
        public void Aim(Vector3 at) { if (cuts && actTime < tLands) cutAt = Vector3.Lerp(cutAt, at, 0.35f); }

        /// The blow has gone through the air.
        public void Miss() => met = -1;

        /// Raises shield or weapon against a blow that comes from a place in the world. Called every frame it follows the claw.
        public void Ward(Vector3 from, bool begins, float seconds)
        {
            wardAt = from;
            if (!begins) return;
            Begin((int)Gesture.Block, seconds);
            wards = true;
            wardWay = WardWay();
        }

        /// The blow is there: it drives shield and arm back, and him with them.
        public void Meet(float strong) { wardPush.speed += 3.2f * strong; actTime = Mathf.Max(actTime, 0.14f); }

        public void Flinch() => Begin((int)Gesture.Hit, 0.36f + 0.3f * Mathf.Min(1.5f, joltHard));

        Vector3 WardWay()
        {
            Vector3 d = ToBody(wardAt - last) - (chest.sqrMagnitude > 0.1f ? chest : new Vector3(0, 1.2f, 0));
            d.z = Mathf.Max(d.z, 0.25f);
            return d.normalized;
        }

        void Fighting(float dt)
        {
            worn = Mathf.Lerp(worn, Worn, Follow(1.6f, dt));
            kneels = Mathf.MoveTowards(kneels, fallen > 0 ? 0 : Kneels * (1 - moving), dt * (Kneels > kneels ? 1.5f : 1.2f));
            wardPush.Pull(0, 110, 13, dt);
            if (act == (int)Gesture.Block && wards) wardWay = Vector3.Slerp(wardWay, WardWay(), Follow(13, dt)).normalized;
            else { wardLift = Mathf.MoveTowards(wardLift, 0, dt * 3); wardSide = Mathf.MoveTowards(wardSide, 0, dt * 3); }
        }

        /// The length along the weapon that should meet the enemy.
        float Edge => halberd ? 1.8f : outer ? 1.36f : axeman ? 0.52f : scout || torch ? 0.4f : 0.6f;

        void Cut(ref Pose p, float t, float l)
        {
            Vector3 to = ToBody(cutAt - last), shoulderAt = chest.sqrMagnitude > 0.1f ? chest + chestTurn * new Vector3(shoulder, 0.2f, 0) : new Vector3(shoulder, 1.42f, 0);
            to.z = Mathf.Max(to.z, 0.35f);
            float low = Mathf.Clamp01((0.95f - to.y) / 0.7f), around = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -35, 35);

            Arm wind, on;
            float turn, bow, side = plane * Rad;
            if (stabs)
            {
                float high = Mathf.Lerp(-0.26f, 0.36f, plane);
                wind = new Arm(0.29f, high, -0.2f, 0.9f, 0.15f, -0.7f);
                Vector3 straight = to - (shoulderAt + new Vector3(0.08f, high - 0.2f, -0.2f));
                wind.aim = straight.normalized;
                on = wind; on.hand = new Vector3(0.14f, high * 0.5f, 0.3f);
                turn = -36; bow = 6 + 8 * plane;
            }
            else
            {
                var keys = outer || halberd ? poles : blades;
                int i = 1;
                while (i < keys.Length - 1 && plane > keys[i].plane) i++;
                ref readonly var a = ref keys[i - 1]; ref readonly var b = ref keys[i];
                float mix = Mathf.InverseLerp(a.plane, b.plane, plane);
                wind = Arm3(a.wind, b.wind, mix); on = Arm3(a.on, b.on, mix);
                turn = Mathf.Lerp(a.turn, b.turn, mix); bow = Mathf.Lerp(a.bow, b.bow, mix);
            }
            float heavy = Mathf.Lerp(0.75f, 1.2f, force * 0.5f);
            turn *= heavy;

            // Where the hand must be so that the edge lies on the mark in the moment it lands.
            Vector3 way = (to - shoulderAt).normalized;
            float far = (to - shoulderAt).magnitude, edge = Mathf.Clamp(far - 0.42f, 0.12f, Edge);
            Vector3 along = stabs ? way : (way + new Vector3(Mathf.Sin(side), Mathf.Cos(side), 0) * 0.28f).normalized, hand = to - along * edge, reach = hand - shoulderAt;
            hand = shoulderAt + reach.normalized * Mathf.Clamp(reach.magnitude, 0.28f, 0.59f);

            float back = Ease(0, tBack, t), blow = Mathf.Clamp01((t - tBack) / (tLands - tBack)), through = Ease(tLands, tOut, t), home = Ease(fakes ? tLands * 0.8f : tOut + 0.02f, l, t);
            float lead = Ease(tBack * 0.7f, tLands * 0.93f, t), exact = blow * blow * (3 - 2 * blow) * (1 - Ease(tLands, tLands + 0.12f, t));
            if (fakes) { float half = Ease(tBack, tLands * 0.75f, t) * (1 - Ease(tLands * 0.8f, tLands * 1.15f, t)); blow = 0.4f * half; lead *= 0.45f; exact = 0; through = 0; }
            else blow = blow * blow * (1.7f - 0.7f * blow); // fastest where it lands
            // What it has met holds the blade up; through the air it swings far out and pulls him along.
            float swung = met > 0 ? 0.42f : met < 0 ? 1.12f : 0.85f, k = back * (1 - home), after = 0.3f * through * swung;
            var arm = t < tLands || fakes ? Arm3(wind, meets, blow) : Arm3(meets, on, through * swung);
            if (biteAt > clock - 0.16f && bite <= 0) arm.hand.z += Mathf.Sin((clock - biteAt) * 60) * 0.012f;
            p.right.To(arm, k);
            if (k * exact > p.touching) { p.touch = hand; p.touchAim = along; p.touching = k * exact; }

            bow += 20 * low;
            float missed = met < 0 ? through * (1 - home) : 0;
            p.spine += new Vector3(Mathf.Lerp(-6 * heavy, bow, lead) + bow * 0.4f * after + 9 * missed, Mathf.Lerp(-turn * 0.6f, turn * 0.62f, lead) + turn * after + around * 0.45f, turn * 0.09f * lead) * k;
            p.neck += new Vector3(-8 * low * lead, Mathf.Lerp(turn * 0.35f, -turn * 0.35f, lead), 0) * k; // his eyes stay on it
            p.shift.z += (Mathf.Lerp(-0.07f, 0.12f, lead) * heavy + 0.09f * missed) * k;
            p.drop += (0.03f + 0.06f * lead + 0.15f * low * lead + 0.04f * worn) * k;
            p.split += (Mathf.Lerp(0.08f, 0.22f, Ease(tBack * 0.8f, tLands * 0.85f, t)) + 0.1f * low * lead) * k;
            p.heel = Mathf.Max(p.heel, 0.3f * lead * k * (1 - moving));
            if (shielded) p.left.To(new Arm(-0.2f - 0.07f * lead, 0.02f - 0.04f * lead, Mathf.Lerp(0.36f, 0.16f, lead), -1, -0.5f, -0.3f), k * 0.85f);
            else if (!bearer && !(gunner || axeman || halberd || archer || rider)) p.left.To(new Arm(Mathf.Lerp(-0.14f, -0.36f, lead), 0.02f, Mathf.Lerp(0.34f, -0.02f, lead), -1, -0.4f, -0.4f), k * 0.8f * (1 - Hurts)); // the other arm keeps the balance
        }

        /// Shield or weapon stands in the way of the real blow, and gives way as hard as it is struck.
        void Warding(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.12f, t) * (1 - Ease(l - 0.3f, l, t)), push = Mathf.Clamp(wardPush.at, -0.05f, 0.3f);
            Vector3 d = wardWay;
            wardLift = k * Mathf.Max(0, d.y) * 0.9f; wardSide = k * d.x * 0.7f;
            if (shielded) { p.left.To(new Arm { hand = new Vector3(-0.08f + 0.24f * d.x, 0.04f + 0.34f * d.y, 0.39f - 0.06f * Mathf.Abs(d.x)) - d * push, elbow = new Vector3(-1, -0.6f, 0) }, k); p.shield = Mathf.Lerp(p.shield, 1, k); }
            else
            {
                float flat = Mathf.Clamp01(d.y * 1.8f); // against a blow from above the weapon lies across, against one from the side it stands
                p.right.To(new Arm { hand = new Vector3(0.12f + 0.2f * d.x, 0.08f + 0.28f * d.y, 0.4f) - d * (push * 1.2f), elbow = new Vector3(1, -0.6f, 0), aim = Vector3.Slerp(new Vector3(0.25f * d.x - 0.1f, 1, 0.12f), new Vector3(-0.95f, 0.3f, 0.15f), flat) }, k);
            }
            p.drop += (0.05f + 0.08f * Mathf.Max(0, d.y) + 0.45f * Mathf.Max(0, push)) * k;
            p.spine += new Vector3(6 - 75 * push, 12 + 18 * d.x, -8 * d.x * push * 5) * k;
            p.neck.x += 30 * push * k;
            p.shift += new Vector3(-0.2f * d.x * push, 0, -0.4f * push);
            p.split += (0.1f + 0.4f * Mathf.Max(0, push)) * k;
        }

        /// What a long fight and his wounds make of the way he stands.
        void Wear(ref Pose p)
        {
            if (worn > 0.02f && !sits)
            {
                float gasp = Mathf.Sin(clock * (2.3f + 2.2f * worn) + seed) * worn;
                p.spine.x += 8 * worn + 1.8f * gasp;
                p.neck.x += 7 * worn * (1 - wary * 0.6f);
                p.shrug += 0.014f * gasp;
                p.drop += 0.025f * worn;
                p.right.hand += new Vector3(0.01f, -0.06f + 0.012f * gasp, -0.02f) * worn;
                p.left.hand += new Vector3(-0.01f, -0.05f + 0.012f * gasp, -0.02f) * worn;
            }
            if (Hurts > 0.02f && !sits)
            {
                float lean = (bad * 2 - 1) * 6 * Hurts;
                p.spine += new Vector3(5 * Hurts, 0, -lean);
                if (shielded) p.left.hand += new Vector3(0.05f, -0.09f, -0.09f) * Hurts;
                else if (!bearer && !archer && !(gunner || axeman || halberd)) p.left.To(new Arm(0.05f, -0.17f, 0.19f, -1, -0.4f, 0.1f), 0.92f * Hurts * (1 - 0.5f * run));
            }
            if (kneels <= 0) return;
            float k = Ease(0, 1, kneels);
            p.drop = Mathf.Lerp(p.drop, 0.43f, k);
            p.split = Mathf.Lerp(p.split, 0.34f, Ease(0, 0.4f, kneels));
            p.heel = Mathf.Max(p.heel, k);
            p.spine.x = Mathf.Lerp(p.spine.x, 21 + 3 * Mathf.Sin(clock * 2.6f), k);
            p.neck.x += 10 * k;
            if (outer) p.right.To(new Arm(0.3f, 0.06f, 0.24f, 0.9f, -0.5f, -0.4f, 0, 1, 0.05f), k); // leans on his spear
            else if (!Holds) { p.touch = new Vector3(0.17f, 0.1f, 0.44f); p.touchAim = new Vector3(0, 0.15f, 1); p.touching = Mathf.Max(p.touching, k); }
            if (Holds && !shielded && !bearer) p.left.To(new Arm(0.05f, -0.19f, 0.18f, -1, -0.4f, 0.1f), k);
        }

        internal bool DrinksRight => bearer;

        /// Reaches out for the flask, sets it to his lips, head back, three deep draughts, and wipes his mouth.
        void Quaff(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.2f, t) * (1 - Ease(l - 0.35f, l, t)), up = Ease(0.25f, 0.6f, t) * (1 - Ease(l - 0.7f, l - 0.35f, t)), gulp = up * Mathf.Max(0, Mathf.Sin((t - 0.6f) * 7.5f)), side = DrinksRight ? 1 : -1;
            var arm = Arm3(new Arm(0.16f * side, 0.06f, 0.4f, side, -0.6f, 0, 0, 1, 0.15f), new Arm(0.035f * side, 0.33f, 0.235f, side, -0.25f, 0.25f, 0.02f * side, 0.35f + 0.12f * gulp, -1), up);
            if (DrinksRight) p.right.To(arm, k); else { p.left.To(arm, k); p.shield *= 1 - 0.6f * k; }
            p.neck.x -= (24 + 5 * gulp) * up;
            p.spine.x -= 7 * up;
            p.shrug += 0.012f * gulp;
            p.look = new Vector2(0, -4); p.looking = Mathf.Max(p.looking, up);
        }
    }
}
