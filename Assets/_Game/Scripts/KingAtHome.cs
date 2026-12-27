using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The king in his own castle: he cannot sit still. He looks after the well, the wall, the horses and the fires, prays, talks with the queen, and stands before his throne. Two shields always go with him.
    public sealed partial class King
    {
        int visits = -1, visited = -1;
        float stayUntil, manners;
        bool stays, atCart;
        Vector3 inspects;

        /// Where he goes or stands, in one or two words.
        internal bool AtCart => atCart && stays;

        /// One thought of his at home.
        void ThinkAtHome()
        {
            float now = Time.time;
            onPath = false; // the road begins only when he sets out
            if (player == null) { var found = GameObject.FindWithTag("Player"); if (found != null) player = found.transform; }
            bool afraid = Afraid();
            if (deed != Activity.None && (afraid || Campaign.Preparing || CastleLife.Raided || Halted)) StopDeed();
            if (afraid)
            {
                stays = false;
                heading = Walker.Flat(transform.forward).normalized;
                PathIndex = RoyalPath.Instance.Nearest(Position);
                Glance(true);
                Cower(RoyalPath.Instance);
                return;
            }
            fleeing = false;
            Pose(CastleLife.Raided ? Stance.Wary : Stance.Easy);
            State = KingState.Waiting;
            Glance(false);
            if (Campaign.Preparing) { ToCart(now); return; }
            var spots = CastleSpots.Instance;
            if (spots == null) { Doing = "At home"; walker.Stop(); return; }
            if (CastleLife.Raided) { Shelter(spots, now); return; }
            if (Halted) { Doing = "Waiting on your word"; walker.Stop(); return; }
            // Whoever comes to him has his ear.
            if (stays && deed != Activity.None && now < stayUntil) { if (Spoken()) { walker.Stop(); walker.Face(player.position - Position); turnsAt = Mathf.Max(turnsAt, now + 0.5f); } else Perform(now); return; }
            if (player != null && (player.position - Position).sqrMagnitude < 7 && stays && now < manners + 40) { walker.Stop(); walker.Face(player.position - Position); stayUntil = Mathf.Max(stayUntil, now + 3); return; }
            if (visits < 0 || now > stayUntil) { Next(spots, now); if (visits < 0) return; }
            var spot = spots[visits];
            float away = Walker.Flat(spot.at - Position).magnitude;
            if (!stays)
            {
                if (away < 0.6f || walker.Arrived && away < 2.5f)
                {
                    stays = true;
                    stayUntil = now + Random.Range(22f, 55f);
                    manners = now + Random.Range(1.5f, 4);
                    walker.Stop();
                    inspects = spots.Way(visits);
                    walker.Face(inspects);
                    if (spot.deed != Activity.None) BeginDeed(spot.deed, spot.look, spot.aside, null);
                    return;
                }
                if (now > stayUntil) { visits = -1; return; }
                Doing = "Walking about his castle";
                walker.Face(Vector3.zero);
                walker.GoTo(spot.at, 1.15f + 0.25f * Mathf.PerlinNoise(now * 0.07f, 4.4f), 0.4f);
                if (walker.Velocity.sqrMagnitude > 0.1f) heading = Walker.Flat(walker.Velocity).normalized;
                return;
            }
            walker.Face(inspects);
            Doing = "At home";
            if (now < manners) return;
            float r = Random.value;
            figure.Rest();
            if (r < 0.3f) figure.Work(Gesture.Talk);
            else if (r < 0.45f) figure.Play(Gesture.Nod);
            else if (r < 0.6f) figure.Play(Gesture.LookAround);
            else if (r < 0.7f) figure.Play(Gesture.Point);
            else if (r < 0.8f) figure.Work(Gesture.CrossArms);
            else if (r < 0.88f) figure.Work(Gesture.Pray);
            manners = now + Random.Range(4f, 10f);
        }

        /// Another place, and not the one from which he comes.
        void Next(CastleSpots spots, float now)
        {
            StopDeed();
            stays = false;
            int next = spots.Find(Nook.King, Position, 120);
            for (int i = 0; i < 4 && (next == visits || next == visited); i++) next = spots.Find(Nook.King, Position, 120);
            visited = visits;
            visits = next;
            stayUntil = now + 110;
        }

        /// Creatures are in the castle: he goes where they come last, before his throne.
        void Shelter(CastleSpots spots, float now)
        {
            Doing = "Going to the keep";
            stays = false;
            stayUntil = 0;
            var path = RoyalPath.Instance;
            Vector3 hall = path[Game.Homeward ? path.Count - 6 : 5];
            figure.Rest();
            if (Walker.Flat(hall - Position).sqrMagnitude < 9) { walker.Stop(); walker.Face(CastleLife.From - Position); Doing = "Before his throne"; return; }
            walker.Face(Vector3.zero);
            walker.GoTo(hall, 2.6f, 1.5f);
        }

        float heldUpAt;

        /// Beside the carriage, near the queen.
        void ToCart(float now)
        {
            Doing = "Getting ready";
            Vector3 place = CastleLife.KingPlace(out Vector3 way);
            float away = Walker.Flat(place - Position).magnitude;
            if (!atCart) { StopDeed(); atCart = true; stays = false; }
            if (away > 3 || walker.Velocity.sqrMagnitude > 0.05f) heldUpAt = now;
            if (stays || away < 0.7f || walker.Arrived && away < 2 || now > heldUpAt + 2.5f) { stays = true; walker.Stop(); walker.Face(way); return; }
            walker.Face(Vector3.zero);
            walker.GoTo(place, away > 45 ? 2.5f : away > 12 ? 1.9f : 1.4f, 0.4f);
        }

        /// It is evening again: he is somewhere in the castle, or at that place.
        internal void ComeHome()
        {
            StopDeed();
            atCart = stays = started = false;
            errand = lastErrand = -1;
            onPath = false;
            visits = visited = -1;
            stayUntil = 0;
            State = KingState.Waiting;
            walker.Setup(0.45f, 1.8f, 2.6f, 3.4f); // nothing hurries him here
            walker.Yield(true);
            var spots = CastleSpots.Instance;
            if (spots == null) return;
            Next(spots, Time.time);
            if (visits < 0) return;
            Put(spots[visits].at, spots.Way(visits));
        }

        /// He stands beside the carriage at once.
        internal void ToCartNow() { if (Acting || Rides) return; StopDeed(); atCart = stays = true; Put(CastleLife.KingPlace(out Vector3 way), way); }
    }
}
