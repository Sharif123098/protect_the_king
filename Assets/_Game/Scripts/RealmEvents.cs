using System.Collections;
using UnityEngine;

namespace ProtectTheKing
{
    /// What is heard in a realm, what the commander thinks when he enters it, and the one thing that happens there on every journey.
    public sealed class RealmEvents : MonoBehaviour
    {
        static RealmEvents instance;

        readonly System.Collections.Generic.HashSet<Realm> greeted = new System.Collections.Generic.HashSet<Realm>(), happened = new System.Collections.Generic.HashSet<Realm>();
        float looksAt, soundsAt, waitsUntil;
        bool busy;
        Realm inside;

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; Realms.DarkReach = 0; Realms.Flare = 1; Realms.Squall = 1; }

        void Update()
        {
            if (Time.time < looksAt || King.Instance == null || Camera.main == null || RoyalPath.Instance == null) return;
            looksAt = Time.time + 0.4f;
            var realm = Realms.Here;
            if (realm == null || Realms.Share < 0.08f || Campaign.Phase != Phase.Road) { inside = null; return; }
            // It is heard long before one is there: seldom, softly, and from where it lies.
            if (Time.time > soundsAt) { soundsAt = Time.time + Random.Range(4f, 9.5f) * Mathf.Lerp(1.8f, 1, Realms.Share); Murmur(realm, Realms.Share); }
            if (realm.Off > 7) { if (realm.Off > 20) inside = null; return; }
            if (inside != realm) { inside = realm; waitsUntil = Time.time + 6; }
            if (Realms.Share > 0.75f && greeted.Add(realm)) AdventureScreen.Tell(realm.Greeting, 4);
            // Only when the king himself is well inside and nothing else is going on.
            if (busy || happened.Contains(realm) || Time.time < waitsUntil || !Adventures.Calm || realm.Away(King.Instance.Position) > 6) return;
            int from = RoyalPath.Instance.Nearest(realm.Line[0]), to = RoyalPath.Instance.Nearest(realm.Line[realm.Line.Length - 1]), first = Mathf.Min(from, to), last = Mathf.Max(from, to);
            float way = Mathf.InverseLerp(first, last, King.Instance.PathIndex);
            if (way < 0.2f || way > 0.88f) return;
            Happen(realm);
        }

        void Happen(Realm realm) { busy = true; happened.Add(realm); StartCoroutine(Run(realm)); }

        static Vector3 Beside(float near, float far)
        {
            var a = Random.Range(0f, Mathf.PI * 2);
            var at = Camera.main.transform.position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Random.Range(near, far);
            if (Terrain.activeTerrain != null) at.y = Terrain.activeTerrain.SampleHeight(at) + Terrain.activeTerrain.transform.position.y + 1.5f;
            return at;
        }

        static void Murmur(Realm realm, float share)
        {
            Noise one; float loud = 0.6f;
            switch (realm.Kind)
            {
                case RealmKind.Fire: one = Random.value < 0.6f ? Noise.FireUp : Random.value < 0.6f ? Noise.Scrape : Noise.HugeStep; loud = 0.5f; break;
                case RealmKind.Mushrooms: one = Random.value < 0.7f ? Noise.Chime : Noise.Breath; loud = 0.35f; break;
                case RealmKind.Crystal: one = Random.value < 0.6f ? Noise.Chime : Random.value < 0.5f ? Noise.Choir : Noise.Scrape; loud = 0.5f; break;
                case RealmKind.BlindFog: one = Random.value < 0.45f ? Noise.Step : Random.value < 0.5f ? Noise.Whisper : Noise.Bell; loud = 0.7f; break;
                case RealmKind.Graveyard: one = Random.value < 0.4f ? Noise.Bell : Random.value < 0.5f ? Noise.Sob : Noise.Scrape; loud = 0.6f; break;
                case RealmKind.Swamp: one = Random.value < 0.4f ? Noise.Drink : Random.value < 0.5f ? Noise.Breath : Noise.Rustle; loud = 0.6f; break;
                case RealmKind.Giants: one = Random.value < 0.5f ? Noise.Scrape : Random.value < 0.5f ? Noise.HugeStep : Noise.Breath; loud = 0.55f; break;
                case RealmKind.Blossom: one = Random.value < 0.6f ? Noise.Chime : Random.value < 0.5f ? Noise.Song : Noise.Rustle; loud = 0.4f; break;
                case RealmKind.Dragons: one = Random.value < 0.4f ? Noise.Crunch : Random.value < 0.6f ? Noise.Breath : Noise.Gnaw; loud = 0.6f; break;
                case RealmKind.Edge: one = Random.value < 0.4f ? Noise.Whisper : Random.value < 0.5f ? Noise.Choir : Noise.Chime; loud = 0.5f; break;
                case RealmKind.Frozen: one = Random.value < 0.5f ? Noise.Glass : Random.value < 0.6f ? Noise.FarCall : Noise.Crunch; loud = 0.45f; break;
                case RealmKind.Sunken: one = Random.value < 0.4f ? Noise.Drink : Random.value < 0.5f ? Noise.Bell : Noise.Choir; loud = 0.4f; break;
                case RealmKind.Cathedral: one = Random.value < 0.5f ? Noise.Choir : Random.value < 0.5f ? Noise.Bell : Noise.Whisper; loud = 0.6f; break;
                case RealmKind.Webs: one = Random.value < 0.5f ? Noise.Rustle : Random.value < 0.6f ? Noise.Whisper : Noise.Breath; loud = 0.5f; break;
                case RealmKind.War: one = Random.value < 0.35f ? Noise.Crunch : Random.value < 0.5f ? Noise.FarCall : Noise.Sob; loud = 0.5f; break;
                case RealmKind.Lanterns: one = Random.value < 0.5f ? Noise.Chime : Random.value < 0.5f ? Noise.Song : Noise.Laugh; loud = 0.35f; break;
                default: one = Random.value < 0.4f ? Noise.TwigSnap : Random.value < 0.5f ? Noise.Breath : Noise.Whisper; loud = 0.8f; break;
            }
            var from = Beside(7, 18);
            if (realm.Off > 18)
            {
                Vector3 eye = Camera.main.transform.position, way = realm.Line[0] - eye, other = realm.Line[realm.Line.Length - 1] - eye;
                if (other.sqrMagnitude < way.sqrMagnitude) way = other;
                from = eye + Vector3.ClampMagnitude(way, 20) + Vector3.up;
            }
            Sounds.Play(one, from, loud * Mathf.Lerp(0.3f, 1, share));
        }

        static void Startle(Vector3 at, float share = 0.8f)
        {
            foreach (var guard in Guard.All) if (Random.value < share) guard.Startled(at, Random.Range(1.2f, 3));
        }

        static void Say(params string[] lines)
        {
            Guard best = null; float least = 900;
            foreach (var guard in Guard.All) { float d = (guard.Position - Camera.main.transform.position).sqrMagnitude; if (d < least) { least = d; best = guard; } }
            if (best != null) Speech.Say(best, lines[Random.Range(0, lines.Length)], 0.6f);
        }

        static bool Attack(params Ambushes.Sort[] sorts)
        {
            if (Ambushes.Instance == null || Journey.Over) return false;
            return Ambushes.Instance.Launch(sorts[Random.Range(0, sorts.Length)], Mathf.Clamp(King.Instance.Progress, 0.15f, 0.8f));
        }

        IEnumerator Run(Realm realm)
        {
            var king = King.Instance;
            switch (realm.Kind)
            {
                case RealmKind.Crystal: // something walks towards them, and where it walks the crystals go out
                {
                    Vector3 way = RoyalPath.Instance.Direction(king.PathIndex), at = king.Position + way * 32;
                    Realms.DarkPlace = at;
                    AdventureScreen.Tell("The crystals ahead are going out. One after the other.", 3.5f);
                    for (float t = 0; t < 1; t += Time.deltaTime / 11)
                    {
                        Realms.DarkPlace = Vector3.Lerp(at, king.Position + way * 6, t);
                        Realms.DarkReach = Mathf.Lerp(4, 24, t);
                        if (Random.value < Time.deltaTime * 1.1f) Sounds.Play(Noise.Glass, Realms.DarkPlace + Vector3.up * 2, 0.8f);
                        if (Random.value < Time.deltaTime * 0.2f) Startle(Realms.DarkPlace);
                        yield return null;
                    }
                    Say("It drinks the light!", "Torches up! Torches up!", "Do not let it reach the king!");
                    Attack(Ambushes.Sort.Wraith, Ambushes.Sort.Stalker, Ambushes.Sort.Behind);
                    yield return new WaitForSeconds(14);
                    float had = Realms.DarkReach;
                    for (float t = 0; t < 1; t += Time.deltaTime / 6) { Realms.DarkReach = Mathf.Lerp(had, 0, t); yield return null; }
                    Realms.DarkReach = 0;
                    Sounds.Play(Noise.Choir, Beside(8, 12), 0.7f);
                    break;
                }
                case RealmKind.Mushrooms: // they breathe in and out, brighter each time, and then something wakes
                    for (int i = 0; i < 4; i++)
                    {
                        Sounds.Play(Noise.Breath, Beside(5, 10), 1);
                        for (float t = 0; t < 1; t += Time.deltaTime / 2.6f) { Realms.Flare = 1 + (0.3f + 0.22f * i) * Mathf.Sin(t * Mathf.PI); yield return null; }
                        if (i == 1) Say("They are breathing. All of them, together.", "Touch nothing. Nothing!", "My grandmother told me about this place.");
                    }
                    Realms.Flare = 1;
                    if (Random.value < 0.6f) Attack(Ambushes.Sort.Thief, Ambushes.Sort.Gang, Ambushes.Sort.Falselight);
                    else { Sounds.Play(Noise.Song, Beside(10, 14), 0.8f); AdventureScreen.Tell("They sing. Nobody dares to speak.", 4); }
                    break;
                case RealmKind.Fire: // the ground shakes, the cracks flare up
                {
                    Vector3 at = Beside(10, 15);
                    AdventureScreen.Tell("The ground moves.", 2.5f);
                    for (float t = 0; t < 1; t += Time.deltaTime / 6)
                    {
                        Realms.Flare = 1 + 1.1f * Mathf.Sin(t * Mathf.PI);
                        if (Random.value < Time.deltaTime * 1.8f) { Feel.Shake(0.22f * Mathf.Sin(t * Mathf.PI)); Sounds.Play(Noise.HugeStep, at, 1.4f); }
                        yield return null;
                    }
                    Realms.Flare = 1;
                    Startle(at);
                    if (Cart.Instance != null) Cart.Instance.Scare();
                    Say("Off the cracks! Keep off the cracks!", "Something is under us!", Cart.Instance != null && Cart.Instance.Steams ? "The engine! Stop the engine!" : "The horses! Hold the horses!");
                    Attack(Ambushes.Sort.Gang, Ambushes.Sort.Pack);
                    break;
                }
                case RealmKind.BlindFog: // somebody walks beside them, always one step too many
                {
                    float angle = Random.Range(0f, 6.28f);
                    for (int i = 0; i < 13; i++)
                    {
                        angle += 0.34f;
                        var at = king.Position + new Vector3(Mathf.Sin(angle), 0.1f, Mathf.Cos(angle)) * 10.5f;
                        Sounds.Play(Noise.Step, at, 1.5f);
                        if (i == 4) Say("Halt! Who walks there?", "I count one step too many.", "That is not one of ours.");
                        if (i == 8) { Startle(at); Sounds.Play(Noise.Whisper, at, 1.4f); }
                        yield return new WaitForSeconds(Mathf.Lerp(1.1f, 0.5f, i / 12f));
                    }
                    if (Random.value < 0.7f) Attack(Ambushes.Sort.Runner, Ambushes.Sort.Stragglers, Ambushes.Sort.Horde);
                    else { Sounds.Play(Noise.Laugh, Beside(9, 12), 0.8f); }
                    break;
                }
                case RealmKind.Graveyard: // a bell counts them, and the ground answers
                    AdventureScreen.Tell("A bell. It rings once for each of you.", 3.5f);
                    for (int i = 0; i < 5; i++)
                    {
                        Sounds.Play(Noise.Bell, king.Position + RoyalPath.Instance.Direction(king.PathIndex) * 16 + Vector3.up * 4, 1.6f);
                        if (i == 2) Say("Do not count along!", "Who rings that? There is no church here.", "The lids. Look at the lids.");
                        for (float t = 0; t < 1; t += Time.deltaTime / 2) { Realms.Flare = 1 + (0.2f + 0.14f * i) * Mathf.Sin(t * Mathf.PI); yield return null; }
                    }
                    Realms.Flare = 1;
                    Startle(Beside(8, 12));
                    Attack(Ambushes.Sort.Graves, Ambushes.Sort.Horde, Ambushes.Sort.Mourner);
                    break;
                case RealmKind.Swamp: // the lights go out, wait, and come back nearer
                    Sounds.Play(Noise.Laugh, Beside(12, 16), 0.7f);
                    yield return Swell(1, 0.12f, 3);
                    AdventureScreen.Tell("Something under the mud has stopped breathing.", 3.5f);
                    yield return new WaitForSeconds(3);
                    Sounds.Play(Noise.Drink, Beside(4, 7), 1.5f);
                    Say("Stay on the road. Whatever you see.", "It has hold of my boot!", "The lights moved. Did you see? They moved.");
                    yield return Swell(0.12f, 1.5f, 1.6f);
                    Startle(Beside(6, 10));
                    Attack(Ambushes.Sort.Gang, Ambushes.Sort.Falselight, Ambushes.Sort.Bodies);
                    yield return Swell(1.5f, 1, 3);
                    break;
                case RealmKind.Giants: // steps, nearer and nearer, and then nothing
                {
                    Vector3 way = RoyalPath.Instance.Direction(king.PathIndex), side = Vector3.Cross(Vector3.up, way) * (Random.value < 0.5f ? 1 : -1);
                    for (int i = 0; i < 7; i++)
                    {
                        float near = i / 6f;
                        Sounds.Play(Noise.HugeStep, king.Position + side * Mathf.Lerp(38, 13, near) - way * Mathf.Lerp(20, 0, near), 1 + 1.4f * near);
                        Feel.Shake(0.05f + 0.22f * near);
                        if (i == 2) Say("Tell me that was thunder.", "Count them. Count the statues!", "One of them is missing.");
                        if (i == 5) { if (Cart.Instance != null) Cart.Instance.Scare(); Startle(king.Position + side * 13); }
                        yield return new WaitForSeconds(1.7f);
                    }
                    yield return new WaitForSeconds(2.5f);
                    AdventureScreen.Tell("It stands still again. It was not standing there before.", 4);
                    if (Random.value < 0.6f) Attack(Ambushes.Sort.TreePack, Ambushes.Sort.Shield, Ambushes.Sort.Siege);
                    break;
                }
                case RealmKind.Blossom: // it sings, and it is very beautiful, and that is the trap
                    Sounds.Play(Noise.Song, Beside(9, 13), 1);
                    AdventureScreen.Tell("Somebody sings between the trees. You know the song.", 4);
                    yield return Swell(1, 1.5f, 4);
                    Say("My mother sang that.", "Do not listen. Sing something else!", "I want to stay here. Just a little.");
                    yield return new WaitForSeconds(3);
                    Sounds.Play(Noise.Sting, 0.5f);
                    yield return Swell(1.5f, 0.35f, 1.2f);
                    Attack(Ambushes.Sort.Mourner, Ambushes.Sort.Thief, Ambushes.Sort.Hanged);
                    yield return new WaitForSeconds(6);
                    yield return Swell(0.35f, 1, 4);
                    break;
                case RealmKind.Dragons: // one of them still dreams
                    Sounds.Play(Noise.Breath, Beside(9, 13), 3);
                    AdventureScreen.Tell("The skulls. Their eyes are getting brighter.", 3.5f);
                    for (int i = 0; i < 3; i++) { yield return Swell(1, 1.5f + 0.3f * i, 1.5f); Sounds.Play(Noise.Breath, Beside(7, 10), 2.4f); Feel.Shake(0.08f + 0.05f * i); yield return Swell(1.5f + 0.3f * i, 1, 1.5f); }
                    Sounds.Play(Noise.FarCall, king.Position + Vector3.up * 14, 2.5f);
                    if (Cart.Instance != null) Cart.Instance.Scare();
                    Say("It is dead. It is dead. It has to be dead.", "Something nests in the bones!", "Shields! From the ribs!");
                    Startle(Beside(9, 12));
                    Attack(Ambushes.Sort.StalkerPack, Ambushes.Sort.Pack, Ambushes.Sort.Stalker);
                    break;
                case RealmKind.Edge: // for a moment nothing has any weight, and no sound
                    AdventureScreen.Tell("It is quiet. You cannot hear your own steps.", 4);
                    yield return Swell(1, 0.2f, 4);
                    Sounds.Play(Noise.Heartbeat, 0.9f);
                    yield return new WaitForSeconds(1.6f);
                    Sounds.Play(Noise.Heartbeat, 1);
                    yield return new WaitForSeconds(1.4f);
                    Sounds.Play(Noise.Thunder, king.Position + Vector3.up * 20, 1.4f); Feel.Shake(0.3f);
                    Startle(king.Position + RoyalPath.Instance.Direction(king.PathIndex) * 14);
                    yield return Swell(0.2f, 1.9f, 0.9f);
                    Say("Hold on to something!", "There is nothing below us. Nothing!", "Do not look over the edge.");
                    Attack(Ambushes.Sort.Wraith, Ambushes.Sort.Falselight);
                    yield return Swell(1.9f, 1, 4);
                    break;
                case RealmKind.Frozen: // a squall, and what hunts in it
                    AdventureScreen.Tell("The wind turns. Hold on to the carriage.", 3.5f);
                    for (float t = 0; t < 1; t += Time.deltaTime / 6) { Realms.Squall = Mathf.Lerp(1, 3.6f, Mathf.SmoothStep(0, 1, t)); if (Random.value < Time.deltaTime * 0.5f) Sounds.Play(Noise.Glass, Beside(6, 12), 0.6f); yield return null; }
                    Sounds.Play(Noise.FarCall, Beside(14, 18), 1.6f);
                    Say("I cannot see the king! Where is the king?", "Close up! Hand on the wheel!", "Wolves. In this?");
                    yield return new WaitForSeconds(2.5f);
                    Startle(Beside(8, 12));
                    Attack(Ambushes.Sort.Pack, Ambushes.Sort.Runner, Ambushes.Sort.Behind);
                    yield return new WaitForSeconds(9);
                    for (float t = 0; t < 1; t += Time.deltaTime / 7) { Realms.Squall = Mathf.Lerp(3.6f, 1, Mathf.SmoothStep(0, 1, t)); yield return null; }
                    Realms.Squall = 1;
                    break;
                case RealmKind.Sunken: // something great swims by above them, and its shadow comes with it
                {
                    Vector3 way = RoyalPath.Instance.Direction(king.PathIndex), side = Vector3.Cross(Vector3.up, way), from = king.Position + side * 42 + way * 10, to = king.Position - side * 42 + way * 10;
                    AdventureScreen.Tell("A shadow. Something swims above you.", 3.5f);
                    Realms.DarkPlace = from;
                    for (float t = 0; t < 1; t += Time.deltaTime / 11)
                    {
                        Realms.DarkPlace = Vector3.Lerp(from, to, t); Realms.DarkReach = 20 * Mathf.Sin(t * Mathf.PI);
                        if (Random.value < Time.deltaTime * 0.35f) Sounds.Play(Noise.Choir, Realms.DarkPlace + Vector3.up * 8, 1.1f);
                        yield return null;
                    }
                    Realms.DarkReach = 0;
                    Say("It did not see us. I think it did not see us.", "Did you see the size of it?", "It is turning round!");
                    if (Random.value < 0.7f) Attack(Ambushes.Sort.Bodies, Ambushes.Sort.Stragglers, Ambushes.Sort.Thief);
                    break;
                }
                case RealmKind.Cathedral: // the choir sings, and row after row the candles go out behind them
                {
                    Vector3 way = RoyalPath.Instance.Direction(king.PathIndex), from = king.Position - way * 26;
                    Sounds.Play(Noise.Choir, king.Position + way * 12 + Vector3.up * 5, 1.4f);
                    AdventureScreen.Tell("A choir. The benches are empty.", 3.5f);
                    for (float t = 0; t < 1; t += Time.deltaTime / 12)
                    {
                        Realms.DarkPlace = Vector3.Lerp(from, king.Position - way * 5, t); Realms.DarkReach = Mathf.Lerp(5, 22, t);
                        if (Random.value < Time.deltaTime * 0.7f) Sounds.Play(Noise.LightsDie, Realms.DarkPlace + Vector3.up, 0.6f);
                        yield return null;
                    }
                    Say("Behind us! The candles!", "Do not look back. Walk!", "They are singing our names.");
                    Attack(Ambushes.Sort.Wraith, Ambushes.Sort.Hanged, Ambushes.Sort.Behind);
                    yield return new WaitForSeconds(12);
                    float had = Realms.DarkReach;
                    for (float t = 0; t < 1; t += Time.deltaTime / 6) { Realms.DarkReach = Mathf.Lerp(had, 0, t); yield return null; }
                    Realms.DarkReach = 0;
                    Sounds.Play(Noise.Bell, king.Position + Vector3.up * 6, 1);
                    break;
                }
                case RealmKind.Webs: // something runs along the threads round them, and one of the cocoons is not empty
                {
                    AdventureScreen.Tell("The threads tremble. Something has noticed you.", 3.5f);
                    float angle = Random.Range(0f, 6.28f);
                    for (int i = 0; i < 9; i++)
                    {
                        angle += 0.55f;
                        var at = king.Position + new Vector3(Mathf.Sin(angle), 0.35f, Mathf.Cos(angle)) * Mathf.Lerp(15, 9, i / 8f);
                        Sounds.Play(Noise.Rustle, at, 1.3f);
                        if (i == 3) Say("Cut nothing. It feels every thread.", "That one moved. In there. It moved!", "Keep your hands off the silk!");
                        if (i == 7) Startle(at);
                        yield return new WaitForSeconds(Mathf.Lerp(1, 0.45f, i / 8f));
                    }
                    Sounds.Play(Noise.Sob, Beside(6, 9), 1.2f);
                    yield return Swell(1, 1.5f, 1.5f);
                    AdventureScreen.Tell("Somebody is breathing in the silk.", 3);
                    if (Random.value < 0.75f) Attack(Ambushes.Sort.Hanged, Ambushes.Sort.Thief, Ambushes.Sort.Behind);
                    yield return Swell(1.5f, 1, 4);
                    break;
                }
                case RealmKind.War: // the old battle begins once more: horns from both sides, marching, and those who still obey
                {
                    Vector3 way = RoyalPath.Instance.Direction(king.PathIndex), side = Vector3.Cross(Vector3.up, way);
                    Sounds.Play(Noise.FarCall, king.Position + side * 26 + way * 8, 1.7f);
                    AdventureScreen.Tell("A horn, on the left. The battle was lost a hundred years ago.", 4);
                    yield return new WaitForSeconds(3.2f);
                    Sounds.Play(Noise.FarCall, king.Position - side * 26 + way * 8, 1.7f);
                    Say("Whose horn is that?", "They are forming up. Hear that? They are forming up!", "We are standing between two armies.");
                    for (int i = 0; i < 12; i++) { float near = i / 11f; for (int k = -1; k <= 1; k += 2) Sounds.Play(Noise.Step, king.Position + side * (k * Mathf.Lerp(24, 9, near)) + way * Random.Range(-3f, 6f), 0.8f + near); if (i == 8) { Startle(king.Position + side * 9); if (Cart.Instance != null) Cart.Instance.Scare(); } yield return new WaitForSeconds(0.62f); }
                    yield return Swell(1, 1.8f, 1);
                    Attack(Ambushes.Sort.Stragglers, Ambushes.Sort.Horde, Ambushes.Sort.Shield);
                    yield return Swell(1.8f, 1, 5);
                    break;
                }
                case RealmKind.Lanterns: // music far away; then from ahead one lantern after the other goes out, and all of them burn again at once
                {
                    Vector3 way = RoyalPath.Instance.Direction(king.PathIndex), from = king.Position + way * 32;
                    Sounds.Play(Noise.Song, king.Position + way * 16, 1);
                    AdventureScreen.Tell("Music. The bowls on the tables are still warm.", 4);
                    yield return new WaitForSeconds(4);
                    Say("Eight bowls. And how many are we?", "Do not sit down. Whatever they offer you.", "Who lit all of these?");
                    for (float t = 0; t < 1; t += Time.deltaTime / 9)
                    {
                        Realms.DarkPlace = Vector3.Lerp(from, king.Position, t); Realms.DarkReach = Mathf.Lerp(5, 26, t);
                        if (Random.value < Time.deltaTime * 0.8f) Sounds.Play(Noise.LightsDie, Realms.DarkPlace + Vector3.up * 2, 0.6f);
                        yield return null;
                    }
                    Sounds.Play(Noise.Laugh, Beside(5, 8), 0.9f);
                    yield return new WaitForSeconds(2.2f);
                    Startle(Beside(7, 11));
                    Attack(Ambushes.Sort.Falselight, Ambushes.Sort.Mourner, Ambushes.Sort.Thief);
                    Realms.Flare = 0.3f;
                    for (float t = 0; t < 1; t += Time.deltaTime / 3) { Realms.DarkReach = Mathf.Lerp(26, 0, t); yield return null; }
                    Realms.DarkReach = 0;
                    yield return Swell(0.3f, 1.3f, 2.5f);
                    yield return Swell(1.3f, 1, 4);
                    break;
                }
                default: // the torches die, a heart beats, and something is very near
                    AdventureScreen.Tell("The torches are dying.", 3);
                    Sounds.Play(Noise.LightsDie, king.Position + Vector3.up * 2, 1);
                    NightLights.Snuff(king.Position, 45, 8);
                    for (int i = 0; i < 7; i++) { Sounds.Play(Noise.Heartbeat, 0.5f + 0.07f * i); if (i == 3) Sounds.Play(Noise.Breath, Camera.main.transform.position - Camera.main.transform.forward * 2, 1); yield return new WaitForSeconds(1.05f - 0.06f * i); }
                    NightLights.Relight(king.Position, 60);
                    yield return new WaitForSeconds(1.3f);
                    Startle(Beside(8, 12));
                    Attack(Ambushes.Sort.Stalker, Ambushes.Sort.Behind, Ambushes.Sort.StalkerPack);
                    break;
            }
            busy = false;
        }

        /// Everything that shines by itself grows brighter or darker.
        static IEnumerator Swell(float from, float to, float seconds)
        {
            for (float t = 0; t < 1; t += Time.deltaTime / seconds) { Realms.Flare = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t)); yield return null; }
            Realms.Flare = to;
        }

        /// What has happened by itself so far, for tests.
        public static string Tell() { var words = "events:"; if (instance != null) foreach (var realm in instance.happened) words += " " + realm.Kind + (instance.busy ? " (going on)" : ""); return words; }

        /// Lets it happen at once, for tests.
        public static bool Test()
        {
            if (instance == null || Realms.Here == null || instance.busy) return false;
            instance.Happen(Realms.Here);
            return true;
        }
    }
}
