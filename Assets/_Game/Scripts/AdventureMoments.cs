using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// A moment for everybody: it comes over the escort whether one looks for it or not.
    abstract class Moment : Adventure
    {
        public override bool Big => true;
        public override bool Stays => !Done;
        public override bool Lingers => things.Count > 0;
        public override bool Seen() => false;
        protected float beganAt;
        bool holds;

        /// The king has to wait because of it. Every beat anew, or Hold(null).
        protected void Hold(string why)
        {
            if (King == null || why == null && !holds) return;
            if (Cart.Instance != null && Cart.Instance.Stuck) return;
            holds = why != null;
            King.Hinder(why);
        }

        /// Everything comes to a good end after so many seconds.
        protected bool Older(float seconds, float now) => now > beganAt + seconds;

        public override void Clear() { Hold(null); base.Clear(); }

        protected static string Name(Kind kind)
        {
            string[] first = kind == Kind.Thief ? new[] { "Black Osric", "Gallows Tam", "One-Eyed Hob", "The Ferryman" } : kind == Kind.Stalker ? new[] { "Morrow", "The Tall Man", "Vesk", "Longfinger" } : kind == Kind.Rootfiend ? new[] { "Mother Thorn", "Hollow Oak", "Rotroot" } : kind == Kind.Wraith ? new[] { "Lady Ashen", "The Weeping Queen", "Sister Silence" } : new[] { "Sir Mordrake", "Corporal Rot", "The Hanged King", "Baron Clay" };
            string[] last = { "eater of horses", "who followed the last king", "the patient", "seven times buried", "whom the priests would not name", "breaker of doors", "the lantern thief", "the last thing he saw", "who counts the captains" };
            return first[Random.Range(0, first.Length)] + ", " + last[Random.Range(0, last.Length)];
        }

        protected static Kind Great()
        {
            float dice = Random.value;
            return Danger > 0.35f && dice < 0.3f ? Kind.Stalker : Danger > 0.3f && dice < 0.45f ? Kind.Wraith : dice < 0.72f ? Kind.Zombie : Kind.Thief;
        }
    }

    /// Something huge circles round them in the fog. Only its steps, only its eyes. Then it comes.
    sealed class Hunt : Moment
    {
        float angle, turns, far, stepAt, shutUntil, stared, lasts;
        int steps;
        bool attacks;
        Vector3 at;
        Creature it;
        Color colour;

        public override bool Prepare()
        {
            beganAt = Time.time;
            lasts = Random.Range(24f, 38f);
            angle = Random.Range(0f, 360f);
            turns = Random.Range(10f, 17f) * (Dice(0.5f) ? 1 : -1);
            colour = Dice(0.5f) ? new Color(1, 0.32f, 0.12f) : new Color(1, 0.8f, 0.25f);
            shutUntil = Time.time + 5;
            stepAt = Time.time + 1;
            AdventureScreen.Tell(Dice(0.5f) ? "The crickets have stopped." : "Something walks beside you. It is not one of yours.", 3);
            NightLights.Snuff(King.Position, 40, 9);
            Sounds.Play(Noise.LightsDie, King.Position + Vector3.up * 2, 1);
            return true;
        }

        public override void Frame(float dt, float now)
        {
            if (attacks) return;
            float share = Mathf.Clamp01((now - beganAt) / lasts);
            angle += turns * (1 + share * 1.2f) * dt;
            far = Mathf.Lerp(Ambushes.Ring + 9, Ambushes.Ring + 1, share);
            Vector3 middle = Reach(King.Position) < 25 ? King.Position : Adventures.Feet;
            at = middle + Quaternion.Euler(0, angle, 0) * Vector3.forward * far;
            var ground = Terrain.activeTerrain;
            if (ground != null) at.y = Mathf.Max(middle.y - 3, ground.SampleHeight(at) + ground.transform.position.y);
            if (now > stepAt)
            {
                steps++;
                stepAt = now + Mathf.Lerp(1.5f, 0.75f, share) * Random.Range(0.85f, 1.15f) + (steps % 7 == 0 ? 2.2f : 0); // it stops, and listens
                Sounds.Play(Noise.HugeStep, at, 1.8f);
                Feel.Shake(0.1f + 0.16f * share);
                if (steps % 5 == 2) { Startle(at, 40); Remark(at, "There! Did you see that?", "It is walking around us.", "That was no horse.", "Close up! Close up!", "It is counting us."); }
                if (steps % 6 == 3 && Cart.Instance != null) Cart.Instance.Fright();
            }
            Place = at;
            Vector3 eyes = at + Vector3.up * 2.5f;
            // Whoever stares at it sees it go out, and then it is somewhere else.
            stared = Ambushes.Looks(eyes) ? stared + dt : Mathf.Max(0, stared - dt);
            if (stared > 1.1f) { stared = 0; shutUntil = now + Random.Range(1.4f, 3); angle += Random.Range(50f, 120f) * Mathf.Sign(turns); if (Dice(0.4f)) turns = -turns; }
            if (now > shutUntil && (now * 0.37f % 1) > 0.05f) Host.Eyes(eyes, colour, 0.3f, 0.34f, 1);
            if (share >= 1) Come();
        }

        void Come()
        {
            attacks = true;
            beganAt = Time.time;
            Sounds.Play(Noise.StalkerCall, at + Vector3.up * 2, 3);
            Feel.Shake(0.5f);
            Startle(at, 45);
            var kind = Great();
            if (Ambushes.Instance != null && Creature.OnGround(at, 8, out var ground)) it = Ambushes.Instance.Champion(kind, ground, Name(kind));
            if (it != null) it.Challenge(); else Attack(Ambushes.Sort.StalkerPack, Danger);
        }

        public override void Beat(float now)
        {
            if (!attacks) { if (!Adventures.Calm && now > beganAt + 9) lasts = Mathf.Min(lasts, now - beganAt + 4); return; } // others were faster: then it does not wait either
            if (it != null ? it.Slain || !it.IsChampion || Older(150, now) : Older(12, now)) { Done = true; Host.Away(it); }
        }
    }

    /// One of the great ones stands on the road and waits for them. It has a name.
    sealed class Champion : Moment
    {
        /// The traitor has sent it.
        public bool Sent;
        /// The name of one that everybody already speaks of; null: any name.
        public string Called;
        Creature it;
        bool rose;

        public override bool Prepare()
        {
            if (Ambushes.Instance == null) return false;
            beganAt = Time.time;
            var path = RoyalPath.Instance;
            int index = Mathf.Min(King.PathIndex + (Forced && !Sent ? 9 : Random.Range(19, 25)), path.Count - 20);
            if (index < King.PathIndex + 5) return false;
            Vector3 way = path.Direction(index), side = new Vector3(way.z, 0, -way.x) * (Dice(0.5f) ? 1 : -1);
            if (!Creature.OnGround(path[index] + side * Random.Range(0.5f, 3.5f), 3, out Place)) return false;
            var kind = Which != null ? (Kind)System.Enum.Parse(typeof(Kind), Which) : Great();
            it = Ambushes.Instance.Champion(kind, Place, Called ?? Name(kind));
            if (it == null) return false;
            At = index;
            if (!Sent) AdventureScreen.Tell(Dice(0.5f) ? "The birds fly up. Something stands on the road." : "The road ahead is empty. Even the flies are gone.", 3);
            Sounds.Play(Noise.FarCall, Place + Vector3.up * 3, 3);
            return true;
        }

        public override void Frame(float dt, float now) { }

        public override void Beat(float now)
        {
            if (it == null || it.Slain || !it.IsChampion) { Done = true; return; }
            float away = Mathf.Min(Walker.Flat(it.Position - King.Position).magnitude, Reach(it.Position));
            if (!rose && (away < 22 || Sent && Older(6, now))) { rose = true; beganAt = now; Startle(it.Position); it.Challenge(); }
            if (Older(rose ? 170 : 240, now) || King.PathIndex > At + 60) { Done = true; Host.Away(it); }
        }
    }

    /// A thunderstorm. In every flash somebody stands between the trees, and in every flash he stands nearer.
    sealed class Storm : Moment
    {
        readonly List<Transform> shades = new List<Transform>();
        Transform bolt;
        Vector3 struck;
        float nextAt, struckAt = -1;
        int flashes, most;
        bool lit;

        public override bool Prepare()
        {
            beganAt = Time.time;
            most = Random.Range(4, 6);
            nextAt = beganAt + 9;
            for (int i = 0; i < 7; i++) { var one = Put(Prop.Shade, King.Position); one.GetComponent<MeshRenderer>().enabled = false; shades.Add(one); }
            bolt = Put(Prop.Bolt, King.Position);
            bolt.gameObject.SetActive(false);
            Host.Turn(NightMood.Thunderstorm);
            AdventureScreen.Tell("A storm comes up. The air tastes of iron.", 3);
            return true;
        }

        public override void Frame(float dt, float now)
        {
            float flash = Adventures.Flash;
            if (struckAt >= 0)
            {
                float since = now - struckAt;
                bool shows = since < 0.34f && (since < 0.1f || since > 0.16f);
                if (bolt.gameObject.activeSelf != shows) bolt.gameObject.SetActive(shows);
                if (shows && Ambushes.Eye != null) bolt.rotation = Quaternion.Euler(0, Yaw(struck - Ambushes.Eye.position), 0);
                float burns = Mathf.Clamp01(since * 2) * Mathf.Clamp01((55 - since) / 12);
                Host.Glow(struck + Vector3.up * (since < 0.4f ? 2 : 1.1f), since < 0.4f ? new Color(0.7f, 0.82f, 1) : new Color(1, 0.5f, 0.16f), since < 0.4f ? 5 : 2, since < 0.4f ? 5 : 2.6f * burns);
                if (since > 0.3f) { Host.Fire(struck, 2.2f * burns); Host.Fire(struck + Vector3.up * 1.2f, 1.5f * burns); }
                if (since > 55) Done = true;
                return;
            }
            if (now > nextAt)
            {
                if (flashes >= most) { Strike(now); return; }
                nextAt = now + Random.Range(4.5f, 8);
                Stand();
                Host.Lightning();
                flashes++;
                if (flashes == 2) Remark(shades[0].position, "There was somebody. In the light. Between the trees.", "I saw them! Did you see them?");
                if (flashes == 4) Remark(shades[0].position, "They are closer. By all saints, they are closer.", "Shields up. Do not blink.");
            }
            bool on = flash > 0.12f;
            if (on == lit) return;
            lit = on;
            foreach (var one in shades) one.GetComponent<MeshRenderer>().enabled = on;
        }

        /// The next flash comes at once, for tests.
        internal void Hurry() => nextAt = 0;

        /// Dark against the fog, before those who look.
        void Stand()
        {
            var eye = Ambushes.Eye;
            float far = Mathf.Lerp(Mathf.Clamp(FogWeather.VisibleDistance * 0.45f, 10, 16), 6.5f, flashes / (float)most);
            Vector3 ahead = eye != null ? Walker.Flat(eye.forward).normalized : King.Heading;
            for (int i = 0; i < shades.Count; i++)
            {
                float angle = i < 4 ? -45 + i * 30 + Random.Range(-12f, 12f) : Random.Range(60f, 300f);
                Vector3 place = Adventures.Feet + Quaternion.Euler(0, angle, 0) * ahead * (far * Random.Range(0.8f, 1.2f));
                bool stands = Creature.OnGround(place, 3, out place) && Cart.Gap(place) > 2 && Life.Nearest(place, 2.2f) == null;
                shades[i].position = stands ? Ground(place) : Vector3.down * 50;
                shades[i].rotation = Quaternion.Euler(0, Yaw(Adventures.Feet - place) + Random.Range(-14f, 14f), 0);
                shades[i].localScale = Vector3.one * Random.Range(0.95f, 1.3f);
            }
        }

        void Strike(float now)
        {
            foreach (var one in shades) one.gameObject.SetActive(false);
            struck = King.Beside(Dice(0.5f) ? Random.Range(6.5f, 10f) : Random.Range(-10f, -6.5f), Random.Range(7f, 13f));
            Place = struck = Ground(struck);
            struckAt = now;
            Put(Prop.Trunk, struck, Random.Range(0f, 360f)).localScale = new Vector3(1.1f, 0.24f, 1.1f); // what is left of the tree
            bolt.position = struck;
            bolt.localScale = new Vector3(26, 34, 1);
            Host.Lightning();
            Sounds.Play(Noise.Thunder, 1);
            Sounds.Play(Noise.GunShot, struck, 2);
            Sounds.Play(Noise.FireUp, struck, 1.6f);
            Feel.Shake(0.9f);
            if (Cart.Instance != null) Cart.Instance.Scare();
            Startle(struck, 45);
            NightLights.Snuff(King.Position, 34, 7);
            if (Adventures.Calm) Attack(Danger > 0.3f && Dice(0.4f) ? Ambushes.Sort.Shield : Ambushes.Sort.Horde, Mathf.Clamp(Danger, 0.2f, 0.75f));
            AdventureScreen.Tell("They were never shadows.", 2.6f);
            Renown.Earn(10, "Stood in the storm");
        }
    }

    /// A tree crashes down across the road. It did not fall by itself.
    sealed class FallenTree : Moment
    {
        enum State { Stands, Falls, Lies, Rolls }
        State state;
        readonly Deed cut = new Deed("cut through the trunk", 7);
        Transform tree;
        Vector3 across, middle;
        float turn, speed, cleared, attackAt, chopAt, swung;
        bool said;

        public override bool Prepare()
        {
            beganAt = Time.time;
            var path = RoyalPath.Instance;
            for (int i = 0; i < 20; i++)
            {
                int index = King.PathIndex + (Forced ? 9 : 17) + i / 2;
                if (index > path.Count - 40) return false;
                Vector3 way = path.Direction(index), side = new Vector3(way.z, 0, -way.x) * (i % 2 == 0 ? 1 : -1);
                Vector3 foot = path[index] + side * Random.Range(3.4f, 4.3f), top = path[index] - side * 3.6f;
                if (!Creature.OnGround(foot, 1, out foot) || !Creature.OnGround(top, 1, out top) || Mathf.Abs(foot.y - top.y) > 1.6f || Mathf.Abs(foot.y - path[index].y) > 0.9f) continue;
                foot = Ground(foot);
                if (Physics.CheckCapsule(foot + Vector3.up * 1.2f, foot + Vector3.up * 5, 0.35f, ~(1 << 2), QueryTriggerInteraction.Ignore) || Physics.CheckCapsule(path[index] + Vector3.up * 1.4f, top + Vector3.up * 1.4f, 0.4f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                At = index;
                Place = foot;
                middle = path[index];
                across = Walker.Flat(top - foot).normalized;
                turn = 0;
                tree = Put(Prop.Trunk, foot, 0);
                if (tree.TryGetComponent<BoxCollider>(out var box)) { box.center = new Vector3(0, 4, 0); box.size = new Vector3(0.5f, 8, 0.5f); }
                Pose();
                return true;
            }
            return false;
        }

        /// Leans over across the road by so many degrees, onto the ground of the other side.
        void Pose()
        {
            float slope = Mathf.Atan2(middle.y - Place.y, Walker.Flat(middle - Place).magnitude) * Mathf.Rad2Deg;
            var axis = Vector3.Cross(Vector3.up, across);
            tree.SetPositionAndRotation(Place + Vector3.up * (0.24f * turn / 90), Quaternion.AngleAxis(swung, Vector3.up) * Quaternion.AngleAxis(Mathf.Min(turn, 89 - slope), axis));
        }

        public override void Frame(float dt, float now)
        {
            if (state == State.Stands)
            {
                if (King.PathIndex < At - 8) return;
                state = State.Falls;
                speed = 1.5f;
                Sounds.Play(Noise.TreeFall, Place + Vector3.up * 2, 2.4f);
                Startle(Place, 40);
                Remark(Place, "The tree! Back! Get back!", "Look out! It is coming down!");
                if (Cart.Instance != null) Cart.Instance.Scare();
            }
            else if (state == State.Falls)
            {
                speed += (6 + turn * 1.15f) * dt;
                turn = Mathf.Min(90, turn + speed * dt);
                Pose();
                if (turn < 88) return;
                state = State.Lies;
                turn = 90;
                Pose();
                tree.GetComponent<BoxCollider>().enabled = true;
                attackAt = now + Random.Range(1.5f, 4);
                Feel.Shake(Mathf.Clamp(1.1f - Reach(middle) * 0.03f, 0.2f, 0.9f));
                if (Volley.Instance != null) for (int i = 0; i < 7; i++) Volley.Instance.Smoke(Place + across * i * 1.1f + Vector3.up * 0.3f, Random.insideUnitSphere * 0.7f + Vector3.up * 0.3f, Random.Range(1.2f, 2.4f), Random.Range(0.8f, 1.6f), new Color(0.35f, 0.32f, 0.28f, 0.3f));
                AdventureScreen.Tell("The road is blocked. Somebody has sawn through that tree.", 3.4f);
                AdventureScreen.Aim("Clear the trunk off the road");
            }
            else if (state == State.Lies)
            {
                // Anywhere along the part that lies on the road.
                float along = Mathf.Clamp(Vector3.Dot(Adventures.Feet - Place, across), 1.2f, 6.8f);
                Vector3 spot = Place + across * along;
                spot.y = Mathf.Lerp(Place.y, middle.y, along / 3.8f);
                bool done = cut.Do(spot, 2.1f);
                if (cut.Done > 0 && Controls.Held(Act.Use) && WorkHands.Struck) { Sounds.Play(Noise.WoodHit, spot, 1); Feel.Shake(0.12f); Bursts.At(spot + Vector3.up * 0.4f, Vector3.up, Bursts.Matter.Bark, 0.8f); }
                Host.Glow(middle + Vector3.up * 0.8f, new Color(1, 0.7f, 0.4f), 0.5f, 0.12f);
                if (!done && cleared < 1) return;
                state = State.Rolls;
                Sounds.Play(Noise.Crunch, spot, 1.6f);
                Sounds.Play(Noise.CartRoll, spot, 1.5f);
                Renown.Earn(done ? 22 : 8, "The road is free");
                CommandScreen.Say("The road is free!");
            }
            else
            {
                swung = Mathf.MoveTowards(swung, 82, dt * 38);
                Pose();
                if (swung >= 82) Done = true;
            }
        }

        public override void Beat(float now)
        {
            if (state == State.Falls || state == State.Lies) { if (King.PathIndex > At - 5) Hold("A tree lies across the road"); } else Hold(null);
            if (state != State.Lies) return;
            if (attackAt > 0 && now > attackAt)
            {
                attackAt = 0;
                if (Adventures.Calm && Dice(0.8f)) { Ambushes.Sort[] who = { Ambushes.Sort.Pack, Ambushes.Sort.Bodies, Ambushes.Sort.Horde, Ambushes.Sort.Stalker }; Attack(who[Random.Range(0, who.Length)], Mathf.Clamp(Danger, 0.12f, 0.7f)); }
            }
            // The men help as soon as nobody attacks them.
            if (!Adventures.Calm || King.PathIndex < At - 9) return;
            int men = 0;
            foreach (var guard in Guard.All) if (guard.Life != null && guard.Life.Standing && (guard.Position - middle).sqrMagnitude < 81) men += guard.Duty == Duty.Axeman ? 3 : 1;
            cleared += Mathf.Min(men, 10) * 0.2f / 170;
            HireMen(now);
            if (!said && men > 2) { said = true; Remark(middle, "Axes! Get that thing off the road!", "Pull! All together now!"); }
        }

        float hiredAt;
        /// Two or three with axes, others take hold of the thin end and heave.
        void HireMen(float now)
        {
            if (now < hiredAt) return;
            hiredAt = now + 9;
            Vector3 way = RoyalPath.Instance.Direction(At), back = Walker.Flat(way - across * Vector3.Dot(way, across)).normalized;
            for (int i = 0; i < 5; i++)
            {
                float along = 2.4f + i * 0.95f;
                Vector3 side = i % 2 == 0 ? back : -back, spot = Place + across * along;
                spot.y = Mathf.Lerp(Place.y, middle.y, along / 3.8f);
                if (Walker.Flat(spot - Adventures.Feet).sqrMagnitude < 1.7f) continue; // the commander's own place
                bool axe = i % 2 == 0;
                Guard.Hire(axe ? Labour.Chop : Labour.Lift, spot + Vector3.up * (axe ? 0.45f : 0.3f), side, Vector3.Cross(Vector3.up, side) * (axe ? 0 : 0.24f), 9.5f, axe ? Held.Axe : Held.None);
            }
        }

        public override bool Seen() => tree != null && Reach(Place) < 60;
        public override bool Lingers => false;
    }

    /// The dead cross the road in a long line. Whoever stands still and lets them pass is given something.
    sealed class Procession : Moment
    {
        const int Many = 11;
        const float Pace = 1.5f, Wide = 12, Apart = 2;
        readonly Transform[] ghosts = new Transform[Many];
        readonly float[] seeds = new float[Many];
        Vector3 middle, across;
        float gone, angryAt = -1, warnedAt;
        bool hummed;

        public override bool Prepare()
        {
            beganAt = Time.time;
            var path = RoyalPath.Instance;
            At = King.PathIndex + (Forced ? 6 : 13);
            if (At > path.Count - 40) return false;
            Vector3 way = path.Direction(At);
            Place = middle = path[At];
            across = Quaternion.Euler(0, Random.Range(-18f, 18f), 0) * new Vector3(way.z, 0, -way.x) * (Dice(0.5f) ? 1 : -1);
            for (int i = 0; i < Many; i++) { ghosts[i] = Put(Prop.Ghost, middle + Vector3.down * 30, Yaw(across)); seeds[i] = Random.value * 20; ghosts[i].localScale = Vector3.one * (i == 0 ? 1.18f : Random.Range(0.78f, 1.08f)); }
            NightLights.Snuff(middle, 30, (Wide * 2 + Many * Apart) / Pace + 3);
            Sounds.Play(Noise.Bell, middle + Vector3.up * 2, 2.6f);
            AdventureScreen.Tell("A bell. The lamps sink. The dead cross the road.", 3.6f);
            AdventureScreen.Tell("Stand still. Lower your weapon.", 3);
            return true;
        }

        static readonly Color pale = new Color(0.55f, 0.8f, 1);

        public override void Frame(float dt, float now)
        {
            if (Done) return;
            bool angry = angryAt >= 0;
            if (!angry) gone += Pace * dt;
            var ground = Terrain.activeTerrain;
            for (int i = 0; i < Many; i++)
            {
                float x = gone - i * Apart - Wide, out_ = Mathf.Abs(x);
                float rises = angry ? 1 - (now - angryAt) / 1.6f : Mathf.Clamp01((Wide - out_) / 3.5f);
                bool shows = rises > 0 && out_ < Wide;
                if (ghosts[i].gameObject.activeSelf != shows) ghosts[i].gameObject.SetActive(shows);
                if (!shows) continue;
                Vector3 at = middle + across * x + Vector3.Cross(Vector3.up, across) * (0.35f * Mathf.Sin(now * 0.5f + seeds[i]));
                at.y = Mathf.Lerp(ghosts[i].position.y, (ground != null ? Mathf.Max(ground.SampleHeight(at) + ground.transform.position.y, out_ < 2.5f ? middle.y : -99) : middle.y) - 2 * (1 - Mathf.SmoothStep(0, 1, rises)) + 0.08f * Mathf.Sin(now * 1.3f + seeds[i]), ghosts[i].position.y < middle.y - 9 ? 1 : 1 - Mathf.Exp(-6 * dt));
                float yaw = angry ? Yaw(Adventures.Feet - at) : Yaw(across);
                ghosts[i].SetPositionAndRotation(at, Quaternion.Euler(angry ? -8 : 3, Mathf.LerpAngle(ghosts[i].eulerAngles.y, yaw, 1 - Mathf.Exp(-7 * dt)), 0));
                if (i % 2 == 0) Host.Glow(ghosts[i].TransformPoint(0, 1, 0.34f), angry ? new Color(1, 0.4f, 0.35f) : pale, i == 0 ? 1.4f : 1.1f, rises * (i == 0 ? 1.4f : 1));
            }
            if (angry) { if (now > angryAt + 1.7f) End(true); return; }
            Hear(Noise.Song, middle + Vector3.up * 1.5f, 1.8f, 6.5f, 9, now);
            if (gone > Wide * 2 + (Many - 1) * Apart) End(false);
        }

        public override void Beat(float now)
        {
            if (Done) return;
            if (King.PathIndex > At - 6 && King.PathIndex <= At + 3) Hold("The dead cross the road"); else Hold(null);
            if (angryAt >= 0 || Saga.Has(Boon.FriendOfTheDead) > 0) return;
            if (!hummed && now > beganAt + 5) { hummed = true; Remark(middle, "Hats off. Do not look at their faces.", "Nobody moves. Nobody breathes.", "My brother... no. No, it cannot be."); }
            if (!Adventures.Calm) { angryAt = now; return; } // a fight chases them away
            float nearest = 99;
            foreach (var ghost in ghosts) if (ghost.gameObject.activeSelf) nearest = Mathf.Min(nearest, Reach(ghost.position));
            bool loud = Sword.Instance != null && Sword.Instance.Striking || Host.Runs || nearest < 1.9f || Arsenal.Instance != null && Arsenal.Instance.Drawn > 0.6f;
            if (!loud || nearest > 17) return;
            if (warnedAt == 0) { warnedAt = now; Sounds.Play(Noise.Whisper, 1); CommandScreen.Say(nearest < 1.9f ? "Step back from them!" : "Be still! They hear you."); return; }
            if (now < warnedAt + 1.6f) return;
            angryAt = now;
            Sounds.Play(Noise.WraithAttack, middle + Vector3.up * 1.5f, 2);
            Feel.Shake(0.5f);
            AdventureScreen.Tell("They turn their faces to you.", 2.5f);
            Startle(middle, 40);
        }

        void End(bool angry)
        {
            Done = true;
            Hold(null);
            foreach (var ghost in ghosts) ghost.gameObject.SetActive(false);
            if (!angry)
            {
                Boons.Cast(Power.Skin, 0.75f, 240, "The blessing of the dead fades");
                AdventureScreen.Tell("The last one bows. What the dead have blessed, the living strike in vain.", 4.5f);
                Host.Loot(middle, 1.5f, "Let the dead pass", ref Holds);
            }
            else if (Adventures.Calm) Attack(Danger > 0.4f ? Ambushes.Sort.Mourner : Ambushes.Sort.Wraith, Mathf.Clamp(Danger, 0.3f, 0.7f));
        }
    }

    /// The moon turns red. For some minutes everything out there is stronger, and every deed counts double.
    sealed class BloodMoon : Moment
    {
        const float Lasts = 165, Rage = 1.17f;
        int waves;
        float nextAt, kings;
        bool on;

        public override bool Prepare()
        {
            beganAt = Time.time;
            nextAt = beganAt + Random.Range(14f, 24f);
            Host.Turn(NightMood.BloodMoon);
            Boons.Cast(Power.Wrath, Rage, Lasts);
            Renown.Worth = 2;
            on = true;
            kings = King.TryGetComponent<Life>(out var life) ? life.Health : 0;
            Sounds.Play(Noise.FarCall, King.Position + Vector3.up * 8 + King.Heading * 20, 3);
            Sounds.Play(Noise.Sting, 0.7f);
            AdventureScreen.Tell("The blood moon rises.", 3, true);
            AdventureScreen.Tell("Until it sets they are stronger, and every deed counts double.", 4);
            Remark(King.Position + Vector3.up * 30, "Look at the moon. Oh no. Look at the moon.", "Red. My father died under a red moon.");
            return true;
        }

        public override void Frame(float dt, float now) { }

        public override void Beat(float now)
        {
            if (Older(Lasts, now)) { Set(); return; }
            if (now < nextAt || waves >= 3 || Older(Lasts - 30, now)) return;
            if (!Adventures.Calm) { nextAt = now + 6; return; }
            nextAt = now + Random.Range(38f, 55f);
            Ambushes.Sort[] who = { Ambushes.Sort.Runner, Ambushes.Sort.Graves, Ambushes.Sort.Pack, Ambushes.Sort.Horde, Ambushes.Sort.Stragglers };
            Attack(who[Random.Range(0, who.Length)], Mathf.Clamp(Danger, 0.15f, 0.6f));
            waves++;
        }

        void Set()
        {
            Done = true;
            Off();
            Host.Turn(NightMood.Moonlight);
            bool whole = King.TryGetComponent<Life>(out var life) && life.Health >= kings * 0.95f;
            Renown.Earn(whole ? 45 : 20, whole ? "Not a scratch on the king" : "Outlived the blood moon");
            AdventureScreen.Tell("The moon is white again.", 3);
        }

        void Off() { if (on) Renown.Worth = 1; on = false; }
        public override void Clear() { Off(); base.Clear(); }
    }

    /// Too many come from behind. The horses run, or the engine does.
    sealed class Chase : Moment
    {
        const int Pack = 7;
        readonly float[] side = new float[Pack], back = new float[Pack], seeds = new float[Pack];
        float gap = 46, lasts, startAt, callAt;
        bool runs, ours, hurt;
        int stopAt;

        public override bool Prepare()
        {
            if (Cart.Instance == null || !Cart.Instance.Carries || King.PathIndex > Cart.Instance.LastStop - 90 || King.PathIndex < 30) return false;
            beganAt = Time.time;
            startAt = beganAt + 7;
            lasts = Random.Range(20f, 28f);
            for (int i = 0; i < Pack; i++) { side[i] = Random.Range(-5f, 5f); back[i] = i * 2.4f + Random.Range(-0.8f, 0.8f); seeds[i] = Random.value * 10; }
            AdventureScreen.Tell("Behind you, howling. Many. Far too many.", 2.8f);
            AdventureScreen.Tell("Climb onto the carriage, or run!", 2.6f, true);
            AdventureScreen.Aim("Keep up with the carriage");
            Sounds.Play(Noise.StalkerCall, Behind(gap), 3);
            Boons.Cast(Power.Swift, 1.15f, 45);
            Remark(Behind(20), "Run! There are dozens of them!", Cart.Instance.Steams ? "Behind us! More wood on the fire!" : "Behind us! Whip the horses!");
            return true;
        }

        static Vector3 Behind(float metres) { var path = RoyalPath.Instance; return path[Mathf.Max(0, King.PathIndex - Mathf.RoundToInt(metres / 2))]; }

        public override void Frame(float dt, float now)
        {
            if (Done) return;
            bool drives = Cart.Instance.Driving;
            if (!runs)
            {
                if (now < startAt && !(Cart.Instance.Seated && now > beganAt + 3)) { gap = Mathf.MoveTowards(gap, 30, dt * 2); Draw(now); return; }
                runs = true;
                stopAt = King.PathIndex;
                startAt = now;
                if (Cart.Instance.Steams) Cart.Instance.Whistle(); else Sounds.Play(Noise.HorseCall, King.Position + Vector3.up * 2 + King.Heading * 4, 1.6f);
                CommandScreen.Say(Cart.Instance.Steams ? "Full steam!" : "The horses run!");
            }
            if (!drives) { ours = true; King.Drive(true); King.Rein(2, 0); } else ours = false;
            float pace = King.Velocity.magnitude;
            gap = Mathf.Clamp(gap + (pace - 3.5f) * dt * 0.8f, 5, 60);
            Draw(now);
            if (Cart.Instance.Stuck || gap < 10 && !hurt) { hurt = true; End(true); return; }
            if (now > startAt + lasts) End(false);
        }

        void Draw(float now)
        {
            var path = RoyalPath.Instance;
            for (int i = 0; i < Pack; i++)
            {
                float metres = (gap + back[i]) / 2;
                int index = King.PathIndex - Mathf.FloorToInt(metres);
                if (index < 2) continue;
                Vector3 at = Vector3.Lerp(path[index], path[index - 1], metres % 1), way = path.Direction(index);
                at += new Vector3(way.z, 0, -way.x) * (side[i] + Mathf.Sin(now * 1.4f + seeds[i]) * 1.2f) + Vector3.up * (0.7f + 0.16f * Mathf.Abs(Mathf.Sin(now * 9 + seeds[i])));
                Host.Eyes(at, new Color(1, 0.22f, 0.1f), 0.1f, 0.12f, 0.9f);
            }
            if (now < callAt) return;
            callAt = now + Random.Range(0.7f, 1.6f);
            Sounds.Play(Random.value < 0.6f ? Noise.StalkerCall : Noise.Scrape, Behind(gap + Random.Range(0f, 8f)), 2.2f);
        }

        void End(bool caught)
        {
            Done = true;
            Release();
            if (caught)
            {
                AdventureScreen.Tell("They have caught up with you!", 2.4f);
                if (Ambushes.Instance != null) Ambushes.Instance.Launch(Ambushes.Sort.Behind, Mathf.Clamp(Danger + 0.15f, 0.3f, 0.8f));
                return;
            }
            Renown.Earn(30, "Outran them");
            AdventureScreen.Tell(Cart.Instance.Steams ? "They fall back. The boiler glows." : "They fall back. The horses steam.", 3.4f);
            if (Dice(0.5f) && Ambushes.Instance != null) Ambushes.Instance.Launch(Kind.Thief, 2, true); // two were faster than the rest
        }

        void Release() { if (ours && King != null) { King.Rein(1, 0); King.Drive(false); } ours = false; }
        public override void Beat(float now) { }
        public override void Clear() { Release(); base.Clear(); }
    }
}
