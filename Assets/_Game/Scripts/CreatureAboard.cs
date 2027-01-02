using UnityEngine;

namespace ProtectTheKing
{
    /// The robbery itself, step by step, so that one sees it coming and can still do something at every step: up the steps to the balcony, the door broken open, into the cabin, the weapon at the king's throat, and out again with the king at his wrist.
    public sealed partial class Creature
    {
        /// His way: from the ground behind the steps to where the king sits, as places on the carriage.
        static readonly Vector3[] raid =
        {
            new Vector3(0.36f, 0, CartBody.Tail - 0.5f), new Vector3(0.38f, 0.48f, CartBody.Tail + 0.12f), new Vector3(0.4f, CartBody.Floor, -2.38f),
            new Vector3(0.4f, CartBody.Floor, -1.78f), new Vector3(0.42f, CartBody.Floor, -0.9f), new Vector3(0.2f, CartBody.Floor, -0.34f)
        };
        const float AtDoor = 3, AtKing = 5, Behind = 0.95f; // numbers of raid; how far the king walks behind him, in the same measure

        static readonly string[] threatening = { "Not a sound, Majesty. Up with you!", "One wrong word and it is your last!", "Drop the sword out there, or he bleeds!", "Stand up, old man. We are going for a walk." },
            pleading = { "Captain! He is in here!", "Captain! He has a blade!", "Take the gold. Take all of it!", "You do not want to do this, man." };

        float raidAt, ground0;      // how far he is on that way; how high the ground lies at its beginning
        Vector3 raidOff, kingOff;   // from where he really stood, going to nothing
        bool mortal;                // the blow was his last, but he still falls out of the door

        bool OnBoard => stage == Stage.Climb || stage == Stage.Break || stage == Stage.Inside || stage == Stage.Threaten || stage == Stage.Lead || stage == Stage.Flung;

        static Vector3 OnRaid(float at, float low)
        {
            var cart = Cart.Instance;
            int i = Mathf.Clamp(Mathf.FloorToInt(at), 0, raid.Length - 2);
            Vector3 place = cart.Hull.TransformPoint(Vector3.LerpUnclamped(raid[i], raid[i + 1], Mathf.Min(at, 0) + Mathf.Max(0, at) - (at < 0 ? 0 : i)));
            if (at <= 0) place.y = low; else if (at < 1) place.y = Mathf.Lerp(low, place.y, at);
            return place;
        }

        /// He has reached the steps.
        void Board()
        {
            gripsWheel = Cart.Instance.Grab(); // another one has the horses by the bridle
            ground0 = Position.y;
            raidAt = 0;
            mortal = false;
            raidOff = Position - OnRaid(0, ground0);
            walker.Lie(true);
            pain = 0;
            band.silent = 0;
            Shouts(grabbing, 0.95f);
            CommandScreen.Say("A robber climbs onto the carriage! Strike him down!");
            Enter(Stage.Climb);
        }

        /// For test plays: how many of those who fight still sit there as if they were behind a bush.
        internal static string Crouchers()
        {
            int fight = 0, low = 0;
            foreach (var one in All) if (one.Lives && one.State == CreatureState.Attacking) { fight++; if (one.body.Hides) low++; }
            return low + " of " + fight + " fight crouched";
        }

        /// For test plays: the one who is nearest goes for the king at once.
        internal static string Rob()
        {
            Creature best = null;
            float least = 1e9f;
            foreach (var one in All)
            {
                float d = (one.Position - Cart.Instance.Steps).sqrMagnitude;
                if (one.Kind == Kind.Thief && one.Lives && one.State == CreatureState.Attacking && one.stage == Stage.None && d < least) { least = d; best = one; }
            }
            if (best == null || Ambushes.Kidnapper != null) return "nobody can";
            Ambushes.Kidnapper = best;
            best.Enter(Stage.Dart);
            return best.name + " goes";
        }

        /// Every frame.
        void Robs(float now, float dt)
        {
            var cart = Cart.Instance;
            var king = King.Instance;
            raidOff = Vector3.MoveTowards(raidOff, Vector3.zero, dt * 2.5f);
            float was = raidAt;
            switch (stage)
            {
                case Stage.Climb:
                    raidAt = Mathf.Min(AtDoor, raidAt + dt * 1.5f);
                    if (raidAt < AtDoor) break;
                    Enter(Stage.Break);
                    stampAt = now + Random.Range(2.6f, 3.6f);
                    soundAt = now + 0.4f;
                    CommandScreen.Say("He breaks the door open! Strike him, before he is inside!");
                    break;
                case Stage.Break:
                    if (now > soundAt) { soundAt = now + Random.Range(0.55f, 0.95f); cart.Struck(Position, 0.8f); }
                    if (now < stampAt) break;
                    cart.Forced = true;
                    cart.Struck(Position, 1.3f);
                    Sounds.Play(Noise.Crunch, Position + Vector3.up, 1.2f);
                    Enter(Stage.Inside);
                    break;
                case Stage.Inside:
                    raidAt = Mathf.Min(AtKing, raidAt + dt * 1.35f);
                    if (raidAt < AtKing) break;
                    Enter(Stage.Threaten);
                    stampAt = now + Random.Range(3.8f, 4.8f);
                    nextLine = now + 1.9f;
                    band.silent = 0;
                    Shouts(threatening, 1);
                    CommandScreen.Say("He holds his blade at the king's throat! Shoot him, or get him from behind!");
                    break;
                case Stage.Threaten:
                    king.Fears(body.Head);
                    if (now > nextLine) { nextLine = now + 99; Speech.Say("The king", king.Position + Vector3.up * 2.6f, pleading[Random.Range(0, pleading.Length)], 1); }
                    if (now < stampAt) break;
                    kingOff = king.Led(true) - OnRaid(AtKing, ground0);
                    Ambushes.Instance.Seize(king);
                    Enter(Stage.Lead);
                    Shouts(towing, 0.9f);
                    CommandScreen.Say("He pulls the king out of the carriage! Strike him!");
                    break;
                case Stage.Lead:
                    raidAt -= dt * 1.05f;
                    kingOff = Vector3.MoveTowards(kingOff, Vector3.zero, dt * 0.9f);
                    float his = Mathf.Min(AtKing, raidAt + Behind);
                    Vector3 stands = OnRaid(his, ground0) + kingOff, goes = Walker.Flat(OnRaid(his - 0.3f, ground0) - OnRaid(his, ground0));
                    king.Lead(stands, goes, dt);
                    if (raidAt > -Behind) break;
                    // Down on the ground: from here on he drags him.
                    body.OnPlanks = false;
                    walker.Lie(false);
                    king.Led(false);
                    king.Taken(stands);
                    LetWheel();
                    Away(king, now);
                    return;
                case Stage.Flung:
                    raidAt = Mathf.Max(0, raidAt - dt * 7);
                    if (raidAt > 0) break;
                    Lands();
                    return;
            }
            body.OnPlanks = raidAt > 0.5f;
            // A blow he shook off must not make him forget what he is doing.
            body.Behave(stage == Stage.Break ? Manner.Wrench : stage == Stage.Threaten ? Manner.Threaten : stage == Stage.Lead ? Manner.Tug : Manner.None);
            Vector3 place = OnRaid(raidAt, ground0) + raidOff;
            transform.position = place;
            Vector3 way = stage == Stage.Break ? cart.transform.forward : stage == Stage.Threaten ? Walker.Flat(cart.Hull.TransformPoint(CartBody.KingSeat) - place)
                : stage == Stage.Flung ? cart.transform.forward : Walker.Flat(OnRaid(raidAt + (raidAt >= was ? 0.3f : -0.3f), ground0) - OnRaid(raidAt, ground0));
            if (way.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 1 - Mathf.Exp(-9 * dt));
            body.LookAt(king.Position + Vector3.up * (king.Rides ? 2.3f : 1.5f));
        }

        /// A good blow throws him out of the door again, backwards and down the steps. The king sits where he sat.
        void Fling()
        {
            bool led = stage == Stage.Lead;
            LetWheel();
            if (led) { King.Instance.Led(false); Ambushes.Instance.Reseat(); }
            Ambushes.Kidnapper = null;
            Threat.FromGuards = Ambushes.Thickness;
            body.Behave(Manner.None);
            Enter(Stage.Flung);
            Sounds.Play(Noise.WoodHit, Position + Vector3.up, 1.1f);
            CommandScreen.Say("Out with him! The king is safe");
            Speech.Say("The king", Cart.Instance.transform.position + Vector3.up * 2.6f, Random.value < 0.5f ? "That was close, Captain. Too close." : "God bless you, Captain!", 0.9f);
        }

        void Lands()
        {
            OffBoard();
            Sounds.Play(Noise.ManFalls, Position, 1.1f);
            if (mortal) { mortal = false; Threat.TakeHit(Threat.Health + 1, Position + Vector3.up * 1.2f, hit.way, hit.weapon, hit.mine); return; }
            Begin(Act.Prowl, Random.Range(2f, 4f));
            Knock();
        }

        /// He is no longer on the carriage, whatever the reason.
        void OffBoard()
        {
            stage = Stage.None;
            raidAt = 0;
            body.OnPlanks = false;
            walker.Lie(false);
            walker.Stand(Cart.Outside(OnRaid(0, ground0), 0.45f), 2.5f);
        }

        /// The journey or a story takes over in the middle of it.
        void Abandon()
        {
            LetWheel();
            if (stage == Stage.Lead) { King.Instance.Led(false); Ambushes.Instance.Reseat(); }
            if (Ambushes.Kidnapper == this) Ambushes.Kidnapper = null;
            Threat.FromGuards = Ambushes.Thickness;
            body.Behave(Manner.None);
            OffBoard();
        }
    }

    public sealed partial class Cart
    {
        float shutAt;
        bool forced;
        /// The back door has been broken open; it stands open for a while.
        internal bool Forced { get => forced && (shutAt = gripped ? Time.time + 4 : shutAt) > Time.time; set { forced = value; shutAt = Time.time + 6; } }
        /// The commander stands in the cabin or on the balcony behind it: nobody gets past him there.
        internal bool Watched => Seated && !Driving && !OnRoof && feet.y < CartBody.CabinHead;
    }

    public sealed partial class Ambushes
    {
        /// The robber has him by the wrist, but both are still on the carriage.
        internal void Seize(King king) { rode = true; returning = false; KingTaken = true; }
        /// He was not even out of the door: back on his bench.
        internal void Reseat() { KingTaken = returning = false; King.Instance.Board(); }
    }

    public sealed partial class King
    {
        /// He shrinks back from somebody right before him.
        internal void Fears(Vector3 face)
        {
            Pose(Stance.Crouched);
            Doing = "A blade at his throat!";
            if (figure == null) return;
            figure.LookAt(face);
            // Both hands up, and they are not steady.
            float shakes = 0.012f * Mathf.Sin(Time.time * 17);
            Transform on = Rides ? cart.Hull : transform;
            Vector3 chest = Rides ? CartBody.KingSeat + Vector3.up * 0.72f : Vector3.up * 1.45f;
            figure.Join(true, on.TransformPoint(chest + new Vector3(0.33f, shakes, 0.3f)));
            figure.Join(false, on.TransformPoint(chest + new Vector3(-0.3f, -shakes, 0.3f)));
        }

        /// Somebody pulls him over the deck of his carriage, or that is over. Returns where he stood up from.
        internal Vector3 Led(bool on)
        {
            if (!on) { walker.Lie(false); return Position; }
            Vector3 stood = cart.Hull.TransformPoint(new Vector3(CartBody.KingSeat.x + 0.2f, CartBody.Floor, CartBody.KingSeat.z + 0.1f));
            Driven = false;
            aside = 0;
            cart.Carry(false);
            walker.Setup(0.45f, 1.8f, 12, 6);
            walker.Yield(true);
            walker.Lie(true);
            Act(true);
            Pose(Stance.Wary);
            State = KingState.Afraid;
            Doing = "Dragged away by robbers";
            transform.position = stood;
            return stood;
        }

        internal void Lead(Vector3 place, Vector3 way, float dt)
        {
            transform.position = place;
            if (way.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 1 - Mathf.Exp(-7 * dt));
            Gripped(place + transform.forward * 0.5f);
        }

        /// His arm is stretched out to the one who has him by the wrist.
        internal void Gripped(Vector3 by) { if (figure != null) figure.Join(true, by + Vector3.up * 1.12f); }
    }
}
