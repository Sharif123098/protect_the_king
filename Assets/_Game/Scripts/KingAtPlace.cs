using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The king where the road ends, after his errand: he does not stand about. He prays, hammers, fishes, eats and dances with those who live there, until the commander speaks to him.
    public sealed partial class King
    {
        Activity deed;
        Vector3 worksOn, standsAside;
        Transform moves;
        int errand = -1, lastErrand = -1, blows;
        float turnsAt, spokeAt, freeAt;
        bool said;
        FishingLine line;

        /// What he is doing right now, once he has come to the place for it.
        internal Activity Busy => stays && !Rides ? deed : Activity.None;
        /// What he works on, where somebody stands who joins him, and what moves there.
        internal Vector3 WorksOn => worksOn;
        internal Vector3 AsidePlace => standsAside;
        internal Transform Moves => moves;
        /// Somebody is with him: he goes on with it for so long.
        internal void Stay(float seconds) { if (stays) stayUntil = Mathf.Max(stayUntil, Time.time + seconds); }
        internal bool AtPlace => !Rides && Campaign.Travels && !Game.Homeward;

        void ThinkAtPlace()
        {
            float now = Time.time;
            var here = CastleLife.Here;
            if (here == null || !Story.Healed || Story.Plays || Afraid() || Halted) { if (errand >= 0 || deed != Activity.None) StopDeed(); errand = -1; stays = false; freeAt = now + 7; Stand(KingState.Waiting, "Among his people"); return; }
            State = KingState.Waiting;
            Glance(false);
            if (stays && deed == Activity.Ring) { Doing = "Dancing"; if (now > stayUntil) { StopDeed(); errand = -1; stays = false; } return; } // CastleLife leads the ring
            // Whoever comes to him has his ear.
            Vector3 to = player != null ? Walker.Flat(player.position - Position) : Vector3.forward * 99;
            if (!stays && Spoken()) { walker.Stop(); walker.Face(to); Doing = "Listening"; freeAt = now + 2.5f; return; }
            if (now < freeAt) { walker.Stop(); Doing = "Among his people"; return; }
            if (errand < 0 || now > stayUntil)
            {
                StopDeed();
                stays = false;
                errand = -1;
                float best = -1;
                for (int i = 0; i < here.Count; i++)
                {
                    if (!PlaceSpots.Kings(here[i].deed) || i == lastErrand) continue;
                    float worth = Random.value;
                    if (worth > best) { best = worth; errand = i; }
                }
                if (errand < 0) return;
                lastErrand = errand;
                stayUntil = now + 60;
            }
            var spot = here[errand];
            float away = Walker.Flat(spot.at - Position).magnitude;
            if (!stays)
            {
                if (away < 0.5f || walker.Arrived && away < 2)
                {
                    walker.Stop();
                    stays = true;
                    stayUntil = now + Random.Range(28f, 48f);
                    BeginDeed(spot.deed, spot.look, spot.aside, spot.thing);
                    return;
                }
                Doing = "Looking around";
                walker.Face(Vector3.zero);
                walker.GoTo(spot.at, 1.25f, 0.35f);
                return;
            }
            Perform(now);
        }

        /// The commander stands before him and looks at him.
        bool Spoken()
        {
            if (player == null) return false;
            Vector3 to = Walker.Flat(player.position - Position);
            return to.sqrMagnitude < 12 && Vector3.Dot(player.forward, -to.normalized) > 0.85f;
        }

        void BeginDeed(Activity what, Vector3 look, Vector3 aside, Transform thing)
        {
            deed = what;
            worksOn = look;
            standsAside = aside;
            moves = thing;
            said = false;
            turnsAt = Time.time + 0.6f;
            walker.Face(look - Position);
            figure.Rest();
            if (what == Activity.Fish)
            {
                figure.Hold(Held.Rod);
                Vector3 water = look;
                line = FishingLine.Cast(() => figure.Hand(true) + transform.rotation * new Vector3(-0.08f, 0.68f, 1.44f), water, GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial);
            }
        }

        /// Puts everything out of his hands.
        internal void StopDeed()
        {
            deed = Activity.None;
            if (line != null) { Destroy(line.gameObject); line = null; }
            figure.Rest();
            figure.Hold(Held.None);
            figure.LookAhead();
        }

        /// Five times in a second: goes on with what he does.
        void Perform(float now)
        {
            walker.Stop();
            walker.Face(worksOn - Position);
            bool near = player != null && (player.position - Position).sqrMagnitude < 49;
            if (near && !said && now > spokeAt) { said = true; spokeAt = now + 12; Speech.Say("King", Position + Vector3.up * 1.7f, CastleLines.Any(Said(deed)), 0.6f); }
            if (deed == Activity.Hammer && figure.Strokes != blows)
            {
                blows = figure.Strokes;
                if (near || player != null && (player.position - Position).sqrMagnitude < 900) { Sounds.Play(Noise.SteelHit, worksOn, 0.6f); if (Volley.Instance != null) for (int i = 0; i < 2; i++) Volley.Instance.Smoke(worksOn, Random.insideUnitSphere * 1.4f + Vector3.up, 0.3f, 0.035f, new Color(1, 0.6f, 0.2f, 0.9f)); }
            }
            if (line != null) line.Under = Mathf.MoveTowards(line.Under, now % 7 < 0.5f ? 0.4f : 0, 0.3f);
            switch (deed) { case Activity.Pray: Doing = "Praying"; break; case Activity.Hammer: Doing = "Trying the hammer"; break; case Activity.Fish: Doing = "Fishing"; break; case Activity.Sea: Doing = "Looking out over the water"; break; case Activity.Eat: Doing = "Eating with them"; break; case Activity.Warm: Doing = "Warming his hands"; break; case Activity.Banner: Doing = "At the banner"; break; case Activity.Horses: Doing = "With the horses"; break; case Activity.Talk: Doing = "Talking with them"; break; default: Doing = "Looking after it"; break; }
            if (now < turnsAt) return;
            float r = Random.value;
            figure.Rest();
            switch (deed)
            {
                case Activity.Pray: figure.Work(Gesture.Pray); turnsAt = now + 20; break;
                case Activity.Hammer: figure.Hold(Held.Hammer); if (r < 0.8f) { blows = figure.Strokes; figure.Work(Gesture.Hammer); turnsAt = now + Random.Range(7f, 12f); } else { figure.Play(Gesture.LookAround); turnsAt = now + 2.5f; } break;
                case Activity.Fish: turnsAt = now + Random.Range(6f, 12f); if (r < 0.3f) figure.Play(Gesture.Nod); break;
                case Activity.Sea: if (r < 0.5f) figure.Work(Gesture.CrossArms); else if (r < 0.7f) figure.Play(Gesture.Point); else figure.Play(Gesture.LookAround); turnsAt = now + Random.Range(5f, 9f); break;
                case Activity.Eat: figure.Hold(Held.Bread); if (r < 0.55f) figure.Play(Townsman.Eating); else if (r < 0.8f) figure.Work(Gesture.Talk); else figure.Play(Gesture.Nod); turnsAt = now + Random.Range(4.5f, 7f); break;
                case Activity.Warm: figure.Work(r < 0.75f ? Gesture.WarmHands : Gesture.Talk); turnsAt = now + Random.Range(7f, 13f); break;
                case Activity.Banner: figure.Play(r < 0.5f ? Gesture.Point : Gesture.Take); turnsAt = now + Random.Range(4f, 7f); break;
                case Activity.Horses: figure.Play(r < 0.6f ? Gesture.Give : Gesture.Nod); turnsAt = now + Random.Range(4f, 7f); break;
                case Activity.Talk: if (r < 0.6f) figure.Work(Gesture.Talk); else figure.Play(r < 0.8f ? Gesture.Nod : Gesture.Point); turnsAt = now + Random.Range(4f, 9f); break;
                default: figure.Play(r < 0.35f ? Gesture.Give : r < 0.6f ? Gesture.Point : r < 0.8f ? Gesture.LookAround : Gesture.Nod); turnsAt = now + Random.Range(3f, 6f); break;
            }
        }

        /// For test plays: he is at once where he does this.
        internal string TestDeed(string what, string which)
        {
            var wanted = (Activity)System.Enum.Parse(typeof(Activity), what);
            StopDeed();
            if (CastleLife.Home)
            {
                var spots = CastleSpots.Instance;
                for (int i = 0; i < spots.Count; i++) if (spots[i].nook == Nook.King && spots[i].deed == wanted) { visits = i; stays = false; stayUntil = Time.time + 60; Put(spots[i].at, spots.Way(i)); return "at home " + what; }
                return "not at home: " + what;
            }
            var here = CastleLife.Here;
            if (here == null || !here.Has(wanted)) return "not here: " + what;
            errand = lastErrand = here.Find(wanted);
            stays = false;
            stayUntil = Time.time + 60;
            Put(here[errand].at, Walker.Flat(here[errand].look - here[errand].at));
            return "at the place " + what;
        }

        static string[] Said(Activity deed)
        {
            switch (deed)
            {
                case Activity.Pray: return new[] { "Kneel with me for a moment, Captain. It costs nothing.", "I do not ask for much. Only for the way home.", "My father prayed standing. I never knew whether it counted." };
                case Activity.Hammer: return new[] { "He says I strike like a king. I do not think it was praise.", "Take the other hammer, Captain. Alone I hit only the anvil.", "One should be able to do this, before one asks it of others." };
                case Activity.Inspect: return new[] { "Knock here. Do you hear it? Hollow.", "Who built this had never met what comes at night.", "Stone by stone, Captain. That is all a kingdom is." };
                case Activity.Fish: return new[] { "Quiet, Captain. He was here a moment ago.", "Nobody bows out here. Not even the fish.", "Take a rod. Whoever catches nothing pays for the soup." };
                case Activity.Sea: return new[] { "Somewhere out there it is already day.", "When I was a boy I wanted to be a helmsman.", "Listen. No enemy, no council. Only water." };
                case Activity.Ring: return new[] { "Come, Captain! That is an order! The only one tonight!", "I have forgotten the steps. Nobody minds!" };
                case Activity.Eat: return new[] { "Sit, Captain. They have cut the bread for you too.", "In the castle it never tastes like this. I will not tell the cook.", "Eat. We ride on an empty stomach often enough." };
                case Activity.Warm: return new[] { "Come to the fire. A captain with cold hands helps nobody.", "They tell me things here that nobody says at court.", "One forgets how good a fire is." };
                case Activity.Banner: return new[] { "It has lain on the ground since the night of the attack. Help me, Captain.", "They should see it from beyond the border. Take the rope with me." };
                case Activity.Horses: return new[] { "He knows me. I think he knows the apples better.", "They have drawn me through worse than this night." };
                default: return new[] { "Go on, tell the captain what you have told me.", "I ask, and they answer. It should always be so easy." };
            }
        }
    }
}
