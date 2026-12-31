using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The commander's potions on the way: one button opens eight bottles, one tap drinks or throws. The night runs slowly while he chooses.
    /// It also shows for how long a potion still works. What he sees by the seer's eye is in BrewSight.
    sealed class BrewBelt : MonoBehaviour
    {
        const float Slow = 0.25f, Sips = 0.95f, Wide = 150, High = 112, Gap = 8, Burst = 5.5f, Frozen = 6, FarThrow = 20;
        const int Across = 4;

        static BrewBelt now;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => now = null;

        internal static bool Open => now != null && now.open;
        /// There is something to use potions for, and nothing else on the glass.
        internal static bool Usable => now != null && !now.open && now.sips <= 0 && WoundedCall.Free;

        bool open;
        float openedAt, sips; // sips: how much of a draught is still to come
        Brew drinks;

        void Awake() { now = this; Brews.Clear(); gameObject.AddComponent<BrewSight>(); }
        void OnDestroy() { if (now != this) return; now = null; Shut(); if (flask != null) Destroy(flask.gameObject); }

        void Update()
        {
            float dt = Time.deltaTime;
            Brews.Flow(dt);
            if (flask != null && flies > 0) Fly();
            if (sips > 0) Drink(dt);
            Courage();
            if (open) Choosing(); else if (Usable && Controls.Down(Act.Brew)) Show();
            Chips();
        }

        // ---- Choosing

        Canvas belt;
        readonly RectTransform[] cells = new RectTransform[Brews.Kinds];
        readonly Image[] plates = new Image[Brews.Kinds], bottles = new Image[Brews.Kinds];
        readonly Text[] many = new Text[Brews.Kinds];
        readonly Vector3[] corners = new Vector3[4];

        void Show()
        {
            if (belt == null) BuildBelt();
            open = Choices.Open = true;
            openedAt = Time.unscaledTime;
            Time.timeScale = Slow;
            for (int i = 0; i < Brews.Kinds; i++)
            {
                int left = Purse.Stock((Brew)i);
                bool works = Brews.On((Brew)i);
                many[i].text = works ? "works" : left > 0 ? "x " + left : Films.State == FilmState.None ? "none" : "ad: +" + Purse.PotionsPerFilm;
                many[i].color = works ? MenuKit.Bone : left > 0 ? MenuKit.Gold : MenuKit.Dim;
                var colour = Brews.Of((Brew)i).Colour;
                bottles[i].color = left > 0 || works ? colour : Color.Lerp(colour, new Color(0.2f, 0.2f, 0.22f), 0.6f);
                plates[i].color = new Color(0.075f, 0.085f, 0.11f, 0.96f);
            }
            belt.enabled = true;
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < Brews.Kinds; i++) { cells[i].GetWorldCorners(corners); Choices.Cards[i] = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y); }
            Choices.Cards[Brews.Kinds] = new Rect(0, 0, Screen.width, Screen.height); // beside the bottles: he lets it be
            Choices.Count = Brews.Kinds + 1;
            Choices.Choose = pick;
            Films.Prepare();
            Sounds.Play(Noise.Glass, 0.12f);
        }

        System.Action<int> pick;

        void Pick(int which)
        {
            if (!open || Time.unscaledTime < openedAt + 0.15f) return;
            Shut();
            if (which < Brews.Kinds) Reach((Brew)which);
        }

        void Shut()
        {
            if (!open) return;
            open = Choices.Open = false;
            Choices.Count = 0;
            Choices.Choose = null;
            if (Mathf.Approximately(Time.timeScale, Slow)) Time.timeScale = 1;
            if (belt != null) belt.enabled = false;
        }

        void Choosing()
        {
            if (Journey.Over || Story.Plays) { Shut(); return; }
            if (Time.timeScale == 1) Time.timeScale = Slow; // somebody else let it go
            if (Controls.Down(Act.Cancel) || Controls.Down(Act.Brew) && Time.unscaledTime > openedAt + 0.15f) { Shut(); return; }
            for (int i = 0; i < Brews.Kinds; i++) if (Controls.Down(i < 3 ? Act.One + i : Act.Four + (i - 3))) { Pick(i); return; }
        }

        // ---- Using one

        /// He wants this one. If he has none, he is asked whether he wants to watch an ad for two of them.
        internal static void Reach(Brew brew)
        {
            if (now == null || Journey.Over) return;
            ref readonly var kind = ref Brews.Of(brew);
            var me = Commander.Instance;
            Guard man = null;
            if (kind.Lasts > 0)
            {
                // Nothing is poured away: neither twice of one kind, nor more kinds than a head can bear.
                if (Brews.On(brew)) { CommandScreen.Say(kind.Name + " still works for " + Mathf.CeilToInt(Brews.Left(brew)) + " seconds"); return; }
                if (Brews.Working >= Brews.AtOnce) { CommandScreen.Say("Two at a time are enough. Your head is spinning"); return; }
            }
            else if (brew == Brew.Healing)
            {
                man = WoundedCall.Patient;
                if (man == null && (me == null || me.GetComponent<Life>().Share > 0.95f)) { CommandScreen.Say("Nobody near you needs it"); return; }
            }
            else if (!Aim(out _)) { CommandScreen.Say("No enemy before you, near enough to throw it"); return; }
            if (Purse.Stock(brew) <= 0) { PotionScreen.Ask(brew, man); return; }
            if (now.sips > 0 || now.flies > 0 || !Purse.Use(brew)) return;
            if (man != null) WoundedCall.Bring(man);
            else if (brew == Brew.Frost) now.Throw();
            else { now.drinks = brew; now.sips = Sips; }
        }

        void Drink(float dt)
        {
            float before = sips;
            sips -= dt;
            WorkHands.Sip(WareShape.Flask(drinks), 1 - Mathf.Max(0, sips) / Sips);
            if (before > Sips * 0.8f && sips <= Sips * 0.8f) Sounds.Play(Noise.Drink, 0.8f);
            if (sips > 0) return;
            ref readonly var kind = ref Brews.Of(drinks);
            if (drinks == Brew.Healing) { var life = Commander.Instance.GetComponent<Life>(); life.Heal(life.Full); }
            else Brews.Begin(drinks);
            if (drinks == Brew.Courage) foreach (var g in Guard.All) if (g.Life.Standing) g.Life.Heal(g.Life.Full * 0.15f);
            CommandScreen.Say(kind.Starts);
            Voice(drinks);
            Breathe(kind.Colour);
        }

        /// Every potion is heard in its own way.
        static void Voice(Brew brew)
        {
            switch (brew)
            {
                case Brew.Healing: Sounds.Play(Noise.Chime, 0.4f); break;
                case Brew.Light: Sounds.Play(Noise.Owl, 0.6f); Sounds.Play(Noise.Chime, 0.3f); break;
                case Brew.Seer: Sounds.Play(Noise.Whisper, 0.8f); Sounds.Play(Noise.Choir, 0.25f); break;
                case Brew.Swift: Sounds.Play(Noise.Heartbeat, 0.8f); Sounds.Play(Noise.Breath, 0.6f); break;
                case Brew.Stone: Sounds.Play(Noise.Scrape, 0.8f); Sounds.Play(Noise.Crunch, 0.5f); break;
                case Brew.Courage: Sounds.Play(Noise.Drum, 0.8f); Sounds.Play(Noise.ManShout, 0.6f); break;
                case Brew.Hush: Sounds.Play(Noise.Release, 0.3f); Sounds.Play(Noise.Breath, 0.4f); break;
            }
        }

        /// A thin breath of its colour, low before him, not in his eyes.
        static void Breathe(Color colour)
        {
            var eye = Ambushes.Eye;
            if (eye == null || Volley.Instance == null) return;
            colour.a = 0.1f;
            Vector3 at = eye.position + eye.forward * 1.3f + Vector3.down * 0.8f;
            for (int i = 0; i < 6; i++) Volley.Instance.Smoke(at + Random.insideUnitSphere * 0.45f, Vector3.up * Random.Range(0.2f, 0.45f), Random.Range(1.2f, 2.2f), Random.Range(0.12f, 0.24f), colour);
        }

        bool brave;

        /// The men bear more while it works. Their courage in striking is read from Brews by themselves.
        void Courage()
        {
            bool on = Brews.On(Brew.Courage);
            if (on == brave) return;
            brave = on;
            foreach (var g in Guard.All) g.Life.Skin = on ? 0.65f : 1;
            foreach (var g in Guard.Fallen) g.Life.Skin = 1;
        }

        // ---- The frost flask

        Transform flask;
        MeshFilter shape;
        Vector3 from, to;
        float thrownAt, flies, coldUntil, nextCold;
        static readonly Color Ice = new Color(0.45f, 0.62f, 0.7f, 0.13f);

        /// The enemy that he looks at, more or less: a thumb is not a marksman.
        static bool Aim(out Vector3 place)
        {
            place = default;
            var eye = Ambushes.Eye;
            if (eye == null) return false;
            float best = float.MaxValue;
            Vector3 ahead = Walker.Flat(eye.forward);
            foreach (var t in Threat.All)
            {
                if (!t.Alive || t.Hidden && !t.Open) continue;
                Vector3 off = Walker.Flat(t.Position - eye.position);
                float far = off.magnitude, aside = Vector3.Angle(ahead, off);
                if (far > FarThrow || aside > 40 && far > 2.5f) continue;
                float worth = far + aside * 0.4f;
                if (worth >= best) continue;
                best = worth;
                place = t.Position;
            }
            return best < float.MaxValue;
        }

        void Throw()
        {
            if (!Aim(out to)) return;
            var eye = Ambushes.Eye;
            from = eye.position + eye.right * 0.25f - eye.up * 0.2f + eye.forward * 0.4f;
            to += Vector3.up * 0.4f;
            thrownAt = Time.time;
            flies = Mathf.Clamp((to - from).magnitude / 14, 0.35f, 1.4f);
            if (flask == null)
            {
                var models = WareModels.Now;
                flask = new GameObject("Frost Flask").transform;
                shape = flask.gameObject.AddComponent<MeshFilter>();
                shape.sharedMesh = WareShape.Flask(Brew.Frost);
                var skin = flask.gameObject.AddComponent<MeshRenderer>();
                skin.sharedMaterials = shape.sharedMesh.subMeshCount > 1 ? new[] { models.figure, models.glass } : new[] { models.figure };
                skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                flask.localScale = Vector3.one * 1.3f;
            }
            flask.gameObject.SetActive(true);
            Sounds.Play(Noise.Swing, from, 0.5f);
        }

        void Fly()
        {
            float k = (Time.time - thrownAt) / flies;
            if (k < 1)
            {
                flask.position = Vector3.Lerp(from, to, k) + Vector3.up * (4 * k * (1 - k) * (0.4f + 0.5f * flies));
                flask.rotation = Quaternion.Euler(k * flies * 420, 0, k * flies * 130);
                return;
            }
            flies = 0;
            flask.gameObject.SetActive(false);
            Sounds.Play(Noise.Glass, to, 1.6f);
            Sounds.Play(Noise.Crunch, to, 1);
            coldUntil = Time.time + Frozen;
            Cold(14);
            for (int i = Creature.All.Count - 1; i >= 0; i--)
            {
                var one = Creature.All[i];
                if (!one.Lives || Walker.Flat(one.Position - to).sqrMagnitude > Burst * Burst) continue;
                one.Threat.TakeHit(12, one.Position + Vector3.up, one.Position - from, Weapon.Sword, true);
                one.Chill(Frozen);
            }
        }

        /// Cold air creeps over the ground.
        void Cold(int puffs)
        {
            if (Volley.Instance == null) return;
            for (int i = 0; i < puffs; i++)
            {
                Vector2 off = Random.insideUnitCircle * Burst * 0.8f;
                Volley.Instance.Smoke(to + new Vector3(off.x, Random.Range(-0.3f, 0.4f), off.y), new Vector3(off.x, 0.3f, off.y) * 0.12f, Random.Range(1.4f, 2.6f), Random.Range(0.35f, 0.7f), Ice);
            }
        }

        // ---- How long a potion still works: a bottle, its name and a line that runs out

        sealed class Chip { public GameObject All; public Image Bottle, Line; public Text Name; public int Shows = -1; }
        readonly Chip[] chips = new Chip[Brews.AtOnce];
        readonly bool[] worked = new bool[Brews.Kinds];
        Canvas signs;
        const float ChipWide = 176, LineWide = 124;

        void Chips()
        {
            if (Time.time < coldUntil && Time.time > nextCold) { nextCold = Time.time + 0.7f; Cold(3); }
            int used = 0;
            for (int i = 0; i < Brews.Kinds; i++)
            {
                bool on = Brews.On((Brew)i);
                if (worked[i] && !on && Brews.Of((Brew)i).Ends != null) { CommandScreen.Say(Brews.Of((Brew)i).Ends); Sounds.Play(Noise.Breath, 0.25f); }
                worked[i] = on;
                if (!on || used == chips.Length) continue;
                if (signs == null) BuildChips();
                var chip = chips[used++];
                ref readonly var kind = ref Brews.Of((Brew)i);
                if (chip.Shows != i) { chip.Shows = i; chip.Bottle.color = chip.Line.color = kind.Colour; chip.Name.text = kind.Name; }
                float left = Brews.Left((Brew)i);
                chip.Line.rectTransform.sizeDelta = new Vector2(LineWide * left / kind.Lasts, 4);
                // It blinks softly towards the end.
                chip.Name.color = left < 8 ? Color.Lerp(MenuKit.Dim, MenuKit.Gold, 0.5f + 0.5f * Mathf.Sin(left * 6)) : MenuKit.Bone;
            }
            if (signs == null) return;
            for (int i = 0; i < chips.Length; i++) if (chips[i].All.activeSelf != i < used) chips[i].All.SetActive(i < used);
            bool shows = used > 0 && !Journey.Over && !Story.Plays && (Commander.Instance == null || !Commander.Instance.WheelOpen);
            if (signs.enabled != shows) signs.enabled = shows;
        }

        void BuildChips()
        {
            signs = MenuKit.Layer("Potions at work", 11, transform, out var root);
            Vector2 left = new Vector2(0, 0.5f), corner = new Vector2(0, 1);
            for (int i = 0; i < chips.Length; i++)
            {
                var back = MenuKit.Box("Potion", root, left, new Vector2(16, 96 - i * 46), new Vector2(ChipWide, 40), new Color(0.02f, 0.03f, 0.045f, 0.55f));
                var chip = chips[i] = new Chip { All = back.gameObject };
                chip.Bottle = MenuKit.Box("Bottle", back.transform, corner, new Vector2(6, -4), Vector2.one * 32, Color.white, MenuArt.Of(Crest.Flask));
                chip.Name = MenuKit.Label("Name", back.transform, corner, new Vector2(44, -4), new Vector2(LineWide, 22), 15, TextAnchor.MiddleLeft, MenuKit.Bone);
                MenuKit.Box("Whole", back.transform, corner, new Vector2(44, -30), new Vector2(LineWide, 4), new Color(1, 1, 1, 0.12f));
                chip.Line = MenuKit.Box("Left", back.transform, corner, new Vector2(44, -30), new Vector2(LineWide, 4), Color.white);
                chip.All.SetActive(false);
            }
        }

        void BuildBelt()
        {
            pick = Pick;
            belt = MenuKit.Layer("Potion Belt", 19, transform, out var root);
            Vector2 corner = new Vector2(0, 1), top = new Vector2(0.5f, 1), low = new Vector2(0.5f, 0);
            float wide = Across * Wide + (Across + 1) * Gap, high = 2 * High + 3 * Gap + 34;
            // On glass under the right thumb, otherwise in the middle, below what he looks at.
            var place = Controls.Touch ? new Vector2(1, 0) : low;
            var board = MenuKit.Board("Belt", root, place, Controls.Touch ? new Vector2(-28, 96) : new Vector2(0, 70), new Vector2(wide, high)).transform;
            MenuKit.Label("Words", board, top, new Vector2(0, -6), new Vector2(wide, 28), 17, TextAnchor.MiddleCenter, MenuKit.Dim, Controls.Touch ? "Which potion? Tap beside them to leave it" : "Which potion? 1 to 8, or B to leave it");
            for (int i = 0; i < Brews.Kinds; i++)
            {
                ref readonly var kind = ref Brews.Of((Brew)i);
                plates[i] = MenuKit.Box("Cell", board, corner, new Vector2(Gap + i % Across * (Wide + Gap), -34 - i / Across * (High + Gap)), new Vector2(Wide, High), Color.white, MenuArt.Fill);
                plates[i].type = Image.Type.Sliced;
                cells[i] = plates[i].rectTransform;
                bottles[i] = MenuKit.Box("Bottle", cells[i], top, new Vector2(-22, -8), Vector2.one * 52, kind.Colour, MenuArt.Of(Crest.Flask));
                many[i] = MenuKit.Label("Many", cells[i], top, new Vector2(36, -8), new Vector2(60, 52), 18, TextAnchor.MiddleCenter, MenuKit.Gold);
                MenuKit.Label("Name", cells[i], low, new Vector2(0, 8), new Vector2(Wide - 8, 38), 17, TextAnchor.MiddleCenter, MenuKit.Bone, kind.Name, false, true);
                if (!Controls.Touch) MenuKit.Label("Key", cells[i], corner, new Vector2(8, -6), new Vector2(20, 18), 14, TextAnchor.MiddleLeft, MenuKit.Dim, (i + 1).ToString());
            }
        }

        // ---- For tests

        internal static string Test(string how)
        {
            if (now == null) return "no belt";
            if (how == "open") { now.Show(); return "open " + now.open; }
            if (how == "clear") { Brews.Clear(); return "cleared"; }
            if (how != "" && System.Enum.TryParse(how, out Brew brew)) Reach(brew);
            var words = new System.Text.StringBuilder("belt:");
            for (int i = 0; i < Brews.Kinds; i++) words.Append(" " + (Brew)i + " " + Purse.Stock((Brew)i) + (Brews.On((Brew)i) ? " (" + Brews.Left((Brew)i).ToString("0") + " s)" : ""));
            int frozen = 0;
            foreach (var c in Creature.All) if (c.Chilled) frozen++;
            return words + " | clearly " + Brews.Clearly.ToString("0.00") + ", sees " + FogWeather.VisibleDistance.ToString("0") + " m, frozen " + frozen + ", signs " + BrewSight.Shown + ", asks " + (PotionScreen.Now != null) + ", usable " + Usable;
        }
    }
}
