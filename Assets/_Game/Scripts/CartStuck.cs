using UnityEngine;

namespace ProtectTheKing
{
    /// A wheel sits deep between roots. The men come, each to a place of his own with something to take hold of, and heave together to a call; the commander may lay his own hands on the wood.
    public sealed partial class Cart
    {
        struct Place
        {
            public Vector3 stand, left, right; // on the carriage: where he stands and what his hands hold
            public float turn;
            public Labour kind;
            public Place(Labour kind, float turn, Vector3 stand, Vector3 left, Vector3 right) { this.kind = kind; this.turn = turn; this.stand = stand; this.left = left; this.right = right; }
        }

        const float RearRail = -2.69f, Rim = CartBody.Half + 0.075f;
        /// Behind it at the posts of the balcony, beside the steps at the corner, and at both rear wheels.
        static readonly Place[] places =
        {
            new Place(Labour.Push, 0, new Vector3(-0.225f, 0, RearRail - 0.74f), new Vector3(-0.36f, 1.32f, RearRail), new Vector3(-0.09f, 1.29f, RearRail)),
            new Place(Labour.Wheel, -90, new Vector3(Rim + 0.5f, 0, -1.78f), new Vector3(Rim, 0.86f, -2.21f), new Vector3(Rim, 1.15f, -1.57f)),
            new Place(Labour.Push, 0, new Vector3(1.02f, 0, RearRail - 0.72f), new Vector3(0.83f, 1.14f, RearRail), new Vector3(0.9f, 1.38f, RearRail)),
            new Place(Labour.Wheel, 90, new Vector3(-Rim - 0.5f, 0, -1.78f), new Vector3(-Rim, 1.15f, -1.57f), new Vector3(-Rim, 0.86f, -2.21f)),
            new Place(Labour.Push, 0, new Vector3(-0.81f, 0, RearRail - 0.75f), new Vector3(-0.9f, 1.24f, RearRail), new Vector3(-0.63f, 1.2f, RearRail))
        };

        readonly Guard[] heavers = new Guard[5];
        float heaveAt, surge, sunk, musterAt, force;
        int calls, sunkSide = 1, atWork;
        string push;

        /// The common beat of all who push.
        internal float HeaveBeat => heaveAt;
        internal int PlaceOf(Guard man) { for (int i = 0; i < heavers.Length; i++) if (heavers[i] == man) return i; return -1; }
        internal Labour WorkAt(int place, out Vector3 left, out Vector3 right) { left = places[place].left; right = places[place].right; return places[place].kind; }
        internal Vector3 StandAt(int place, out Vector3 way)
        {
            way = Quaternion.Euler(0, places[place].turn, 0) * Vector3.forward;
            way = transform.TransformDirection(way);
            return transform.TransformPoint(places[place].stand);
        }

        void BeginHeaving()
        {
            heaveAt = surge = force = 0;
            calls = -1;
            musterAt = Time.time + Random.Range(0.8f, 1.6f); // they look at it first
            sunkSide = Random.value < 0.5f ? -1 : 1;
        }

        /// Every 0.4 s: who comes, and who lets go.
        void Muster(float now)
        {
            if (now < musterAt) return;
            musterAt = now + 0.4f;
            Vector3 mine = player != null ? player.position : Vector3.one * 9999;
            for (int i = 0; i < heavers.Length; i++)
            {
                Vector3 stand = StandAt(i, out _);
                bool taken = !Seated && Walker.Flat(mine - stand).sqrMagnitude < 0.22f; // the commander's own place
                if (heavers[i] != null && (taken || !heavers[i].CanHeave || heavers[i].Lost)) { heavers[i].LetGo(); heavers[i] = null; }
                if (heavers[i] == null && !taken && !Guard.Alarmed) heavers[i] = Guard.ForHeaving(this, stand);
            }
        }

        void Dismiss() { for (int i = 0; i < heavers.Length; i++) if (heavers[i] != null) { heavers[i].LetGo(); heavers[i] = null; } atWork = 0; }

        void Loosen(float dt)
        {
            if (gripped)
            {
                if (!Carries) { Ungrab(); return; }
                if (Random.value < dt * 2) joltSpeed += Random.Range(-14f, 14f);
                return;
            }
            float now = Time.time;
            Muster(now);
            heaveAt += dt * 0.4f;
            float c = heaveAt - Mathf.Floor(heaveAt), strong = Rise(0.02f, 0.3f, c) * (1 - Rise(0.52f, 0.92f, c));
            atWork = 0;
            for (int i = 0; i < heavers.Length; i++) if (heavers[i] != null && heavers[i].Heaves(this, i, dt)) atWork++;
            bool helps = CanPush && Prompts.Offer(push ??= Controls.TellHold(Act.Use, "push the carriage free"), Mathf.Clamp01(Freed), 3) && Controls.Held(Act.Use);
            if (helps) LayHands(dt);
            float men = atWork + (helps ? 3 : 0);
            force = Mathf.MoveTowards(force, Mathf.Min(1, men / 6), dt * 1.5f);
            if (Freed < 1) Freed += dt * (0.35f + 1.5f * strong) * ((Guard.Alarmed ? 0 : atWork > 0 ? 0.012f + 0.0092f * atWork : 0.012f) + (helps ? 0.08f : 0));
            // It gives a little with every heave, each time a little more, and falls back.
            surge = Mathf.Lerp(surge, strong * force * (0.035f + 0.1f * Mathf.Clamp01(Freed)), 1 - Mathf.Exp(-9 * dt));
            sunk = Mathf.MoveTowards(sunk, 1 - 0.55f * strong * force * (0.3f + 0.7f * Mathf.Clamp01(Freed)), dt * 3);
            int call = Mathf.FloorToInt(heaveAt - 0.12f);
            if (call != calls && men > 0)
            {
                calls = call;
                Guard caller = null;
                foreach (var one in heavers) if (one != null && (caller == null || Random.value < 0.35f)) caller = one;
                if (caller != null && atWork > 1) Sounds.Play(call % 3 == 0 ? Noise.ManShout : Noise.ManTalk, caller.Position + Vector3.up * 1.6f, 0.32f);
                Sounds.Play(Noise.CartRoll, transform.TransformPoint(new Vector3(sunkSide, 0.6f, CartBody.Rear)), 0.4f + 0.7f * force);
                joltSpeed += Random.Range(4f, 9f) * (call % 2 == 0 ? 1 : -1) * force;
                if (Seated) Feel.Shake(0.12f * force);
            }
            if (Carries && (Freed < 1 || strong < 0.9f && men > 0)) return;
            Stuck = CanPush = false;
            Dismiss();
            king.Hinder(null);
            joltSpeed += 26 * sunkSide;
            Sounds.Play(Noise.CartRoll, transform.position, 1.5f);
            Sounds.Play(Noise.WoodHit, transform.TransformPoint(new Vector3(sunkSide, 0.4f, CartBody.Rear)), 0.8f);
            if (!Ambushes.KingAway) CommandScreen.Say("The carriage is free again"); // there are worse things then
            if (helps) { Feel.Shake(0.2f); Renown.Earn(10, "Lent a hand"); }
        }

        static float Rise(float from, float to, float t) { t = Mathf.Clamp01((t - from) / (to - from)); return t * t * (3 - 2 * t); }

        /// Free again it climbs out of the hole.
        void Settle(float dt) { if (surge != 0 || sunk != 0) { surge = Mathf.MoveTowards(surge, 0, dt * 0.2f); sunk = Mathf.MoveTowards(sunk, 0, dt * 1.8f); } }
        Quaternion Tilted => Quaternion.Euler(-1.3f * sunk, 0, -2.3f * sunkSide * sunk);

        // ---- The commander's hands

        /// Where his hands would lie, from where he stands. towards: level, into the wood.
        bool Holds(out Vector3 left, out Vector3 right, out Vector3 stand, out Vector3 towards)
        {
            Vector3 at = transform.InverseTransformPoint(player.position + Vector3.down), l, r, way;
            if (at.z < CartBody.Tail + 0.45f && Mathf.Abs(at.x) < 1.35f)
            {
                way = Vector3.forward;
                if (at.x > 0.45f) { l = new Vector3(0.83f, 1.42f, RearRail); r = new Vector3(0.89f, 1.58f, RearRail); }
                else { float post = -0.9f + 0.27f * Mathf.Clamp(Mathf.Round((at.x + 0.9f) / 0.27f - 0.5f), 0, 2); l = new Vector3(post, 1.55f, RearRail); r = new Vector3(post + 0.27f, 1.53f, RearRail); }
            }
            else
            {
                float side = at.x < 0 ? -1 : 1, x, y, z, wide = 0.19f;
                if (at.z < -1.2f) { x = CartBody.Half + 0.02f; y = CartBody.RearWheel * 2 - 0.02f; z = Mathf.Clamp(at.z, -1.85f, -1.6f); wide = 0.15f; }
                else if (at.z > 1.45f) { x = CartBody.Half + 0.05f; y = CartBody.FrontWheel * 2 + 0.14f; z = Mathf.Clamp(at.z, 1.55f, 1.95f); }
                else { x = 1.03f; y = 1.54f; z = Mathf.Clamp(at.z, -0.98f, 0.94f); }
                way = new Vector3(-side, 0, 0);
                l = new Vector3(side * x, y, z - side * -wide * -1); r = new Vector3(side * x, y, z + side * -wide * -1);
            }
            Vector3 middle = (l + r) * 0.5f;
            left = body.TransformPoint(l); right = body.TransformPoint(r);
            stand = transform.TransformPoint(new Vector3(middle.x, 0, middle.z) - way * 0.5f);
            towards = transform.TransformDirection(way);
            return Vector3.Dot(Walker.Flat(eye.forward).normalized, towards) > 0.3f;
        }

        /// He steps close, braces himself and pushes with them.
        void LayHands(float dt)
        {
            if (!Holds(out var left, out var right, out var stand, out var towards)) return;
            WorkHands.Show(Labour.Push, left, right, 0.7f + 0.3f * Mathf.Clamp01(Freed), heaveAt);
            Vector3 step = Walker.Flat(stand - player.position);
            if (walks != null && walks.enabled && step.sqrMagnitude < 4) walks.Move(Vector3.ClampMagnitude(step * 4, 1.1f) * dt);
            float off = Vector3.SignedAngle(Walker.Flat(player.forward), towards, Vector3.up);
            if (Mathf.Abs(off) > 14) player.Rotate(0, Mathf.Clamp(off, -1, 1) * 55 * dt, 0);
            closeUntil = Time.time + 0.4f;
        }
        float closeUntil;

        /// For test plays: puts the commander at a place of the carriage, facing it.
        internal void PutBeside(float x, float z)
        {
            Vector3 at = transform.TransformPoint(new Vector3(x, 0, z)), to = transform.TransformDirection(z < CartBody.Tail ? Vector3.forward : new Vector3(-Mathf.Sign(x), 0, 0));
            if (Creature.OnGround(at, 3, out var ground)) at = ground;
            if (walks != null) walks.enabled = false;
            player.SetPositionAndRotation(at + Vector3.up * 1.05f, Quaternion.LookRotation(Walker.Flat(to)));
            if (walks != null) walks.enabled = true;
        }

        internal Vector3 WayAt(Guard man) { int i = PlaceOf(man); if (i < 0) return Vector3.forward; StandAt(i, out var way); return way; }

        /// For test plays.
        internal string TellWork()
        {
            var words = new System.Text.StringBuilder("stuck " + Stuck + ", freed " + Freed.ToString("0.00") + ", beat " + heaveAt.ToString("0.00") + ", forward " + (surge * 100).ToString("0.0") + " cm, at work " + atWork + ", hands " + WorkHands.Busy);
            for (int i = 0; i < heavers.Length; i++) if (heavers[i] != null) words.Append(" | " + i + " " + heavers[i].Duty + " " + heavers[i].TellWork(StandAt(i, out _)));
            return words.ToString();
        }
    }
}
