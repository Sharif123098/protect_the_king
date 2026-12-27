using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Somebody in a long cloak: a body and a head that turns to whoever speaks with him. He sways, and rocks as he walks.
    sealed class Stranger
    {
        readonly Transform body, head;
        readonly float neck, bent, seed;
        float bob, sway, yaw;
        Vector3 last;
        public Vector3 At;
        /// Where he turns when he stands.
        public float Yaw;

        public Stranger(Transform body, Transform head, float neck, float bent, Vector3 at, float yaw)
        {
            this.body = body; this.head = head; this.neck = neck; this.bent = bent;
            At = last = at;
            Yaw = this.yaw = yaw;
            seed = Random.value * 50;
        }

        public Vector3 Head => At + Vector3.up * (neck + 0.12f);

        public void Frame(float dt, float now, bool looks)
        {
            if (dt <= 0) return;
            Vector3 step = Walker.Flat(At - last);
            last = At;
            float pace = step.magnitude / dt;
            if (pace > 0.3f) yaw = Mathf.MoveTowardsAngle(yaw, Quaternion.LookRotation(step).eulerAngles.y, dt * 360); else yaw = Mathf.MoveTowardsAngle(yaw, Yaw, dt * 140);
            sway = Mathf.MoveTowards(sway, Mathf.Clamp01(pace / 1.4f), dt * 3);
            bob += pace * dt * 4.4f;
            var turn = Quaternion.Euler(3 * sway + 1.2f * Mathf.Sin(now * 0.9f + seed), yaw, Mathf.Sin(bob) * 3.4f * sway + 0.8f * Mathf.Sin(now * 0.63f + seed));
            body.SetPositionAndRotation(At + Vector3.up * (Mathf.Abs(Mathf.Cos(bob)) * 0.045f * sway), turn);
            head.position = body.TransformPoint(0, neck, bent);
            var eye = Ambushes.Eye;
            var to = looks && eye != null ? Quaternion.LookRotation(eye.position - head.position) : turn * Quaternion.Euler(4 + 5 * Mathf.Sin(now * 0.31f + seed), 26 * Mathf.Sin(now * 0.43f + seed), 0);
            float away = Quaternion.Angle(turn, to);
            if (away > 75) to = Quaternion.Slerp(turn, to, 75 / away);
            head.rotation = Quaternion.Slerp(head.rotation, to, 1 - Mathf.Exp(-5 * dt));
        }

        public void Show(bool on) { body.gameObject.SetActive(on); head.gameObject.SetActive(on); }
    }

    /// Somebody who lost his way and comes along to the next resting place, if he lives so long.
    sealed class LostSoul : Adventure
    {
        enum Kind { Child, Pilgrim, Messenger, Buried }
        Kind kind;
        readonly bool dug;
        readonly Deed take = new Deed("take the hand"), talk = new Deed("speak");
        Stranger one;
        Transform body, lamp;
        GameObject legs;
        Walker walker;
        bool follows, seen, lost;
        float goAt, scaredAt, danger, wordAt, goneAt;
        public LostSoul() { }
        public LostSoul(Vector3 there) { dug = true; Place = there; }
        public override bool Lingers => true;
        public override bool Stays => follows && !Done;

        public override bool Prepare()
        {
            if (!dug && !Find(At, 4, 13, 0.7f, out Place)) return false;
            kind = dug ? Kind.Buried : Which != null ? (Kind)System.Enum.Parse(typeof(Kind), Which) : Dice(0.5f) ? Kind.Child : Dice(0.5f) ? Kind.Pilgrim : Kind.Messenger;
            float yaw = Random.Range(0f, 360f);
            bool child = kind == Kind.Child;
            body = Put(child ? Prop.Child : Prop.Pilgrim, Place, yaw);
            one = new Stranger(body, Put(child ? Prop.ChildHead : Prop.PilgrimHead, Place, yaw), child ? 0.82f : 1.38f, 0.02f, Place, yaw);
            lamp = Put(Prop.Lantern, Place, yaw);
            if (child) lamp.localScale = Vector3.one * 0.8f;
            if (dug) Join(Time.time);
            return true;
        }

        public override void Frame(float dt, float now)
        {
            if (lost || Done && now > goneAt) { one.Show(false); lamp.gameObject.SetActive(false); return; }
            float away = Reach(one.At);
            if (follows && legs != null) one.At = Vector3.Lerp(one.At, legs.transform.position, 1 - Mathf.Exp(-14 * dt));
            if (away < 9) one.Yaw = Yaw(Adventures.Feet - one.At);
            one.Frame(dt, now, away < 11);
            // The lantern hangs in the hand.
            lamp.SetPositionAndRotation(body.TransformPoint(kind == Kind.Child ? new Vector3(0.26f, 0.24f, 0.27f) : new Vector3(-0.3f, 0.62f, 0.22f)), body.rotation);
            Host.Glow(lamp.position + Vector3.up * 0.14f, kind == Kind.Child ? new Color(1, 0.74f, 0.4f) : new Color(1, 0.62f, 0.28f), 0.9f, 0.95f);
            if (follows) return;
            Hear(kind == Kind.Child ? Dice(0.35f) ? Noise.Song : Noise.Sob : Noise.Breath, one.Head, kind == Kind.Child ? 2 : 1.4f, 5, 11, now);
            if ((kind == Kind.Child ? take : talk).Do(one.At, 2.6f)) Join(now);
        }

        void Join(float now)
        {
            follows = true;
            goAt = now + (dug ? 2.5f : 0.6f);
            legs = new GameObject("Companion");
            legs.transform.SetParent(Host.transform, false);
            legs.transform.position = Place;
            legs.AddComponent<NavMeshAgent>();
            walker = legs.AddComponent<Walker>();
            walker.Setup(0.3f, kind == Kind.Child ? 1 : 1.7f, 9, 7);
            walker.SetPriority(70);
            if (kind != Kind.Buried) Renown.Earn(8, kind == Kind.Child ? "Took a child along" : "Took somebody along");
            AdventureScreen.Tell(kind == Kind.Child ? Dice(0.5f) ? "Child: \"Are you a real knight?\"" : "Child: \"They took my mother. May I walk with you?\""
                : kind == Kind.Pilgrim ? "Pilgrim: \"Heaven sent you. I walked in circles for two nights.\"" : kind == Kind.Messenger ? "Messenger: \"I carry something for the king. Bring me to a safe place first.\"" : "Buried man: \"Air... Do not leave me here. I know who did this.\"", 3.6f);
            AdventureScreen.Aim("Bring " + (kind == Kind.Child ? "the child" : "him") + " safely to the next resting place");
        }

        public override void Beat(float now)
        {
            if (!seen && !dug && Reach(Place) < 26 && (kind == Kind.Child || Ambushes.InView(Place, 1)))
            {
                seen = true;
                if (kind == Kind.Child) Remark(Place, "Is that a child crying? Out here?", "Listen. Somebody weeps over there.");
                else Remark(Place, "Somebody stands there! He waves at us.", "A man, all alone. Is he real?");
            }
            if (!follows || Done || now < goAt) return;
            Place = one.At;
            At = King.PathIndex;
            // Beside the commander; in a fight or when he drives, beside the carriage.
            bool fight = !Adventures.Calm, close = fight || Reach(one.At) > 40 || !Adventures.Free;
            Vector3 goal = close ? King.Beside(-2.6f, -2.5f) : Adventures.Feet - Walker.Flat(Adventures.Player.forward).normalized * 1.6f + Walker.Flat(Adventures.Player.right).normalized * 0.8f;
            goal = Cart.Outside(goal, 0.5f);
            float far = Walker.Flat(goal - one.At).magnitude;
            walker.GoTo(goal, far > 7 || fight && far > 3 ? 4.6f : far > 2.5f ? Pace.Hurry : Pace.Walk * 1.05f, 0.7f);
            if (far > 55 && !Ambushes.InView(one.At, 1) && Creature.OnGround(RoyalPath.Instance[King.PathIndex - 6], 3, out var there) && legs.TryGetComponent<NavMeshAgent>(out var agent) && agent.isOnNavMesh) { agent.Warp(there); one.At = there; }

            // What comes too near and is not held off takes him.
            bool near = false;
            foreach (var c in Creature.All) near |= c.State == CreatureState.Attacking && c.Lives && (c.Position - one.At).sqrMagnitude < 2.4f * 2.4f;
            danger = Mathf.Max(0, danger + (near ? 0.2f : -0.05f));
            if (near && now > scaredAt) { scaredAt = now + 4; Sounds.Play(kind == Kind.Child ? Noise.Sob : Noise.ManHurt, one.Head, 1.6f); CommandScreen.Say(kind == Kind.Child ? "The child! Help it!" : "Your companion is attacked!"); }
            if (danger > 4.5f) { Lose(); return; }
            if (now > wordAt) { if (wordAt > 0 && !fight && Reach(one.At) < 12 && Dice(0.6f)) AdventureScreen.Tell(Word(), 3.2f); wordAt = now + Random.Range(28f, 60f); }
        }

        string Word()
        {
            if (kind == Kind.Child) switch (Random.Range(0, 5)) { case 0: return "Child: \"Does the king sleep in there?\""; case 1: return "Child: \"I am not afraid. Only a bit.\""; case 2: return "Child: \"The trees have faces. You must not look back at them.\""; case 3: return "Child: \"When I am big I will be a captain, too.\""; default: return "Child: \"Can the horse talk?\""; }
            if (kind == Kind.Messenger) return Dice(0.5f) ? "Messenger: \"They paid me to be late. I was not late.\"" : "Messenger: \"He wears a mark on his ring. You will see it.\"";
            return Dice(0.5f) ? "\"Do you smell that? Wet fur. They are not far.\"" : "\"I walked this road as a boy. There were no graves then.\"";
        }

        void Lose()
        {
            lost = Done = true;
            Sounds.Play(kind == Kind.Child ? Noise.Sob : Noise.ManFalls, one.At, 2);
            AdventureScreen.Tell(kind == Kind.Child ? "The child let go of your hand and ran off into the dark." : "They have taken him.", 4);
            Drop();
        }

        public override void Rested()
        {
            if (!follows || Done) return;
            Done = true;
            goneAt = Time.time + 14;
            Saga.Helped++;
            walker.Stop();
            AdventureScreen.Tell(kind == Kind.Child ? "Child: \"My aunt lives here. This is for you. It was my father's.\"" : kind == Kind.Messenger ? "Messenger: \"Safe. Then this is yours. Show it to the king.\"" : "\"I will not forget you, captain. Take this.\"", 4);
            Renown.Earn(35, "Brought home alive");
            Host.Loot(one.At, 1.8f, "A grateful gift", ref Holds);
        }

        void Drop() { if (legs != null) Object.Destroy(legs); legs = null; walker = null; }
        public override void Clear() { Drop(); base.Clear(); }
        public override bool Seen() => !lost && !(Done && Time.time > goneAt) && base.Seen();
    }

    /// He sits against a stone and bleeds. Or he has bled long ago, and only sits there.
    sealed class WoundedKnight : Adventure
    {
        readonly Deed help = new Deed("help the knight");
        Transform body, head;
        bool dead, seen, told;
        float healed;
        public override bool Lingers => true;

        public override bool Prepare()
        {
            if (!Find(At, 3.6f, 9, 1, out Place)) return false;
            dead = Which != null ? Which == "Dead" : Dice(0.28f);
            float yaw = ToRoad + Random.Range(-45f, 45f);
            body = Put(Prop.Knight, Place, yaw, true);
            head = Put(Prop.KnightHead, body.TransformPoint(0, 0.84f, -0.12f), yaw);
            return true;
        }

        public override void Frame(float dt, float now)
        {
            if (Done && dead) return;
            Host.Glow(body.TransformPoint(-0.75f, 0.12f, 0.3f), dead ? new Color(0.55f, 0.8f, 0.5f) : new Color(1, 0.66f, 0.34f), 0.75f, 0.55f);
            // The living breathe and look up. The dead do not.
            float breath = dead ? 0 : Mathf.Sin(now * (Done ? 1.6f : 2.9f));
            bool looks = !dead && Reach(Place) < 8;
            var to = looks ? Quaternion.LookRotation(Adventures.Feet + Vector3.up * 1.6f - head.position) : body.rotation * Quaternion.Euler(dead ? 38 : 26 + 5 * breath, dead ? 12 : 0, dead ? 14 : 0);
            head.rotation = Quaternion.Slerp(head.rotation, to, 1 - Mathf.Exp(-3 * dt));
            head.position = body.TransformPoint(0, 0.84f + 0.008f * breath, -0.12f);
            if (Done) return;
            if (!dead) Hear(Noise.ManHurt, head.position, 1.3f, 7, 14, now); else Hear(Noise.Gnaw, head.position, 0.9f, 12, 22, now);
            if (help.Do(Place, 2.3f, true)) Ask();
        }

        public override void Beat(float now)
        {
            float away = Reach(Place);
            if (!seen && away < 22 && Ambushes.InView(Place, 0.8f)) { seen = true; Remark(Place, "A knight! He sits there, captain, against the stone.", "That is blue cloth. One of ours."); }
            if (!told && !Done && away < 6) { told = true; if (dead) Remark(Place, "I see no breath, captain.", "He does not even look at us."); else Remark(Place, "He breathes! He is alive!", "Hold on, brother."); }
        }

        void Ask() => Choice.Ask(dead ? "The knight does not answer" : "\"Captain... I waited for you.\"", dead ? "His hand is cold, but it holds something." : "He has lost much blood. There is not enough bandage for both of you.", true, card =>
        {
            if (card < 0) return;
            Done = true;
            if (dead) { Wake(card); return; }
            int shown = 0;
            foreach (var lair in Ambushes.Instance.Lairs) if (shown < 3 && !lair.Found && !lair.Passed && lair.At > King.PathIndex) { Ambushes.Report(lair); shown++; }
            if (card == 0)
            {
                Host.Hurt(0.3f, Place, true);
                Saga.Helped++;
                Sounds.Play(Noise.HelpUp, 0.9f);
                Renown.Earn(30, "Saved a knight");
                AdventureScreen.Tell("Knight: \"I will live. Hear me: I know where the next " + (shown > 1 ? shown + " packs sleep." : "ones sleep.") + "\"", 4);
                Host.Loot(Place, 1.7f, "A knight's thanks", ref Holds);
            }
            else
            {
                AdventureScreen.Tell("Knight: \"Then take what I know, and go. They sleep there, and there.\"", 4);
                Host.Loot(Place, 0.7f, "The knight's last word", ref Holds);
            }
        }, dead ? "Open his hand" : "Bind his wounds", dead ? "Whatever he holds, he does not need it." : "Costs a third of your life. He will not forget it.", dead ? "Close his eyes" : "Take his message", dead ? "A captain owes him that." : "He tells what he knows, and stays here.");

        void Wake(int card)
        {
            if (card == 1 && Dice(0.65f))
            {
                AdventureScreen.Tell("He was a good man once. You feel lighter.", 3);
                Boons.Cast(Power.Skin, 0.8f, 200);
                Host.Loot(Place, 1, "Honoured the dead", ref Holds);
                return;
            }
            Host.Loot(Place, 1, "Took it from his hand", ref Holds);
            Sounds.Play(Noise.ZombieAttack, Place, 1.4f);
            Feel.Shake(0.5f);
            Host.Hurt(9, Place);
            AdventureScreen.Tell("The hand closes around yours.", 2.4f);
            Startle(Place);
            Attack(Ambushes.Sort.Bodies, Mathf.Clamp(Danger, 0.15f, 0.55f));
        }
    }

    /// Nobody has seen his face. He sells what others have lost, for renown or for blood.
    sealed class Trader : Adventure
    {
        static readonly (string name, string words, int price)[] wares =
        {
            ("Quiver and powder", "Everything full again.", 20), ("The king's draught", "Closes every wound. Lifts the fallen.", 45), ("Whetstone", "Your blows hurt a quarter more until this road ends.", 60), ("Map of bones", "Shows you where the next five packs sleep.", 30),
            ("Black mail", "Blows hurt you less until this road ends.", 60), ("A box without a key", "He does not know what is in it, or does not say.", 25), ("Lamp of a lighthouse", "The fog is thinner until this road ends.", 40), ("Bread for the men", "All guards are well again.", 25)
        };
        const int Blood = 100;
        readonly Deed trade = new Deed("trade");
        readonly int[] offers = new int[3];
        readonly string[] greetings = { "\"You look like somebody who still has something to lose.\"", "\"I take renown. It weighs so little.\"", "\"Buy. Tomorrow I sell your things.\"", "\"The king? I sold him his first horse.\"" };
        Stranger one;
        Transform body;
        int bought;
        bool seen;
        public override bool Lingers => true;

        public override bool Prepare()
        {
            if (!Find(At, 3.4f, 6.5f, 0.9f, out Place)) return false;
            float yaw = ToRoad;
            body = Put(Prop.Trader, Place, yaw);
            one = new Stranger(body, Put(Prop.TraderHead, Place, yaw), 1.4f, 0.05f, Place, yaw);
            Pick();
            return true;
        }

        void Pick() { int many = 0; while (many < 3) { int w = Random.Range(0, wares.Length); if (System.Array.IndexOf(offers, w, 0, many) < 0) offers[many++] = w; } }

        public override void Frame(float dt, float now)
        {
            float away = Reach(Place);
            if (away < 10) one.Yaw = Yaw(Adventures.Feet - Place);
            one.Frame(dt, now, away < 14);
            Host.Glow(body.TransformPoint(0.36f, 0.9f, 0.36f), new Color(1, 0.62f, 0.26f), 1.1f, 1.15f);
            if (Done) return;
            Hear(Noise.Bell, one.Head, 1.2f, 9, 16, now);
            if (trade.Do(Place, 2.7f, true)) Ask();
        }

        public override void Beat(float now)
        {
            if (seen || Reach(Place) > 22 || !Ambushes.InView(Place, 1.4f)) return;
            seen = true;
            Remark(Place, "A trader? In this night? Count your fingers afterwards.", "He has no face, captain. But he has arrows.", "I know him. My grandfather knew him, too.");
        }

        void Ask()
        {
            string Name(int i) => wares[offers[i]].name;
            string Words(int i) => wares[offers[i]].words + "\n" + (i == 2 ? "Costs blood" : "Costs " + wares[offers[i]].price + " renown");
            Choice.Ask("The man without a face", greetings[Random.Range(0, greetings.Length)] + "\nYour renown: " + Renown.Points, true, card =>
            {
                if (card < 0) return;
                if (card < 2 && !Renown.Spend(wares[offers[card]].price)) { AdventureScreen.Tell("Trader: \"So little? Come back when they sing about you.\"", 3); return; }
                if (card == 2) Host.Hurt(0.3f, Place, true);
                Sell(offers[card]);
                if (++bought >= 2) { Done = true; AdventureScreen.Tell("Trader: \"Enough. One does not empty a shop.\"", 3); } else Pick();
            }, Name(0), Words(0), Name(1), Words(1), Name(2), Words(2));
        }

        void Sell(int ware)
        {
            Sounds.Play(Noise.Chime, 0.8f);
            switch (ware)
            {
                case 0: if (Arsenal.Instance != null) Arsenal.Instance.Give(99, 99); break;
                case 1: Host.HealAll(1); break;
                case 2: Boons.Cast(Power.Arm, 1.25f, 99999); break;
                case 3: { int n = 0; foreach (var lair in Ambushes.Instance.Lairs) if (n < 5 && !lair.Found && !lair.Passed && lair.At > King.PathIndex) { Ambushes.Report(lair); n++; } } break;
                case 4: Boons.Cast(Power.Skin, 0.8f, 99999); break;
                case 6: Boons.Cast(Power.Lifted, 0.74f, 99999); break;
                case 7: foreach (var life in Life.All) if (life.Who == Who.Guard && life.Standing) life.Heal(life.Full); break;
                default:
                    if (Dice(0.25f) && !Holds) { AdventureScreen.Tell("The box is empty. When you look up, he laughs without a sound.", 3); return; }
                    Host.Loot(Place, 2, "The box opens", ref Holds);
                    return;
            }
            AdventureScreen.Tell(wares[ware].name + ".", 2.4f, true);
            if (Holds && Dice(0.6f)) { AdventureScreen.Tell("Trader: \"And this. It burns my fingers.\"", 3); Holds = false; Host.FoundPiece(Place); }
        }
    }

    /// A light that wants to be followed. If it hums it means well. If it whispers it does not.
    sealed class GhostGuide : Adventure
    {
        const float Pace = 2.7f;
        Transform ghost;
        Vector3 at, end;
        Vector3[] way;
        int corner;
        bool good, seen, leads;
        float shown = 1, yaw, leftAt;
        public override bool Lingers => true;
        public override bool Stays => leads && !Done;

        public override bool Prepare()
        {
            if (!Find(At, 5, 9, 0.6f, out Place)) return false;
            good = Which != null ? Which == "Good" : Saga.Has(Boon.FriendOfTheDead) > 0 || Holds || Dice(0.62f);
            int from = At;
            Vector3 start = Place;
            if (!Find(from + Random.Range(9, 16), 11, 24, 1, out end)) return false;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(start, end, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            way = path.corners;
            Place = at = start;
            At = from;
            ghost = Put(Prop.Ghost, at, yaw = ToRoad);
            return true;
        }

        public override void Frame(float dt, float now)
        {
            if (Done) shown = Mathf.MoveTowards(shown, 0, dt * 0.6f);
            var colour = good ? new Color(0.55f, 0.82f, 1) : new Color(0.62f, 0.95f, 0.62f);
            float height = 0.12f + 0.09f * Mathf.Sin(now * 1.1f) - 2.1f * (1 - shown);
            if (shown > 0)
            {
                ghost.SetPositionAndRotation(at + Vector3.up * height, Quaternion.Euler(leads && !Done ? 6 : 0, yaw, 0));
                Host.Glow(ghost.TransformPoint(0, 1, 0.34f), colour, 1.3f, shown * (1 + 0.2f * Mathf.Sin(now * 2)));
            }
            else if (ghost.gameObject.activeSelf) ghost.gameObject.SetActive(false);
            if (Done) return;
            Hear(good ? Noise.Song : Noise.Whisper, at + Vector3.up * 1.5f, 1.9f, 6, 11, now);
            float away = Reach(at);
            if (!leads)
            {
                yaw = Mathf.MoveTowardsAngle(yaw, Yaw(Adventures.Feet - at), dt * 60);
                if (away > 7.5f || !Adventures.Free) return;
                leads = true;
                leftAt = now;
                corner = 1;
                AdventureScreen.Tell("It beckons, and glides away from you.", 2.8f);
                return;
            }
            if (away < 9.5f && corner < way.Length)
            {
                Vector3 to = Walker.Flat(way[corner] - at);
                if (to.magnitude < 0.25f) { corner++; return; }
                yaw = Mathf.MoveTowardsAngle(yaw, Yaw(to), dt * 200);
                at += to.normalized * (Pace * Mathf.Lerp(1, 0.45f, (away - 5) / 5) * dt);
                at.y = Mathf.Lerp(at.y, Mathf.Lerp(at.y, way[corner].y, Mathf.Clamp01(Pace * dt / Mathf.Max(0.1f, to.magnitude))), 1);
                if (Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var hit, 4, 1, QueryTriggerInteraction.Ignore)) at.y = Mathf.Lerp(at.y, hit.point.y, 1 - Mathf.Exp(-8 * dt));
                Place = at;
            }
            else if (corner < way.Length) yaw = Mathf.MoveTowardsAngle(yaw, Yaw(Adventures.Feet - at), dt * 120); // waits for him
            else if (away < 5) Arrive();
            if (away > 45 || now > leftAt + 90) { Done = true; } // he did not want to
        }

        public override void Beat(float now)
        {
            if (seen || Reach(at) > 26 || !Ambushes.InView(at, 1.4f)) return;
            seen = true;
            if (good) Remark(at, "A ghost! It... it hums. I know that song.", "It looks at you, captain. Not at us.");
            else Remark(at, "Do not go with it. Listen, it whispers.", "Its light is green. My grandmother warned me of the green ones.");
        }

        void Arrive()
        {
            Done = true;
            if (good)
            {
                Sounds.Play(Noise.Choir, at, 1);
                AdventureScreen.Tell("It points at the ground, and is gone.", 3);
                var chest = new OldChest(end) { Holds = Holds };
                if (Host.Follow(chest, At)) Holds = false; else Host.Loot(end, 1.8f, "The ghost's treasure", ref Holds);
                return;
            }
            Sounds.Play(Noise.WraithAttack, at + Vector3.up, 1.5f);
            Feel.Shake(0.4f);
            NightLights.Snuff(at, 24, 6);
            AdventureScreen.Tell("There is nothing here. Only graves.", 3);
            Startle(at);
            Attack(Dice(0.5f) ? Ambushes.Sort.Graves : Ambushes.Sort.Wraith, Mathf.Clamp(Danger, 0.2f, 0.6f));
            Renown.Earn(6, "Fell for it");
        }
    }

    /// She knows two ways to the next resting place: one that is slow and still, and one that is short.
    sealed class Crone : Adventure
    {
        readonly Deed listen = new Deed("listen to her");
        Stranger one;
        Transform body;
        int chosen = -1;
        bool seen;
        float doneAt;
        public override bool Lingers => true;
        public override bool Stays => chosen >= 0 && !Done;
        public override bool Seen() => chosen < 0 && base.Seen();

        public override bool Prepare()
        {
            if (!Find(At, 3.4f, 7, 0.7f, out Place)) return false;
            float yaw = ToRoad;
            body = Put(Prop.Crone, Place, yaw);
            one = new Stranger(body, Put(Prop.CroneHead, Place, yaw), 1.06f, 0.24f, Place, yaw);
            return true;
        }

        public override void Frame(float dt, float now)
        {
            if (things.Count == 0) return;
            float away = Reach(Place);
            if (away < 10) one.Yaw = Yaw(Adventures.Feet - Place);
            one.Frame(dt, now, away < 12);
            Host.Glow(body.TransformPoint(0.32f, 1.1f, 0.47f), new Color(0.6f, 0.75f, 1), 0.9f, 0.85f);
            if (chosen >= 0) return;
            Hear(Noise.Song, one.Head, 1.5f, 12, 20, now);
            if (!listen.Do(Place, 2.6f, true)) return;
            Choice.Ask("\"Two ways lead on, my dear.\"", "\"One is long and still. The other is short, and it has teeth. The king goes where you tell him.\"", true, card =>
            {
                if (card < 0) return;
                chosen = card;
                doneAt = now;
                if (card == 0) { Boons.Cast(Power.Wrath, 0.72f, 99999); Boons.Cast(Power.Tread, 0.86f, 99999); Boons.Cast(Power.Lifted, 0.85f, 99999); }
                else { Boons.Cast(Power.Wrath, 1.2f, 99999); Boons.Cast(Power.Tread, 1.18f, 99999); Boons.Cast(Power.Luck, 1.6f, 99999); }
                AdventureScreen.Tell(card == 0 ? "Old woman: \"Slow feet live longer.\"" : "Old woman: \"Ha! So was I, once.\"", 3);
                AdventureScreen.Aim(card == 0 ? "The still way: slower and safer until the next rest" : "The short way: faster, harder, richer until the next rest");
            }, "The still way", "Slower, but weaker enemies and thinner fog.", "The short way", "Faster and richer, but they strike harder.");
        }

        public override void Beat(float now)
        {
            if (chosen >= 0 && things.Count > 0 && now > doneAt + 5 && !base.Seen()) base.Clear(); // where did she go?
            if (seen || Reach(Place) > 22 || things.Count == 0 || !Ambushes.InView(Place, 1)) return;
            seen = true;
            Remark(Place, "An old woman. Be polite, captain. Please.", "She was not there a moment ago. I swear it.");
        }

        public override void Rested()
        {
            if (chosen < 0 || Done) return;
            Done = true;
            Lift();
            if (chosen == 1) Renown.Earn(45, "The short way"); else Renown.Earn(12, "The still way");
        }

        void Lift()
        {
            if (chosen == 0) { Boons.Lift(Power.Wrath, 0.72f); Boons.Lift(Power.Tread, 0.86f); Boons.Lift(Power.Lifted, 0.85f); }
            else if (chosen == 1) { Boons.Lift(Power.Wrath, 1.2f); Boons.Lift(Power.Tread, 1.18f); Boons.Lift(Power.Luck, 1.6f); }
        }

        public override void Clear() { if (!Done) Lift(); base.Clear(); }
    }
}
