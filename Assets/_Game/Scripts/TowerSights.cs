using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What there is to see from the watchtower: eyes at the edge of the wood, a far fire, lights that nobody carries, and whoever is really out there: the patrol, a stranger on the road, attackers on their way.
    public sealed partial class Tower
    {
        enum Seen { Wolves, Figure, Fire, Wisp, Candles, Lantern, Cart, Owl, Attackers }

        sealed class Sight
        {
            public Seen kind;
            public string tells, hint;
            public Vector3 place, drift, aside;
            public readonly List<NightLights.FarGlow> glows = new List<NightLights.FarGlow>();
            public readonly List<Transform> bodies = new List<Transform>();
            public readonly List<Vector3> offs = new List<Vector3>(); // of the glows, then of the bodies
            public float born, until, watched, hintAt, seed;
            public bool named;
        }

        [SerializeField] Transform[] beasts = new Transform[0]; // some that crouch, the last two stand upright
        public void AssignBeasts(Transform[] all) => beasts = all;

        static readonly Color Eyeshine = new Color(0.55f, 0.8f, 0.2f), Flame = new Color(1, 0.36f, 0.08f), Cold = new Color(0.12f, 0.4f, 1), Wax = new Color(1, 0.55f, 0.2f), Evil = new Color(1, 0.08f, 0.02f), Pale = new Color(0.5f, 0.6f, 0.75f);

        readonly List<Sight> sights = new List<Sight>();
        readonly List<Seen> before = new List<Seen>();
        float nextSight, toldFor;
        bool spotted; // the attackers who come have been seen by somebody up here

        static readonly Dictionary<Seen, (string[] tells, string[] hints)> lines = new Dictionary<Seen, (string[], string[])>
        {
            { Seen.Wolves, (new[] { "Wolves. They sit and look at the gate", "Wolves, and one is bigger than the others", "A pack of wolves. They wait for somebody" }, new[] { "Eyes! There, at the edge of the wood!", "Something shines down there. In pairs.", "Do you see them? They have been sitting there for a while." }) },
            { Seen.Figure, (new[] { "Somebody stands there. He does not move at all", "A man without a lantern. He looks up here", "It has the shape of a man. It is too tall" }, new[] { "Next to that tree, Captain. That was not there before.", "Is that a trunk? Trunks do not have shoulders.", "Do not look too long at that one, Captain." }) },
            { Seen.Fire, (new[] { "A fire, and nobody sits at it", "A camp far out. Shadows go round the fire", "A hut is burning, far away. It is too late to help" }, new[] { "A fire! Far out, behind the trees!", "Who makes a fire out there? Nobody of ours.", "Red light, there. Smoke, too. I can smell it." }) },
            { Seen.Wisp, (new[] { "A cold light. There is no hand that holds it", "A will-o'-the-wisp. It wants somebody to follow it", "The blue light stops when one looks at it" }, new[] { "The blue one is back. Do not wave at it.", "A light, but it does not walk. It floats.", "Last year a man followed that one." }) },
            { Seen.Candles, (new[] { "Monks with candles. They sing, but one hears nothing", "A funeral. They carry something long", "Hooded people with candles. One is missing in the middle" }, new[] { "Lights in a row! Somebody walks there, slowly.", "Count them. And count again when they pass the tree.", "A procession? At this hour?" }) },
            { Seen.Lantern, (new[] { "Somebody with a lantern. He keeps looking back", "A child's lantern. No child", "A lantern goes along the path, and then it goes out" }, new[] { "A lantern between the trees. He is far from the road.", "Somebody has lost his way down there.", "There goes a light. It swings too much." }) },
            { Seen.Cart, (new[] { "A late cart. It turns off to the village", "A cart with two lamps, and nobody on the seat", "A cart full of barrels. The horse knows the way" }, new[] { "Two lamps side by side. A cart, I would say.", "Wheels! Do you hear them? There!", "A cart. He should not stop there." }) },
            { Seen.Owl, (new[] { "Only an owl. A very big one", "An owl. It has a mouse, and no fear of us", "Two owls. They look like one with four eyes" }, new[] { "Something sits up in that tree.", "Two eyes, very high up. High is not good.", "It turned its head all the way round!" }) },
            { Seen.Attackers, (new[] { "They are coming here! Blow the horn!", "Attackers! They run to the gate!", "They come for us! The horn, quickly!" }, new[] { "They are coming! Blow the horn, Captain!", "To arms! Look at the road!", "That is no patrol! The horn!" }) }
        };

        /// Where one has to look when they come.
        Vector3 DangerPlace()
        {
            foreach (var one in sights) if (one.kind == Seen.Attackers) return one.place;
            var foe = Threat.Nearest(CastleGate.Place, 80, true);
            return foe != null ? foe.Position : Gatehouse.Coming > 0 ? Gatehouse.ComesFrom : transform.TransformPoint(0, 0, -50);
        }

        void Sights(float now, float dt)
        {
            bool up = Up && here.y > Floor - 1;
            // Those who come are seen first by whoever looks.
            if (Gatehouse.Coming > 0 && Gatehouse.ToldAt != toldFor && up) { toldFor = Gatehouse.ToldAt; spotted = false; if (now < Gatehouse.ComesAt) Show(Seen.Attackers, now); }
            if (up && now > nextSight && !CastleLife.Raided && CastleLife.Home)
            {
                nextSight = now + Random.Range(14f, 32f);
                if (sights.Count < 3)
                {
                    Seen what = Seen.Wolves;
                    for (int i = 0; i < 12; i++) { what = (Seen)Random.Range(0, 8); if (!before.Contains(what)) break; }
                    before.Add(what);
                    if (before.Count > 5) before.RemoveAt(0);
                    Show(what, now);
                }
            }
            for (int i = sights.Count - 1; i >= 0; i--)
            {
                var one = sights[i];
                if (now > one.until || !up && now > one.born + 10 && one.kind != Seen.Attackers || CastleLife.Raided) { Hide(one); sights.RemoveAt(i); continue; }
                Move(one, now, dt);
                if (now > one.hintAt && one.hintAt > 0 && up)
                {
                    one.hintAt = 0;
                    var man = FreeMan();
                    if (man == null) { one.hintAt = now + 2; continue; }
                    bool danger = one.kind == Seen.Attackers;
                    man.Point(one.place, one.hint, danger ? 0.9f : 0.5f);
                    if (danger) spotted = true;
                }
            }
        }

        TowerMan FreeMan() { int from = Random.Range(0, men.Length); for (int i = 0; i < men.Length; i++) { var one = men[(from + i) % men.Length]; if (one.isActiveAndEnabled && one.Free) return one; } return null; }

        /// For tests, too.
        internal string Show(string what) { if (!System.Enum.TryParse(what, out Seen which)) return "no such sight"; Show(which, Time.time); return sights.Count + " sights, newest at " + (sights.Count > 0 ? transform.InverseTransformPoint(sights[sights.Count - 1].place).ToString("0") : ""); }

        void Show(Seen kind, float now)
        {
            var (tells, hints) = lines[kind];
            var one = new Sight { kind = kind, tells = tells[Random.Range(0, tells.Length)], hint = hints[Random.Range(0, hints.Length)], born = now, until = now + Random.Range(28f, 60f), hintAt = now + Random.Range(3f, 7f), seed = Random.value * 50 };
            bool far = kind == Seen.Fire || kind == Seen.Candles || kind == Seen.Cart;
            if (kind == Seen.Attackers) { one.place = Gatehouse.ComesFrom; one.until = Gatehouse.ComesAt + 4; one.hintAt = Mathf.Lerp(now, Gatehouse.ComesAt, 0.45f); }
            else
            {
                bool found = false;
                for (int i = 0; i < 14 && !found; i++)
                {
                    float angle = Random.Range(-58f, 58f), away = far ? Random.Range(68f, 100f) : Random.Range(36f, 66f);
                    Vector3 place = Ground(transform.TransformPoint(Quaternion.Euler(0, 180 + angle, 0) * Vector3.forward * away));
                    if (Physics.Linecast(transform.TransformPoint(0.4f, Floor + 1.7f, -10.2f), place + Vector3.up * 1.6f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    foreach (var other in sights) if ((other.place - place).sqrMagnitude < 350) goto next;
                    one.place = place;
                    found = true;
                    next:;
                }
                if (!found) return;
            }
            Vector3 toUs = Walker.Flat(transform.position - one.place).normalized, side = new Vector3(toUs.z, 0, -toUs.x) * (Random.value < 0.5f ? 1 : -1);
            one.aside = side;
            void Glow(Vector3 off, float radius, float bright, Color colour) { one.glows.Add(new NightLights.FarGlow { radius = radius, bright = 0, colour = colour }); one.offs.Add(off); NightLights.Far.Add(one.glows[one.glows.Count - 1]); strong.Add(bright); }
            void Body(int first, int last, Vector3 off) { for (int i = first; i < last; i++) if (!beasts[i].gameObject.activeSelf) { beasts[i].gameObject.SetActive(true); beasts[i].rotation = Quaternion.LookRotation(toUs); one.bodies.Add(beasts[i]); bodyOffs.Add(off); return; } }
            strong.Clear();
            bodyOffs.Clear();
            int upright = Mathf.Max(0, beasts.Length - 2);
            switch (kind)
            {
                case Seen.Wolves:
                    for (int i = Random.Range(3, 6); i > 0; i--)
                    {
                        Vector3 off = side * Random.Range(-6f, 6f) + toUs * Random.Range(-3f, 3f);
                        Body(0, upright, off);
                        foreach (float x in new[] { -0.11f, 0.11f }) Glow(off + side * x + toUs * 0.75f + Vector3.up * 0.92f, 0.3f, 1.6f, Eyeshine);
                    }
                    one.drift = side * Random.Range(-0.12f, 0.12f);
                    break;
                case Seen.Owl:
                    foreach (float x in new[] { -0.12f, 0.12f }) Glow(side * x + Vector3.up * Random.Range(5.98f, 6f), 0.34f, 1.7f, new Color(1, 0.6f, 0.1f));
                    break;
                case Seen.Figure:
                    Body(upright, beasts.Length, Vector3.zero);
                    foreach (float x in new[] { -0.07f, 0.07f }) Glow(side * x + toUs * 0.2f + Vector3.up * 2.05f, 0.24f, 0.7f, Pale);
                    break;
                case Seen.Fire:
                    Glow(Vector3.up, 7, 0.8f, Flame);
                    Glow(Vector3.up * 0.6f, 1.8f, 3, Flame);
                    break;
                case Seen.Wisp: Glow(Vector3.up * 1.5f, 2.6f, 1.5f, Cold); one.drift = side * 0.5f; break;
                case Seen.Lantern: Glow(Vector3.up * 1.1f, 2.4f, 1.3f, Wax); one.drift = side * 1.1f; break;
                case Seen.Cart: foreach (float x in new[] { -0.8f, 0.8f }) Glow(side * x + Vector3.up * 1.9f, 2, 1.3f, Wax); one.drift = side * 1.4f; break;
                case Seen.Candles: for (int i = 0; i < 7; i++) if (i != 3 || Random.value < 0.6f) Glow(-side * (i * 1.7f) + Vector3.up * 1.35f, 1, 1.5f, Wax); one.drift = side * 0.75f; break;
                case Seen.Attackers:
                    for (int i = Mathf.Min(7, Gatehouse.Coming); i > 0; i--)
                    {
                        Vector3 off = side * Random.Range(-3.4f, 3.4f) + toUs * Random.Range(-5f, 4f);
                        Body(0, upright, off);
                        foreach (float x in new[] { -0.1f, 0.1f }) Glow(off + side * x + toUs * 0.75f + Vector3.up * 1.05f, 0.34f, 1.9f, Evil);
                    }
                    break;
            }
            one.offs.AddRange(bodyOffs);
            for (int i = 0; i < one.glows.Count; i++) one.offs.Add(new Vector3(strong[i], 0, 0)); // how bright each may become
            sights.Add(one);
        }

        readonly List<float> strong = new List<float>();
        readonly List<Vector3> bodyOffs = new List<Vector3>();

        static Vector3 Ground(Vector3 place) { var land = Terrain.activeTerrain; if (land != null) place.y = land.SampleHeight(place) + land.transform.position.y; return place; }

        void Move(Sight one, float now, float dt)
        {
            float age = now - one.born, left = one.until - now, shine = Mathf.Clamp01(age / 2.5f) * Mathf.Clamp01(left / 2);
            if (one.kind == Seen.Attackers)
            {
                float share = Mathf.InverseLerp(one.born, Gatehouse.ComesAt, now);
                one.place = Ground(Vector3.Lerp(Gatehouse.ComesFrom, CastleGate.Place - CastleGate.Inward * 13, share * share * 0.5f + share * 0.5f));
                shine = Mathf.Clamp01(age);
            }
            else if (one.kind == Seen.Figure && one.watched > 2.6f) { one.until = Mathf.Min(one.until, now + 0.4f); } // whoever looks at it too long sees it go
            else if (one.kind != Seen.Wisp || one.watched < 0.2f) one.place = Ground(one.place + one.drift * dt);
            int many = one.glows.Count;
            for (int i = 0; i < many; i++)
            {
                var glow = one.glows[i];
                float wave = Mathf.PerlinNoise(now * (one.kind == Seen.Fire ? 5 : 1.7f), one.seed + i * 3.1f), blink = 1;
                if (one.kind == Seen.Wolves || one.kind == Seen.Owl || one.kind == Seen.Attackers) blink = Mathf.PerlinNoise(now * 0.9f, one.seed + i / 2 * 7) > 0.24f ? 1 : 0;
                Vector3 off = one.offs[i];
                if (one.kind == Seen.Wisp) off += Vector3.up * Mathf.Sin(now * 0.8f) * 0.7f + one.aside * Mathf.Sin(now * 0.37f + one.seed) * 2;
                else if (one.drift.sqrMagnitude > 0.3f) off += Vector3.up * Mathf.Sin(now * 4.4f + i * 1.7f) * 0.06f;
                glow.place = one.place + off;
                glow.bright = one.offs[many + one.bodies.Count + i].x * shine * blink * (0.75f + 0.45f * wave);
            }
            for (int i = 0; i < one.bodies.Count; i++) one.bodies[i].position = Ground(one.place + one.offs[many + i]);
        }

        static void Hide(Sight one) { foreach (var glow in one.glows) NightLights.Far.Remove(glow); foreach (var body in one.bodies) if (body != null) body.gameObject.SetActive(false); }
        void ClearSights() { foreach (var one in sights) Hide(one); sights.Clear(); }

        // ---- Through the glass

        /// What is in the middle of the glass gets a name after a moment.
        void Name(float now, float dt)
        {
            Vector3 from = eye.transform.position, way = eye.transform.forward;
            string words = null;
            float best = 0.9985f;
            Sight hit = null;
            foreach (var one in sights)
            {
                Vector3 to = one.place + Vector3.up * (one.kind == Seen.Owl ? 6 : 1.2f) - from;
                float dot = Vector3.Dot(to.normalized, way);
                if (dot > best || dot > 0.994f && one.kind == Seen.Attackers && hit == null) { best = Mathf.Max(best, dot); hit = one; }
            }
            if (hit != null) { hit.watched += dt; if (hit.watched > 0.8f) words = hit.tells; }
            else
            {
                foreach (var one in Sentry.All) if (one.Outside && Hits(one.Position)) words = one.Down ? one.Title + ". He lies on the ground!" : one.Rounds ? one.Title + ", on his beat" : one.Title + ", at his post";
                if (GateLife.OnTheRoad(out var guest) && Hits(guest)) words = "Somebody with a lantern. He comes to the gate";
                foreach (var one in Threat.All) if (one.ScaresKing && !one.Hidden && Hits(one.Position)) words = one.Title;
            }
            bool Hits(Vector3 place) => Vector3.Dot((place + Vector3.up - from).normalized, way) > 0.9978f;
            if (words != nameText.text && (words != null || nameText.text != "")) nameText.text = words ?? "";
            if (hit == null || hit.named || words == null) return;
            hit.named = true;
            hit.hintAt = 0;
            Named?.Invoke(hit.tells);
            Sounds.Play(Noise.Chime, 0.3f);
            if (hit.kind == Seen.Attackers) spotted = true;
            else if (++found <= 12) Score.Win(5, "Good eyes");
        }

        int found;
        Canvas mask;
        Text nameText;

        /// A round picture with a dark rim.
        void ShowGlass(bool on)
        {
            if (mask == null)
            {
                mask = new GameObject("Spyglass").AddComponent<Canvas>();
                mask.transform.SetParent(transform, false);
                mask.renderMode = RenderMode.ScreenSpaceOverlay;
                mask.sortingOrder = -5;
                var scaler = mask.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 720);
                scaler.matchWidthOrHeight = 1;
                const int size = 256;
                var picture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Round", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float r = new Vector2(x - 127.5f, y - 127.5f).magnitude / 128;
                        pixels[y * size + x] = new Color32(2, 3, 5, (byte)(255 * Mathf.Clamp01(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.86f, 0.93f, r)) + 0.35f * Mathf.InverseLerp(0.55f, 0.9f, r))));
                    }
                picture.SetPixels32(pixels);
                picture.Apply(false, true);
                RectTransform Part(string name, Vector2 at, Vector2 wide, Texture texture)
                {
                    var part = new GameObject(name).AddComponent<RawImage>();
                    part.raycastTarget = false;
                    part.texture = texture;
                    part.color = texture == null ? new Color32(2, 3, 5, 255) : new Color32(255, 255, 255, 255);
                    var box = part.rectTransform;
                    box.SetParent(mask.transform, false);
                    box.anchoredPosition = at;
                    box.sizeDelta = wide;
                    return box;
                }
                Part("Round", Vector2.zero, new Vector2(720, 720), picture);
                Part("Left", new Vector2(-1359, 0), new Vector2(2000, 722), null);
                Part("Right", new Vector2(1359, 0), new Vector2(2000, 722), null);
                nameText = new GameObject("Name").AddComponent<Text>();
                nameText.raycastTarget = false;
                nameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                nameText.fontSize = 22;
                nameText.alignment = TextAnchor.MiddleCenter;
                nameText.color = new Color(0.93f, 0.85f, 0.66f);
                nameText.rectTransform.SetParent(mask.transform, false);
                nameText.rectTransform.anchoredPosition = new Vector2(0, 190);
                nameText.rectTransform.sizeDelta = new Vector2(560, 60);
                nameText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            }
            nameText.text = "";
            mask.enabled = on;
        }
    }
}
