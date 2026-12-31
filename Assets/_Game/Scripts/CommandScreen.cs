using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// Everything drawn on the screen for the commander: the groups of guards and their orders, how king, guards and he himself fare, danger, the order wheel, hints and the end of the journey.
    public sealed class CommandScreen : MonoBehaviour
    {
        const int Rows = Commander.Groups, MostMen = 16;
        const float RowHeight = 25, HintTime = 20, SaidTime = 2.6f, KingBar = 316, OwnBar = 190, HelpBar = 170, DangerReach = 30;

        static readonly Color Bone = new Color(0.86f, 0.84f, 0.78f), Dim = new Color(0.62f, 0.64f, 0.66f), Gold = new Color(0.92f, 0.72f, 0.36f),
            Danger = new Color(0.95f, 0.36f, 0.26f), Blood = new Color(0.72f, 0.24f, 0.19f), Night = new Color(0.02f, 0.03f, 0.045f, 0.62f), None = new Color(0, 0, 0, 0);

        static readonly string[] Orders = { "Protect king", "Follow me", "Hold here", "Attack", "Scout ahead", "Fall back" }; // as in Order
        static readonly string[] Entries = { "Scout\nahead", "Attack", "Hold\nhere", "King:\nwalk on", "Fall\nback", "King:\nwait", "Follow\nme", "Protect\nthe king" }; // as in Commander.Pick

        sealed class Row
        {
            public int Count = -1;
            public Order Order;
            public string Doing;
            public Text Number, Name, Told, Now;
            public Image Back, Edge;
            public int Men; // when they set out
            public float Moved; // how far the line stands from where it was built
            public readonly Image[] Pips = new Image[MostMen]; // one for each man
            public Vector2 First; // where the first of them is
        }

        readonly Row[] rows = new Row[Rows];
        readonly Text[] entries = new Text[Commander.Picks];
        Font font;
        Font titleFont;
        Texture2D wheelPicture, dotPicture, ringPicture, arcPicture;
        Sprite wheelShape, dotShape, ringShape, arcShape;

        Canvas still, live, fight, wheel, hints, end, list;
        GameObject guardPanel, kingPanel, helpBar;
        Image kingLife, cartLife, ownLife, helped, arc, dot, ring, wedge, cover;
        Text kingText, warning, said, wheelWho, helpText, endTitle, endReason, endKey;
        CanvasGroup saidFade, hintFade, ownFade, helpFade, arcFade, endFade;

        static readonly int[] tally = new int[6]; // as in Order
        bool dirty = true, aiming, wheelShown;
        Commander.Pick picked = Commander.Pick.None;
        float nextCheck, hintsUntil, saidUntil;
        KingState kingState;
        string kingDoing;
        Life king, own;
        Threat nearest;
        Transform eye;
        float ownUntil, endedAt = -1, lifeAt = -1, wallsAt = -1, ownAt = -1, helpedAt = -1, wokeAt;

        static CommandScreen instance;
        const float MoreBar = 110;
        Text arms;
        Image more; // how near the next arrow or shot is
        float moreAt;
        CanvasGroup armsFade;
        Weapon armsOf;
        int armsLeft = -1;
        float armsUntil;
        string asked;
        Text deed, rank;
        Image rankBar;
        CanvasGroup deedFade, rankFade;
        float deedUntil, rankUntil, rankAt = -1;
        int deedPoints;

        Text points, gained;
        CanvasGroup gainedFade;
        float gainedUntil, counted, swell;
        int gain, shownPoints = -1;

        /// The score runs up to its new value, and what was won stands below it for a moment.
        void OnScore(int now, int won, string why)
        {
            if (won <= 0) { counted = now; return; }
            float t = Time.unscaledTime;
            gain = t < gainedUntil - 0.8f ? gain + won : won;
            gained.text = "+" + gain + (string.IsNullOrEmpty(why) ? "" : "  " + why);
            gainedUntil = t + 3;
            swell = 1;
        }

        void ShowScore(float now)
        {
            counted = Mathf.MoveTowards(counted, Score.Points, Time.unscaledDeltaTime * Mathf.Max(40, Mathf.Abs(Score.Points - counted) * 3));
            int whole = Mathf.RoundToInt(counted);
            if (whole != shownPoints) { shownPoints = whole; points.text = whole.ToString("N0", CultureInfo.InvariantCulture); }
            if (swell > 0) { swell = Mathf.Max(0, swell - Time.unscaledDeltaTime * 2.5f); points.rectTransform.localScale = Vector3.one * (1 + 0.16f * swell); }
            Fade(gainedFade, (gainedUntil - now) / 0.7f);
        }

        void BuildScore()
        {
            float edge = -16 - right - (Controls.Touch ? 290 : 0), wide = Controls.Touch ? 118 : 148; // on the phone three buttons lie in that corner
            var panel = Box("Score", still.transform, TopRight, new Vector2(edge, -12), new Vector2(wide, 52), Night);
            Label("Name", panel.transform, new Vector2(1, 1), new Vector2(-12, -5), new Vector2(120, 14), 12, TextAnchor.MiddleRight, Dim).text = "SCORE";
            points = Label("Points", live.transform, TopRight, new Vector2(edge - 12, -27), new Vector2(wide - 18, 34), 28, TextAnchor.MiddleRight, Gold);
            if (titleFont != null) points.font = titleFont;
            gained = Label("Gained", live.transform, TopRight, new Vector2(edge - 4, -68), new Vector2(300, 22), 15, TextAnchor.MiddleRight, Gold);
            gained.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            gainedFade = gained.gameObject.AddComponent<CanvasGroup>();
            gainedFade.alpha = 0;
            counted = Score.Points;
        }

        // ---- How far: to the carriage as the crow flies, and from there to the place by road

        static readonly string[] PlaceNames = { "Village", "Abbey", "Mine", "Fort", "Harbour" }; // as in Goal
        static readonly string[] steps = new string[1201]; // "0 m" to "1200 m", each written once
        const float InSight = 15; // nearer than this it needs no arrow, unless it is behind the commander
        Text nearName, nearFar, roadFar;
        Image arrow;
        Transform sought; // what the arrow points to
        Texture2D arrowPicture;
        Sprite arrowShape;
        string nearShown, roadName;
        int nearMetres = -1, roadMetres = -1;
        float arrowAt = 999;

        void BuildWay()
        {
            arrowShape = Arrow(32, out arrowPicture);
            nearName = Label("Near", live.transform, Top, new Vector2(-138, -66), new Vector2(80, 24), 15, TextAnchor.MiddleLeft, Dim);
            nearFar = Label("Near far", live.transform, Top, new Vector2(-58, -66), new Vector2(80, 24), 17, TextAnchor.MiddleLeft, Bone);
            roadFar = Label("Road far", live.transform, Top, new Vector2(92, -66), new Vector2(180, 24), 17, TextAnchor.MiddleRight, Gold);
            arrow = Box("Way", fight.transform, Top, new Vector2(4, -78), new Vector2(17, 17), Gold, arrowShape);
            arrow.rectTransform.pivot = Middle;
            arrow.enabled = false;
        }

        /// A few times in a second. Words are only made anew when a number has changed.
        void ShowWay()
        {
            var king = King.Instance;
            var cart = Cart.Instance;
            var path = RoyalPath.Instance;
            bool cartCounts = cart != null && !Campaign.AtCastle && !Ambushes.KingAway, aboard = cart != null && cart.Seated && cartCounts;
            string name = king == null || eye == null ? "" : aboard ? "On the carriage" : cartCounts ? "Carriage" : "The king";
            sought = name.Length == 0 || aboard ? null : cartCounts ? cart.transform : king.transform;
            if (name != nearShown) { nearShown = nearName.text = name; nearMetres = -1; if (sought == null) nearFar.text = ""; }
            if (sought != null)
            {
                int far = Mathf.RoundToInt(cartCounts ? Cart.Gap(eye.position) : Walker.Flat(sought.position - eye.position).magnitude);
                if (far > 30) far = Mathf.RoundToInt(far * 0.2f) * 5; // nobody needs to see every step then
                far = Mathf.Min(far, steps.Length - 1);
                if (far != nearMetres) { nearMetres = far; nearFar.text = steps[far] ??= far + " m"; }
            }

            string place = !Campaign.Travels || king == null || path == null || cart == null ? "" : Game.Homeward ? "Castle" : PlaceNames[(int)Campaign.Goal];
            int left = place.Length == 0 ? 0 : Mathf.Max(0, cart.LastStop - king.PathIndex) * 2;
            left = left >= 1000 ? (left + 50) / 100 * 100 : (left + 5) / 10 * 10;
            if (place == roadName && left == roadMetres) return;
            roadName = place;
            roadMetres = left;
            roadFar.text = place.Length == 0 ? "" : left >= 1000 ? place + "  " + (left * 0.001f).ToString("0.0", CultureInfo.InvariantCulture) + " km" : place + "  " + left + " m";
        }

        /// Up means straight ahead. It is only there when the carriage is far away or out of sight.
        void TurnArrow()
        {
            bool on = false;
            if (sought != null && eye != null)
            {
                float turn = Vector3.SignedAngle(Walker.Flat(eye.forward), Walker.Flat(sought.position - eye.position), Vector3.up);
                on = nearMetres > InSight || nearMetres > 2 && Mathf.Abs(turn) > 45;
                if (on && Mathf.Abs(Mathf.DeltaAngle(turn, arrowAt)) > 1.5f) { arrowAt = turn; arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -turn); }
            }
            if (arrow.enabled != on) arrow.enabled = on;
        }

        /// A slender arrow head that points up, with soft edges.
        static Sprite Arrow(int size, out Texture2D picture)
        {
            picture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Arrow", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float aside = Mathf.Abs(x - (size - 1) * 0.5f), high = y / (size - 1f);
                    float inside = Mathf.Min((1 - high) * size * 0.42f - aside, (y - 1) - Mathf.Max(0, size * 0.24f - aside * 0.6f)); // a notch at the foot
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(inside + 0.5f) * 255));
                }
            picture.SetPixels32(pixels);
            picture.Apply(false, true);
            return Sprite.Create(picture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }

        /// Puts everything away while a scene is shown, and brings it back.
        public static void Show(bool on)
        {
            if (instance == null) return;
            instance.hidden = !on;
            instance.still.enabled = instance.live.enabled = instance.fight.enabled = on;
            if (instance.list != null) instance.list.enabled = on;
            if (!on) instance.hints.enabled = false; else instance.dirty = true;
        }
        bool hidden;

        /// A few words in the middle of the screen.
        public static void Say(string words) { if (instance != null) instance.OnSaid(words); }

        void Awake()
        {
            instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            wheelShape = Disc(256, 0.43f, out wheelPicture);
            dotShape = Disc(16, 0, out dotPicture);
            ringShape = Disc(48, 0.84f, out ringPicture);
            arcShape = Disc(256, 0.965f, out arcPicture);
            titleFont = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Liberation Serif" }, 46);
            still = Layer("Still", 10);
            live = Layer("Live", 11);
            fight = Layer("Fight", 12);
            hints = Layer("Hints", 13);
            wheel = Layer("Wheel", 14);
            end = Layer("End", 20);
            var part = Screen.safeArea;
            float unit = Mathf.Sqrt(Screen.width / 1280f * Screen.height / 720f); // as the CanvasScaler counts
            left = part.xMin / unit;
            right = (Screen.width - part.xMax) / unit;
            BuildGuards();
            BuildKing();
            BuildScore();
            BuildMiddle();
            BuildHints();
            BuildFight();
            BuildWheel();
            BuildEnd();
            wokeAt = Time.unscaledTime;
            hintsUntil = Controls.Touch || Game.Homeward || Campaign.Done > 0 ? 0 : Time.unscaledTime + HintTime;
            if (Controls.Touch) Glass.Make();
        }

        float left, right; // what a round corner or a camera takes away at the sides

        void OnEnable()
        {
            Guard.Alarm += OnGuard;
            Guard.Changed += OnGuard;
            Commander.ChosenChanged += OnChosen;
            Commander.Said += OnSaid;
            Guard.StruckDown += OnDown;
            Guard.HelpedUp += OnUp;
            Guard.GivenUp += OnLost;
            Journey.Rested += OnRested;
            Journey.Ended += OnEnded;
            Journey.Revived += OnRevived;
            Renown.Earned += OnEarned;
            Renown.Rose += OnRose;
            Score.Changed += OnScore;
            dirty = true;
        }

        void Start()
        {
            // Journey has already decided where this try begins.
            if (Journey.Began > 0) hintsUntil = 0;
            cover.color = Journey.Began > 0 ? Color.black : None;
            OnSaid(!Campaign.Travels ? "The king is at home" : Journey.Began > 0 ? "On the road again" : Game.Homeward ? "Bring the king home" : Campaign.Now.Task);
        }

        void OnDisable()
        {
            Guard.Alarm -= OnGuard;
            Guard.Changed -= OnGuard;
            Commander.ChosenChanged -= OnChosen;
            Commander.Said -= OnSaid;
            Guard.StruckDown -= OnDown;
            Guard.HelpedUp -= OnUp;
            Guard.GivenUp -= OnLost;
            Journey.Rested -= OnRested;
            Journey.Ended -= OnEnded;
            Journey.Revived -= OnRevived;
            Renown.Earned -= OnEarned;
            Renown.Rose -= OnRose;
            Score.Changed -= OnScore;
        }

        void OnDestroy()
        {
            Destroy(wheelShape); Destroy(dotShape); Destroy(ringShape); Destroy(arcShape);
            Destroy(wheelPicture); Destroy(dotPicture); Destroy(ringPicture); Destroy(arcPicture);
            Destroy(titleFont);
            Destroy(arrowShape); Destroy(arrowPicture);
        }

        void OnGuard(Guard guard) => dirty = true;
        void OnChosen() { dirty = true; wheelShown = false; } // an open wheel shows its receivers anew

        void OnDown(Guard guard) { dirty = true; OnSaid(guard.Title + " has fallen"); }
        void OnUp(Guard guard) { dirty = true; OnSaid(guard.Title + " stands again"); }
        void OnLost(Guard guard) { dirty = true; OnSaid(guard.Title + " is lost"); }
        /// Deeds in quick succession add up on the screen.
        void OnEarned(int points, string why)
        {
            float now = Time.unscaledTime;
            deedPoints = now < deedUntil - 0.8f ? deedPoints + points : points;
            deed.text = why + "  +" + deedPoints + (Renown.Streak > 1 ? "\n" + Renown.Streak + " in a row" : "");
            deedUntil = now + 2.6f;
            rankUntil = now + 5;
            rank.text = Renown.Title;
        }

        void OnRose(int to)
        {
            OnSaid("The men call you " + Renown.Title + " now. You strike harder.");
            rankAt = -1;
            Sounds.Play(Noise.Horn, 0.35f);
        }

        void OnRested() => OnSaid("Resting place reached. Everyone regains his strength.");

        void OnSaid(string words)
        {
            said.text = words;
            saidUntil = Time.unscaledTime + SaidTime + words.Length * 0.02f;
        }

        // ---- Keeping it up to date

        void Update()
        {
            float now = Time.unscaledTime;
            ShowEnd(now);
            if (endedAt >= 0) return;
            if (hidden) { if (hintsUntil > 0) hintsUntil += Time.unscaledDeltaTime; return; }
            if (dirty || now >= nextCheck)
            {
                dirty = false;
                nextCheck = now + 0.25f;
                ShowGuards();
                ShowKing();
                ShowWay();
                FindNearest();
            }
            ShowFight(now);
            TurnArrow();
            ShowArms(now);
            ShowScore(now);

            var commander = Commander.Instance;
            ShowAim(commander != null && commander.Aimed != null);
            ShowWheel(commander);

            Fade(saidFade, (saidUntil - now) / 0.6f);
            Fade(deedFade, (deedUntil - now) / 0.7f);
            Fade(rankFade, (rankUntil - now) / 1.2f);
            if (rankFade.alpha > 0) Fill(rankBar, Renown.ToNext, OwnBar, ref rankAt);
            if (!Controls.Touch && Controls.Down(Act.Help)) hintsUntil = hintsUntil > now + 1 ? now + 0.3f : now + HintTime;
            Fade(hintFade, (hintsUntil - now) / 1.5f);
            if (hints.enabled != hintFade.alpha > 0) hints.enabled = !hints.enabled;
        }

        static void Fade(CanvasGroup group, float alpha)
        {
            alpha = Mathf.Clamp01(alpha);
            if (group.alpha != alpha) group.alpha = alpha;
        }

        void ShowGuards()
        {
            if (guardPanel.activeSelf != Guard.All.Count > 0) guardPanel.SetActive(!guardPanel.activeSelf);
            var commander = Commander.Instance;
            for (int i = 0; i < Rows; i++)
            {
                var row = rows[i];
                int count = Sum(i, out var order, out string doing);
                ShowMen(i, row);
                if (row.Count != count)
                {
                    bool few = row.Count < 1, none = count == 0;
                    row.Count = count;
                    if (few || none)
                    {
                        row.Number.text = none ? "" : (i + 1).ToString();
                        row.Name.text = row.Men == 0 ? "" : Commander.NameOf((Group)i);
                        row.Name.color = none ? Dim : Bone;
                        row.Told.text = row.Now.text = "";
                        row.Doing = null;
                    }
                }
                bool chosen = count > 0 && commander != null && commander.IsChosen((Group)i);
                row.Edge.color = chosen ? Gold : None;
                row.Back.color = chosen ? new Color(Gold.r, Gold.g, Gold.b, 0.16f) : None;
                row.Number.color = chosen ? Gold : Dim;
                if (count == 0) continue;

                if (row.Doing == null || row.Order != order)
                {
                    row.Order = order;
                    row.Told.text = Orders[(int)order];
                    row.Told.color = order == Order.Attack ? Danger : Bone;
                }
                if (row.Doing != doing) row.Now.text = row.Doing = doing;
            }
            Pack();
        }

        int packed = -1;

        /// Only the groups that march tonight have a line, one below the other, and the panel is as high as they need.
        void Pack()
        {
            int used = 0;
            foreach (var row in rows) if (row.Men > 0) used++;
            if (used == packed || used == 0) return;
            packed = used;
            float high = Controls.Touch ? 23 : RowHeight;
            int line = 0;
            for (int i = 0; i < Rows; i++)
            {
                var row = rows[i];
                if (row.Men == 0) continue;
                int slot = Controls.Touch ? line : Rows - used + line; // the panel of the big screen grows from the bottom
                line++;
                float down = (i - slot) * high - row.Moved;
                if (down == 0) continue;
                row.Moved += down;
                var by = new Vector2(0, down);
                foreach (var part in new Graphic[] { row.Back, row.Edge, row.Number, row.Name, row.Told, row.Now }) part.rectTransform.anchoredPosition += by;
                foreach (var pip in row.Pips) pip.rectTransform.anchoredPosition += by;
                row.First += by;
            }
            var size = ((RectTransform)guardPanel.transform).sizeDelta;
            ((RectTransform)guardPanel.transform).sizeDelta = new Vector2(size.x, used * high + (Controls.Touch ? 10 : 12));
        }

        /// A dot for every man: pale while he is well, redder the worse he is hurt, a ring when he has fallen, a trace when he is lost.
        void ShowMen(int group, Row row)
        {
            int man = 0;
            foreach (var guard in Guard.All)
                if (man < MostMen && (int)Commander.GroupOf(guard.Duty) == group)
                    Pip(row.Pips[man++], dotShape, row.Men > 8 ? 5 : row.Men > 5 ? 6 : 9, guard.Life == null || guard.Life.Share > 0.85f ? Bone : Color.Lerp(Danger, Gold, guard.Life.Share * 1.3f - 0.3f));
            foreach (var guard in Guard.Fallen)
                if (man < MostMen && (int)Commander.GroupOf(guard.Duty) == group) Pip(row.Pips[man++], ringShape, row.Men > 8 ? 6 : row.Men > 5 ? 7 : 10, Danger);
            if (man > row.Men)
            {
                row.Men = man;
                if (row.First == Vector2.zero) row.First = row.Pips[0].rectTransform.anchoredPosition;
                int lines = man > 8 ? 2 : 1, across = (man + lines - 1) / lines; // many men stand in two lines
                float step = Mathf.Min(Controls.Touch ? 12 : 11, 57f / across);
                for (int i = 0; i < MostMen; i++) row.Pips[i].rectTransform.anchoredPosition = row.First + new Vector2(i % across * step, lines == 1 ? 0 : i < across ? 4 : -4);
            }
            for (; man < MostMen; man++) Pip(row.Pips[man], dotShape, 5, man < row.Men ? new Color(1, 1, 1, 0.16f) : None);
        }

        static void Pip(Image pip, Sprite shape, float size, Color colour)
        {
            if (pip.sprite != shape) pip.sprite = shape;
            if (pip.color != colour) pip.color = colour;
            if (pip.rectTransform.sizeDelta.x != size) pip.rectTransform.sizeDelta = new Vector2(size, size);
        }

        /// What most of a group are told and do. Returns how many they are.
        static int Sum(int group, out Order order, out string doing)
        {
            for (int o = 0; o < tally.Length; o++) tally[o] = 0;
            int count = 0, most = 0;
            foreach (var guard in Guard.All)
            {
                if ((int)Commander.GroupOf(guard.Duty) != group) continue;
                count++;
                tally[(int)guard.Order]++;
            }
            order = Order.ProtectKing;
            for (int o = 0; o < tally.Length; o++) if (tally[o] > most) { most = tally[o]; order = (Order)o; }
            doing = "";
            most = 0;
            foreach (var guard in Guard.All)
            {
                if ((int)Commander.GroupOf(guard.Duty) != group || guard.Order != order) continue;
                int same = 0;
                foreach (var other in Guard.All) if ((int)Commander.GroupOf(other.Duty) == group && other.Order == order && other.Doing == guard.Doing) same++;
                if (same > most) { most = same; doing = guard.Doing ?? ""; }
            }
            return count;
        }

        void ShowKing()
        {
            var king = King.Instance;
            if (kingPanel.activeSelf != (king != null)) kingPanel.SetActive(king != null);
            if (kingText.enabled != (king != null)) kingText.enabled = king != null;
            ShowWarning(king);
            if (king == null) return;
            string doing = king.Doing;
            if (kingDoing == null || king.State != kingState || kingDoing != doing)
            {
                kingState = king.State;
                kingDoing = doing ?? "";
                kingText.text = "The king:  " + (kingDoing.Length > 0 ? kingDoing : kingState.ToString());
                kingText.color = kingState == KingState.Afraid ? Danger : kingState == KingState.Waiting ? Gold : Bone;
            }
            if (this.king == null) king.TryGetComponent(out this.king);
            if (this.king != null) Fill(kingLife, this.king.Share, KingBar, ref lifeAt);
            if (Cart.Instance != null) Fill(cartLife, Cart.Instance.Whole, KingBar, ref wallsAt);
        }

        static void Fill(Image bar, float share, float width, ref float shown)
        {
            if (Mathf.Abs(share - shown) < 0.002f) return;
            shown = share;
            bar.rectTransform.sizeDelta = new Vector2(width * share, bar.rectTransform.sizeDelta.y);
        }

        void FindNearest()
        {
            if (eye == null) { nearest = null; return; }
            var unseen = Creature.FromAside(eye, out pressing); // who comes at him from where he does not look goes before who is only near
            nearest = unseen != null ? unseen.Threat : Threat.Nearest(eye.position, DangerReach, true);
        }
        bool pressing; // it is about to strike

        /// His own health while it matters, where the nearest enemy is when he cannot see it, and the fallen guard beside him.
        void ShowFight(float now)
        {
            if (eye == null && Camera.main != null) eye = Camera.main.transform;
            var commander = Commander.Instance;
            if (own == null && commander != null) commander.TryGetComponent(out own);
            if (own != null)
            {
                if (own.Share < 0.995f || Guard.Alarmed) ownUntil = now + 2.5f;
                Fill(ownLife, own.Share, OwnBar, ref ownAt);
            }
            Fade(ownFade, ownUntil - now);

            float turn = 0;
            if (nearest != null && nearest.Alive && !nearest.Hidden && eye != null)
                turn = Vector3.SignedAngle(Walker.Flat(eye.forward), Walker.Flat(nearest.Position - eye.position), Vector3.up);
            Fade(arcFade, Mathf.MoveTowards(arcFade.alpha, Mathf.Abs(turn) > 38 ? pressing ? 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 14) : 0.5f : 0, Time.unscaledDeltaTime * (pressing ? 9 : 4)));
            if (turn != 0) arc.rectTransform.localRotation = Quaternion.Euler(0, 0, 14 - turn);

            string ask = Prompts.Words;
            float share = Prompts.Share;
            if (ask != null && ask != asked) helpText.text = asked = ask;
            if (ask != null && helpBar.activeSelf != share >= 0) helpBar.SetActive(share >= 0);
            Fade(helpFade, Mathf.MoveTowards(helpFade.alpha, ask != null ? 1 : 0, Time.unscaledDeltaTime * 5));
            if (share >= 0) Fill(helped, share, HelpBar, ref helpedAt);
        }

        /// Bow or gun and what is left for it. Hidden while he carries the sword.
        void ShowArms(float now)
        {
            var a = Arsenal.Instance;
            if (a == null) return;
            int left = a.Weapon == Weapon.Bow ? a.Arrows : a.Weapon == Weapon.Gun ? a.Loaded < 1 ? -10 - a.Shots : a.Shots : 0;
            if (a.Weapon != armsOf || left != armsLeft)
            {
                armsOf = a.Weapon;
                armsLeft = left;
                if (a.Weapon == Weapon.Sword) armsUntil = now + 0.6f;
                else
                {
                    armsUntil = float.MaxValue;
                    arms.text = a.Weapon == Weapon.Bow ? "Bow    " + a.Arrows + (a.Arrows == 1 ? " arrow" : " arrows") : left <= -10 && a.Shots > 0 ? "Gun    loading" : "Gun    " + a.Shots + (a.Shots == 1 ? " shot" : " shots");
                    arms.color = (a.Weapon == Weapon.Bow ? a.Arrows : a.Shots) < 3 ? Danger : Bone;
                }
            }
            Fade(armsFade, (armsUntil - now) / 0.5f);
            if (a.Weapon != Weapon.Sword) Fill(more, a.Weapon == Weapon.Bow ? a.NextArrow : a.NextShot, MoreBar, ref moreAt);
        }

        void OnEnded(Outcome how)
        {
            endedAt = Time.unscaledTime;
            if (list != null) list.enabled = false;
            still.enabled = live.enabled = fight.enabled = hints.enabled = wheel.enabled = false;
            var journey = Journey.Instance;
            var king = King.Instance;
            if (how == Outcome.Won)
            {
                int men = 0;
                foreach (var row in rows) men += row.Men;
                endTitle.text = "The king has reached his throne";
                endReason.text = Guard.All.Count == men ? "All of his guards came home with him." : Guard.All.Count + " of " + men + " guards came home with him.";
                endReason.text += "   " + Renown.Title + ", score " + Score.Points + (Score.Points >= Score.Best ? ", your best." : ". Your best: " + Score.Best + ".");
                endReason.text += "\n+" + Journey.Pay + " coins" + (Journey.PayLost == 0 ? " for a mission without losses." : ". " + Journey.PayLost + (Journey.PayLost == 1 ? " man" : " men") + " stayed behind, with everybody it would have been " + Purse.PayFor(0) + ".") + "   You have " + Purse.Coins + " coins.";
                Sounds.Play(Noise.Coins, 0.6f);
                endKey.text = Controls.Touch ? "Tap: the next evening in the castle" : "Enter:  the next evening in the castle      Esc:  to the menu";
                return;
            }
            bool stolen = Journey.Abducted, kings = stolen || journey.Victim != null && journey.Victim.Who == Who.King;
            endTitle.text = stolen ? "The king has been carried off" : kings ? "The king is dead" : "You have fallen";
            float left = king != null && RoyalPath.Instance != null ? (RoyalPath.Instance.Count - king.PathIndex) * 0.002f : 0;
            endReason.text = (stolen ? "The robbers have him, " : kings ? "He died " : "The king is left without his commander, ") + (!Campaign.Travels ? "in his own castle." : left.ToString("0.0", CultureInfo.InvariantCulture) + (Game.Homeward ? " km from his throne." : " km from " + Campaign.Now.Place + "."));
            endReason.text += "   " + Renown.Title + ", score " + Score.Points + ".";
            endKey.text = ""; // the buttons of RevivalScreen stand there
        }

        /// The dead one lives: the dark lifts, and everything is on the screen again.
        void OnRevived()
        {
            endedAt = -1;
            wokeAt = Time.unscaledTime;
            end.enabled = false;
            endFade.alpha = 0;
            cover.color = new Color(0, 0, 0, 0);
            if (list != null) list.enabled = true;
            still.enabled = live.enabled = fight.enabled = hints.enabled = true;
        }

        /// The picture darkens slowly, then the words. A new try comes out of the dark the same way.
        void ShowEnd(float now)
        {
            if (endedAt < 0)
            {
                if (!end.enabled) return;
                float dark = Journey.Began > 0 ? Mathf.Clamp01(1.5f - (now - wokeAt)) : 0;
                cover.color = new Color(0, 0, 0, dark);
                if (dark <= 0) end.enabled = false;
                return;
            }
            end.enabled = true;
            bool leaving = Journey.Instance != null && Journey.Instance.Leaving;
            bool won = Journey.Instance != null && Journey.Instance.Outcome == Outcome.Won; // then the throne may still be seen
            float past = now - endedAt - (won ? 1.5f : 0), goal = leaving ? 1 : (won ? 0.6f : 0.84f) * Mathf.SmoothStep(0, 1, (past - 0.6f) / 2.4f);
            if (cover.color.a < goal || !leaving) cover.color = new Color(0.008f, 0.01f, 0.014f, leaving ? Mathf.MoveTowards(cover.color.a, 1, Time.unscaledDeltaTime * 2) : goal);
            Fade(endFade, leaving ? endFade.alpha - Time.unscaledDeltaTime * 3 : (past - 1.4f) / 1.4f);
        }

        void ShowWarning(King king)
        {
            bool on = Guard.Alarmed;
            if (on && !warning.enabled)
            {
                bool ahead = king == null || Vector3.Dot(Guard.DangerPlace - king.Position, king.Heading) > 0, scout = Guard.Spotter != null && Guard.Spotter.Duty == Duty.Scout;
                warning.text = ahead ? scout ? "Scouts see danger ahead" : "Danger ahead" : scout ? "Scouts see danger behind us" : "Danger behind us";
            }
            if (warning.enabled != on) warning.enabled = on;
        }

        void ShowAim(bool enemy)
        {
            if (enemy == aiming) return;
            aiming = enemy;
            dot.color = enemy ? Danger : new Color(Bone.r, Bone.g, Bone.b, 0.6f);
            ring.enabled = enemy;
        }

        void ShowWheel(Commander commander)
        {
            bool open = commander != null && commander.WheelOpen;
            if (open != wheelShown)
            {
                wheelShown = wheel.enabled = open;
                if (open) wheelWho.text = commander.Receivers("\n");
                if (open && Controls.Touch) ShowChips(commander);
                if (list != null) list.enabled = !open; // the group buttons take its place
            }
            if (!open || commander.Picked == picked) return;
            if (picked >= 0) entries[(int)picked].color = Bone;
            picked = commander.Picked;
            wedge.enabled = picked >= 0;
            if (picked < 0) return;
            entries[(int)picked].color = Gold;
            wedge.rectTransform.localRotation = Quaternion.Euler(0, 0, 22.5f - 45 * (int)picked);
        }

        // ---- Building it

        static readonly Vector2 BottomLeft = Vector2.zero, TopRight = Vector2.one, Bottom = new Vector2(0.5f, 0), Top = new Vector2(0.5f, 1), Middle = new Vector2(0.5f, 0.5f), Left = new Vector2(0, 0.5f);

        void BuildGuards()
        {
            if (Controls.Touch) { BuildGuardsSmall(); return; }
            guardPanel = Box("Guards", still.transform, BottomLeft, new Vector2(16, 16), new Vector2(434, Rows * RowHeight + 12), Night).gameObject;
            for (int i = 0; i < Rows; i++)
            {
                var row = rows[i] = new Row();
                float up = 22 + (Rows - 1 - i) * RowHeight;
                row.Back = Box("Chosen", live.transform, BottomLeft, new Vector2(20, up), new Vector2(426, RowHeight - 1), None);
                row.Edge = Box("Edge", live.transform, BottomLeft, new Vector2(18, up), new Vector2(3, RowHeight - 1), None);
                row.Number = Label("Number", live.transform, BottomLeft, new Vector2(29, up), new Vector2(18, RowHeight), 15, TextAnchor.MiddleLeft, Dim);
                row.Name = Label("Name", live.transform, BottomLeft, new Vector2(50, up), new Vector2(110, RowHeight), 15, TextAnchor.MiddleLeft, Bone);
                for (int man = 0; man < MostMen; man++)
                {
                    row.Pips[man] = Box("Man", live.transform, BottomLeft, new Vector2(161 + man * 11, up + 12), new Vector2(9, 9), None, dotShape);
                    row.Pips[man].rectTransform.pivot = Middle;
                }
                row.Told = Label("Order", live.transform, BottomLeft, new Vector2(218, up), new Vector2(110, RowHeight), 15, TextAnchor.MiddleLeft, Bone);
                row.Now = Label("Doing", live.transform, BottomLeft, new Vector2(326, up), new Vector2(116, RowHeight), 14, TextAnchor.MiddleLeft, Dim);
            }
        }

        /// On a phone only names and dots, in the upper corner, away from the thumbs.
        void BuildGuardsSmall()
        {
            list = Layer("List", 11);
            const float high = 23;
            var corner = new Vector2(0, 1);
            float from = left + 12;
            guardPanel = Box("Guards", list.transform, corner, new Vector2(from, -10), new Vector2(196, Rows * high + 10), Night).gameObject;
            for (int i = 0; i < Rows; i++)
            {
                var row = rows[i] = new Row();
                float down = -15 - i * high;
                row.Back = Box("Chosen", list.transform, corner, new Vector2(from + 3, down), new Vector2(190, high - 1), None);
                row.Edge = Box("Edge", list.transform, corner, new Vector2(from + 1, down), new Vector2(3, high - 1), None);
                row.Number = Label("Number", list.transform, corner, new Vector2(from, down), Vector2.zero, 1, TextAnchor.MiddleLeft, None);
                row.Name = Label("Name", list.transform, corner, new Vector2(from + 12, down), new Vector2(110, high), 15, TextAnchor.MiddleLeft, Bone);
                for (int man = 0; man < MostMen; man++)
                {
                    row.Pips[man] = Box("Man", list.transform, corner, new Vector2(from + 128 + man * 12, down - high / 2), new Vector2(9, 9), None, dotShape);
                    row.Pips[man].rectTransform.pivot = Middle;
                }
                row.Told = Label("Order", list.transform, corner, Vector2.zero, Vector2.zero, 1, TextAnchor.MiddleLeft, None);
                row.Now = Label("Doing", list.transform, corner, Vector2.zero, Vector2.zero, 1, TextAnchor.MiddleLeft, None);
                row.Number.enabled = row.Told.enabled = row.Now.enabled = false;
            }
        }

        // The groups as big buttons beside the open wheel, for fingers.
        readonly Image[] chips = new Image[Rows];
        readonly Text[] chipNames = new Text[Rows];

        void BuildChips()
        {
            for (int i = 0; i < Rows; i++)
            {
                chips[i] = Box("Group", wheel.transform, Left, new Vector2(left + 40, 190 - i * 76), new Vector2(230, 66), Night);
                chipNames[i] = Label("Name", chips[i].transform, Middle, Vector2.zero, new Vector2(220, 60), 20, TextAnchor.MiddleCenter, Bone);
                chipNames[i].text = Commander.NameOf((Group)i);
            }
            Label("Whom", wheel.transform, Left, new Vector2(left + 40, 250), new Vector2(230, 30), 17, TextAnchor.MiddleCenter, Dim).text = "Who? None means all.";
        }

        void ShowChips(Commander commander)
        {
            for (int i = 0; i < Rows; i++)
            {
                bool chosen = commander.IsChosen((Group)i);
                chips[i].color = chosen ? new Color(Gold.r, Gold.g, Gold.b, 0.4f) : new Color(0.02f, 0.03f, 0.045f, 0.8f);
                chipNames[i].color = rows[i].Count > 0 ? Bone : Dim;
            }
        }

        /// Which group's button lies there, or -1. pixel: from the lower left corner of the screen.
        public static int GroupAt(Vector2 pixel)
        {
            if (instance == null || instance.chips[0] == null || !instance.wheel.enabled) return -1;
            for (int i = 0; i < Rows; i++) if (RectTransformUtility.RectangleContainsScreenPoint(instance.chips[i].rectTransform, pixel)) return i;
            return -1;
        }

        void BuildKing()
        {
            var panel = Box("King", still.transform, Top, new Vector2(0, -12), new Vector2(392, 82), Night);
            kingPanel = panel.gameObject;
            BuildWay();
            kingText = Label("King", live.transform, Top, new Vector2(0, -14), new Vector2(380, 24), 16, TextAnchor.MiddleCenter, Bone);
            kingLife = Bar("King", -40, Blood);
            cartLife = Bar("Cabin", -52, new Color(0.6f, 0.68f, 0.78f));
            warning = Label("Warning", live.transform, Top, new Vector2(0, -95), new Vector2(380, 24), 16, TextAnchor.MiddleCenter, Danger);
            warning.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            warning.enabled = false;

            Image Bar(string name, float up, Color colour)
            {
                const float left = -142;
                Label(name, panel.transform, Top, new Vector2(left - 24, up + 19), new Vector2(36, 16), 11, TextAnchor.MiddleLeft, Dim).text = name;
                var back = Box(name + " Back", panel.transform, Top, new Vector2(left, up + 12), new Vector2(KingBar, 3), new Color(1, 1, 1, 0.14f));
                var front = Box(name, live.transform, Top, new Vector2(left, up), new Vector2(0, 3), colour);
                back.rectTransform.pivot = front.rectTransform.pivot = new Vector2(0, 1);
                return front;
            }
        }

        void BuildFight()
        {
            var mine = Box("Commander", fight.transform, Bottom, new Vector2(0, 22), new Vector2(OwnBar + 24, 32), Night);
            ownFade = mine.gameObject.AddComponent<CanvasGroup>();
            Label("Name", mine.transform, Top, new Vector2(0, -3), new Vector2(OwnBar, 16), 12, TextAnchor.MiddleCenter, Dim).text = "Commander";
            ownLife = Track(mine.transform, new Vector2(0, -23), OwnBar, Blood);

            var lift = Box("Help", fight.transform, Bottom, new Vector2(0, 202), new Vector2(470, 46), new Color(Night.r, Night.g, Night.b, 0.78f));
            helpFade = lift.gameObject.AddComponent<CanvasGroup>();
            helpText = Label("Words", lift.transform, Top, new Vector2(0, -6), new Vector2(460, 24), 17, TextAnchor.MiddleCenter, Gold);
            helpBar = new GameObject("Bar", typeof(RectTransform));
            var place = (RectTransform)helpBar.transform;
            place.SetParent(lift.transform, false);
            place.anchorMin = place.anchorMax = place.pivot = Top;
            place.anchoredPosition = Vector2.zero;
            place.sizeDelta = Vector2.zero;
            helped = Track(place, new Vector2(0, -36), HelpBar, Gold);

            var box = Box("Arms", fight.transform, new Vector2(1, 0), new Vector2(-16 - right, 16), new Vector2(150, 30), Night);
            armsFade = box.gameObject.AddComponent<CanvasGroup>();
            arms = Label("Left", box.transform, Middle, Vector2.zero, new Vector2(140, 28), 16, TextAnchor.MiddleCenter, Bone);
            more = Track(box.transform, new Vector2(0, -25), MoreBar, Gold);

            arc = Box("Danger", fight.transform, Middle, Vector2.zero, new Vector2(500, 500), Danger, arcShape);
            arc.type = Image.Type.Filled;
            arc.fillMethod = Image.FillMethod.Radial360;
            arc.fillOrigin = (int)Image.Origin360.Top;
            arc.fillAmount = 28f / 360;
            arcFade = arc.gameObject.AddComponent<CanvasGroup>();
            ownFade.alpha = helpFade.alpha = arcFade.alpha = armsFade.alpha = 0;
        }

        /// A thin empty bar at the top middle of its parent, and what fills it from the left.
        static Image Track(Transform parent, Vector2 at, float width, Color colour)
        {
            Box("Back", parent, Top, at, new Vector2(width, 3), new Color(1, 1, 1, 0.16f));
            var front = Box("Fill", parent, Top, at - new Vector2(width / 2, 0), new Vector2(0, 3), colour);
            front.rectTransform.pivot = new Vector2(0, 1);
            return front;
        }

        void BuildEnd()
        {
            cover = Box("Dark", end.transform, Middle, Vector2.zero, Vector2.zero, None);
            cover.rectTransform.anchorMin = Vector2.zero;
            cover.rectTransform.anchorMax = Vector2.one;
            var words = new GameObject("Words").AddComponent<RectTransform>();
            words.SetParent(end.transform, false);
            endFade = words.gameObject.AddComponent<CanvasGroup>();
            endFade.alpha = 0;
            endTitle = Label("Title", words, Middle, new Vector2(0, 46), new Vector2(1000, 60), 46, TextAnchor.MiddleCenter, Bone);
            if (titleFont != null) endTitle.font = titleFont;
            Box("Line", words, Middle, new Vector2(0, 4), new Vector2(90, 1), new Color(Gold.r, Gold.g, Gold.b, 0.7f));
            endReason = Label("Reason", words, Middle, new Vector2(0, -28), new Vector2(1000, 30), 19, TextAnchor.MiddleCenter, Dim);
            endKey = Label("Key", words, Middle, new Vector2(0, -104), new Vector2(1000, 30), 17, TextAnchor.MiddleCenter, Gold);
        }

        void BuildMiddle()
        {
            dot = Box("Dot", live.transform, Middle, Vector2.zero, new Vector2(5, 5), new Color(Bone.r, Bone.g, Bone.b, 0.6f), dotShape);
            ring = Box("Ring", live.transform, Middle, Vector2.zero, new Vector2(26, 26), Danger, ringShape);
            ring.enabled = false;
            said = Label("Said", live.transform, Bottom, new Vector2(0, 168), new Vector2(600, 28), 17, TextAnchor.MiddleCenter, Bone);
            said.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            saidFade = said.gameObject.AddComponent<CanvasGroup>();
            saidFade.alpha = 0;
            // Deeds beside the middle, rank at the bottom.
            deed = Label("Deed", live.transform, Middle, new Vector2(250, -40), new Vector2(300, 50), 18, TextAnchor.MiddleLeft, Gold);
            deed.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            deedFade = deed.gameObject.AddComponent<CanvasGroup>();
            var honour = Box("Renown", live.transform, Bottom, new Vector2(0, 58), new Vector2(OwnBar + 24, 32), Night);
            rankFade = honour.gameObject.AddComponent<CanvasGroup>();
            rank = Label("Rank", honour.transform, Top, new Vector2(0, -3), new Vector2(OwnBar + 20, 16), 12, TextAnchor.MiddleCenter, Gold);
            rankBar = Track(honour.transform, new Vector2(0, -23), OwnBar, Gold);
            deedFade.alpha = rankFade.alpha = 0;
        }

        void BuildHints()
        {
            var panel = Box("Keys", hints.transform, TopRight, new Vector2(-16, -96), new Vector2(326, 374), Night); // the commander's sword is in the lower corner
            hintFade = panel.gameObject.AddComponent<CanvasGroup>();
            Label("Key", panel.transform, Left, new Vector2(14, 0), new Vector2(90, 362), 14, TextAnchor.MiddleLeft, Gold).text =
                "Left mouse\nRight mouse\nWheel, V\nCtrl or R\nE\nE\n1 - 6\nT\nQ\nF\nG\nH\nX\nB\nF1";
            Label("Meaning", panel.transform, Left, new Vector2(104, 0), new Vector2(216, 362), 14, TextAnchor.MiddleLeft, Bone).text =
                "strike / hold to draw the bow / fire\nblock / aim\nsword, bow, gun\ncrouch: creep up on enemies\nhold: healing potion for a fallen guard\nclimb onto the carriage, drive it\nchoose a group\nall guards\nhold: order wheel\nattack / hold, where I look\nprotect the king\nfollow me\nking: wait / walk on\npotions\nshow or hide these keys";
            foreach (var text in panel.GetComponentsInChildren<Text>()) text.lineSpacing = 1.45f;
        }

        void BuildWheel()
        {
            Box("Wheel", wheel.transform, Middle, Vector2.zero, new Vector2(460, 460), new Color(0.02f, 0.03f, 0.045f, 0.8f), wheelShape);
            wedge = Box("Picked", wheel.transform, Middle, Vector2.zero, new Vector2(460, 460), new Color(Gold.r, Gold.g, Gold.b, 0.2f), wheelShape);
            wedge.type = Image.Type.Filled;
            wedge.fillMethod = Image.FillMethod.Radial360;
            wedge.fillOrigin = (int)Image.Origin360.Top;
            wedge.fillClockwise = true;
            wedge.fillAmount = 1f / Commander.Picks;
            wedge.enabled = false;
            for (int i = 0; i < entries.Length; i++)
            {
                float angle = i * Mathf.PI * 2 / entries.Length;
                entries[i] = Label("Entry", wheel.transform, Middle, new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * 164, new Vector2(110, 50), 17, TextAnchor.MiddleCenter, Bone);
                entries[i].text = Entries[i];
            }
            wheelWho = Label("Who", wheel.transform, Middle, new Vector2(0, -30), new Vector2(150, 64), 15, TextAnchor.MiddleCenter, Bone);
            wheelWho.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            if (Controls.Touch) { BuildChips(); wheelWho.enabled = false; }
            wheel.enabled = false;
        }

        Canvas Layer(string name, int order)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(transform, false);
            var canvas = layer.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = layer.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        static T Place<T>(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size) where T : Graphic
        {
            var part = new GameObject(name).AddComponent<T>();
            part.raycastTarget = false;
            var box = part.rectTransform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = box.pivot = corner;
            box.anchoredPosition = at;
            box.sizeDelta = size;
            return part;
        }

        static Image Box(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size, Color colour, Sprite shape = null)
        {
            var image = Place<Image>(name, parent, corner, at, size);
            image.sprite = shape;
            image.color = colour;
            return image;
        }

        Text Label(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size, int height, TextAnchor align, Color colour)
        {
            var text = Place<Text>(name, parent, corner, at, size);
            text.font = font;
            text.fontSize = height;
            text.alignment = align;
            text.color = colour;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// A white disc with soft edges, or a ring when hole (share of the radius) is above zero.
        static Sprite Disc(int size, float hole, out Texture2D picture)
        {
            picture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Disc", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float middle = (size - 1) * 0.5f, outer = size * 0.5f - 1;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = Mathf.Sqrt((x - middle) * (x - middle) + (y - middle) * (y - middle));
                    float cover = Mathf.Clamp01(outer - r + 0.5f) * (hole > 0 ? Mathf.Clamp01(r - outer * hole + 0.5f) : 1);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(cover * 255));
                }
            picture.SetPixels32(pixels);
            picture.Apply(false, true);
            return Sprite.Create(picture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }
    }
}
