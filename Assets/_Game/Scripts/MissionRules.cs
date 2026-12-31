using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Something must be done before a candle has burned down. It only burns while the wheels stand still.
    sealed class RuleCandle : Mission
    {
        const float PerPoint = 0.42f; // so many seconds may be lost for each point of the road
        bool warned, out_;

        internal override string Words => Missions.Left > 0 ? "The candle" : "The candle is out";
        internal override int State => Missions.Left > 0 ? 1 : 0;
        internal override bool Well => Missions.Left > 0;

        public override void Beat(float now)
        {
            base.Beat(now);
            if (out_ || !Stands || Story.Plays) return;
            Missions.Left -= Step / (RoyalPath.Instance.Count * PerPoint);
            if (!warned && Missions.Left < 0.3f) { warned = true; AdventureScreen.Tell("King: \"The candle, Captain. Look how small it is. We must not stand still.\"", 4); }
            if (Missions.Left > 0) return;
            out_ = true;
            Sounds.Play(Noise.LightsDie, 0.6f);
            AdventureScreen.Tell("The candle has gone out. Drive on. Perhaps he is stronger than wax.", 4.5f);
        }
    }

    /// Things lie beside the road and have to be found: scattered letters, herbs, or lamps that somebody should light.
    class RuleGather : Mission
    {
        MissionPiece piece;
        int nextAt = -1;

        internal override string Words => Errand.Needs + ": " + Missions.Got + " of " + Errand.Need;
        internal override float Share => -1;
        internal override bool Told => Missions.Got < Errand.Need;
        /// One may be missing.
        internal override bool Well => Missions.Got >= Errand.Need - 1;

        public override void Beat(float now)
        {
            base.Beat(now);
            if (Missions.Got >= Errand.Need) return;
            int at = King.PathIndex, count = RoyalPath.Instance.Count;
            if (nextAt < 0) nextAt = at + Random.Range(20, 45);
            if (piece != null && !piece.Cleared || at < nextAt || at + 60 > count) return;
            nextAt = at + 12; // no room there: again a little further on
            var one = new MissionPiece { Owner = this };
            if (!Host.Follow(one, at + Random.Range(38, 46))) return;
            piece = one;
            // The next ones lie all along the rest of the way, two more than are needed.
            nextAt = at + Mathf.Max(55, Mathf.RoundToInt((count - at) * 0.85f / (Errand.Need - Missions.Got + 2) * Random.Range(0.75f, 1.25f)));
        }

        /// One of them has been found.
        internal virtual void Found(Vector3 place)
        {
            Missions.Got++;
            Renown.Earn(8, Errand.Needs);
            string[] says = Errand.Finds;
            AdventureScreen.Tell(Missions.Got >= Errand.Need ? Errand.AllFound : says[(Missions.Got - 1) % says.Length], 4);
        }

        /// Where the present one lies, for tests.
        internal override Vector3? Lies => piece != null && !piece.Cleared && !piece.Done ? piece.Here : null;
        internal override string Tells => ", next at " + nextAt + (piece != null && !piece.Cleared ? ", one lies at " + piece.At : "");
    }

    /// One of the things that RuleGather wants.
    sealed class MissionPiece : Adventure
    {
        internal RuleGather Owner;
        internal bool Cleared { get; private set; }
        internal Vector3 Here => Place;
        Deed deed;
        Vector3 shine;
        bool seen, burns;
        float high, phase;

        public override bool Lingers => burns;

        public override bool Prepare()
        {
            var errand = Campaign.Now;
            if (!Find(At, 3.2f, 9, 0.8f, out Place) && !Find(At, 3, 14, 0.7f, out Place)) return false;
            Put(errand.Thing, Place, errand.Rule == Rule.Lamps ? ToRoad : Random.Range(0f, 360f));
            burns = false;
            high = errand.Rule == Rule.Lamps ? 1.32f : 0.25f;
            shine = Place + Vector3.up * high;
            phase = Random.Range(0f, 6f);
            deed = new Deed(errand.Doing, errand.Rule == Rule.Lamps ? 1.6f : 0.9f);
            return true;
        }

        public override void Frame(float dt, float now)
        {
            var errand = Campaign.Now;
            if (burns) { Host.Glow(shine, errand.Glow, 0.9f, 1.5f); Host.Fire(shine - Vector3.up * 0.06f, 0.16f); return; }
            if (Reach(Place) > 45) return;
            // Only a hint, so that one who looks for it finds it.
            Host.Glow(shine, errand.Glow, 0.45f, 0.5f + 0.2f * Mathf.Sin(now * 1.7f + phase), false);
            if (Done || !deed.Do(Place + Vector3.up * 0.4f, 2.3f)) return;
            Done = true;
            Owner.Found(Place);
            if (errand.Rule == Rule.Lamps) { burns = true; Sounds.Play(Noise.FireUp, shine, 0.8f); return; }
            Sounds.Play(Noise.Chime, Place, 0.7f);
            things[0].SetActive(false);
        }

        public override void Beat(float now)
        {
            if (seen || Done || Reach(Place) > 24 || !Ambushes.InView(shine, 1)) return;
            seen = true;
            Remark(Place, "There, beside the road!", "Look, Captain. Is that not one of them?", "Something shines over there.");
        }

        public override void Clear() { Cleared = true; base.Clear(); }
    }

    /// Glass rides on the carriage. Hard blows against the cabin break it, one piece after the other.
    sealed class RuleCargo : Mission
    {
        const float PerPiece = 0.13f; // part of the cabin that is lost with each of them
        float whole = -1, sum;

        internal override string Words => Errand.Needs + ": " + (Errand.Need - Missions.Got) + " of " + Errand.Need;
        internal override float Share => 1 - Missions.Got / (float)Errand.Need;
        internal override bool Well => Missions.Got * 2 <= Errand.Need;

        public override void Beat(float now)
        {
            base.Beat(now);
            var cart = Cart.Instance;
            if (cart == null) return;
            if (whole >= 0 && cart.Whole < whole) sum += whole - cart.Whole; // somebody may mend it on the way: only what is lost counts
            whole = cart.Whole;
            if (sum < PerPiece || Missions.Got >= Errand.Need) return;
            sum -= PerPiece;
            Missions.Got++;
            Sounds.Play(Noise.Glass, cart.transform.position + Vector3.up * 1.5f, 0.9f);
            CommandScreen.Say(Missions.Got >= Errand.Need ? "The last glass is broken" : "A glass has broken. Keep them off the carriage!");
        }
    }

    /// Nobody may know that the king travels: covered lamps, soft steps. Long fights are heard far away, and three times somebody comes to look.
    sealed class RuleSecret : Mission
    {
        const float PerPoint = 0.3f; // so many seconds of noise for each point of the road
        int came;

        internal override string Words => Missions.Left > 0 ? "Unnoticed" : "They know it";
        internal override int State => Missions.Left > 0 ? 1 : 0;
        internal override bool Well => Missions.Left > 0;

        public override bool Prepare()
        {
            Missions.Loud = 0.55f;
            Missions.Lamps = 0.5f;
            came = Steps;
            return base.Prepare();
        }

        static int Steps => Missions.Left <= 0 ? 3 : Missions.Left < 0.34f ? 2 : Missions.Left < 0.67f ? 1 : 0;

        public override void Beat(float now)
        {
            base.Beat(now);
            if (Missions.Left > 0 && !Adventures.Calm) Missions.Left -= Step / (RoyalPath.Instance.Count * PerPoint);
            if (came >= Steps || !Adventures.Calm || Story.Plays || Ambushes.Instance == null || !Ambushes.Instance.Launch(Ambushes.Sort.Behind, 0.35f + 0.1f * came)) return;
            came++;
            AdventureScreen.Tell(came == 3 ? "Now every tree knows who sits in the carriage." : "The noise was heard. Somebody comes to see who travels there.", 4);
            if (came == 3) Missions.Lamps = Missions.Loud = 1; // nothing left to hide
        }

        public override void Clear() { Missions.Loud = Missions.Lamps = 1; base.Clear(); }
    }

    /// Somebody sits behind on the carriage, and the commander has to look after him now and then: a prisoner works at his ropes, a singer gets bored and sings, a sick child is cold.
    sealed class RuleRider : Mission
    {
        const float Lasts = 150; // seconds until it is too late, while everything is quiet
        static readonly Vector3 seat = new Vector3(-0.36f, CartBody.Floor, -2.15f);

        Figure body;
        GameObject box;
        Deed deed;
        float wordAt, criesUntil, beat;
        int word;
        bool warned, gone;

        internal override string Words => criesUntil > 0 ? Errand.Cries : Errand.Needs;
        internal override int State => criesUntil > 0 ? 1 : 0;
        internal override bool Told => !gone;
        internal override bool Well => Missions.Got < 3;

        public override bool Prepare()
        {
            var cart = Cart.Instance;
            if (cart == null || Revels.Instance == null) return false;
            Figure pattern = null;
            foreach (var one in Revels.Instance.GetComponentsInChildren<Figure>(true)) if (one.name == Errand.Looks) { pattern = one; break; }
            if (pattern == null) return false;
            bool child = Errand.Looks.Contains("Child");
            box = Host.Take(Prop.Crate, Vector3.zero, Quaternion.identity, false);
            box.transform.SetParent(cart.Hull, false);
            box.transform.SetLocalPositionAndRotation(seat + new Vector3(0, 0, 0.42f), Quaternion.Euler(0, 4, 0));
            // Asleep while it is copied, so that nothing in it wakes at the wrong place.
            bool was = pattern.gameObject.activeSelf;
            if (was) pattern.gameObject.SetActive(false);
            body = Object.Instantiate(pattern.gameObject, cart.Hull).GetComponent<Figure>();
            if (was) pattern.gameObject.SetActive(true);
            body.name = Errand.Name;
            body.transform.SetLocalPositionAndRotation(seat, Quaternion.Euler(0, 180, 0));
            body.gameObject.SetActive(true);
            body.Sit(new Vector3(0, child ? 0.66f : 0.42f, -0.4f), false);
            deed = new Deed(Errand.Doing, 1.6f);
            wordAt = Time.time + Random.Range(18f, 30f);
            return base.Prepare();
        }

        Vector3 Mouth => body.transform.position + Vector3.up * 1.1f;

        public override void Frame(float dt, float now)
        {
            if (gone || body == null || Story.Plays) return;
            bool cries = criesUntil > 0;
            if (Errand.Trouble == Trouble.Song) { beat += dt * 1.8f; body.Revel(cries ? Revel.Lute : Revel.None, beat, 1); if (cries) Hear(Noise.Laugh, Mouth, 1.3f, 2, 4, now); }
            Vector3 place = body.transform.position;
            place.y = Adventures.Feet.y; // he sits high, and is reached from the ground
            if (Missions.Left > 0.75f && !cries || !deed.Do(place, 3.1f)) return;
            Missions.Left = 1;
            criesUntil = 0;
            Missions.Loud = 1;
            warned = false;
            body.Play(Gesture.Nod);
            Speech.Say(Errand.Name, Mouth, Errand.Finds[Random.Range(0, Errand.Finds.Length)], 0.9f);
        }

        public override void Beat(float now)
        {
            base.Beat(now);
            if (gone || body == null || Story.Plays) return;
            bool calm = Adventures.Calm, near = Reach(body.transform.position) < 9;
            if (criesUntil > 0)
            {
                if (now < criesUntil) return;
                criesUntil = 0;
                Missions.Loud = 1;
                Missions.Left = 0.6f;
                return;
            }
            // Nobody unties a knot, or sings, while somebody looks at him. A child is not cold beside a friend.
            Missions.Left -= Step / Lasts * (near && calm ? 0.35f : calm ? 1 : Errand.Trouble == Trouble.Song ? 0.4f : 1.6f);
            if (!warned && Missions.Left < 0.35f) { warned = true; CommandScreen.Say(Errand.Warns); }
            if (Missions.Left > 0)
            {
                if (calm && near && now > wordAt) { wordAt = now + Random.Range(35f, 60f); body.Play(Gesture.Talk); Speech.Say(Errand.Name, Mouth, Errand.Talks[word++ % Errand.Talks.Length], 0.7f); }
                return;
            }
            Missions.Got++;
            if (!Well && Errand.Trouble == Trouble.Rope) // the third time he is gone
            {
                gone = true;
                body.gameObject.SetActive(false);
                AdventureScreen.Tell("The rope hangs empty over the rail. He is gone.", 5);
                return;
            }
            criesUntil = now + 30;
            AdventureScreen.Tell(Errand.TooLate, 4.5f);
            if (Errand.Trouble == Trouble.Song) Missions.Loud = 1.7f;
            else if (Errand.Trouble == Trouble.Rope) { Sounds.Play(Noise.ManShout, Mouth, 1.6f); Attack(Ambushes.Sort.Behind, 0.45f); }
            else Sounds.Play(Noise.Sob, Mouth, 1);
        }

        /// Whoever passed over the scene finds him beside the king all the same.
        internal override void After()
        {
            Missions.Loud = 1;
            Vector3 aside = King.transform.right * 1.5f;
            StepDown(Ground(King.Position + aside), -aside);
        }

        /// He gets down where he is expected, for the scene.
        internal Figure StepDown(Vector3 at, Vector3 way)
        {
            if (gone) return null;
            gone = true;
            body.Revel(Revel.None, 0);
            body.GetUp();
            body.transform.SetParent(Host.transform, true);
            body.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Walker.Flat(way)));
            return body;
        }

        public override void Clear()
        {
            Missions.Loud = 1;
            if (body != null) Object.Destroy(body.gameObject);
            Host.Give(box);
            box = null;
            base.Clear();
        }
    }

    /// One with a name is out here, and has to die. First its tracks, which tell where it is soft; then itself. Whoever gets past it meets it again on the way home.
    sealed class RuleHunt : RuleGather
    {
        Champion hunted;
        float nextTry;
        bool tracks;

        internal override string Hello => Game.Homeward ? Errand.Again : Errand.How;
        internal override string Words => Missions.Got < Errand.Need && tracks ? base.Words : Errand.Prey;
        internal override int State => Missions.Slain ? -1 : Missions.Got;
        internal override bool Told => !Missions.Slain;
        internal override bool Well => Missions.Slain;

        public override bool Prepare()
        {
            tracks = Errand.Rule == Rule.Hunt && !Game.Homeward;
            Creature.ChampionFell += OnFell;
            nextTry = Time.time + 20;
            return base.Prepare();
        }

        void OnFell(Creature who)
        {
            if (who.ChampionName != Errand.Prey || Missions.Slain) return;
            Missions.Slain = true;
            Renown.Earn(60, Errand.Prey);
            AdventureScreen.Tell(Errand.Prey + " is dead.", 4, true);
        }

        public override void Beat(float now)
        {
            if (Missions.Slain) return;
            if (tracks) base.Beat(now);
            if (now < nextTry || hunted != null && !hunted.Done) return;
            nextTry = now + 8;
            float share = King.PathIndex / (float)RoyalPath.Instance.Count;
            bool ripe = tracks && Missions.Got >= Errand.Need || share > (tracks ? 0.7f : 0.3f);
            if (!ripe || share > 0.94f || !Adventures.Calm || Adventures.Busy || Story.Plays || King.State != KingState.Walking) return;
            var one = new Champion { Called = Errand.Prey, Which = Errand.PreyKind };
            if (Host.Follow(one, King.PathIndex)) { hunted = one; nextTry = now + 90; }
        }

        internal override void Found(Vector3 place)
        {
            base.Found(place);
            if (Missions.Got == Errand.Need) Boons.Cast(Power.Arm, 1.25f, 1500, "The tracks have grown cold");
        }

        public override void Clear() { Creature.ChampionFell -= OnFell; base.Clear(); }
    }

    /// The message was false. Nobody waits at the place but those who wrote it, and nobody gets away before they are beaten.
    sealed class RuleTrap : Mission
    {
        bool began, over;
        int waves, tries;
        float nextAt, until;

        internal override bool Told => began && !over;
        internal override string Words => "Hold out";
        internal override float Share => -1;
        internal override bool Holding => began && !over;

        internal override void After()
        {
            if (began) return;
            began = true;
            nextAt = Time.time + 6;
            until = Time.time + 240;
            Sounds.Play(Noise.Horn, King.Position + Vector3.up * 2, 0.8f);
            AdventureScreen.Tell("It was a trap. Stay with the king until it is quiet.", 5);
        }

        public override void Beat(float now)
        {
            base.Beat(now);
            if (!Holding) return;
            if (now < until && !Adventures.Calm) { nextAt = now + 5; return; }
            if (now < nextAt) return;
            if (now >= until || waves == 2 || tries > 6)
            {
                over = true;
                AdventureScreen.Tell("Nothing moves any more. They have had enough.", 5);
                AdventureScreen.Aim(Story.LeaveHint);
                return;
            }
            bool comes = Ambushes.Instance != null && Ambushes.Instance.Launch(Ambushes.Sort.Pack, 0.45f + 0.15f * waves);
            if (comes) waves++; else tries++;
            nextAt = now + (comes ? 8 : 3);
        }

        internal override string Tells => ", waves " + waves + ", tries " + tries;
    }
}
