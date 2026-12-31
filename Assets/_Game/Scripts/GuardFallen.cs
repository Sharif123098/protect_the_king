using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// What becomes of a guard who is struck down: he lies there until someone helps him up, or he is lost.
    public sealed partial class Guard
    {
        /// Those who lie on the ground and can still be saved. Guard.All holds only those who stand.
        public static readonly List<Guard> Fallen = new List<Guard>();
        public static event Action<Guard> StruckDown, HelpedUp, GivenUp;

        const float Patience = 100, TooFarOn = 60, HelpTime = 6.5f, Again = 0.45f, OutOfSight = 45; // seconds, metres from the king, seconds, share of his health, metres

        CarriedLight carried;
        Guard helper, patient;
        float fellAt, helpedAt, upAt;
        bool down;

        public Life Life { get; private set; }
        /// How far he has been helped up, 0 to 1.
        public float Helped { get; private set; }
        /// The middle of his body, also when he lies on his back.
        public Vector3 Middle => down ? figure != null && figure.Loose ? Walker.Flat(figure.Middle) + Vector3.up * Position.y : Position - transform.forward * 0.8f : Position;

        void OnFell(Life who)
        {
            if (who.Who != Who.Guard && All.Count > 0 && All[0] == this) Mourn(who);
            if (who != Life) return;
            byCommander = false;
            EndFight();
            blockAt = shotAt = reloadAt = lanceAt = 0;
            mark = null;
            EndPastime();
            Rouse();
            EndErrand();
            spied = null;
            Unhorsed(Position + transform.forward * 3);
            drinksTill = 0;
            sunkDown = false;
            if (figure != null) figure.Sinks = false;
            DropFlask();
            down = true;
            getUpAt = evadeAt = 0;
            minds = joined = null;
            fellAt = Time.time;
            Helped = bandaged = 0;
            helper = null;
            patient = null;
            Order = Order.ProtectKing;
            OrderPoint = Vector3.zero;
            Target = null;
            All.Remove(this);
            Fallen.Add(this);
            placesChanged = true;
            if (figure != null) { figure.SetChosen(false); Topples(UnityEngine.Random.value < 0.5f); }
            walker.Lie(true);
            if (carried != null) carried.Burn = 0.25f;
            Sounds.Play(Noise.ManFalls, Position);
            Say("Fallen");
            StruckDown?.Invoke(this);
        }

        void OnRose(Life who)
        {
            if (who != Life || !down) return;
            down = false;
            Helped = 0;
            var hand = !byCommander && helper != null && !helper.down ? helper : null;
            helper = null;
            float slowly = hand != null ? 2.3f : Figure.Length(Gesture.Die);
            upAt = Time.time + slowly;
            Fallen.Remove(this);
            Register();
            BeginDuty();
            walker.Lie(false);
            if (figure != null)
            {
                figure.Rise(slowly);
                figure.SetChosen(Commander.Instance != null && Commander.Instance.IsChosen(Commander.GroupOf(duty)));
            }
            if (carried != null) carried.Burn = 1;
            Sounds.Play(Noise.HelpUp, Position);
            Say("Getting up");
            if (hand != null) LeanOn(hand);
            HelpedUp?.Invoke(this);
            if (byCommander) Thank(Cue.Lifted, upAt - Time.time + 0.6f);
            byCommander = false;
        }

        /// Where the potion goes.
        internal Vector3 Mouth => figure != null && figure.Loose ? figure.Eyes : Position - transform.forward * 1.5f + Vector3.up * 0.3f;

        /// The commander's healing potion: he is as good as new.
        internal void Cure()
        {
            if (!down || !Fallen.Contains(this)) return;
            byCommander = true;
            Life.Heal(Life.Full);
        }

        float bandaged; // how far his comrades have bandaged him: that keeps him alive, but only a potion or a blessing gets him up

        /// Someone kneels beside him and does part of the work of getting him up.
        public void Help(float share, bool commander = false)
        {
            if (!down || !Fallen.Contains(this)) return;
            byCommander = commander;
            helpedAt = Time.time;
            Helped += share;
            if (Helped >= 1) Life.Heal(Life.Full * Again);
        }

        void Lie()
        {
            ComeToRest();
            float now = Time.time;
            if (Helped > 0 && now > helpedAt + 0.7f) Helped = Mathf.Max(0, Helped - Time.deltaTime * 0.25f);
            if (now < nextThink) return;
            nextThink = now + 0.5f;
            var king = King.Instance;
            if (Fallen.Contains(this))
            {
                if (CastleLife.Home && now > fellAt + Patience && !CastleLife.Raided) { Life.Heal(Life.Full * Again); return; } // at home nobody is left lying
                bool left = king != null && Campaign.Travels && (king.Position - Position).sqrMagnitude > TooFarOn * TooFarOn && Walker.Flat(Post - Position).sqrMagnitude > TooFarOn * TooFarOn;
                if (now < helpedAt + 2 || (now < fellAt + Patience && !left)) return;
                Fallen.Remove(this);
                if (carried != null) carried.Burn = 0;
                GivenUp?.Invoke(this);
                grieveAt = now + UnityEngine.Random.Range(2.5f, 6);
            }
            else if (player == null || (player.position - Position).sqrMagnitude > OutOfSight * OutOfSight) gameObject.SetActive(false);
        }

        /// Goes to a fallen comrade and bandages him, so that he lives longer, while no enemy is near. True while he does.
        bool Tend()
        {
            bool free = opponent == null && !rides && !Alarmed && (Order == Order.ProtectKing || Order == Order.FollowMe || Order == Order.Scout) && Fallen.Count > 0;
            if (!free || patient == null || !patient.down || patient.helper != this)
            {
                if (patient != null && figure != null && figure.Labour == Labour.Bandage) figure.Rest();
                patient = free ? FindPatient() : null;
                if (patient == null) return false;
                patient.helper = this;
                BeginDuty();
            }
            Vector3 beside = patient.Middle - patient.transform.right * 0.62f; // on his left, where he will hold him afterwards
            if (!NavMesh.SamplePosition(beside, out _, 0.7f, NavMesh.AllAreas)) beside = patient.Middle + patient.transform.right * 0.62f;
            float away = Walker.Flat(beside - Position).magnitude;
            Say("Helping");
            if (away > 0.35f && !(There && away < 1)) { if (figure != null && figure.Labour == Labour.Bandage) figure.Rest(); Go(beside, Jog, 0.3f); return true; }
            walker.Stop();
            walker.Face(patient.Middle - Position);
            TendWith(patient); // see GuardWork
            patient.bandaged += Beat / HelpTime;
            if (patient.bandaged >= 1) { patient.fellAt = Time.time + Patience; patient.helper = null; patient = null; if (figure != null && figure.Labour == Labour.Bandage) figure.Rest(); }
            return true;
        }

        /// The nearest fallen one nobody cares for, if no other guard is better placed to go.
        Guard FindPatient()
        {
            foreach (var lying in Fallen)
            {
                if (lying.bandaged >= 1) continue;
                if (lying.helper != null && lying.helper.patient == lying && All.Contains(lying.helper)) continue;
                float mine = Way(this, lying);
                if (mine > (Outpost ? 22 : 45)) continue;
                bool best = true;
                foreach (var g in All) best &= g == this || g.patient != null || Way(g, lying) >= mine;
                if (best) return lying;
            }
            return null;
        }

        /// Metres to go, more for those whose place is with the king.
        static float Way(Guard g, Guard lying) => (g.Position - lying.Position).magnitude + (g.rides ? 90 : g.duty == Duty.Shield ? 25 : g.duty == Duty.Banner ? 12 : 0);
    }
}
