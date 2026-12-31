using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// "Aden is badly hurt. Give him a healing potion." One tap, wherever the commander stands, and the flask flies to him. Without a potion the same card offers an ad.
    /// It only ever speaks of one man, the worst, and it is quiet for a while when nobody answers.
    sealed class WoundedCall : MonoBehaviour
    {
        const float Reach = 34, Wide = 344, High = 118, Stays = 14, Hushed = 45, Refused = 90;

        static WoundedCall now;
        static Rect touches; // on the screen, while it is shown

        readonly Dictionary<Guard, float> passed = new Dictionary<Guard, float>();
        Guard who;
        float nextLook, shownAt, quietUntil;
        Canvas canvas;
        CanvasGroup fade;
        RectTransform card;
        Text title, deed, place;
        Image rim, blood, sign;
        int metres = -1, potions = -1, way = -1;
        readonly Vector3[] corners = new Vector3[4];
        Vector2Int screen;

        // The flask in the air.
        Transform flask;
        Guard gets;
        Vector3 from;
        float thrownAt, flies;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { now = null; touches = default; }

        internal static void Make(GameObject on) { if (now != null) return; now = on.AddComponent<WoundedCall>(); on.AddComponent<AdviceButton>(); }

        /// The card lies under a finger there.
        internal static bool Hit(Vector2 pixel) => now != null && now.Asks && touches.Contains(pixel);
        bool Asks => who != null && fade != null && fade.alpha > 0.3f;

        /// He can reach for a potion: nothing else is on the glass.
        internal static bool Free => !Journey.Over && !Story.Plays && !Choices.Open && PotionScreen.Now == null && Time.timeScale > 0.05f && (Commander.Instance == null || !Commander.Instance.WheelOpen) && (Campaign.Travels || CastleLife.Raided);

        void Update()
        {
            float t = Time.time;
            if (flask != null && gets != null) Fly(t);
            bool free = Free && gets == null;
            if (t >= nextLook)
            {
                nextLook = t + 0.25f;
                ArmyAdvice.AfterFight();
                if (free) Look(t);
            }
            if (!free && PotionScreen.Now == null && (Journey.Over || Story.Plays)) who = null;
            bool shows = free && who != null;
            if (shows && canvas == null) Build();
            if (canvas == null) return;
            fade.alpha = Mathf.MoveTowards(fade.alpha, shows ? 1 : 0, Time.unscaledDeltaTime * (shows ? 4 : 7));
            bool seen = fade.alpha > 0;
            if (canvas.enabled != seen) canvas.enabled = seen;
            if (!shows) return;
            Write();
            if (Controls.Down(Act.Heal)) Give(t);
        }

        void Look(float t)
        {
            if (Commander.Instance == null) return;
            if (who != null && t > shownAt + Stays) { passed[who] = t + Hushed; quietUntil = t + 9; who = null; }
            var worst = t < quietUntil && who == null ? null : Guard.Worst(Commander.Instance.transform.position, Reach, passed);
            if (worst == who) return;
            // Not from one to the other and back while the finger is on its way.
            if (who != null && worst != null && t < shownAt + 2.5f && Guard.Worst(who.Position, 0.1f, passed) == who) return;
            if (who == null && worst != null) Sounds.Play(Noise.Chime, 0.35f);
            who = worst;
            shownAt = t;
            metres = potions = way = -1;
            if (passed.Count > 40) passed.Clear();
        }

        /// Whom the card speaks of, otherwise the worst within his reach, or null.
        internal static Guard Patient => now == null || Commander.Instance == null ? null : now.who != null ? now.who : Guard.Worst(Commander.Instance.transform.position, Reach, nobody);
        static readonly Dictionary<Guard, float> nobody = new Dictionary<Guard, float>();

        void Give(float t)
        {
            var man = who;
            if (Purse.Potions <= 0) { PotionScreen.Ask(Brew.Healing, man, () => { passed[man] = Time.time + Refused; quietUntil = Time.time + Refused * 0.5f; who = null; }); return; }
            if (!Purse.Use(Brew.Healing)) return;
            Throw(man, t);
        }

        /// Bought or earned just now: it goes to him the same way.
        internal static void Bring(Guard man) { if (now != null) now.Throw(man, Time.time); else man.Receive(); }

        /// Out of his hand in a bow, the way one throws something to a friend.
        internal void Throw(Guard man, float t)
        {
            who = null;
            gets = man;
            var eye = Ambushes.Eye;
            from = eye != null ? eye.position + eye.right * 0.22f - eye.up * 0.28f + eye.forward * 0.35f : transform.position;
            thrownAt = t;
            flies = Mathf.Clamp((man.CatchesAt - from).magnitude / 13, 0.45f, 1.5f);
            if (flask == null)
            {
                var models = WareModels.Now;
                flask = new GameObject("Thrown Flask").transform;
                if (models != null)
                {
                    flask.gameObject.AddComponent<MeshFilter>().sharedMesh = models.potion;
                    var skin = flask.gameObject.AddComponent<MeshRenderer>();
                    skin.sharedMaterials = models.potion != null && models.potion.subMeshCount > 1 ? new[] { models.figure, models.glass } : new[] { models.figure };
                    skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            flask.SetParent(null);
            flask.localScale = Vector3.one * 1.25f;
            flask.gameObject.SetActive(true);
            Sounds.Play(Noise.Swing, from, 0.4f);
        }

        void Fly(float t)
        {
            float k = (t - thrownAt) / flies;
            if (!gets.Life.Standing && !Guard.Fallen.Contains(gets) || Journey.Over) { flask.gameObject.SetActive(false); gets = null; return; }
            if (k < 1)
            {
                Vector3 to = gets.CatchesAt;
                flask.position = Vector3.Lerp(from, to, k) + Vector3.up * (4 * k * (1 - k) * (0.35f + 0.16f * flies * flies * 4));
                flask.rotation = Quaternion.Euler(k * flies * 330, k * flies * 110, 20);
                return;
            }
            var man = gets;
            gets = null;
            bool lay = Guard.Fallen.Contains(man);
            Sounds.Play(Noise.Glass, man.CatchesAt, 0.35f);
            man.Receive();
            Sounds.Play(Noise.Drink, man.CatchesAt, 0.9f);
            Warm(man);
            if (lay) flask.gameObject.SetActive(false); else man.TakeFlask(flask);
        }

        /// A breath of warm light over him, no more than from a candle.
        static void Warm(Guard man)
        {
            if (Volley.Instance == null) return;
            for (int i = 0; i < 6; i++) Volley.Instance.Smoke(man.Middle + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.3f, 1.2f), Random.Range(-0.3f, 0.3f)), Vector3.up * Random.Range(0.25f, 0.5f), Random.Range(1.2f, 2), Random.Range(0.12f, 0.24f), new Color(0.95f, 0.62f, 0.3f, 0.16f));
        }

        // ---- The card

        void Write()
        {
            var man = who;
            if (metres < 0) title.text = man.Title + (Guard.Fallen.Contains(man) ? " is struck down" : " is injured badly");
            if (potions != Purse.Potions)
            {
                potions = Purse.Potions;
                string words = potions > 0 ? "give him a healing potion (" + potions + ")" : "no potion left: an ad brings two";
                deed.text = Controls.Touch ? char.ToUpper(words[0]) + words.Substring(1) : "C: " + words;
                deed.color = potions > 0 ? MenuKit.Gold : new Color(1, 0.82f, 0.5f);
            }
            var eye = Ambushes.Eye;
            if (eye != null)
            {
                Vector3 to = man.Position - eye.position, local = eye.InverseTransformDirection(Walker.Flat(to));
                int far = Mathf.RoundToInt(Walker.Flat(to).magnitude);
                float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                int side = Mathf.Abs(angle) < 35 ? 0 : Mathf.Abs(angle) > 135 ? 3 : angle > 0 ? 1 : 2;
                if (far != metres || side != way)
                {
                    metres = far; way = side;
                    place.text = far + " m, " + (side == 0 ? "ahead" : side == 1 ? "to the right" : side == 2 ? "to the left" : "behind you");
                }
            }
            blood.rectTransform.sizeDelta = new Vector2((Wide - 104) * Mathf.Clamp01(man.Life.Share), 5);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.4f);
            rim.color = Color.Lerp(new Color(0.62f, 0.2f, 0.16f, 0.75f), new Color(0.95f, 0.66f, 0.34f, 0.95f), pulse);
            sign.color = Color.Lerp(MenuKit.Gold, Color.white, pulse * 0.4f);
            if (screen.x == Screen.width && screen.y == Screen.height && touches.width > 1) return;
            screen = new Vector2Int(Screen.width, Screen.height);
            Canvas.ForceUpdateCanvases();
            card.GetWorldCorners(corners);
            touches = Rect.MinMaxRect(corners[0].x - 8, corners[0].y - 8, corners[2].x + 8, corners[2].y + 8);
        }

        void Build()
        {
            canvas = MenuKit.Layer("Wounded", 14, transform, out var root);
            fade = canvas.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
            // On the right, over the fighting buttons and under the row of the orders: free glass on every phone.
            Vector2 right = new Vector2(1, 0.5f), corner = new Vector2(0, 1);
            var back = MenuKit.Box("Card", root, right, new Vector2(-22, 92), new Vector2(Wide, High), new Color(0.05f, 0.045f, 0.05f, 0.8f), MenuArt.Fill);
            back.type = Image.Type.Sliced;
            card = back.rectTransform;
            rim = MenuKit.Box("Rim", card, Vector2.one * 0.5f, Vector2.zero, new Vector2(Wide, High), Color.white, MenuArt.Frame);
            rim.type = Image.Type.Sliced;
            sign = MenuKit.Box("Flask", card, corner, new Vector2(18, -30), new Vector2(54, 54), MenuKit.Gold, MenuArt.Of(Crest.Flask));
            title = MenuKit.Label("Who", card, corner, new Vector2(84, -10), new Vector2(Wide - 96, 32), 23, TextAnchor.MiddleLeft, MenuKit.Bone, "", true);
            deed = MenuKit.Label("What", card, corner, new Vector2(84, -41), new Vector2(Wide - 98, 40), 17, TextAnchor.MiddleLeft, MenuKit.Gold, "", false, true);
            place = MenuKit.Label("Where", card, corner, new Vector2(84, -82), new Vector2(Wide - 98, 20), 15, TextAnchor.MiddleLeft, MenuKit.Dim, "");
            MenuKit.Box("Life", card, corner, new Vector2(84, -104), new Vector2(Wide - 104, 5), new Color(0, 0, 0, 0.6f));
            blood = MenuKit.Box("Left", card, corner, new Vector2(84, -104), new Vector2(10, 5), new Color(0.75f, 0.16f, 0.12f, 0.95f));
        }

        void OnDestroy() { if (now == this) now = null; if (flask != null) Destroy(flask.gameObject); }
    }

    public sealed partial class Guard
    {
        Transform flaskHeld;

        /// Holds the caught flask until it is empty.
        internal void TakeFlask(Transform flask)
        {
            if (drinksTill <= 0 || figure == null) { flask.gameObject.SetActive(false); return; }
            flaskHeld = flask;
            figure.Grasp(flask);
        }

        void DropFlask()
        {
            if (flaskHeld == null) return;
            flaskHeld.SetParent(null);
            flaskHeld.gameObject.SetActive(false);
            flaskHeld = null;
        }
    }
}
