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
        void OnDestroy() { if (instance == this) instance = null; Realms.DarkReach = 0; Realms.Flare = 1; }

        void Update()
        {
            if (Time.time < looksAt || King.Instance == null || Camera.main == null || RoyalPath.Instance == null) return;
            looksAt = Time.time + 0.4f;
            var realm = Realms.Here;
            if (realm == null || Realms.Share < 0.55f || Campaign.Phase != Phase.Road) { inside = null; return; }
            if (inside != realm) { inside = realm; waitsUntil = Time.time + 6; soundsAt = Time.time + 1.5f; }
            if (greeted.Add(realm)) AdventureScreen.Tell(realm.Greeting, 4);
            if (Time.time > soundsAt) { soundsAt = Time.time + Random.Range(4f, 9.5f); Murmur(realm); }
            // Only when the king himself is well inside and nothing else is going on.
            if (busy || happened.Contains(realm) || Time.time < waitsUntil || !Adventures.Calm || realm.Away(King.Instance.Position) > 6) return;
            int from = RoyalPath.Instance.Nearest(realm.Line[0]), to = RoyalPath.Instance.Nearest(realm.Line[realm.Line.Length - 1]), first = Mathf.Min(from, to), last = Mathf.Max(from, to);
            float way = Mathf.InverseLerp(first, last, King.Instance.PathIndex);
            if (way < 0.3f || way > 0.85f) return;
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

        static void Murmur(Realm realm)
        {
            Noise one; float loud = 0.6f;
            switch (realm.Kind)
            {
                case RealmKind.Fire: one = Random.value < 0.6f ? Noise.FireUp : Random.value < 0.6f ? Noise.Scrape : Noise.HugeStep; loud = 0.5f; break;
                case RealmKind.Mushrooms: one = Random.value < 0.7f ? Noise.Chime : Noise.Breath; loud = 0.35f; break;
                case RealmKind.Crystal: one = Random.value < 0.6f ? Noise.Chime : Random.value < 0.5f ? Noise.Choir : Noise.Scrape; loud = 0.5f; break;
                case RealmKind.BlindFog: one = Random.value < 0.45f ? Noise.Step : Random.value < 0.5f ? Noise.Whisper : Noise.Bell; loud = 0.7f; break;
                default: one = Random.value < 0.4f ? Noise.TwigSnap : Random.value < 0.5f ? Noise.Breath : Noise.Whisper; loud = 0.8f; break;
            }
            Sounds.Play(one, Beside(7, 18), loud);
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
                    Vector3 way = RoyalPath.Instance.Direction(king.PathIndex), at = king.Position + way * 40;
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
                    if (Random.value < 0.6f) Attack(Ambushes.Sort.Thief, Ambushes.Sort.Burrow, Ambushes.Sort.Falselight);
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
                    Say("Off the cracks! Keep off the cracks!", "Something is under us!", "The horses! Hold the horses!");
                    Attack(Ambushes.Sort.Burrow, Ambushes.Sort.Pack);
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

        /// Lets it happen at once, for tests.
        public static bool Test()
        {
            if (instance == null || Realms.Here == null || instance.busy) return false;
            instance.Happen(Realms.Here);
            return true;
        }
    }
}
