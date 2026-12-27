using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// An old chest. Most hold something; some are watched, some bite. Whoever looks first can tell which.
    sealed class OldChest : Adventure
    {
        enum Kind { Plain, Guarded, Trap, Mimic, Treasure }
        Kind kind;
        readonly Deed open = new Deed("open the chest", 1.4f);
        Transform chest, lid, lamp, jaw;
        Threat threat;
        bool opened, seen, told;
        float swing, biteAt, snap;
        readonly bool rich;

        public OldChest() { }
        /// The treasure a ghost leads to.
        public OldChest(Vector3 there) { rich = true; Place = there; }
        public override bool Lingers => true;

        public override bool Prepare()
        {
            if (!rich && !Find(At, 4.2f, 13, 0.8f, out Place)) return false;
            float dice = Random.value;
            kind = rich ? Kind.Treasure : Which != null ? (Kind)System.Enum.Parse(typeof(Kind), Which) : dice < 0.42f ? Kind.Plain : dice < 0.62f ? Kind.Guarded : dice < 0.82f ? Kind.Trap : Kind.Mimic;
            float yaw = ToRoad + Random.Range(-50f, 50f);
            chest = Put(Prop.Chest, Place, yaw, true);
            lid = Put(Prop.Lid, chest.TransformPoint(0, 0.44f, -0.26f), yaw);
            // What gives it away.
            if (kind == Kind.Trap) Put(Prop.Skeleton, Ground(Place + chest.TransformDirection(0.35f, 0, 1.35f)), yaw + Random.Range(-40f, 40f));
            if (kind == Kind.Guarded) for (int i = 0; i < 3; i++) Put(Prop.Mound, Ground(Place + Quaternion.Euler(0, yaw + 70 + i * 100 + Random.Range(-20f, 20f), 0) * Vector3.forward * Random.Range(2.2f, 3.2f)), Random.Range(0f, 360f));
            if (kind == Kind.Plain || kind == Kind.Trap || rich) lamp = Put(Prop.Lantern, Ground(Place + chest.TransformDirection(Random.value < 0.5f ? 0.75f : -0.75f, 0, 0.25f)), Random.Range(0f, 90f));
            return true;
        }

        public override void Frame(float dt, float now)
        {
            if (lamp != null) Host.Glow(lamp.position + Vector3.up * 0.16f, new Color(1, 0.6f, 0.24f), 1, 0.9f);
            else if (!opened) Host.Glow(Place + Vector3.up * 0.5f, kind == Kind.Mimic ? new Color(0.65f, 0.9f, 0.3f) : new Color(1, 0.8f, 0.36f), 0.75f, 0.32f + 0.25f * Mathf.Sin(now * 1.7f));
            if (threat != null) { Snap(dt, now); return; }
            swing = Mathf.MoveTowards(swing, opened ? 1 : 0, dt * 1.7f);
            lid.rotation = chest.rotation * Quaternion.Euler(-108 * Mathf.SmoothStep(0, 1, swing), 0, 0);
            if (opened) { Host.Glow(Place + Vector3.up * 0.55f, new Color(1, 0.78f, 0.3f), 0.8f, Mathf.Clamp01(1.4f - (now - biteAt) * 0.12f)); return; }
            if (open.Do(Place, 2.1f)) Open(now);
        }

        public override void Beat(float now)
        {
            if (opened) return;
            float away = Reach(Place);
            if (!seen && away < 20 && Ambushes.InView(Place, 0.5f))
            {
                seen = true;
                Remark(Place, "There is a chest over there, captain.", "Somebody left a chest behind. Who does that?", "A chest! Careful. Nothing out here is a gift.");
            }
            if (told || away > 6 || kind == Kind.Plain || rich) return;
            told = true;
            if (kind == Kind.Trap) Remark(Place, "He opened it before us. Look at the arrow.", "Dead men around a chest. Think twice.");
            else if (kind == Kind.Guarded) Remark(Place, "Fresh graves around it. I do not like this.", "Somebody lies here, and watches it.");
            else Remark(Place, "Did it just... breathe?", "There are no hinges on that chest.");
        }

        void Open(float now)
        {
            opened = true;
            biteAt = now;
            Sounds.Play(Noise.ChestOpen, Place + Vector3.up * 0.4f);
            if (kind == Kind.Mimic) { Wake(now); return; }
            Done = true;
            if (kind == Kind.Trap)
            {
                Host.Hurt(16, Place);
                Feel.Shake(0.5f);
                Sounds.Play(Noise.ArrowHit, Place, 1);
                if (Volley.Instance != null) for (int i = 0; i < 4; i++) Volley.Instance.Smoke(Place + Vector3.up * 0.6f + Random.insideUnitSphere * 0.3f, Vector3.up * 0.4f + Random.insideUnitSphere * 0.4f, Random.Range(2.5f, 4), 1.4f, new Color(0.35f, 0.5f, 0.2f, 0.4f));
                CommandScreen.Say("A trap!");
                Host.Loot(Place, 0.7f, "Took the bait", ref Holds);
                return;
            }
            Host.Loot(Place, kind == Kind.Plain ? 1 : 1.8f, kind == Kind.Guarded ? "Robbed the dead" : rich ? "The ghost's treasure" : "Treasure found", ref Holds);
            if (kind != Kind.Guarded) return;
            Sounds.Play(Noise.ZombieCall, Place, 1.5f);
            AdventureScreen.Tell("The graves around it open.", 2.5f);
            Startle(Place);
            Attack(Ambushes.Sort.Graves, Mathf.Clamp(Danger, 0.15f, 0.6f));
        }

        // ---- The one that bites

        void Wake(float now)
        {
            jaw = Put(Prop.Jaw, Place, chest.eulerAngles.y);
            threat = chest.gameObject.AddComponent<Threat>();
            threat.Setup("Mimic", 85, false, 0.5f);
            threat.Struck += Hit;
            threat.Fell += Fell;
            Host.Hurt(14, Place);
            Feel.Shake(0.7f);
            Sounds.Play(Noise.CrawlerAttack, Place, 1.4f);
            CommandScreen.Say("It has teeth!");
            Startle(Place);
            biteAt = now + 1.6f;
        }

        void Hit(Vector3 from) { snap = 0.4f; Sounds.Play(Noise.WoodHit, Place, 1); }

        void Fell()
        {
            Done = true;
            Sounds.Play(Noise.CrawlerDie, Place, 1.2f);
            jaw.gameObject.SetActive(false);
            biteAt = Time.time;
            Unthreat();
            Host.Loot(Place, 2, "Mimic slain", ref Holds);
        }

        void Snap(float dt, float now)
        {
            snap = Mathf.MoveTowards(snap, 0, dt * 1.6f);
            chest.rotation = Quaternion.RotateTowards(chest.rotation, Quaternion.Euler(0, Yaw(Adventures.Feet - Place), 0), dt * 70);
            jaw.rotation = chest.rotation;
            lid.position = chest.TransformPoint(0, 0.44f, -0.26f);
            lid.rotation = chest.rotation * Quaternion.Euler(-Mathf.Max(4, 28 + 22 * Mathf.Abs(Mathf.Sin(now * 3.1f)) - 40 * snap), 0, 0);
            Host.Glow(Place + Vector3.up * 0.5f, new Color(0.6f, 0.95f, 0.25f), 0.8f, 0.8f);
            if (now < biteAt || Reach(Place) > 2.1f) return;
            biteAt = now + Random.Range(1.5f, 2.3f);
            snap = 1;
            Sounds.Play(Noise.CrawlerAttack, Place, 1);
            Host.Hurt(11, Place);
        }

        void Unthreat()
        {
            if (threat == null) return;
            threat.Struck -= Hit;
            threat.Fell -= Fell;
            Object.Destroy(threat);
            threat = null;
        }

        public override void Clear() { Unthreat(); base.Clear(); }
    }

    /// A small stone house for somebody holy. Who kneels there may take one of three gifts.
    sealed class Shrine : Adventure
    {
        static readonly (string name, string words)[] gifts =
        {
            ("Edge of dawn", "Your blows hurt a third more for five minutes."), ("Skin of stone", "Blows hurt you a third less for five minutes."), ("Clear night", "The fog draws back for five minutes."),
            ("Peace", "What comes for you is weaker for four minutes."), ("Mercy", "Every wound is closed now, and the fallen rise."), ("Winged heels", "You run faster for six minutes."), ("Blood price", "A third of your life for much renown. It hurts.")
        };
        static readonly Color[] flames = { new Color(1, 0.72f, 0.36f), new Color(0.55f, 0.8f, 1), new Color(0.8f, 0.6f, 1), new Color(0.6f, 1, 0.7f) };
        readonly Deed pray = new Deed("kneel at the shrine");
        readonly int[] offers = new int[3];
        Transform shrine;
        Color flame;
        float spent = -1;
        bool seen;
        public override bool Lingers => true;

        public override bool Prepare()
        {
            if (!Find(At, 3.8f, 10, 1, out Place)) return false;
            shrine = Put(Prop.Shrine, Place, ToRoad + Random.Range(-20f, 20f), true);
            flame = flames[Random.Range(0, flames.Length)];
            int many = 0;
            while (many < 3) { int one = Random.Range(0, gifts.Length); if (System.Array.IndexOf(offers, one, 0, many) < 0) offers[many++] = one; }
            return true;
        }

        public override void Frame(float dt, float now)
        {
            float left = spent < 0 ? 1 : Mathf.Clamp01(1 - (now - spent) / 4);
            Host.Glow(shrine.TransformPoint(0, 0.55f, 0.3f), flame, 1.15f, left * 1.1f);
            if (spent >= 0) return;
            Hear(Noise.Choir, Place + Vector3.up, 1.5f, 9, 17, now);
            if (pray.Do(Place, 2.3f, true))
                Choice.Ask("The shrine listens", "Take one gift. The others go out with the candles.", true, card => { if (card >= 0) Bless(offers[card]); }, gifts[offers[0]].name, gifts[offers[0]].words, gifts[offers[1]].name, gifts[offers[1]].words, gifts[offers[2]].name, gifts[offers[2]].words);
        }

        public override void Beat(float now)
        {
            if (seen || Reach(Place) > 22 || !Ambushes.InView(Place, 1)) return;
            seen = true;
            Remark(Place, "Candles. Who lights candles out here?", "A shrine. My mother would make me kneel.", "Say a word for us too, captain.");
        }

        void Bless(int gift)
        {
            spent = Time.time;
            Done = true;
            Sounds.Play(Noise.Chime, 1);
            Sounds.Play(Noise.Choir, 0.8f);
            switch (gift)
            {
                case 0: Boons.Cast(Power.Arm, 1.34f, 300, "The edge of dawn fades"); break;
                case 1: Boons.Cast(Power.Skin, 0.66f, 300, "The skin of stone crumbles"); break;
                case 2: Boons.Cast(Power.Lifted, 0.5f, 300, "The fog comes back"); break;
                case 3: Boons.Cast(Power.Wrath, 0.72f, 240, "The peace is over"); break;
                case 4: Host.HealAll(1); break;
                case 5: Boons.Cast(Power.Swift, 1.16f, 360, "Your feet grow heavy again"); break;
                default: Host.Hurt(0.33f, Place, true); Renown.Earn(45, "Blood price"); break;
            }
            AdventureScreen.Tell(gifts[gift].name + ".", 2.4f, true);
        }
    }

    /// A grave beside the road: with a sword in it, with a riddle on it, or with a bell that rings although nobody pulls it.
    sealed class OldGrave : Adventure
    {
        enum Kind { Sword, Riddle, Bell }
        static readonly (string words, string right, string wrong, string alsoWrong)[] riddles =
        {
            ("I grow when you feed me, and I die when I drink.", "Fire", "A wolf", "The king"), ("The more you take from me, the larger I become.", "A grave", "Hunger", "A treasure"),
            ("I follow you all day and leave you at night.", "Your shadow", "Your guard", "The road"), ("Everybody brings me along, and I stay when he is gone.", "A name", "A sword", "A secret"),
            ("I have a neck but no head, and I warm you from within.", "A bottle", "A hanged man", "A shirt"), ("Who makes me does not need me. Who needs me does not know it.", "A coffin", "A crown", "A lie"),
            ("I speak every language and have never learned one.", "The echo", "The dead", "The priest"), ("I am always coming and never here.", "Tomorrow", "The enemy", "The wind"), ("Say my name, and I am gone.", "Silence", "A ghost", "An oath")
        };
        Kind kind;
        Deed deed;
        Transform sword;
        bool seen, answered;
        float doneAt, rise;
        int riddle;
        public override bool Lingers => true;

        public override bool Prepare()
        {
            if (!Find(At, 3.8f, 11, 1.1f, out Place)) return false;
            kind = Which != null ? (Kind)System.Enum.Parse(typeof(Kind), Which) : (Kind)Random.Range(0, 3);
            float yaw = ToRoad + Random.Range(-35f, 35f);
            var turn = Quaternion.Euler(0, yaw, 0);
            Put(Prop.Mound, Place, yaw);
            if (kind != Kind.Bell || Dice(0.5f)) Put(Prop.Stone, Ground(Place + turn * new Vector3(0, 0, -1.15f)), yaw, true);
            if (kind == Kind.Sword) sword = Put(Prop.OldSword, Place + turn * new Vector3(0, 0.12f, 0.3f), yaw + Random.Range(-15f, 15f));
            if (kind == Kind.Bell) Put(Prop.BellPost, Ground(Place + turn * new Vector3(-0.62f, 0, -0.85f)), yaw);
            deed = kind == Kind.Sword ? new Deed("pull out the sword", 2.4f) : kind == Kind.Riddle ? new Deed("read the stone") : new Deed("dig", 4);
            riddle = Random.Range(0, riddles.Length);
            return true;
        }

        static readonly Color pale = new Color(0.5f, 0.78f, 1);

        public override void Frame(float dt, float now)
        {
            if (kind == Kind.Sword && sword != null)
            {
                Host.Glow(sword.position + Vector3.up * 0.75f, pale, 0.9f, answered ? Mathf.Clamp01(1 - (now - doneAt)) : 0.7f + 0.2f * Mathf.Sin(now * 1.2f) + deed.Done);
                rise = answered ? Mathf.MoveTowards(rise, 1.4f, dt * 1.6f) : deed.Done * 0.18f;
                sword.position = new Vector3(sword.position.x, Place.y + 0.12f + rise, sword.position.z);
                if (answered && now > doneAt + 0.9f) { sword.gameObject.SetActive(false); sword = null; }
            }
            else if (!answered) Host.Glow(Place + Vector3.up * (kind == Kind.Bell ? 1 : 0.35f), kind == Kind.Bell ? new Color(1, 0.86f, 0.5f) : new Color(0.6f, 1, 0.75f), 0.8f, 0.5f + 0.18f * Mathf.Sin(now * 2.1f));
            if (answered) return;
            if (kind == Kind.Bell) Hear(Noise.Bell, Place + Vector3.up, 2.2f, 3.5f, 8, now);
            else if (kind == Kind.Riddle) Hear(Noise.Whisper, Place + Vector3.up * 0.5f, 1.4f, 7, 13, now);
            if (!deed.Do(Place, 2.3f, kind == Kind.Riddle)) return;
            if (kind == Kind.Sword) Pull(now);
            else if (kind == Kind.Bell) Dig(now);
            else Ask();
        }

        public override void Beat(float now)
        {
            if (seen || Reach(Place) > (kind == Kind.Bell ? 36 : 20) || kind != Kind.Bell && !Ambushes.InView(Place, 0.8f)) return;
            seen = true;
            if (kind == Kind.Bell) Remark(Place, "Do you hear the bell? Nobody rings a bell out here.", "They tie bells to graves, in case somebody wakes up down there.");
            else if (kind == Kind.Sword) Remark(Place, "A sword in a grave. Leave it, captain. Or don't.", "Whoever lies there wanted to keep that sword.");
            else Remark(Place, "There is something written on that stone.", "The stone whispers. I am not making this up.");
        }

        void Over(float now) { answered = Done = true; doneAt = now; }

        void Pull(float now)
        {
            Over(now);
            Sounds.Play(Noise.SteelHit, Place + Vector3.up, 1);
            Boons.Cast(Power.Arm, 1.22f, 99999);
            AdventureScreen.Tell("The sword of a dead king.", 3, true);
            AdventureScreen.Tell("Its edge stays on your own blade until the end of the way.", 3.5f);
            Host.Loot(Place, 1, "Took the dead king's sword", ref Holds);
            if (!Dice(0.65f)) return;
            AdventureScreen.Tell("He wants it back.", 2.2f);
            Startle(Place);
            Attack(Ambushes.Sort.Graves, Mathf.Clamp(Danger + 0.1f, 0.2f, 0.7f));
        }

        void Dig(float now)
        {
            Over(now);
            if (Which == null && Dice(0.4f))
            {
                Sounds.Play(Noise.ZombieAttack, Place, 1.4f);
                Feel.Shake(0.5f);
                AdventureScreen.Tell("He has been dead for a long time. He rang all the same.", 3);
                Startle(Place);
                Attack(Ambushes.Sort.Graves, 0.15f);
                Host.Loot(Place, 0.8f, "Opened the grave", ref Holds);
                return;
            }
            Sounds.Play(Noise.Breath, Place, 1);
            AdventureScreen.Tell("He is alive! They buried him alive.", 3);
            var saved = new LostSoul(Place) { Holds = Holds };
            if (Host.Follow(saved, At)) { Holds = false; Renown.Earn(20, "Dug out alive"); }
            else Host.Loot(Place, 1.6f, "Dug out alive", ref Holds);
        }

        void Ask()
        {
            var one = riddles[riddle];
            int right = Random.Range(0, 3);
            string Card(int i) => i == right ? one.right : (i + 3 - right) % 3 == 1 ? one.wrong : one.alsoWrong;
            Choice.Ask("The stone asks", "\"" + one.words + "\"", true, card =>
            {
                if (card < 0) return;
                Over(Time.time);
                if (card == right)
                {
                    AdventureScreen.Tell("The stone is content. Something lies behind it.", 3);
                    Host.Loot(Place, 1.7f, "Solved the riddle", ref Holds);
                    return;
                }
                Sounds.Play(Noise.ZombieCall, Place, 1.6f);
                AdventureScreen.Tell("Wrong. The answer was: " + one.right.ToLowerInvariant() + ". They come to tell you.", 3.5f);
                Startle(Place);
                Attack(Ambushes.Sort.Graves, Mathf.Clamp(Danger, 0.15f, 0.55f));
            }, Card(0), "", Card(1), "", Card(2), "");
        }
    }

    /// Others camped here before. Their letter tells what waits further on, and it is true.
    sealed class LostCamp : Adventure
    {
        readonly Deed read = new Deed("read the letter");
        Transform letter;
        Vector3 fire;
        bool seen, warm;
        public override bool Lingers => true;

        public override bool Prepare()
        {
            if (!Find(At, 5.5f, 13, 1.7f, out Place)) return false;
            float yaw = ToRoad + Random.Range(-40f, 40f);
            var turn = Quaternion.Euler(0, yaw, 0);
            Put(Prop.Tent, Ground(Place - turn * Vector3.forward * 1.1f), yaw, true);
            fire = Ground(Place + turn * new Vector3(Random.Range(-0.7f, 0.7f), 0, 1.7f));
            Put(Prop.Embers, fire, yaw + 180 + Random.Range(-30f, 30f));
            letter = Put(Prop.Letter, Ground(Place + turn * new Vector3(Dice(0.5f) ? 1.7f : -1.7f, 0, 1.1f)), Random.Range(0f, 360f), true);
            if (Dice(0.55f)) Put(Prop.Skeleton, Ground(Place + turn * new Vector3(Dice(0.5f) ? 2.2f : -2.2f, 0, 2.6f)), Random.Range(0f, 360f));
            return true;
        }

        public override void Frame(float dt, float now)
        {
            Host.Glow(fire + Vector3.up * 0.3f, new Color(1, 0.42f, 0.14f), 1.1f, warm ? 1.9f : 0.8f);
            Host.Fire(fire + Vector3.up * 0.05f, warm ? 0.85f : 0.3f);
            if (Done) return;
            Host.Glow(letter.position + Vector3.up * 0.55f, new Color(1, 0.9f, 0.65f), 0.4f, 0.25f);
            if (!read.Do(letter.position, 2, true)) return;
            Choice.Ask("A letter, half burnt", Host.Rumour(), false, card =>
            {
                Done = true;
                if (card == 0) { Host.Loot(Place, 1.2f, "Searched the camp", ref Holds); return; }
                warm = true;
                Sounds.Play(Noise.FireUp, fire, 0.8f);
                Host.HealAll(0.5f, false);
                AdventureScreen.Tell("The fire burns once more. It does you all good.", 3);
                if (Holds) Host.Loot(Place, 0.4f, "In the ashes", ref Holds);
            }, "Search the tent", "Whoever slept here needs nothing any more.", "Stir up the fire", "Half of every wound closes.");
        }

        public override void Beat(float now)
        {
            if (seen || Reach(Place) > 24 || !Ambushes.InView(Place, 1)) return;
            seen = true;
            Remark(Place, "A camp. The fire still glows, and nobody is here.", "They left everything behind. Even their boots.", "Look for a letter, captain. People always write letters.");
        }
    }

    /// Wood for a fire that can be seen from the castle. Its light drives off the fog and everything that hides in it.
    sealed class Beacon : Adventure
    {
        readonly Deed light = new Deed("light the beacon", 2.6f);
        Vector3 bowl;
        float litAt = -1, smokeAt;
        bool seen;
        public override bool Lingers => true;
        public override bool Seen() => base.Seen() || litAt >= 0 && Time.time < litAt + 100 && Reach(Place) < 80;

        public override bool Prepare()
        {
            if (!Find(At, 4.5f, 11, 1.1f, out Place)) return false;
            Put(Prop.Beacon, Place, Random.Range(0f, 360f), true);
            bowl = Place + Vector3.up * 2.35f;
            return true;
        }

        public override void Frame(float dt, float now)
        {
            if (litAt < 0)
            {
                Host.Glow(bowl + Vector3.down * 0.15f, new Color(1, 0.4f, 0.12f), 0.7f, 0.35f + light.Done);
                if (light.Do(Place, 2.4f)) Light(now);
                return;
            }
            float burns = Mathf.Clamp01((now - litAt) / 1.2f) * Mathf.Clamp01((litAt + 105 - now) / 15);
            Host.Glow(bowl + Vector3.up * 0.45f, new Color(1, 0.55f, 0.18f), 2.6f, 3.6f * burns);
            Host.Fire(bowl + Vector3.down * 0.25f, 1.7f * burns);
            if (burns < 0.3f || now < smokeAt || Reach(Place) > 45 || Volley.Instance == null) return;
            smokeAt = now + 0.14f;
            Volley.Instance.Smoke(bowl + Random.insideUnitSphere * 0.25f, new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(1.4f, 2.4f), Random.Range(-0.3f, 0.3f)), 0.8f, Random.Range(0.35f, 0.7f), new Color(1, Random.Range(0.4f, 0.7f), 0.15f, 0.55f));
        }

        public override void Beat(float now)
        {
            if (seen || litAt >= 0 || Reach(Place) > 20 || !Ambushes.InView(Place, 1.6f)) return;
            seen = true;
            Remark(Place, "A beacon! Light it, captain. They hate the light.", "Dry wood up there. One spark, and the night is ours for a while.");
        }

        void Light(float now)
        {
            litAt = now;
            Done = true;
            Sounds.Play(Noise.FireUp, bowl, 2.5f);
            Feel.Shake(0.15f);
            Boons.Cast(Power.Lifted, 0.5f, 100, "The beacon burns down, and the fog creeps back");
            Boons.Cast(Power.Wrath, 0.7f, 100);
            for (int i = Creature.All.Count - 1; i >= 0; i--) { var c = Creature.All[i]; if (c.Lives && !c.IsChampion && (c.Position - Place).sqrMagnitude < 50 * 50) c.Flee(); }
            Renown.Earn(18, "Beacon lit");
            AdventureScreen.Tell("The beacon burns. Fog and beasts draw back.", 3.2f);
            Startle(Place, 45);
            Remark(Place, "Ha! Run, you devils!", "I can see my own feet again!", "They will see that from the towers!");
        }
    }

    /// As long as this pole of skulls stands, everything out there is stronger.
    sealed class Totem : Adventure
    {
        const float Curse = 1.3f;
        Threat threat;
        Transform pole;
        bool seen, felt, broken;
        float lean, fell, brokenAt, yaw;
        public override bool Lingers => true;

        public override bool Prepare()
        {
            if (!Find(At, 4.5f, 12, 0.8f, out Place)) return false;
            pole = Put(Prop.Totem, Place, yaw = ToRoad, true);
            threat = pole.gameObject.AddComponent<Threat>();
            threat.Setup("Cursed totem", 110, false, 0.3f);
            threat.Struck += Struck;
            threat.Fell += Broke;
            return true;
        }

        static readonly Color red = new Color(1, 0.16f, 0.1f);

        public override void Frame(float dt, float now)
        {
            if (!broken)
            {
                Host.Glow(Place + Vector3.up * 2, red, 1.25f, 0.9f + 0.3f * Mathf.Sin(now * 2.6f));
                Hear(Noise.Whisper, Place + Vector3.up * 1.6f, 1.8f, 5, 10, now);
                lean = Mathf.MoveTowards(lean, 0, dt * 14);
                pole.rotation = Quaternion.Euler(lean * 0.6f, yaw, lean);
                return;
            }
            fell = Mathf.Min(1, fell + dt * (0.3f + fell * 2.4f));
            pole.rotation = Quaternion.Euler(-88 * fell, yaw, 0);
            if (now < brokenAt + 1) Host.Glow(Place + Vector3.up, red, 2, 2 * (1 - (now - brokenAt)));
        }

        public override void Beat(float now)
        {
            if (broken) return;
            int off = King.PathIndex - At;
            if (!felt && off > -28 && off < 30) { felt = true; Boons.Cast(Power.Wrath, Curse, 9999); AdventureScreen.Tell("Something whispers. The night grows heavier.", 3); }
            if (!seen && Reach(Place) < 22 && Ambushes.InView(Place, 1.8f)) { seen = true; Remark(Place, "A cursed pole! Break it, captain!", "Skulls, and they look at us. Cut that thing down!"); }
        }

        void Struck(Vector3 from) { lean = Random.value < 0.5f ? 7 : -7; Sounds.Play(Noise.WoodHit, Place + Vector3.up, 1); }

        void Broke()
        {
            broken = Done = true;
            brokenAt = Time.time;
            if (felt) Boons.Lift(Power.Wrath, Curse);
            Unthreat();
            pole.GetComponent<BoxCollider>().enabled = false;
            Sounds.Play(Noise.Crunch, Place, 1.4f);
            Sounds.Play(Noise.WraithDie, Place + Vector3.up * 2, 1.2f);
            Feel.Shake(0.25f);
            Bursts.At(Place + Vector3.up * 1.4f, Vector3.up, Bursts.Matter.Bone, 1);
            Boons.Cast(Power.Wrath, 0.82f, 120);
            Renown.Earn(25, "Curse broken");
            AdventureScreen.Tell("The curse is broken. Out there something howls.", 3);
        }

        void Unthreat()
        {
            if (threat == null) return;
            threat.Struck -= Struck;
            threat.Fell -= Broke;
            Object.Destroy(threat);
            threat = null;
        }

        public override void Clear()
        {
            if (felt && !broken) Boons.Lift(Power.Wrath, Curse); // it reaches only so far
            Unthreat();
            base.Clear();
        }
    }
}
