using System.Collections;
using UnityEngine;

namespace ProtectTheKing
{
    /// The scenes that are written as lines in Errands: who speaks is in the picture, and between the lines they do what the signs say.
    public sealed partial class Story
    {
        Destination place;
        Townsman host;
        Vector3 kingAt, hostAt, work; // where they stand and what it is about, tonight
        int cuts;

        static string Who(string line) => line.Substring(0, line.IndexOf(':'));

        IEnumerator Speak(string line)
        {
            string who = Who(line);
            var speaks = Townsman.Find(who);
            string words = line.Substring(line.IndexOf(':') + 1).Trim();
            Figure mouth = speaks != null ? speaks.Figure : who == "King" ? king.Figure : null, ears = who == "King" ? Hears() : king.Figure;
            float lasts = 1 + words.Length * 0.062f;
            if (mouth != null) mouth.Tell(words, lasts);
            if (ears != null && ears != mouth && lasts > 2.4f && Random.value < 0.6f) StartCoroutine(Nods(ears, lasts * Random.Range(0.45f, 0.75f)));
            yield return Say(who, words);
        }

        /// Whom the king talks to.
        Figure Hears() => host != null && (host.Position - king.Position).sqrMagnitude < 16 ? host.Figure : queen != null && (queen.Position - king.Position).sqrMagnitude < 16 ? queen.Figure : null;

        /// Who listens nods when he has understood.
        IEnumerator Nods(Figure who, float after)
        {
            yield return Wait(after);
            if (Plays && who != null) who.Play(Gesture.Nod);
        }

        /// A picture of him who speaks, from beside the other one. Now and then both of them, so that one sees where they are.
        void Close(string line, Townsman other)
        {
            Vector3 his = king.Position, hers = other.Position, way = Walker.Flat(hers - his), high = Vector3.up * 1.5f;
            float far = Mathf.Max(0.8f, way.magnitude);
            way /= far;
            bool kings = Who(line) == "King";
            Vector3 speaks = kings ? his : hers, hears = kings ? hers : his, to = kings ? way : -way, middle = (his + hers) * 0.5f, off = Free(middle, new Vector3(way.z, 0, -way.x), 4);
            Vector3 face = speaks + Vector3.up * Mathf.Clamp((kings ? king.Figure : other.Figure).Eyes.y - speaks.y, 1.05f, 1.62f), eye = Vector3.up * (0.08f + face.y - speaks.y); // an old man is bent
            switch (cuts++ % 5)
            {
                case 2: Shot(middle + off * 3.1f + high, middle + off * 2.7f + high, middle + high * 0.95f, middle + high * 0.95f, 8, 42, 38); break;
                case 4: Shot(speaks + to * 1.5f + off * 1.2f + Vector3.up * 1.2f, speaks + to * 1.3f + off * 1.1f + Vector3.up * 1.25f, face, face, 7, 40, 36); break;
                default: Shot(hears + off * 1.05f - to * 0.5f + eye, hears + off * 0.95f - to * 0.35f + eye, face, face, 8, 36, 32); break;
            }
        }

        /// The queen beside the carriage.
        IEnumerator Bye()
        {
            while (Curtain.Covers) yield return null;
            var errand = Campaign.Now;
            Vector3 middle = (king.Position + queen.Position) * 0.5f, line = Walker.Flat(king.Position - queen.Position).normalized, off = Free(middle, new Vector3(line.z, 0, -line.x), 6), high = Vector3.up * 1.5f;
            king.Figure.LookAt(queen.Position + Vector3.up * 1.56f);
            queen.Figure.LookAt(king.Position + Vector3.up * 1.62f);
            cuts = Random.Range(0, 5);
            Title(errand.Title);
            Shot(middle + off * 8.5f + Vector3.up * 3.6f + line * 2, middle + off * 5.5f + Vector3.up * 2.2f, middle + high, middle + high, 5.5f, 50, 44);
            yield return Wait(4.6f);
            foreach (string one in errand.Bye)
            {
                if (one == "#gift")
                {
                    Shot(middle + off * 2.3f + Vector3.up * 1.5f, middle + off * 1.9f + Vector3.up * 1.5f, middle + Vector3.up * 1.4f, middle + Vector3.up * 1.38f, 5, 42, 36);
                    king.Put(Ground(queen.Position + line * HandOver.Near), -line); // within each other's reach; the picture changes at the same moment
                    queen.Figure.Hold(errand.Gift);
                    yield return Wait(0.5f);
                    yield return HandOver.Pass(queen.Figure, king.Figure, errand.Gift);
                    Sounds.Play(Noise.Chime, 0.35f);
                    yield return Wait(0.5f);
                }
                else if (one == "#captain")
                {
                    Vector3 captain = player.position + Vector3.up * 0.7f, toHim = Walker.Flat(captain - king.Position).normalized, face = king.Position + Vector3.up * 1.62f;
                    king.Figure.LookAt(captain);
                    king.Face(toHim);
                    Shot(king.Position + toHim * 2.3f + high, king.Position + toHim * 2.1f + high, face, face, 6, 38, 34);
                    cuts = -1;
                }
                else
                {
                    if (cuts >= 0) Close(one, queen);
                    yield return Speak(one);
                }
            }
            king.Put(Ground(queen.Position + line * HandOver.Near), -line); // back to her; the picture changes at the same moment
            Vector3 hands = (king.Position + queen.Position) * 0.5f;
            Shot(hands + off * 2.3f + Vector3.up * 1.5f, hands + off * 1.9f + Vector3.up * 1.45f, hands + Vector3.up * 1.4f, hands + Vector3.up * 1.4f, 3, 42, 36);
            yield return HandOver.Clasp(king.Figure, queen.Figure, 2.4f);
            cuts = 0;
            queen.Figure.Play(Gesture.Bow);
            king.Figure.LookAhead();
            king.GoTo(Ground(Cart.Outside(cart.transform.position + line * 1.5f, 0.7f)), 1.5f);
            Shot(middle + off * 5 + Vector3.up * 1.9f - line * 2.5f, middle + off * 4.4f + Vector3.up * 1.8f - line * 2.5f, king.Position + high, cart.transform.position + high, 3.4f, 48, 46);
            yield return Wait(3);
        }

        /// Where he is needed.
        IEnumerator There()
        {
            var errand = Campaign.Now;
            MissionPlace.Meet(errand, place, out kingAt, out hostAt, out work);
            host = (errand.Host != null ? Townsman.Find(errand.Host) : null) ?? Townsman.Find(place.Host);
            var lines = Missions.Bad && errand.ThereElse != null ? errand.ThereElse : errand.There;
            Vector3 ahead = cart.transform.forward, right = new Vector3(ahead.z, 0, -ahead.x), stands = cart.transform.position, high = Vector3.up * 1.5f;
            Vector3 meets = Ground(kingAt), toHost = Walker.Flat(hostAt - kingAt).normalized;
            if (host != null) { host.Acting = true; host.Warp(Ground(hostAt), -toHost); }
            cuts = Random.Range(0, 5);

            Title(char.ToUpper(errand.Place[0]) + errand.Place.Substring(1));
            Vector3 off = Free(stands + ahead * 5, right, 7);
            Shot(stands + ahead * 11 + off * 5 + Vector3.up * 3.4f, stands + ahead * 9 + off * 4 + Vector3.up * 2.2f, stands + ahead * 2 + high, stands + high, 5, 54, 47);
            yield return Wait(4.4f);
            king.Alight();
            king.Put(Ground(meets - toHost * 2.6f), toHost);
            king.GoTo(meets, 1.2f);
            Vector3 between = meets + toHost * 0.8f;
            off = Free(between, new Vector3(toHost.z, 0, -toHost.x), 6);
            Shot(between + off * 6 + Vector3.up * 2.6f, between + off * 4 + Vector3.up * 1.8f, between + high, between + high, 4, 50, 44);
            if (host != null) { host.Play(Gesture.Bow); host.Figure.LookAt(meets + Vector3.up * 1.62f); }
            yield return Until(() => king.ThereNow, 3.5f);
            king.Face(toHost);
            if (host != null) king.Figure.LookAt(host.Position + Vector3.up * 1.56f);
            foreach (string one in lines)
            {
                switch (one)
                {
                    case "#take": yield return TakeOut(errand.Gift, meets, toHost); break;
                    case "#give":
                        if (host != null) king.Put(Ground(host.Position - Walker.Flat(host.Position - king.Position).normalized * HandOver.Near), host.Position - king.Position);
                        Shot(between + off * 2.3f + Vector3.up * 1.5f, between + off * 1.9f + Vector3.up * 1.5f, between + Vector3.up * 1.4f, between + Vector3.up * 1.38f, 4, 44, 38);
                        if (host != null) { host.Face(king.Position - host.Position); yield return HandOver.Pass(king.Figure, host.Figure, errand.Gift); }
                        king.Figure.Hold(Held.None);
                        yield return Wait(0.7f);
                        break;
                    case "#look": yield return LookThere(4, 2.4f); break;
                    case "#deed":
                        king.Figure.Hold(Held.None);
                        king.Figure.Play(Gesture.Point);
                        yield return LookThere(5.5f, 0.9f);
                        if (errand.Works) place.Fulfil(false);
                        Missions.Kindle();
                        Sounds.Play(Noise.Chime, 0.8f);
                        Reward();
                        yield return Wait(4.6f);
                        break;
                    case "#down":
                    {
                        Vector3 beside = Ground(meets + off * -1.2f + toHost * 0.5f); // on the side where the camera is not
                        var guest = Missions.StepDown(beside, host != null ? host.Position - beside : toHost);
                        if (guest == null) break;
                        Vector3 face = beside + Vector3.up * 1.4f;
                        guest.Play(Gesture.Bow);
                        Shot(face + off * 2.6f + toHost * 0.8f, face + off * 2.1f + toHost * 0.6f, face, face, 4, 42, 36);
                        yield return Wait(2.6f);
                        break;
                    }
                    case "#horn":
                        Sounds.Play(Noise.Horn, work, 1.4f);
                        foreach (var guard in Guard.All) if (Random.value < 0.7f) guard.Startled(work, Random.Range(1f, 3f));
                        yield return Wait(0.8f);
                        break;
                    case "#cheer":
                        Town.Mood = Mood.Joyful;
                        if (host != null) host.Hold(Held.None);
                        Shot(between + off * 4 + toHost * 2 + Vector3.up * 1.6f, between + off * 7 + toHost * 3 + Vector3.up * 3.4f, between + high, between + Vector3.up, 5, 50, 58);
                        foreach (var guard in Guard.All) if (Random.value < 0.6f && guard.TryGetComponent<Figure>(out var man)) man.Play(Gesture.Cheer);
                        if (host != null) { host.Play(Gesture.Cheer); host.Figure.LookAt(king.Position + Vector3.up * 1.62f); king.Figure.LookAt(host.Position + Vector3.up * 1.56f); }
                        king.Face(toHost);
                        yield return Wait(3.2f);
                        break;
                    default:
                        if (host != null)
                        {
                            Vector3 hers = Walker.Flat(host.Position - king.Position); // whatever they have just looked at
                            king.Face(hers);
                            host.Face(-hers);
                            king.Figure.LookAt(host.Figure.Eyes);
                            host.Figure.LookAt(king.Figure.Eyes);
                            Close(one, host);
                        }
                        yield return Speak(one);
                        break;
                }
            }
            yield return Wait(0.8f);
        }

        /// Over their shoulders to the thing it is all about.
        IEnumerator LookThere(float lasts, float wait)
        {
            Vector3 way = Walker.Flat(work - king.Position).normalized, side = new Vector3(way.z, 0, -way.x), from = king.Position - way * 3.4f + side * 1.3f + Vector3.up * 2.1f;
            king.Figure.LookAt(work);
            king.Face(way);
            if (host != null) { host.Figure.LookAt(work); host.Face(work - host.Position); }
            Vector3 sees = Vector3.Lerp(king.Position + Vector3.up * 1.5f, work, 0.75f);
            Shot(from, from + way * 0.9f, sees, work, lasts, 52, 40);
            yield return Wait(wait);
        }

        /// Out of the carriage he takes what he has brought.
        IEnumerator TakeOut(Held what, Vector3 back, Vector3 way)
        {
            Vector3 ahead = cart.transform.forward, steps = Ground(cart.Steps), off = Free(steps, new Vector3(ahead.z, 0, -ahead.x), 4), high = Vector3.up * 1.5f;
            king.Figure.LookAhead();
            king.Put(steps, ahead);
            Shot(steps + off * 2.9f - ahead * 0.3f + high, steps + off * 2.2f + ahead * 0.1f + high, steps + high * 0.85f, steps + high * 0.9f, 4, 44, 36);
            yield return Wait(0.35f);
            king.Figure.Play(Gesture.Take);
            Sounds.Play(Noise.ChestOpen, steps + Vector3.up, 0.6f);
            yield return Wait(Figure.ImpactTime(Gesture.Take));
            king.Figure.Hold(what);
            king.Face(off * 0.8f + ahead * 0.6f);
            yield return Wait(1.5f);
            king.Put(back, way);
            if (host != null) king.Figure.LookAt(host.Position + Vector3.up * 1.56f);
        }

        void EndThere()
        {
            Healed = true;
            Reward();
            if (Campaign.Now.Works) place.Fulfil(true);
            Missions.Kindle();
            Missions.After();
            if (Town.Mood != Mood.Joyful) Town.Mood = Mood.Joyful;
            king.Alight();
            king.Figure.Hold(Held.None);
            king.Figure.LookAhead();
            if ((king.Position - kingAt).sqrMagnitude > 9) king.Put(Ground(kingAt), hostAt - kingAt);
            king.Act(false);
            if (host != null) { host.Hold(Held.None); host.Figure.LookAhead(); host.Acting = false; }
            if (!Missions.Holds) AdventureScreen.Aim(LeaveHint);
        }
    }
}
