using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// People who have made themselves comfortable at a fire beside the road: they eat and laugh, make music and dance, or listen to an old man. When something comes out of the wood they duck, and go on when it is over.
    /// They look like the people of the castle, whose bodies they borrow.
    sealed class Company : Adventure
    {
        enum Kind { Supper, Music, Tales }

        sealed class Guest
        {
            public Figure figure;
            public Revel does;
            public bool sits, eats, tells;
            public Vector3 at;
            public float yaw, next, low; // low: how high he sits
            public int number;
        }

        struct Wanted { public string who; public Revel does; public int log; public float aside; public bool eats, tells; public Vector3 stands; }

        static Mesh log;
        static Dictionary<string, Figure> patterns;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { log = null; patterns = null; lastKind = -1; }
        static int lastKind = -1;

        readonly List<Guest> guests = new List<Guest>();
        readonly List<GameObject> own = new List<GameObject>();
        readonly List<Wanted> coming = new List<Wanted>();
        Kind kind;
        Deed deed;
        Vector3 fire;
        Quaternion turn; // z looks to the road
        AudioSource band;
        Color lantern;
        Vector3 lamp;
        bool seen, met, scared, thanked;
        float beat, calmAt, toastUntil, wordAt, high;

        public override bool Lingers => true;

        public override bool Prepare()
        {
            if (Revels.Instance == null || !Find(At, 5.5f, 17, 2.4f, out Place) && !Find(At, 5.5f, 21, 2.4f, out Place) && !(Forced && Find(At, 5, 20, 1.9f, out Place))) return false;
            int pick = Random.Range(0, 3);
            if (pick == lastKind) pick = (pick + Random.Range(1, 3)) % 3;
            kind = Which != null ? (Kind)System.Enum.Parse(typeof(Kind), Which) : (Kind)pick;
            lastKind = (int)kind;
            turn = Quaternion.Euler(0, ToRoad + Random.Range(-18f, 18f), 0);
            fire = Ground(Place);
            Put(Prop.Embers, fire, Random.Range(0f, 360f));
            high = Random.Range(0.75f, 1.05f);
            var hues = new[] { new Color(1, 0.55f, 0.75f), new Color(0.5f, 1, 0.75f), new Color(0.6f, 0.75f, 1), new Color(1, 0.85f, 0.4f), new Color(0.85f, 0.6f, 1) };
            lantern = hues[Random.Range(0, hues.Length)];
            deed = new Deed(kind == Kind.Supper ? "share their supper" : kind == Kind.Music ? "clap along" : "listen to the old man");
            lamp = Put(Prop.Lantern, Ground(Round(150, 2.7f)), Random.Range(0f, 360f)).position + Vector3.up * 0.16f;
            for (int i = 0; i < 3; i++) Log(i);
            var round = new GameObject("Company Ground").AddComponent<NavMeshObstacle>();
            round.transform.SetParent(Host.transform, false);
            round.transform.position = fire;
            round.shape = NavMeshObstacleShape.Capsule; round.radius = 2.5f; round.height = 3; round.center = Vector3.up; round.carving = true;
            own.Add(round.gameObject);
            Invite();
            return true;
        }

        static float Bearing(int log) => log == 0 ? 180 : log == 1 ? 98 : -98;
        Vector3 Round(float bearing, float away) => fire + turn * Quaternion.Euler(0, bearing, 0) * Vector3.forward * away;

        void Log(int i)
        {
            if (log == null)
            {
                var s = new Shape(true) { Group = 1 };
                s.At(new Vector3(0, 0.5f, 0));
                s.Rod(new Vector3(-0.92f, 0.22f, 0), new Vector3(0.95f, 0.23f, 0.02f), 0.23f, 0.21f, Ink.Bark, 9);
                s.Rod(new Vector3(0.5f, 0.32f, -0.1f), new Vector3(0.62f, 0.55f, -0.24f), 0.05f, 0.03f, Ink.DeadBark, 5);
                log = Happenings.Down(s.Finish("Company Log", null), 0.5f);
            }
            var one = new GameObject("Company Log");
            one.transform.SetParent(Host.transform, false);
            Vector3 at = Ground(Round(Bearing(i), 1.95f));
            one.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Walker.Flat(fire - at)));
            one.AddComponent<MeshFilter>().sharedMesh = log;
            var skin = one.AddComponent<MeshRenderer>();
            skin.sharedMaterial = Ambushes.Stuff;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var box = one.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.45f, 0); box.size = new Vector3(1.9f, 0.9f, 0.5f);
            own.Add(one);
        }

        /// Who sits where. On a weak phone two fewer.
        void Invite()
        {
            void Sits(string who, int log, float aside, Revel does, bool eats = false, bool tells = false) => coming.Add(new Wanted { who = who, log = log, aside = aside, does = does, eats = eats, tells = tells });
            void Stands(string who, Vector3 where, Revel does) => coming.Add(new Wanted { who = who, log = -1, stands = where, does = does });
            float hand = Random.value < 0.5f ? 1 : -1;
            switch (kind)
            {
                case Kind.Supper:
                    Sits("Drinker", 1, 0.42f, Revel.Drink); Sits("Laughing Man", 1, -0.44f, Revel.Laugh); Sits("Dancing Woman 2", 0, 0.4f * hand, Revel.None, true); Sits("Listening Child 1", 0, -0.42f * hand, Revel.None, true);
                    Sits("Drinker 2", 2, 0.05f, Revel.Drink); Stands("Clapper 2", new Vector3(2.6f * hand, 0, 1.5f), Revel.Laugh);
                    break;
                case Kind.Music:
                    Stands(Dice(0.5f) ? "Fiddler" : "Lute Player", new Vector3(2.5f * hand, 0, 1.7f), Revel.Fiddle); Stands("Jumper", new Vector3(-0.5f * hand, 0, 2.6f), Revel.Jig); Sits("Clapper", 0, 0.42f, Revel.Clap);
                    Sits("Drinker", 0, -0.42f, Revel.Drink); Stands("Drummer", new Vector3(3.1f * hand, 0, 0.4f), Revel.Drum); Sits("Listening Child 2", 1 + (hand > 0 ? 1 : 0), 0, Revel.Clap);
                    break;
                default:
                    Sits("Old Berthold", 0, 0, Revel.None, false, true); Sits("Listening Child 1", 1, 0.4f, Revel.Listen); Sits("Listening Child 3", 1, -0.42f, Revel.Listen); Sits("Dancing Woman", 2, 0.42f, Revel.Listen);
                    Sits("Young Man", 2, -0.4f, Revel.None, true); Stands("Clapper 2", new Vector3(-2.5f * hand, 0, 1.6f), Revel.None);
                    break;
            }
            if (Controls.Touch && coming.Count > 5) coming.RemoveAt(coming.Count - 1);
        }

        /// One at a time, so that no picture has to wait for it.
        void Come(Wanted one)
        {
            if (patterns == null) { patterns = new Dictionary<string, Figure>(); foreach (var f in Revels.Instance.GetComponentsInChildren<Figure>(true)) patterns[f.name] = f; }
            if (!patterns.TryGetValue(one.who, out var pattern) || pattern == null) return;
            if (one.log < 0)
            {
                // Not into a tree: on the other side of the fire, or he stays at home.
                bool Free() => !Physics.CheckCapsule(Ground(fire + turn * one.stands) + Vector3.up * 0.5f, Ground(fire + turn * one.stands) + Vector3.up * 1.5f, 0.4f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                if (!Free()) { one.stands.x = -one.stands.x; if (!Free()) return; }
            }
            bool was = pattern.gameObject.activeSelf;
            if (was) pattern.gameObject.SetActive(false);
            var body = Object.Instantiate(pattern.gameObject, Host.transform);
            if (was) pattern.gameObject.SetActive(true);
            body.name = one.who + " (on the road)";
            var guest = new Guest { figure = body.GetComponent<Figure>(), does = one.who == "Lute Player" ? Revel.Lute : one.does, sits = one.log >= 0, eats = one.eats, tells = one.tells, number = guests.Count, next = Time.time + Random.Range(1f, 4f) };
            if (guest.sits)
            {
                var from = own[one.log].transform;
                bool child = one.who.Contains("Child");
                float size = child ? 0.62f : 1;
                guest.low = 0.44f / size;
                guest.at = from.position + from.right * one.aside + from.forward * (0.4f * size);
                guest.yaw = from.eulerAngles.y - one.aside * 16;
            }
            else { guest.at = Ground(fire + turn * one.stands); guest.yaw = Yaw(guest.does == Revel.Jig ? turn * Vector3.forward : fire - guest.at); }
            body.transform.SetPositionAndRotation(guest.at, Quaternion.Euler(0, guest.yaw, 0));
            var wall = body.AddComponent<CapsuleCollider>();
            wall.radius = 0.26f; wall.height = 1.4f; wall.center = Vector3.up * 0.75f;
            body.SetActive(true);
            if (guest.sits) guest.figure.Sit(new Vector3(0, guest.low, -0.4f), false);
            if (guest.eats) guest.figure.Hold(Held.Bread);
            guests.Add(guest);
            own.Add(body);
        }

        public override void Frame(float dt, float now)
        {
            float flame = scared ? 0.6f : 1;
            Host.Glow(fire + Vector3.up * 0.4f, new Color(1, 0.55f, 0.2f), 1.3f, 2.6f * flame);
            Host.Fire(fire + Vector3.up * 0.05f, high * flame);
            Host.Glow(lamp, lantern, 0.6f, 0.8f);
            if (Reach(fire) > 62) { if (band != null && band.isPlaying) band.Stop(); return; }
            Play(dt);
            foreach (var one in guests)
            {
                if (one.figure == null) continue;
                if (scared) { one.figure.Revel(Revel.None, beat); continue; }
                bool toasts = now < toastUntil;
                one.figure.Revel(one.does, beat, one.does == Revel.Drink ? toasts ? 2 : 1 : one.does == Revel.Laugh ? 0.55f + 0.45f * Mathf.Sin(now * 0.7f + one.number) : 1);
                if (now < one.next) continue;
                one.next = now + (one.eats ? Random.Range(3.2f, 6.5f) : one.tells ? Random.Range(2.6f, 5f) : Random.Range(7f, 16f));
                if (one.eats) one.figure.Play(Gesture.Eat);
                else if (one.tells) one.figure.Play(Random.value < 0.5f ? Gesture.Talk : Random.value < 0.5f ? Gesture.Point : Gesture.Hush);
                else if (one.does == Revel.None || one.does == Revel.Laugh) one.figure.Play(Random.value < 0.6f ? Gesture.Talk : Gesture.Nod);
                if (met && Reach(one.at) < 7 && Random.value < 0.35f && one.does != Revel.Fiddle) one.figure.Play(Gesture.Wave);
            }
            Hear(kind == Kind.Tales ? Noise.ManTalk : Dice(0.55f) ? Noise.Laugh : Noise.ManTalk, fire + Vector3.up, 0.9f, 3.5f, 9, now);
            if (scared || thanked || guests.Count < 3 || !deed.Do(fire + (Walker.Flat(Adventures.Feet - fire).normalized * 1.6f), 2.4f, true)) return;
            thanked = Done = true;
            toastUntil = now + 4;
            Thank();
        }

        void Play(float dt)
        {
            if (kind != Kind.Music || SoundPlayer.Instance == null) { beat += dt * 1.7f; return; }
            if (band == null)
            {
                band = new GameObject("Company Band").AddComponent<AudioSource>();
                band.transform.SetParent(Host.transform, false);
                band.transform.position = fire + Vector3.up;
                band.playOnAwake = false; band.loop = true; band.spatialBlend = 1; band.dopplerLevel = 0; band.rolloffMode = AudioRolloffMode.Linear; band.minDistance = 4; band.maxDistance = 46; band.volume = 0;
                own.Add(band.gameObject);
            }
            band.volume = Mathf.MoveTowards(band.volume, scared ? 0 : 0.5f, dt * (scared ? 2 : 0.6f));
            var tune = SoundPlayer.Instance.Get(Bed.Reel);
            if (tune == null) { beat += dt / SoundForge.ReelBeat; return; }
            if (band.clip != tune || !band.isPlaying) { band.clip = tune; band.Play(); }
            // They keep the beat of what is heard.
            float heard = band.time / SoundForge.ReelBeat, whole = SoundForge.ReelBeats;
            beat += dt / SoundForge.ReelBeat;
            float off = Mathf.Repeat(heard - beat + whole * 0.5f, whole) - whole * 0.5f;
            beat += off * Mathf.Min(1, dt * 4);
        }

        void Thank()
        {
            foreach (var one in guests) if (one.does != Revel.Fiddle && one.does != Revel.Lute && one.does != Revel.Drum && Random.value < 0.7f) one.figure.Play(one.sits ? Gesture.Nod : Gesture.Cheer);
            Renown.Earn(8, kind == Kind.Supper ? "Shared a supper" : kind == Kind.Music ? "Danced on the road" : "Heard an old tale");
            Sounds.Play(kind == Kind.Tales ? Noise.Chime : Noise.Laugh, fire + Vector3.up, 1);
            if (kind == Kind.Supper)
            {
                Host.HealAll(0.3f, false);
                AdventureScreen.Tell(One("\"Eat, soldier! The road is long, and the soup is only half burnt.\"", "\"To the king! And to whoever cooked this. It was not me.\"", "\"Bread for your men too. Nobody guards well on an empty belly.\""), 4);
            }
            else if (kind == Kind.Music)
            {
                Sounds.Play(Noise.Claps, fire + Vector3.up, 1);
                Host.HealAll(0.15f, false);
                AdventureScreen.Tell(One("\"Ha! He has it in his feet, look at him!\"", "\"They say that the dark ones hate music. So play louder!\"", "\"One more, for the king!\""), 4);
            }
            else AdventureScreen.Tell("Old man: " + Host.Rumour(), 6);
            // His men laugh with them.
            int many = 0;
            foreach (var g in Guard.All) if ((g.Position - fire).sqrMagnitude < 256 && many < 4 && Random.value < 0.6f) { many++; g.Sign(Random.value < 0.5f ? Gesture.Cheer : Gesture.Nod, Random.Range(0.3f, 1.6f)); }
        }

        static string One(params string[] of) => of[Random.Range(0, of.Length)];

        public override void Beat(float now)
        {
            if (coming.Count > 0) { Come(coming[0]); coming.RemoveAt(0); return; }
            bool danger = !Adventures.Calm && Threat.Nearest(fire, 34, true) != null;
            if (danger) calmAt = now + 3.5f;
            if (danger != scared && (danger || now > calmAt))
            {
                scared = danger;
                if (scared) Sounds.Play(Noise.ManShout, fire + Vector3.up, 0.9f);
                foreach (var one in guests)
                {
                    if (one.figure == null) continue;
                    if (scared) { if (one.sits) one.figure.GetUp(); one.figure.Work(Gesture.Cower); }
                    else { one.figure.Rest(); if (one.sits) one.figure.Sit(new Vector3(0, one.low, -0.4f), false); one.next = now + Random.Range(1f, 4f); }
                }
            }
            if (scared) return;
            if (!seen && Reach(fire) < 27 && Ambushes.InView(fire, 1))
            {
                seen = true;
                if (kind == Kind.Music) Remark(fire, "Do you hear that? Somebody plays, out here!", "Music. My feet want to go there.", "They dance! In this wood!");
                else if (kind == Kind.Supper) Remark(fire, "I smell soup. Real soup!", "People at a fire. And they laugh.", "Look, somebody has supper.");
                else Remark(fire, "An old man, and children around him. This late?", "He tells them a story. I know that one.", "A fire, and nobody screams. How nice.");
            }
            if (!met && Reach(fire) < 7.5f)
            {
                met = true;
                wordAt = now + Random.Range(12f, 20f);
                AdventureScreen.Tell(kind == Kind.Supper ? One("\"A soldier of the king! Move over, make room!\"", "\"Come closer, we do not bite. Those out there do.\"") : kind == Kind.Music ? One("\"Clap, stranger, or dance. Only do not stand about!\"", "\"The night is long. We make it shorter.\"")
                    : One("Child: \"Shh! He is just coming to the dragon!\"", "Old man: \"... and the thing in the wood had no face at all.\""), 3.5f);
            }
            else if (met && now > wordAt && Reach(fire) < 9)
            {
                wordAt = now + Random.Range(14f, 26f);
                AdventureScreen.Tell(kind == Kind.Supper ? One("\"And then the goat stood on the roof! On the roof!\"", "\"Who has eaten my crust? I saw that.\"", "\"My wife makes better soup. Do not tell this one.\"")
                    : kind == Kind.Music ? One("\"Faster! He still has breath!\"", "\"I have worn out two pairs of shoes on this tune.\"") : One("Child: \"And did the knight come back?\"", "Old man: \"Nobody asked the wolf what he thought of it.\"", "Child: \"Again! From the beginning!\""), 3.2f);
            }
        }

        public override void Clear()
        {
            foreach (var one in own) if (one != null) Object.Destroy(one);
            own.Clear();
            guests.Clear();
            coming.Clear();
            band = null;
            base.Clear();
        }
    }
}
