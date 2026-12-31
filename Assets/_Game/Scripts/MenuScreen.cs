using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The main menu: the escort waits in the night, the camera drifts around the carriage, and the player sets out, goes on, or draws up his men.
    [DefaultExecutionOrder(40)] // after the designer has said what he wants to see, before figures and horses move
    public sealed class MenuScreen : MonoBehaviour
    {
        const float Glide = 1.7f, Aside = 2.5f, Fog = 0.044f, HighFog = 0.0035f, Sunk = 26; // seconds, metres, how thick the fog is around the carriage and in the designer, and how deep the wood sinks there

        /// Where the camera is: turned around a point, so high and so far away.
        struct View
        {
            public float Turn, Lift, Far, Aside, Down, Wide;
            public Vector3 At;
            public static View Between(in View a, in View b, float k) => new View
            {
                Turn = Mathf.Lerp(a.Turn, b.Turn, k), Lift = Mathf.Lerp(a.Lift, b.Lift, k), Far = Mathf.Lerp(a.Far, b.Far, k), Aside = Mathf.Lerp(a.Aside, b.Aside, k), Down = Mathf.Lerp(a.Down, b.Down, k), Wide = Mathf.Lerp(a.Wide, b.Wide, k), At = Vector3.Lerp(a.At, b.At, k)
            };
        }

        [SerializeField] Camera eye;
        [SerializeField] MenuMan[] men;
        [SerializeField] Figure coachman;
        [SerializeField] Light moon;
        [SerializeField] MenuMist mist;
        [SerializeField] Material lines;
        [SerializeField] Sprite[] faces;
        [SerializeField] Transform wood;

        ArmyDesigner designer;
        EventSystem events;
        Canvas screen;
        CanvasGroup fade;
        Sprite shade;
        MenuButton goOn, begin, design, shop, night, sound;
        Text speed;
        float glide, lift, lit = -1, litFar = -1, seed;
        bool sure;
        int rateBefore;
        Color sky, side, low;
        float moonlight;
        Quaternion moonStands;

        /// For the builder of the scene. men: the whole pool, kind after kind. faces: a picture of each kind. wood: all that stands around the men and would hide them in the designer.
        public void Assign(Camera eye, MenuMan[] men, Figure coachman, Light moon, MenuMist mist, Material lines, Sprite[] faces, Transform wood) { this.wood = wood; this.faces = faces; this.eye = eye; this.men = men; this.coachman = coachman; this.moon = moon; this.mist = mist; this.lines = lines; }

        void Start()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            rateBefore = Application.targetFrameRate;
            if (!Application.isMobilePlatform) Application.targetFrameRate = 60; // a menu need not heat the computer
            coachman.Sit(CartBody.CoachSeat, false);
            seed = Random.value * 40;
            sky = RenderSettings.ambientSkyColor; side = RenderSettings.ambientEquatorColor; low = RenderSettings.ambientGroundColor;
            moonlight = moon.intensity;
            moonStands = moon.transform.rotation;
            RenderSettings.fogColor = eye.backgroundColor;
            SoundPlayer.Create(eye.transform); // wind and crickets, and the sounds of the world are ready earlier
            events = MenuKit.Events(transform);
            events.pixelDragThreshold = Mathf.Max(10, Screen.height / 60); // a finger is not still
            designer = gameObject.AddComponent<ArmyDesigner>();
            designer.Setup(eye, men, lines, faces, () => { events.sendNavigationEvents = true; Write(); if (!Controls.Touch) design.Select(); });
            Build();
            Write();
            Look(0);
            if (ArmyAdvice.Straight()) Design();
            else if (!Controls.Touch) events.firstSelectedGameObject = (goOn != null ? goOn : begin).gameObject;
        }

        void OnDestroy()
        {
            MenuKit.Drop(shade);
            if (!Application.isMobilePlatform) Application.targetFrameRate = rateBefore;
        }

        void Update()
        {
            bool free = !Curtain.Covers;
            if (events.enabled != free) events.enabled = free;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            glide = Mathf.MoveTowards(glide, designer.Open ? 1 : 0, dt / Glide);
            Look(dt);
            float seen = ShopScreen.Now != null ? 0 : Mathf.Clamp01(1 - glide * 3.5f);
            if (fade.alpha != seen)
            {
                fade.alpha = seen;
                screen.enabled = seen > 0;
                fade.interactable = fade.blocksRaycasts = seen > 0.9f && !designer.Open;
            }
            designer.Show(Mathf.InverseLerp(0.72f, 1, glide));
        }

        // ---- The camera

        /// For pictures of another shape.
        internal void Again() { lit = -1; Look(0); }
        internal ArmyDesigner Designer => designer;
        /// For tests: as it would be built now.
        internal void Rebuild() { DestroyImmediate(screen.gameObject); MenuKit.Drop(shade); goOn = null; Build(); Write(); }

        void Look(float dt)
        {
            float now = Time.unscaledTime * 0.06f + seed, k = glide * glide * glide * (glide * (glide * 6 - 15) + 10);
            var near = new View { Turn = 44 + 25 * Mathf.Sin(now), Lift = 8.5f + 3 * Mathf.Sin(now * 1.7f + 1), Far = 10.6f + 1.3f * Mathf.Sin(now * 1.3f + 2), Aside = Aside, Wide = 44, At = new Vector3(0, 1.25f, 1.8f) };
            var view = near;
            if (k > 0)
            {
                Vector2 aside = designer.Aside;
                view = View.Between(near, new View { Turn = near.Turn + Mathf.DeltaAngle(near.Turn, designer.Turned + 180), Lift = designer.Tilted, Far = designer.Away, Aside = aside.x, Down = aside.y, Wide = ArmyDesigner.Angle, At = designer.Focus }, k);
            }
            var turned = Quaternion.Euler(view.Lift, view.Turn + 180, 0);
            Vector3 at = view.At - turned * new Vector3(view.Aside, view.Down, view.Far);
            // Whoever stands before the camera is looked over, not through.
            float wants = 0;
            if (k < 0.5f)
                for (int i = 0; i < men.Length; i++)
                {
                    if (!men[i].gameObject.activeSelf) continue;
                    Vector2 off = men[i].At - new Vector2(at.x, at.z);
                    float close = 1 - off.magnitude / 2.6f;
                    if (close > 0) wants = Mathf.Max(wants, close * (3 - 2 * close) * 1.3f);
                }
            lift = Mathf.Lerp(lift, wants, dt > 0 ? 1 - Mathf.Exp(-1.6f * dt) : 1);
            at.y += lift;
            eye.transform.SetPositionAndRotation(at, turned);
            if (at.y < 0.6f) eye.transform.position = new Vector3(at.x, 0.6f, at.z);
            // In the designer the moon looks over the player's shoulder, so that everybody shows his colours.
            if (k > 0) moon.transform.rotation = Quaternion.Slerp(moonStands, Quaternion.Euler(42, view.Turn + 180 + 28, 0), k);
            if (lit == k && Mathf.Abs(litFar - view.Far) < 0.5f) return;
            lit = k;
            litFar = view.Far;
            eye.fieldOfView = view.Wide;
            eye.farClipPlane = Mathf.Lerp(70, view.Far + 190, k);
            eye.nearClipPlane = Mathf.Lerp(0.2f, 1, k);
            // From above the night is a little lighter, so that one sees whom one moves.
            RenderSettings.fogDensity = Mathf.Lerp(Fog, Mathf.Min(HighFog, 0.32f / view.Far), Mathf.Sqrt(k));
            float bright = 1 + 2.4f * k;
            RenderSettings.ambientSkyColor = sky * bright; RenderSettings.ambientEquatorColor = side * bright; RenderSettings.ambientGroundColor = low * bright;
            moon.intensity = moonlight * (1 + 3.4f * k);
            mist.Strength = 1 - Mathf.Clamp01(k * 1.6f);
            if (wood == null) return;
            wood.localPosition = Vector3.down * (Sunk * Mathf.SmoothStep(0, 1, k * 1.5f));
            bool stands = k < 0.66f;
            if (wood.gameObject.activeSelf != stands) wood.gameObject.SetActive(stands);
        }

        // ---- The entries

        void Build()
        {
            screen = MenuKit.Layer("Main Menu", 10, transform, out var root);
            fade = screen.gameObject.AddComponent<CanvasGroup>();
            shade = MenuKit.Paint(64, 1, (x, y) => { float k = Mathf.Clamp01((1 - x) / 2); return k * k * (3 - 2 * k); });
            var dark = MenuKit.Sheet("Shade", screen.transform, new Color(0.01f, 0.013f, 0.02f, 0.92f), shade);
            dark.rectTransform.anchorMax = new Vector2(0.62f, 1);
            dark.transform.SetAsFirstSibling();

            // One column, in the middle of the height whatever shape the screen has.
            const float edge = 64, wide = 512, half = 346;
            Vector2 corner = new Vector2(0, 1), middleLeft = new Vector2(0, 0.5f);
            var column = new GameObject("Column", typeof(RectTransform)).GetComponent<RectTransform>();
            column.SetParent(root, false);
            column.anchorMin = column.anchorMax = column.pivot = middleLeft;
            column.anchoredPosition = new Vector2(edge, 0);
            column.sizeDelta = new Vector2(wide, 708);
            column.gameObject.AddComponent<MenuEntrance>();
            MenuKit.Label("Title", column, corner, new Vector2(0, -2), new Vector2(700, 78), 62, TextAnchor.MiddleLeft, MenuKit.Bone, "Protect the King", true).gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            MenuKit.Label("Under the Title", column, corner, new Vector2(3, -78), new Vector2(700, 28), 19, TextAnchor.MiddleLeft, new Color(0.74f, 0.75f, 0.76f), "One road, one night, one carriage to bring home");

            float at = -130;
            MenuButton Next(string words, Crest sign, Worth worth, float high, int letters, System.Action act, string under = null)
            {
                var button = MenuKit.Button(words, column, corner, new Vector2(0, at), new Vector2(wide, high), letters, act).Dress(worth, sign, under);
                at -= high + 13;
                return button;
            }
            // What matters most comes first, and is golden.
            bool goes = Game.CanContinue;
            if (goes) goOn = Next("Continue", Crest.Crown, Worth.Main, 92, 34, () => Leave(Game.Continue), Game.ContinueWords);
            else begin = Next("New journey", Crest.Crown, Worth.Main, 92, 34, Begin, "Straight into the first story");
            design = Next("Design the escort", Crest.Shield, Worth.Usual, 76, 27, Design, "");
            shop = Next("Shop", Crest.Coin, Worth.Usual, 62, 24, () => ShopScreen.Open(() => { Write(); if (!Controls.Touch) shop.Select(); }), "");
            if (goes) begin = Next("New journey", Crest.Banner, Worth.Usual, 62, 24, Begin);

            at -= 4;
            MenuKit.Label("Settings", column, corner, new Vector2(3, at), new Vector2(120, 22), 17, TextAnchor.MiddleLeft, MenuKit.Gold, "Settings", true);
            MenuKit.Box("Line", column, corner, new Vector2(84, at - 11), new Vector2(wide - 84, 1), new Color(MenuKit.Gold.r, MenuKit.Gold.g, MenuKit.Gold.b, 0.45f));
            at -= 32;
            const float low = 62, gap = 12, broad = half - gap / 2, slim = wide - half - gap / 2;
            MenuButton Beside(string words, Crest sign, System.Action act) => MenuKit.Button(words, column, corner, new Vector2(half + gap / 2, at), new Vector2(slim, low), 19, act).Dress(Worth.Small, sign);
            night = MenuKit.Button("Night", column, corner, new Vector2(0, at), new Vector2(broad, low), 21, () => { Game.LongNight = !Game.LongNight; Write(); }).Dress(Worth.Small, Crest.Moon, "");
            sound = Beside("Sound", Crest.Horn, () => { Phone.TurnSound(); Write(); });
            at -= low + gap;
            bool leaves = !Application.isMobilePlatform;
            speed = MenuKit.Speed(column, corner, new Vector2(0, at), new Vector2(leaves ? broad : wide, low), 20, Write);
            if (leaves) Beside("Quit", Crest.Door, Quit);
            at -= low + gap;
            if (Phone.TestVersion) Visits(root);
            if (Game.BestScore > 0) MenuKit.Label("Best", column, corner, new Vector2(3, at + 2), new Vector2(wide, 26), 18, TextAnchor.MiddleLeft, MenuKit.Gold, "Best score  " + Game.BestScore, true);
        }

        /// Only in the test version: every place of the road is one touch away.
        void Visits(Transform root)
        {
            Vector2 corner = new Vector2(1, 1);
            var list = new GameObject("Visits", typeof(RectTransform)).GetComponent<RectTransform>();
            list.SetParent(root, false);
            list.anchorMin = list.anchorMax = list.pivot = corner;
            list.anchoredPosition = new Vector2(-24, -92);
            list.sizeDelta = new Vector2(500, 460);
            for (int i = 0; i < Game.Places.Length; i++)
            {
                int which = i;
                MenuKit.Button(Game.Places[i].name, list, corner, new Vector2(i % 2 == 0 ? -254 : 0, -(i / 2) * 62), new Vector2(244, 54), 20, () => Leave(() => Game.Visit(which)));
            }
            list.gameObject.SetActive(false);
            MenuKit.Label("Version", root, corner, new Vector2(-340, -40), new Vector2(300, 24), 16, TextAnchor.MiddleRight, MenuKit.Dim, "Test version " + Application.version);
            MenuKit.Button("Visit a place (test)", root, corner, new Vector2(-24, -24), new Vector2(300, 56), 20, () => list.gameObject.SetActive(!list.gameObject.activeSelf));
        }

        void Write()
        {
            sure = false;
            begin.Text = "New journey";
            shop.Below = Purse.Coins + " coins. Weapons, lights, and more for the carriage";
            design.Below = ArmyAdvice.Under(ArmyPlan.Now.Length + " soldiers march with the king.  Rating " + Scores.Rating(ArmyPlan.Now) + " / 10");
            night.Text = Game.LongNight ? "Night: long" : "Night: short";
            night.Below = Game.LongNight ? "every stretch of the road" : "some stretches left out";
            speed.text = MenuKit.Number(Phone.Feeling);
            sound.Text = Phone.Sound ? "Sound on" : "Sound off";
            sound.Shows = Phone.Sound ? Crest.Horn : Crest.Mute;
        }

        void Leave(System.Action how)
        {
            PlayerPrefs.Save();
            how();
        }

        /// The old journey is lost when a new one begins, so ask once.
        void Begin()
        {
            if (Game.CanContinue && !sure) { sure = true; begin.Text = "Really? The old journey ends"; return; }
            Leave(Game.Begin);
        }

        void Design()
        {
            ArmyAdvice.Heard();
            events.sendNavigationEvents = false; // there the arrows move the men
            events.SetSelectedGameObject(null);
            designer.Begin();
        }

        internal static void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
