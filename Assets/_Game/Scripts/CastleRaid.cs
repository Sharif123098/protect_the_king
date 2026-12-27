using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    enum RaidSort { Pack, Dead, Climber, Wraith, Siege, Both, Nothing }

    /// The nights are not quiet, not even behind walls: now and then something tries to get in. Also the change of the watch.
    public sealed partial class CastleLife
    {
        readonly List<Creature> raiders = new List<Creature>();
        Sentry[] garrison = new Sentry[0];
        RaidSort sort, lastSort = RaidSort.Nothing;
        Band raidBand;
        float raidAt, raidBegan, nextWave, watchAt, garrisonAt, changeAt, idleSince, blazeAt;
        int waves, came, garrisonNext, shouts;
        bool brokeIn, foolish, loud;
        static readonly RaidSort[] all = { RaidSort.Pack, RaidSort.Dead, RaidSort.Climber, RaidSort.Wraith, RaidSort.Siege, RaidSort.Both, RaidSort.Nothing };

        /// They come through the gate and everybody hears it, not over the wall in silence.
        public static bool Loud => Instance != null && Instance.loud;

        // ---- The castle's own guards

        void BeginWatch()
        {
            garrison = FindObjectsByType<Sentry>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            foreach (var one in garrison) one.gameObject.SetActive(false);
            changeAt = Time.time + Random.Range(60f, 160f);
        }

        /// One of them after the other: switched on when somebody could see him, or when he is needed.
        void Watches(float now)
        {
            if (garrison.Length == 0 || now < garrisonAt) return;
            garrisonAt = now + 0.1f;
            var one = garrison[garrisonNext = (garrisonNext + 1) % garrison.Length];
            if (one == null) return;
            Vector3 eye = Ambushes.Eye != null ? Ambushes.Eye.position : Vector3.zero;
            bool was = one.gameObject.activeSelf;
            float reach = Home ? was ? 74 : 66 : was ? 50 : 42;
            bool wanted = (one.Position - eye).sqrMagnitude < reach * reach || Raided && Home;
            if (was && !wanted && !one.Calm) return;
            if (was != wanted) one.gameObject.SetActive(wanted);
            if (Home && !Raided && now > changeAt) ChangeOver(now);
        }

        /// Two who stand not too far from each other change their places.
        void ChangeOver(float now)
        {
            changeAt = now + 8;
            if (Sentry.All.Count < 2) return;
            var one = Sentry.All[Random.Range(0, Sentry.All.Count)];
            var other = Sentry.All[Random.Range(0, Sentry.All.Count)];
            if ((one.Position - other.Position).sqrMagnitude > 75 * 75 || !Sentry.Change(one, other)) return;
            changeAt = now + Random.Range(120f, 260f);
            if ((one.Position - player.position).sqrMagnitude < 200) Speech.Say(one.Title, one.Position + Vector3.up * 1.6f, CastleLines.Change, 0.4f);
        }

        // ---- What comes at night

        /// How hard it is now, 0 to 1.
        static float Hard => Mathf.Clamp01(Campaign.Done * 0.14f);

        void BeginRaids()
        {
            foreach (var one in garrison) if (one != null) one.Begin();
            raiders.Clear();
            Raided = false;
            raidAt = Time.time + (Campaign.Done == 0 ? Random.Range(200f, 320f) : Random.Range(150f, 300f));
        }

        void Raids(float now)
        {
            if (Raided) { Raiding(now); return; }
            if (now < raidAt) return;
            if (Campaign.Phase != Phase.Castle || Campaign.Asking || Story.Plays || Journey.Over || Guard.Alarmed || Choice.Open || CastleGate.Instance == null) { raidAt = now + Random.Range(12f, 30f); return; }
            RaidSort next;
            do next = all[Random.Range(0, all.Length)];
            while (next == lastSort || Campaign.Done == 0 && (next == RaidSort.Siege || next == RaidSort.Both || next == RaidSort.Wraith) || Campaign.Done < 2 && next == RaidSort.Siege || next == RaidSort.Nothing && Random.value < 0.4f);
            StartRaid(next);
        }

        /// For tests: a raid of this sort now.
        internal string StartRaid(string name) => System.Enum.TryParse(name, out RaidSort which) ? StartRaid(which) : "no such raid";

        string StartRaid(RaidSort which)
        {
            var spots = CastleSpots.Instance;
            var pack = Ambushes.Instance;
            if (spots == null || pack == null || !Home || Raided) return "not now";
            float now = Time.time;
            sort = lastSort = which;
            raidBegan = now;
            raidBand = new Band { sprung = true, patience = Random.Range(8f, 20f), later = Random.Range(5f, 12f), runners = Random.Range(0, 0.1f + 0.4f * Hard) };
            raiders.Clear();
            came = shouts = 0;
            brokeIn = foolish = false;
            waves = which == RaidSort.Siege ? 2 + Campaign.Done / 3 : 0;
            nextWave = now + 38;
            blazeAt = 0;
            idleSince = now;
            loud = which != RaidSort.Climber && which != RaidSort.Wraith;
            Raided = true;
            DropChore();
            if (loud)
            {
                int front = spots.Nearest(Nook.Front, CastleGate.Place);
                Front = front >= 0 ? spots[front].at : CastleGate.Place + CastleGate.Inward * 9;
                From = CastleGate.Place - CastleGate.Inward * 14;
            }
            else
            {
                int breach = spots.Some(Nook.Breach, player.position, 18, 90);
                if (breach < 0) breach = spots.Some(Nook.Hide, player.position, 15, 90);
                From = Front = breach >= 0 ? spots[breach].at : CastleGate.Place;
            }
            int hard = Mathf.Min(4, Campaign.Done);
            switch (which)
            {
                case RaidSort.Pack: Send(Kind.Crawler, Random.Range(3, 5) + hard, false); if (hard > 1) Send(Kind.Stalker, 1, false); break;
                case RaidSort.Dead: Send(Kind.Zombie, Random.Range(4, 6) + hard, false); break;
                case RaidSort.Climber: Send(Kind.Stalker, hard > 2 ? 2 : 1, true); break;
                case RaidSort.Wraith: Send(Kind.Wraith, 1, true); if (hard > 2) Send(Kind.Crawler, 2, true); break;
                case RaidSort.Siege: Send(Kind.Zombie, 4, false); Send(Kind.Crawler, 2 + hard / 2, false); break;
                case RaidSort.Both: Send(Kind.Crawler, 2 + hard / 2, false); Send(Kind.Crawler, 2 + hard / 2, true); break;
            }
            Alarm();
            return which + ", " + came + " of them";
        }

        /// Horn and bell, and a shout from where it is seen.
        void Alarm()
        {
            Vector3 at = loud ? CastleGate.Place + CastleGate.Inward * 4 : From;
            Sounds.Play(Noise.Horn, at + Vector3.up * 4, 2);
            Sounds.Play(Noise.Bell, King.Instance.Position + Vector3.up * 20, 1.4f);
            Speech.Say("Gate guard", at + Vector3.up * 2, CastleLines.OfRaid(sort), 1);
            AdventureScreen.Aim(loud ? "Hold the outer gate" : "Something is inside the walls. Find it");
            CommandScreen.Say((loud ? "The outer gate" : "The wall") + ": " + Whither(at));
        }

        /// Where that is, for somebody who looks as the commander does.
        string Whither(Vector3 place)
        {
            Vector3 to = Walker.Flat(place - player.position);
            float angle = Vector3.SignedAngle(Walker.Flat(player.forward), to, Vector3.up), wide = Mathf.Abs(angle);
            return (wide < 35 ? "straight ahead" : wide > 140 ? "behind you" : angle > 0 ? "to your right" : "to your left") + ", " + Mathf.RoundToInt(to.magnitude / 5) * 5 + " paces.";
        }

        void Send(Kind kind, int many, bool overTheWall)
        {
            var spots = CastleSpots.Instance;
            for (int i = 0; i < many; i++)
            {
                int spot = -1;
                for (int k = 0; k < 6; k++) { spot = overTheWall ? spots.Some(Nook.Breach, Front, 0, 60) : spots.Some(Nook.Outside, CastleGate.Place, 0, 90); if (spot >= 0 && !Ambushes.InView(spots[spot].at, 1.4f)) break; }
                if (spot < 0) continue;
                Vector3 place = spots[spot].at + Town.Some(3);
                if (!Creature.OnGround(place, 3, out place)) place = spots[spot].at;
                var one = Ambushes.Instance.Raider(kind, place, overTheWall ? King.Instance.Position : CastleGate.Place, raidBand);
                if (one == null) continue;
                raiders.Add(one);
                came++;
            }
        }

        void Raiding(float now)
        {
            if (Journey.Over) return;
            int left = 0, inside = 0;
            Creature last = null;
            foreach (var one in raiders)
            {
                if (!one.Raids && !one.Stirs) continue;
                left++;
                last = one;
                if (Vector3.Dot(one.Position - CastleGate.Place, CastleGate.Inward) > 14) inside++;
            }
            if (left > 0) idleSince = now;
            if (sort == RaidSort.Nothing) { if (now > raidBegan + 22) { foolish = true; EndRaid(true); } return; }

            if (loud && CastleGate.Broken && !brokeIn)
            {
                brokeIn = true;
                Speech.Say("Gate guard", CastleGate.Place + CastleGate.Inward * 4 + Vector3.up * 2, CastleLines.Broken, 1);
                Sounds.Play(Noise.Horn, CastleGate.Place + Vector3.up * 4, 1.6f);
            }
            if (loud && CastleGate.Shut) Brace(now);
            if (waves > 0 && (now > nextWave || left < 2 && now > raidBegan + 15))
            {
                waves--;
                nextWave = now + Random.Range(30f, 45f);
                int hard = Mathf.Min(4, Campaign.Done);
                Send(Random.value < 0.5f ? Kind.Zombie : Kind.Crawler, 3 + hard / 2, false);
                if (Random.value < 0.5f) Send(Kind.Stalker, 1, false);
                Speech.Say("Gate guard", CastleGate.Place + CastleGate.Inward * 4 + Vector3.up * 2, "There are more of them!", 0.9f);
            }
            // Some get past everybody: the stores burn.
            if (blazeAt == 0 && inside > 0 && now > raidBegan + 25) blazeAt = now + Random.Range(6f, 16f);
            if (blazeAt > 0 && now > blazeAt && inside > 0) { blazeAt = float.MaxValue; if (Random.value < 0.35f + Hard * 0.4f) Ignite(now); }
            // The last one hides, or they have lost heart.
            if (left > 0 && now > raidBegan + 150 + waves * 30) foreach (var one in raiders) if (one.Lives) one.Flee();
            if (last != null && now > raidBegan + 50 + shouts * 25 && left <= 2 && waves == 0) { shouts++; Point(last); }
            if (left == 0 && waves == 0 && now > idleSince + 2.5f) EndRaid(true);
        }

        /// Somebody has seen the last of them.
        void Point(Creature last) { AdventureScreen.Aim("One is left, " + Whither(last.Position)); }

        /// The commander may lean against the gate too: then it holds longer.
        void Brace(float now)
        {
            Vector3 to = Walker.Flat(CastleGate.Place - player.position);
            if (to.sqrMagnitude > 3.4f * 3.4f || Vector3.Dot(player.forward, CastleGate.Inward) > 0.3f) return;
            if (!Prompts.Offer(Tell("brace the gate", true), CastleGate.Whole, 3) || !Controls.Held(Act.Use)) return;
            CastleGate.Brace(Time.deltaTime);
        }

        void EndRaid(bool held)
        {
            if (!Raided) return;
            float now = Time.time;
            Raided = false;
            raidAt = now + Random.Range(240f, 480f);
            foreach (var one in raiders) if (one.Lives) one.Flee();
            raiders.Clear();
            CastleGate.Mend();
            if (!held) { Quench(false); return; }
            AdventureScreen.Aim("");
            if (foolish) { Speech.Say("Gate guard", CastleGate.Place + CastleGate.Inward * 4 + Vector3.up * 2, CastleLines.Foolish, 0.9f); CommandScreen.Say("A false alarm."); return; }
            int points = 15 + came * 5 + Campaign.Done * 4 - (brokeIn ? 5 : 0);
            Score.Win(points, brokeIn ? "The castle is cleared" : "The castle holds");
            Renown.Earn(8 + came * 2, "The castle holds");
            foreach (var one in Sentry.All) if (Random.value < 0.7f) one.Cheer();
            Guard near = null;
            foreach (var guard in Guard.All) { guard.CheerAtHome(); if (near == null || (guard.Position - player.position).sqrMagnitude < (near.Position - player.position).sqrMagnitude) near = guard; }
            if (near != null) Speech.Say(near, CastleLines.Won, 0.8f);
            Sounds.Play(Noise.Won, 0.5f);
        }

        // ---- Fire in the stores

        GameObject blaze;
        Vector3 blazeBy;
        float blazeLeft, blazeBegan;

        void Ignite(float now)
        {
            var spots = CastleSpots.Instance;
            int stall = spots.Some(Nook.Stall, player.position, 0, 300);
            var pattern = GameObject.Find("Cauldron");
            if (stall < 0 || pattern == null || pattern.transform.childCount == 0 || blaze != null) return;
            blaze = new GameObject("Blaze");
            Vector3 place = spots[stall].at + spots.Way(stall) * 1.4f;
            blaze.transform.position = place;
            for (int i = 0; i < 6; i++)
            {
                var flame = Instantiate(pattern.transform.GetChild(0).gameObject, blaze.transform);
                Vector3 off = Quaternion.Euler(0, i * 61, 0) * Vector3.forward * (i * 0.17f);
                flame.transform.localPosition = off;
                flame.transform.localScale = Vector3.one * Random.Range(1.6f, 2.8f);
                flame.transform.localRotation = Quaternion.Euler(0, i * 80, 0);
            }
            var glow = blaze.AddComponent<Light>();
            glow.color = new Color(1, 0.55f, 0.2f);
            glow.range = 14;
            glow.intensity = 9;
            glow.shadows = LightShadows.None;
            blazeBy = place;
            blazeLeft = 1;
            blazeBegan = now;
            Sounds.Play(Noise.FireUp, place, 1.6f);
            Speech.Say("Porter", place + Vector3.up * 2, CastleLines.Burns, 0.9f);
        }

        /// Every frame while it burns: the commander and whoever stands near beats it out.
        void Burn(float now)
        {
            if (blaze == null) return;
            float flicker = 0.85f + 0.3f * Mathf.PerlinNoise(now * 5, 3);
            blaze.transform.localScale = Vector3.one * (Mathf.Lerp(0.4f, 1.1f, blazeLeft) * (0.94f + 0.08f * flicker));
            if (blaze.TryGetComponent<Light>(out var glow)) glow.intensity = 9 * blazeLeft * flicker;
            if ((player.position - blazeBy).sqrMagnitude < 14 && Prompts.Offer(Tell("beat out the fire", true), 1 - blazeLeft, 3) && Controls.Held(Act.Use)) blazeLeft -= Time.deltaTime / 5;
            if (blazeLeft <= 0) { Quench(true); return; }
            if (now > blazeBegan + 75) { Quench(false); Score.Win(-Mathf.Min(Score.Points, 15), "The stores have burnt"); }
        }

        void Quench(bool byHim)
        {
            if (blaze == null) return;
            Destroy(blaze);
            blaze = null;
            if (!byHim) return;
            Sounds.Play(Noise.Release, blazeBy, 0.6f);
            Score.Win(15, "The stores are saved");
            Speech.Say("Porter", blazeBy + Vector3.up * 1.6f, "The flour is saved, Captain! Tomorrow you get the first loaf.", 0.7f);
        }
    }
}
