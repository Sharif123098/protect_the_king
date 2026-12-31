using System.Collections;
using UnityEngine;

namespace ProtectTheKing
{
    /// The gangs of the forest: where their men hide, and what happens to a king whom they have in their hands.
    public sealed partial class Ambushes
    {
        /// So many metres from where they took him, and nobody finds him again.
        internal const float GoneAt = 36;

        /// He who has his hands on the door, or on the king himself. Null when nobody has.
        public static Creature Kidnapper { get; internal set; }
        /// The king is being dragged away right now.
        public static bool KingTaken { get; private set; }
        /// He is not where he belongs: dragged away, or on his way back.
        public static bool KingAway => KingTaken || Instance != null && Instance.returning;

        bool returning, rode; // rode: he sat in the carriage when they took him
        float freeAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void KingIsSafe() { Kidnapper = null; KingTaken = false; }

        /// On the road, out of any scene, and alive.
        internal static bool MayTake(King king)
        {
            if (Instance == null || KingTaken || Journey.Over || Story.Plays || !Campaign.Travels || king.Acting && !Instance.returning || king.State == KingState.Arrived) return false;
            var cart = Cart.Instance;
            return cart != null && king.PathIndex < cart.LastStop - 12 && king.TryGetComponent<Life>(out var his) && his.Standing;
        }

        /// Out of the carriage, and into the hands of the robber.
        internal void Seize(King king, Vector3 place)
        {
            if (!returning) rode = king.Rides;
            returning = false;
            KingTaken = true;
            king.Taken(place);
        }

        /// He is free, and goes back to where he sat.
        internal void Release()
        {
            KingTaken = false;
            var king = King.Instance;
            if (king == null) return;
            returning = true;
            if (Journey.Over) return;
            freeAt = Time.time;
            CommandScreen.Say("The king is free! Bring him back to his carriage!");
            Speech.Say("The king", king.Position + Vector3.up * 1.8f, Random.value < 0.5f ? "Captain! I have never been so glad to see a sword." : "Bless you. My arm! Back to the carriage, quickly.", 0.95f);
        }

        /// A few times a second: on his own feet to the steps, and in.
        void Fetch(King king, float now)
        {
            if (!returning) return;
            if (!king.TryGetComponent<Life>(out var his) || !his.Standing) return;
            if (!rode) { returning = false; king.Act(false); return; }
            Vector3 steps = Cart.Outside(Cart.Instance.Steps, 0.2f);
            float away = Walker.Flat(steps - king.Position).magnitude;
            if (away > 1.2f && now < freeAt + 45) { king.Returns(steps); return; }
            returning = false;
            king.Board();
        }

        /// Too far: the night has him.
        internal void Gone()
        {
            Kidnapper = null;
            Journey.Instance.LoseKing();
        }

        /// After a film he sits in his carriage again, as if a good man had brought him.
        void Restored()
        {
            Kidnapper = null;
            if (!KingAway) return;
            KingTaken = returning = false;
            if (rode) King.Instance.Board(); else King.Instance.Act(false);
        }

        // ---- Their bodies

        /// The saved world still holds bodies without height. New ones are drawn while the world begins, one after the other, long before anybody meets them.
        IEnumerator Renew()
        {
            for (int i = 0, thief = 0; i < pool.Length; i++)
            {
                if (!pool[i].Renew(pool[i].Kind == Kind.Thief ? thief++ : -1)) continue;
                yield return null;
            }
        }

        // ---- Where they hide

        /// Men behind trunks and bushes on both sides; now and then two at a fire as if they were only wanderers, or one who begs at the roadside.
        void Hide(King king, Lair it)
        {
            int left = it.thieves;
            float ruse = Random.value;
            if (ruse < 0.35f)
            {
                var beggar = Creature.OnGround(it.Place, 1.5f, out var spot) ? Take(Kind.Thief) : null;
                if (beggar != null) { Enlist(it, beggar, spot, king, Hiding.Camp); beggar.Beg(); left--; }
            }
            else if (ruse < 0.65f)
            {
                it.Scene = Scene.Fire;
                for (int i = 0; i < 2; i++) if (Creature.OnGround(it.Place + Quaternion.Euler(0, i * 150 + it.reach * 20, 0) * Vector3.forward * 1.4f, 1, out var seat)) { Join(it, Kind.Thief, seat, king, Hiding.Camp); left--; }
                it.remains = LairRemains.Put(it);
            }
            int hand = Random.value < 0.5f ? -1 : 1;
            for (int i = 0; i < left; i++)
                if (Place(it.At + Random.Range(-6, 8), 4, 5, Random.Range(11f, 24f), i % 3 == 1 ? -hand : hand, out var den)) Join(it, Kind.Thief, den, king, Hiding.Usual);
        }
    }

    public sealed partial class Creature
    {
        bool renewed;
        /// Gives it the body its kind has today. which: how one of the robbers looks, -1: as it was. False when there was nothing to do.
        internal bool Renew(int which = -1)
        {
            if (renewed) return false;
            renewed = true;
            Meet();
            if (!body.Remake(which)) return false;
            ref readonly var self = ref Self;
            if (walker != null) walker.Setup(self.radius, self.height, self.acceleration, self.turning);
            name = self.title;
            return true;
        }
    }

    public sealed partial class CreatureBody
    {
        /// Draws the body anew where the saved one is out of date. False when it is still good.
        internal bool Remake(int which)
        {
            if (kind != Kind.Thief && (kind != Kind.Zombie || variant % 5 != 4)) return false;
            if (which >= 0) variant = which;
            var hide = Skin;
            Build(new[] { hide, hide, eyes.Length > 0 ? eyes[0].sharedMaterial : hide });
            return true;
        }
    }

    public sealed partial class King
    {
        /// Somebody has him by the wrist and pulls him out.
        internal void Taken(Vector3 place)
        {
            if (Rides) { Driven = false; aside = 0; cart.Carry(false); walker.Setup(0.45f, 1.8f, 12, 6); walker.Yield(true); }
            Put(place, transform.forward);
            Act(true);
            State = KingState.Afraid;
            Doing = "Dragged away by robbers";
        }

        /// Free again, and on the way to his carriage.
        internal void Returns(Vector3 steps) { State = KingState.Waiting; Doing = "Back to his carriage"; GoTo(steps, 2.6f); }

        /// He stumbles after him.
        internal void Follow(Vector3 to, float pace) { walker.Face(Vector3.zero); walker.GoTo(to, pace, 0.15f); }
    }

    public sealed partial class Journey
    {
        /// It ended because they carried off the king, alive.
        public static bool Abducted => Instance != null && Instance.Outcome == Outcome.Lost && Instance.Victim == null;

        internal void LoseKing() { if (Outcome == Outcome.Walking) End(Outcome.Lost); }
    }
}
