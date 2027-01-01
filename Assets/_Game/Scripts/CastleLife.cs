using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The castle between two journeys. In the evening everybody is somewhere: men at the fires, the king on his rounds, guards on the walls, people at their work.
    /// When an errand is accepted, all this turns into a departure: horses, chests, lamps, and every man at his place. What gets in at night is in CastleRaid.cs, what the commander can lend a hand with in CastleChores.cs.
    [DefaultExecutionOrder(60)] // when everybody has woken up
    public sealed partial class CastleLife : MonoBehaviour
    {
        const float Longest = 58, Least = 24; // seconds until everybody is ready, whatever happens

        public static CastleLife Instance { get; private set; }
        /// Creatures are trying to get into the castle right now.
        public static bool Raided { get; private set; }
        /// Nobody travels: the king is at home, or everybody gets ready for him.
        public static bool Home => Instance != null && Campaign.Phase != Phase.Road;
        /// Where the men stand against them, and from where they come.
        public static Vector3 Front { get; private set; }
        public static Vector3 From { get; private set; }

        /// A small story between the people is being played, and where. Free people near by may stop and look.
        public static bool Drama => CastleDrama.Plays;
        public static Vector3 DramaAt => CastleDrama.At;

        Transform player;
        CastleDrama drama;
        Action ready;
        Coroutine departure;
        readonly List<Townsman> helpers = new List<Townsman>(); // who has left his work for the departure
        bool settled;

        void Awake() { Instance = this; Raided = false; }
        void OnEnable() => Campaign.Turned += OnTurned;
        void OnDisable() => Campaign.Turned -= OnTurned;
        void OnDestroy() { Untie(); if (Instance == this) { Instance = null; Raided = false; } }

        void Start()
        {
            var found = GameObject.FindWithTag("Player");
            if (found != null) player = found.transform;
            BeginWatch();
            drama = gameObject.AddComponent<CastleDrama>();
            if (Home) Evening(true); else CastleGate.Set(true, true);
        }

        void OnTurned(Phase to)
        {
            if (to == Phase.Castle) Evening(true);
            else if (to == Phase.Road) SetOff();
        }

        void Update()
        {
            float now = Time.time;
            Watches(now);
            if (player == null || Time.timeScale == 0) return;
            if (!Home) { Away(now); return; }
            if (away) Away(now); // the evening has begun: that ends it
            if (!settled) return;
            Raids(now);
            Burn(now);
            drama.Live(now);
            if (CastleDrama.Plays && chore == null) return; // first this, then the hens
            if (Campaign.AtCastle) WithKing(now);
            Chores(now);
        }

        // ---- The evening

        /// Everybody is where an evening finds him, and nobody has seen how he got there.
        void Evening(bool withPlayer)
        {
            StopDeparture();
            settled = false;
            var path = RoyalPath.Instance;
            var cart = Cart.Instance;
            var king = King.Instance;
            var spots = CastleSpots.Instance;
            if (path == null || cart == null || king == null || player == null) return;
            CastleGate.Set(false, true);
            int at = cart.FirstStop;
            cart.Wait(path[at], path.Direction(at + 1));
            cart.Rests();
            for (int i = 0; i < 2; i++)
            {
                int rail = Rail(i);
                if (rail >= 0) cart.HorseAt(i, spots[rail].look, Quaternion.LookRotation(spots[rail].turn));
                else cart.HorseAt(i, cart.HorsePlace(i), cart.transform.rotation);
            }
            int stalls = 0;
            king.Put(KingPlace(out Vector3 his), his); // from wherever the world was saved
            if (spots != null)
            {
                foreach (var guard in Guard.All) guard.Appear(path[Random.Range(at, Mathf.Min(path.Count, at + 45))]);
                foreach (var guard in Guard.All.ToArray())
                {
                    if (guard.HasHorse)
                    {
                        int stall = Stall(stalls), rows = 0;
                        for (int k = stalls; stall < 0 && k > 0; k--) { stall = Stall(k - 1); rows = stalls - k + 1; } // more horses than places: in a second row
                        if (stall >= 0) guard.Unsaddle(spots[stall].look - spots[stall].turn * (2.9f * (rows > 0 ? 1 : 0)) + Vector3.Cross(Vector3.up, spots[stall].turn) * (1.7f * Mathf.Max(0, rows - 1)), spots[stall].turn);
                        stalls++;
                    }
                    guard.ComeHome();
                }
            }
            king.ComeHome();
            if (withPlayer) Welcome(path, at, spots);
            BeginRaids();
            drama.Begin(player);
            BeginChores();
            settled = true;
        }

        static int Rail(int which) => Nth(Nook.Rail, which);
        static int Stall(int which) => Nth(Nook.Horse, which);
        static int Nth(Nook nook, int which)
        {
            var spots = CastleSpots.Instance;
            if (spots == null) return -1;
            for (int i = 0; i < spots.Count; i++) if (spots[i].nook == nook && which-- == 0) return i;
            return -1;
        }

        /// The commander stands in the ward near the carriage and looks at the nearest fire with somebody at it.
        void Welcome(RoyalPath path, int at, CastleSpots spots)
        {
            Vector3 way = path.Direction(at), right = new Vector3(way.z, 0, -way.x), place = Guard.WalkOut(path[at + 1], right, 5.2f, false);
            if ((place - path[at + 1]).sqrMagnitude < 10) place = Guard.WalkOut(path[at + 1], -right, 5.2f, false);
            Vector3 look = path[at] - place;
            float least = 30;
            foreach (var guard in Guard.All)
            {
                float away = Walker.Flat(guard.Position - place).magnitude;
                if (away < least && away > 4) { least = away; look = guard.Position - place; }
            }
            bool walks = player.TryGetComponent<CharacterController>(out var body) && body.enabled;
            if (walks) body.enabled = false;
            player.SetPositionAndRotation(place + Vector3.up * 1.1f, Quaternion.LookRotation(Walker.Flat(look)));
            if (walks) body.enabled = true;
        }

        /// Horses that stand about take up room too.
        internal static void Horses(Vector3 near, Action<UnityEngine.Object, Vector3, float> take)
        {
            CastleDrama.Instance?.Room(take);
            var cart = Cart.Instance;
            if (cart == null) return;
            for (int i = 0; i < 2; i++) if (cart.Loose(i)) { var one = cart.HorseOf(i); if ((one.transform.position - near).sqrMagnitude < 3600) take(one, one.transform.position, 0.85f); }
            foreach (var guard in Guard.All) if (guard.Waits is Horse other && (other.transform.position - near).sqrMagnitude < 3600) take(other, other.transform.position, 0.85f);
        }

        // ---- Setting out

        /// Where the king waits beside the carriage, and to whom he looks: the queen.
        internal static Vector3 KingPlace(out Vector3 way)
        {
            var cart = Cart.Instance;
            var queen = Townsman.Find("Queen");
            Vector3 stands = cart.transform.position, hers = queen != null ? queen.Home : stands + cart.transform.right * 4.6f, side = Walker.Flat(stands - hers).normalized;
            way = -side;
            Vector3 place = hers + side * 1.45f;
            return Creature.OnGround(place, 1.5f, out var ground) ? ground : place;
        }

        /// An errand was accepted: horses, carriage, chests, men. ready is called when all stand in their places.
        public void GetReady(Action ready)
        {
            this.ready = ready;
            StopDeparture();
            StopTrouble();
            departure = StartCoroutine(Departure());
        }

        /// The king travels: whatever goes on in the castle ends, or waits until he is back.
        void StopTrouble()
        {
            drama.End();
            comesAt = guestAt = 0;
            EndRaid(false);
            DropChore();
        }

        /// Whoever does not want to wait for it: everybody stands ready at once.
        public void Hurry()
        {
            if (!Campaign.Preparing || ready == null) return;
            StopDeparture();
            var cart = Cart.Instance;
            cart.HarnessNow();
            foreach (var guard in Guard.All) guard.FallIn();
            King.Instance.ToCartNow();
            CastleGate.Set(true, true);
            Done();
        }

        void Done()
        {
            var then = ready;
            ready = null;
            departure = null;
            then?.Invoke();
        }

        void StopDeparture()
        {
            if (departure != null) StopAllCoroutines();
            departure = null;
            foreach (var one in helpers) if (one != null) one.Acting = false;
            helpers.Clear();
        }

        /// The king has got in.
        void SetOff()
        {
            StopDeparture();
            ready = null;
            settled = false;
            StopTrouble();
            if (Cart.Instance != null && !Cart.Instance.Ready) Cart.Instance.HarnessNow();
            foreach (var guard in Guard.All) guard.SetOff();
            CastleGate.Set(true, false);
        }

        IEnumerator Departure()
        {
            float began = Time.time;
            var cart = Cart.Instance;
            foreach (var guard in Guard.All) if (guard.Order != Order.ProtectKing) guard.Give(Order.ProtectKing);
            Sounds.Play(Noise.Horn, cart.transform.position + Vector3.up * 3, 1);
            var queen = Take("Queen");
            if (queen != null) queen.GoTo(queen.Home, 1.5f);
            var master = Take("Stablemaster");
            var groom = Take("Stable boy") ?? Take("Groom") ?? Take("Stable hand");
            if (master != null) Speech.Say("Stablemaster", master.Position, cart.Steams ? "The king travels! Light the fire, give her steam!" : "The king travels! Horses to the carriage!", 0.9f);
            if (cart.Steams) StartCoroutine(Stoke(master ?? groom));
            else
            {
                StartCoroutine(Harness(0, master, 0.6f));
                StartCoroutine(Harness(1, groom, 4));
            }
            var hands = Nearest(3, cart.transform.position, false);
            for (int i = 0; i < hands.Count; i++) StartCoroutine(Load(hands[i], i));
            toLoad = Nth(Nook.Load, 0) < 0 ? 0 : hands.Count;
            var lookers = Nearest(5, cart.transform.position, true);
            for (int i = 0; i < lookers.Count; i++) StartCoroutine(LookOn(lookers[i], i));
            yield return new WaitForSeconds(3);
            Sounds.Play(Noise.Bell, cart.transform.position + Vector3.up * 20, 0.6f);
            CastleGate.Set(true, false);
            var first = Guard.All.Count > 0 ? Guard.All[Random.Range(0, Guard.All.Count)] : null;
            if (first != null) Speech.Say(first, CastleLines.FallIn, 0.7f);
            while (true)
            {
                yield return null;
                float passed = Time.time - began;
                if (cart.Pulled) { cart.ClimbUp(); if (passed > 6) cart.LightUp(); }
                if (passed < Least) continue;
                int away = 0;
                foreach (var guard in Guard.All) if (!guard.InPlace) away++;
                bool there = King.Instance == null || King.Instance.AtCart;
                if (away == 0 && cart.Ready && there && (toLoad <= 0 || passed > 48) || passed > Longest) break;
            }
            if (!cart.Ready) cart.HarnessNow();
            foreach (var guard in Guard.All) if (!guard.InPlace) guard.FallIn();
            if (King.Instance != null && !King.Instance.AtCart) King.Instance.ToCartNow();
            foreach (var one in lookers) if (one != null) one.Play(Random.value < 0.6f ? Gesture.Wave : Gesture.Bow);
            Speech.Say("Coachman", cart.transform.position + Vector3.up * 2, cart.Steams ? "All is ready, Captain. She has steam, and I want to be back." : "All is ready, Captain. The horses want to go, and I want to be back.", 0.8f);
            cart.Whistle(1.2f);
            yield return new WaitForSeconds(3.2f);
            Done();
        }

        /// Somebody leaves his work for this.
        Townsman Take(string title) { var one = Townsman.Find(title); if (one == null || one.Acting) return null; Take(one); return one; }
        void Take(Townsman one) { one.Acting = true; helpers.Add(one); }

        /// Those who are nearest and have nothing more important to do. all: children too.
        List<Townsman> Nearest(int many, Vector3 to, bool all)
        {
            var found = new List<Townsman>();
            for (int k = 0; k < many; k++)
            {
                Townsman best = null;
                float least = 70 * 70;
                foreach (var one in Townsman.All)
                {
                    if (!one.InCastle || one.Acting || one.Child && !all || one.Does == Trade.Lady || one.Does == Trade.Elder || one.Title == "Rider" || one.Title == "Priest" || one.Title == "Cook") continue;
                    float away = (one.Position - to).sqrMagnitude;
                    if (away < least) { least = away; best = one; }
                }
                if (best == null) break;
                Take(best);
                found.Add(best);
            }
            return found;
        }

        static IEnumerator Go(Townsman who, Vector3 place, float pace, float longest)
        {
            who.GoTo(place, pace);
            float until = Time.time + longest;
            while (Time.time < until && !who.Arrived) yield return null;
        }

        /// With the steam engine nobody fetches horses: a man goes to the fire box, lays wood on, and lights it.
        IEnumerator Stoke(Townsman man)
        {
            var cart = Cart.Instance;
            yield return new WaitForSeconds(1);
            if (man != null)
            {
                Vector3 beside = cart.transform.TransformPoint(new Vector3(1.75f, 0, CartBody.Hitch + 1.8f));
                if ((man.Position - beside).sqrMagnitude > 30 * 30) man.Warp(cart.transform.TransformPoint(new Vector3(12, 0, 8)), -cart.transform.right);
                yield return Go(man, beside, 2, 16);
                man.Face(-cart.transform.right);
                man.Play(Gesture.Fork);
                yield return new WaitForSeconds(2);
            }
            cart.Stoke();
            if (man == null) yield break;
            yield return new WaitForSeconds(5);
            yield return Go(man, cart.transform.TransformPoint(new Vector3(4.4f, 0, 6.5f)), 1.2f, 8);
            man.Face(cart.transform.position - man.Position);
        }

        /// A stable hand fetches one of the horses at the rail, leads it up to the carriage, and buckles it in.
        IEnumerator Harness(int horse, Townsman man, float after)
        {
            var cart = Cart.Instance;
            var spots = CastleSpots.Instance;
            yield return new WaitForSeconds(after);
            int rail = Rail(horse);
            if (man == null || rail < 0) { yield return new WaitForSeconds(9 + horse * 4); cart.Harness(horse); yield break; }
            var beast = cart.HorseOf(horse).transform;
            if ((man.Position - spots[rail].at).sqrMagnitude > 30 * 30) man.Warp(spots[rail].at + Town.Some(1.5f), -spots.Way(rail));
            yield return Go(man, spots[rail].at, 2.6f, 14);
            man.Face(beast.position - man.Position);
            man.Play(Gesture.Take);
            yield return new WaitForSeconds(1.3f);
            float side = horse * 2 - 1, began = Time.time;
            var way = new List<Vector3>();
            var frame = cart.transform;
            Vector3 mine = frame.InverseTransformPoint(man.Position);
            if (mine.x * side < 0) way.Add(frame.TransformPoint(new Vector3(mine.x < 0 ? -1.5f : 1.5f, 0, 10.8f)));
            else if (mine.z < 0) way.Add(frame.TransformPoint(new Vector3(side * 3.6f, 0, 1.5f)));
            way.Add(frame.TransformPoint(new Vector3(side * 2, 0, 7.6f)));
            foreach (var point in way)
            {
                Vector3 place = Creature.OnGround(point, 2, out var ground) ? ground : point;
                man.GoTo(place, 1.55f);
                while (!man.Arrived && Time.time < began + 34) { Follow(cart, horse, beast, man); yield return null; }
            }
            man.GoTo(frame.TransformPoint(new Vector3(side * 1.75f, 0, 6.2f)), 1);
            cart.Harness(horse);
            float until = Time.time + 1.2f;
            while (Time.time < until) yield return null;
            man.Stop();
            man.Face(cart.HorsePlace(horse) - man.Position);
            yield return new WaitForSeconds(1.4f);
            man.Play(Gesture.Take);
            Sounds.Play(Noise.Scrape, man.Position + Vector3.up, 0.5f);
            yield return new WaitForSeconds(3);
            yield return Go(man, frame.TransformPoint(new Vector3(side * 4.4f, 0, 6.5f + horse)), 1.2f, 8);
            man.Face(cart.transform.position - man.Position);
        }

        /// The horse walks behind the shoulder of the man who leads it.
        static void Follow(Cart cart, int horse, Transform beast, Townsman man)
        {
            float dt = Time.deltaTime;
            Vector3 ahead = man.transform.forward, goal = man.Position - ahead * 1.75f + man.transform.right * 0.5f, to = Walker.Flat(goal - beast.position);
            float far = to.magnitude;
            Quaternion turn = beast.rotation;
            Vector3 place = beast.position;
            if (far > 0.25f)
            {
                turn = Quaternion.RotateTowards(turn, Quaternion.LookRotation(far > 0.8f ? to : ahead), 62 * dt);
                float straight = Mathf.Clamp01(Vector3.Dot(turn * Vector3.forward, to / far) * 1.3f);
                place += turn * Vector3.forward * (Mathf.Min(far * 1.1f, 2.1f) * Mathf.Max(0.12f, straight) * dt);
            }
            if (UnityEngine.AI.NavMesh.SamplePosition(place, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) place.y = Mathf.Lerp(place.y, hit.position.y, 1 - Mathf.Exp(-8 * dt));
            cart.HorseAt(horse, place, turn);
        }

        const float StepsAside = 0.4f; // where the steps and the door of the carriage are
        int toLoad; // how many have not yet put their first load into the carriage
        Townsman loading; // who stands at the steps

        /// Chests and sacks from the heap to the steps of the carriage, twice if there is time.
        IEnumerator Load(Townsman who, int number)
        {
            var cart = Cart.Instance;
            float began = Time.time;
            yield return new WaitForSeconds(number * 1.7f);
            int heap = Nth(Nook.Load, number);
            if (heap < 0) heap = Nth(Nook.Load, 0);
            if (heap < 0) yield break;
            var spots = CastleSpots.Instance;
            for (int turn = 0; turn < 2; turn++)
            {
                var kind = (number + turn) % 3 == 0 ? Held.Sack : (number + turn) % 3 == 1 ? Held.Crate : Held.Basket;
                Vector3 way = spots.Way(heap), lies = spots[heap].at + way * 0.5f;
                var load = HandLoad.Lay(kind, lies, Quaternion.LookRotation(way), who.Figure);
                yield return Go(who, spots[heap].at, turn == 0 ? 2.4f : 1.7f, 22);
                who.Face(lies - who.Position);
                yield return new WaitForSeconds(0.35f);
                load.Grab(who.Figure); // down with the knees, both hands under it, and up
                for (float until = Time.time + 1.6f; Time.time < until && who.Figure.Gripped < 0.98f;) yield return null;
                yield return new WaitForSeconds(0.25f);
                load.Raise(1.15f);
                yield return new WaitForSeconds(1.2f);
                Vector3 before = cart.transform.TransformPoint(new Vector3(StepsAside, 0, CartBody.Tail - 1.9f - number * 0.6f)), steps = cart.transform.TransformPoint(new Vector3(StepsAside, 0, CartBody.Tail - 0.22f));
                before.y = steps.y = who.Position.y;
                float hand = cart.transform.InverseTransformPoint(who.Position).x < 0 ? -1 : 1; // around the rear corner, not through the carriage
                Vector3 round = cart.transform.TransformPoint(new Vector3(hand * 2.7f, 0, CartBody.Tail - 1.1f));
                round.y = who.Position.y;
                yield return Go(who, round, 1.4f, 22);
                yield return Go(who, before, 1.35f, 8);
                for (float until = Time.time + 9; Time.time < until && loading != null && loading != who;) { who.Face(cart.transform.position - who.Position); yield return null; } // one after the other at the narrow steps
                loading = who;
                who.AtSteps = true;
                yield return Go(who, steps, 1.1f, 6);
                who.Face(cart.transform.forward);
                for (int again = 0; again < 3 && Walker.Flat(steps - who.Position).sqrMagnitude > 0.03f; again++) yield return Go(who, steps, 1.1f, 1.5f);
                who.Face(cart.transform.forward);
                yield return new WaitForSeconds(0.4f);
                if (load != null && load.InHands)
                {
                    float high = CartBody.Floor + load.Low + 0.02f;
                    load.Bring(cart.transform.TransformPoint(new Vector3(StepsAside, high, -2.66f)), cart.transform.rotation, 1.1f, 0.16f);
                    yield return new WaitForSeconds(1.3f);
                    if (load != null) load.Shove(cart.transform.TransformPoint(new Vector3(StepsAside, high, -0.7f)), 1.1f, true); // and in through the door
                    cart.Struck(steps, 0.12f);
                }
                yield return new WaitForSeconds(0.7f);
                yield return Go(who, cart.transform.TransformPoint(new Vector3(hand * 1.7f, 0, CartBody.Tail - 1)), 1.3f, 5); // out of the way of the next one
                who.AtSteps = false;
                if (turn == 0) toLoad--;
                if (loading == who) loading = null;
                yield return Go(who, round, 1.5f, 6);
                if (Time.time > began + 26) break;
            }
            yield return Go(who, cart.transform.TransformPoint(new Vector3((cart.transform.InverseTransformPoint(who.Position).x < 0 ? -1 : 1) * (5.4f + number), 0, -5.5f - number)), 1.4f, 14);
            who.Face(cart.transform.position - who.Position);
        }

        /// Comes to see him off.
        IEnumerator LookOn(Townsman who, int number)
        {
            yield return new WaitForSeconds(Random.Range(1.5f, 9f));
            var cart = Cart.Instance;
            float side = number % 2 * 2 - 1;
            Vector3 place = cart.transform.TransformPoint(new Vector3(side * Random.Range(6.2f, 8.6f), 0, 6 - number * 2.7f));
            if (!Creature.OnGround(place, 3, out place)) yield break;
            yield return Go(who, place, who.Child ? 2.6f : Random.Range(1.4f, 2.2f), 32);
            who.Face(cart.transform.position + cart.transform.forward * 2 - who.Position);
            while (true)
            {
                who.Figure.LookAt(cart.transform.position + Vector3.up * 1.7f);
                yield return new WaitForSeconds(Random.Range(3f, 9f));
                float r = Random.value;
                who.Play(r < 0.35f ? Gesture.Talk : r < 0.6f ? Gesture.Nod : r < 0.8f ? Gesture.LookAround : Gesture.Wave);
            }
        }
    }
}
