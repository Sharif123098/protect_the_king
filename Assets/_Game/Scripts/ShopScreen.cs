using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The shop: shelves on the left, their goods beside them, coins above, and below a film for more of them. In the menu one sees the carriage wear what is bought.
    /// It lies over the menu or over the pause, and time does not matter to it.
    sealed class ShopScreen : MonoBehaviour
    {
        internal static ShopScreen Now { get; private set; }
        /// The frame in which it was closed: its key means nothing to others then.
        internal static int Left { get; private set; } = -1;

        const int Supplies = 0, CellWide = 192, CellHigh = 96, Across = 4, Down = 10;
        const float Wide = 812, High = 690, TabWide = 158, RowHigh = 72, RowGap = 6, Bar = 12;
        /// The tabs on the left. Everything about the carriage lies under one of them, and there one chooses the part of it. 0: supplies, otherwise a shelf and one more.
        static readonly (string name, Crest sign, int[] shelves)[] groups =
        {
            ("Supplies", Crest.Flask, new[] { 0 }), ("Blades", Crest.Crown, On(Shelf.Blades)), ("Bows", Crest.Aim, On(Shelf.Bows)), ("Guns", Crest.Horn, On(Shelf.Guns)),
            ("Carriage", Crest.Wheel, On(Shelf.Wheels, Shelf.Springs, Shelf.Hubs, Shelf.Front, Shelf.Roof, Shelf.Aboard, Shelf.Walls, Shelf.Paint, Shelf.Pull)), ("Lamps", Crest.Moon, On(Shelf.Lamps)), ("Torches", Crest.Picture, On(Shelf.Torches)), ("Uniforms", Crest.Banner, On(Shelf.Coats))
        };
        static int[] On(params Shelf[] shelves) => Array.ConvertAll(shelves, s => (int)s + 1);

        /// One thing on the shelf that is open.
        sealed class Line { public Goods Ware; public Brew Brew; public Image Back; public Text Name; public MenuButton Button; public ScoreTable Scores; public int State = -1; }

        static int shelf = 1; // the one that was open last
        Action closed;
        RectTransform goods;
        readonly MenuButton[] tabs = new MenuButton[groups.Length], parts = new MenuButton[9];
        readonly List<Line> lines = new List<Line>();
        readonly List<Score10> scores = new List<Score10>(), worn = new List<Score10>();
        ScrollRect list;
        RectTransform window;
        Text coins, note;
        RenderTexture pictures;
        Material paint;
        bool inWorld;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Now = null; Left = -1; shelf = 1; }

        internal static void Open(Action closed)
        {
            if (Now != null) return;
            Now = new GameObject("Shop").AddComponent<ShopScreen>();
            Now.closed = closed;
            Now.Build();
        }

        void Build()
        {
            inWorld = King.Instance != null;
            if (inWorld) { Choices.Open = true; Choices.Count = 0; } // whoever reads fingers leaves them to this screen
            if (EventSystem.current == null || !EventSystem.current.isActiveAndEnabled) MenuKit.Events(transform);
            Films.Prepare();
            MenuKit.Layer("Shop Screen", 70, transform, out var root);
            var dark = MenuKit.Sheet("Dark", root.parent, new Color(0.008f, 0.01f, 0.014f, inWorld ? 0.85f : 0.12f));
            dark.raycastTarget = true; // nothing behind it can be touched
            dark.transform.SetAsFirstSibling();
            Vector2 topLeft = new Vector2(0, 1), topRight = Vector2.one, middleLeft = new Vector2(0, 0.5f);
            var board = MenuKit.Board("Board", root, inWorld ? Vector2.one * 0.5f : middleLeft, inWorld ? Vector2.zero : new Vector2(28, 0), new Vector2(Wide, High)).transform;
            MenuKit.Label("Title", board, topLeft, new Vector2(22, -10), new Vector2(360, 52), 36, TextAnchor.MiddleLeft, MenuKit.Bone, "The Quartermaster", true);
            MenuKit.Box("Coin", board, topRight, new Vector2(-190, -18), new Vector2(36, 36), MenuKit.Gold, MenuArt.Of(Crest.Coin));
            coins = MenuKit.Label("Coins", board, topRight, new Vector2(-22, -10), new Vector2(160, 52), 32, TextAnchor.MiddleLeft, MenuKit.Gold, "", true);
            for (int i = 0; i < tabs.Length; i++)
            {
                int which = i;
                tabs[i] = MenuKit.Button(groups[i].name, board, topLeft, new Vector2(14, -70 - i * 66), new Vector2(TabWide, 58), 19, () => Turn(groups[which].shelves[0])).Dress(Worth.Small, groups[i].sign);
            }
            float from = 14 + TabWide + 12, room = Wide - from - 14, part = (room - 24) / 5;
            for (int i = 0; i < parts.Length; i++)
            {
                int which = groups[4].shelves[i];
                parts[i] = MenuKit.Button(Goods.ShelfNames[which - 1], board, topLeft, new Vector2(from + i % 5 * (part + 6), -70 - i / 5 * 60), new Vector2(part, 54), 16, () => Turn(which), TextAnchor.MiddleCenter).Dress(Worth.Small);
            }
            Shelves(board, from, room);
            Vector2 low = Vector2.zero, lowRight = new Vector2(1, 0);
            FilmButton.Make(board, low, new Vector2(14, 12), new Vector2(330, 60), 21, "WATCH AD: +" + Purse.PerFilm + " COINS", "", "+" + Purse.PerFilm + " coins", Earned);
            note = MenuKit.Label("Note", board, low, new Vector2(358, 12), new Vector2(270, 60), 16, TextAnchor.MiddleLeft, MenuKit.Dim, "", false, true);
            MenuKit.Button("Back", board, lowRight, new Vector2(-14, 12), new Vector2(150, 60), 22, Close, TextAnchor.MiddleCenter).Dress(Worth.Usual, Crest.Door);
            Say("");
            Paint();
            Purse.Changed += Refresh;
            Turn(shelf);
        }

        void OnDestroy()
        {
            Purse.Changed -= Refresh;
            if (pictures != null) { pictures.Release(); Destroy(pictures); }
            if (paint != null) Destroy(paint);
            if (Now != this) return;
            Now = null;
            if (inWorld) Choices.Open = false;
        }

        void Update()
        {
            if (pictures != null && !pictures.IsCreated()) Paint(); // a phone forgets them while another app is in front
            if (!Films.Asking && Controls.Down(Act.Cancel)) Close();
            Follow();
        }

        internal void Close()
        {
            if (Films.Asking) return;
            Left = Time.frameCount;
            Now = null;
            if (inWorld) Choices.Open = false;
            Destroy(gameObject);
            closed?.Invoke();
        }

        void Say(string words) => note.text = words.Length > 0 ? words : "Every mission pays " + Purse.LeastPay + " to " + Purse.MostPay + " coins: the more men come home, the more." + (Purse.Tribute > 0 ? " +" + Purse.Tribute + " for its fine looks." : "");

        void Earned(bool earned)
        {
            if (!earned) return;
            Sounds.Play(Noise.Coins, 0.7f);
            Purse.Earn(Purse.PerFilm);
            Say("+" + Purse.PerFilm + " coins. Thank you!");
        }

        internal void Turn(int to)
        {
            shelf = Mathf.Clamp(to, 0, Goods.ShelfNames.Length);
            Say("");
            Fill();
            if (!Controls.Touch) tabs[Group].Select();
        }

        // ---- The goods

        static int Group => Mathf.Max(0, Array.FindIndex(groups, g => Array.IndexOf(g.shelves, shelf) >= 0));

        /// The window in which they stand. What does not fit is reached with a finger, the wheel or the keys.
        void Shelves(Transform board, float from, float room)
        {
            Vector2 topLeft = new Vector2(0, 1), topRight = Vector2.one;
            var box = MenuKit.Box("Shelves", board, topLeft, new Vector2(from, -70), new Vector2(room, 540), new Color(0, 0, 0, 0.01f));
            box.raycastTarget = true; // the gaps can be dragged, too
            box.gameObject.AddComponent<RectMask2D>();
            window = box.rectTransform;
            goods = new GameObject("Goods", typeof(RectTransform)).GetComponent<RectTransform>();
            goods.SetParent(window, false);
            goods.anchorMin = goods.anchorMax = goods.pivot = topLeft;
            var track = MenuKit.Box("Bar", window, topRight, Vector2.zero, new Vector2(Bar - 4, 0), new Color(1, 1, 1, 0.08f));
            track.rectTransform.anchorMin = new Vector2(1, 0);
            var handle = MenuKit.Box("Handle", track.transform, Vector2.zero, Vector2.zero, Vector2.zero, MenuKit.Gold);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle.rectTransform;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            list = window.gameObject.AddComponent<ScrollRect>();
            list.viewport = window;
            list.content = goods;
            list.horizontal = false;
            list.elasticity = 0.08f;
            list.decelerationRate = 0.1f;
            list.scrollSensitivity = 45;
            list.verticalScrollbar = bar;
            list.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        /// With keys: what is chosen comes into sight.
        GameObject followed;
        void Follow()
        {
            var now = Controls.Touch || EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
            if (now == followed) return;
            followed = now;
            if (now == null) return;
            foreach (var line in lines)
            {
                if (line.Button == null || line.Button.gameObject != now) continue;
                var row = line.Back.rectTransform;
                float top = -row.anchoredPosition.y, seen = window.rect.height;
                goods.anchoredPosition = new Vector2(0, Mathf.Clamp(goods.anchoredPosition.y, Mathf.Max(0, top + row.sizeDelta.y - seen), top));
            }
        }

        /// Another shelf: all of it anew.
        void Fill()
        {
            int group = Group;
            for (int i = 0; i < tabs.Length; i++) { tabs[i].Usual = i == group ? MenuKit.Gold : MenuKit.Bone; tabs[i].Small = i != group; tabs[i].Paint(); }
            bool carriage = groups[group].shelves.Length > 1;
            for (int i = 0; i < parts.Length; i++) { bool here = groups[4].shelves[i] == shelf; parts[i].gameObject.SetActive(carriage); parts[i].Usual = here ? MenuKit.Gold : MenuKit.Bone; parts[i].Small = !here; parts[i].Paint(); }
            window.anchoredPosition = new Vector2(window.anchoredPosition.x, carriage ? -194 : -70);
            window.sizeDelta = new Vector2(window.sizeDelta.x, carriage ? 416 : 540);
            for (int i = goods.childCount - 1; i >= 0; i--) { var old = goods.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
            lines.Clear();
            list.velocity = Vector2.zero;
            goods.anchoredPosition = Vector2.zero;
            goods.sizeDelta = new Vector2(window.sizeDelta.x - Bar, 0);
            float y = 0;
            if (shelf == Supplies) for (int i = 0; i < Brews.Kinds; i++) Show(Row(null, ref y, (Brew)i), Cell((Brew)i));
            else foreach (var ware in Goods.All) if ((int)ware.Shelf == shelf - 1) Picture(Row(ware, ref y), ware);
            goods.sizeDelta = new Vector2(goods.sizeDelta.x, y - RowGap);
            Refresh();
        }

        static void Picture(Transform picture, Goods ware)
        {
            var middle = Vector2.one * 0.5f;
            if (ware.Shelf == Shelf.Paint || ware.Shelf == Shelf.Coats)
            {
                bool lacquer = ware.Shelf == Shelf.Paint;
                MenuKit.Box("Main", picture, middle, new Vector2(0, lacquer ? 3 : 0), new Vector2(78, lacquer ? 40 : 46), ware.Main * 1.25f + new Color(0, 0, 0, 1));
                if (lacquer) MenuKit.Box("Second", picture, middle, new Vector2(0, -20), new Vector2(78, 7), ware.Second);
            }
            else if (ware.Shelf == Shelf.Walls) MenuKit.Box("Sign", picture, middle, Vector2.zero, Vector2.one * 46, ware.Number == 0 ? new Color(0.62f, 0.42f, 0.25f) : ware.Number == 1 ? new Color(0.55f, 0.58f, 0.62f) : new Color(0.85f, 0.9f, 0.97f), MenuArt.Of(Crest.Shield));
            else if (ware.Mixed) for (int i = 0; i < 4; i++) Glow(picture, new Vector2(-33 + i * 22, 0), 34, Paints.Feast(i));
            else if (ware.Shelf == Shelf.Lamps || ware.Shelf == Shelf.Torches) Glow(picture, Vector2.zero, 58, ware.Glow);
            else if (Drawn(ware)) Now.Show(picture, Cell(ware));
            else MenuKit.Box("Sign", picture, middle, Vector2.zero, Vector2.one * 46, ware.Shelf == Shelf.Roof ? MenuKit.Gold : new Color(0.4f, 0.42f, 0.46f), MenuArt.Of(ware.Shelf == Shelf.Roof ? Crest.Crown : ware.Shelf == Shelf.Front ? Crest.Moon : ware.Shelf == Shelf.Aboard ? Crest.Door : Crest.Wheel));
        }

        /// Prices, scores and what is in use. Nothing is built anew but a button that says something else.
        void Refresh()
        {
            coins.text = Purse.Coins.ToString();
            foreach (var line in lines)
            {
                var ware = line.Ware;
                if (ware == null) line.Name.text = Brews.Of(line.Brew).Name + "  (" + Purse.Stock(line.Brew) + ")";
                bool owned = ware != null && Purse.Owns(ware), used = ware != null && Purse.Worn(ware.Shelf) == ware;
                int price = ware == null ? Purse.PotionPrice : ware.Price, state = used ? 0 : owned ? 1 : Purse.Coins >= price ? 2 : 3;
                if (ware != null)
                {
                    Scores.Of(ware, scores);
                    if (!used) Scores.Of(Purse.Worn(ware.Shelf), worn);
                    line.Scores.Set(scores, used ? null : worn);
                }
                if (state == line.State) continue;
                line.State = state;
                line.Back.color = used ? new Color(0.3f, 0.23f, 0.11f, 0.75f) : new Color(1, 1, 1, 0.045f);
                line.Name.color = used ? MenuKit.Gold : MenuKit.Bone;
                bool chosen = false;
                if (line.Button != null)
                {
                    chosen = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == line.Button.gameObject;
                    line.Button.gameObject.SetActive(false);
                    Destroy(line.Button.gameObject);
                }
                line.Button = MenuKit.Button(used ? "In use" : owned ? "Use" : price.ToString(), line.Back.transform, Vector2.one, new Vector2(-6, -8), new Vector2(122, 56), 21, () => Press(ware, line.Brew), TextAnchor.MiddleCenter);
                line.Button.Dress(Worth.Usual, used ? Crest.Tick : owned ? Crest.None : Crest.Coin);
                if (state == 2) { line.Button.Golden = true; line.Button.Paint(); }
                if (used) line.Button.Allow(false);
                else if (chosen && !Controls.Touch) line.Button.Select();
            }
        }

        static string WordsOf(Brew brew) => Brews.Of(brew).Words + (Brews.Of(brew).Lasts > 0 ? " Works for " + Brews.Of(brew).Lasts + " seconds." : "");

        /// ware: null for a potion. Gives the place for its picture.
        Transform Row(Goods ware, ref float y, Brew brew = Brew.Healing)
        {
            var topLeft = new Vector2(0, 1);
            float wide = goods.sizeDelta.x, room = wide - 136 - 134;
            if (ware != null) Scores.Of(ware, scores); else scores.Clear();
            float high = RowHigh + (scores.Count + 1) / 2 * ScoreTable.Line + (scores.Count > 0 ? 6 : 0);
            var line = new Line { Ware = ware, Brew = brew, Back = MenuKit.Box("Row", goods, topLeft, new Vector2(0, -y), new Vector2(wide, high), Color.clear) };
            var row = line.Back.transform;
            y += high + RowGap;
            var picture = MenuKit.Box("Picture", row, topLeft, new Vector2(6, -6), new Vector2(120, 60), new Color(0.03f, 0.04f, 0.06f, 0.9f)).transform;
            line.Name = MenuKit.Label("Name", row, topLeft, new Vector2(136, -5), new Vector2(room, 24), 20, TextAnchor.MiddleLeft, MenuKit.Bone, ware == null ? "" : ware.Name, true);
            MenuKit.Label("Words", row, topLeft, new Vector2(136, -30), new Vector2(room, 40), 16, TextAnchor.UpperLeft, new Color(0.78f, 0.79f, 0.81f), ware == null ? WordsOf(brew) : ware.Tribute > 0 ? ware.Words + " +" + ware.Tribute + (ware.Tribute == 1 ? " coin" : " coins") + " after every mission." : ware.Words, false, true);
            if (ware != null) line.Scores = ScoreTable.Make(row, new Vector2(12, -RowHigh), wide - 20, 2, scores.Count, outOf: true);
            lines.Add(line);
            return picture;
        }

        static void Glow(Transform on, Vector2 at, float size, Color colour)
        {
            MenuKit.Box("Glow", on, Vector2.one * 0.5f, at, Vector2.one * size, new Color(colour.r, colour.g, colour.b, 0.35f), Light);
            MenuKit.Box("Flame", on, Vector2.one * 0.5f, at, Vector2.one * (size * 0.55f), Color.Lerp(colour, Color.white, 0.25f), Light);
        }

        static Sprite light_;
        static Sprite Light { get { if (light_ == null) light_ = MenuKit.Paint(48, 48, (x, y) => { float k = Mathf.Clamp01(1.15f - Mathf.Sqrt(x * x + y * y) * 1.15f); return k * k * (3 - 2 * k); }); return light_; } }

        void Press(Goods ware, Brew brew)
        {
            if (ware == null) Fetch(brew);
            else if (Purse.Owns(ware)) { Purse.Wear(ware); Say(ware.Name + Use(ware)); }
            else if (Purse.Buy(ware)) { Sounds.Play(Noise.Coins, 0.7f); Say(ware.Name + (Later(ware) ? Use(ware) : " is yours.")); }
            else Missing(ware.Price);
        }

        /// Nobody changes horses in the middle of the forest.
        static bool Later(Goods ware) => ware.Shelf == Shelf.Pull && Cart.Instance != null && !Campaign.AtCastle;
        static string Use(Goods ware) => Later(ware) ? ": ready for you at the castle." : ": in use now.";

        void Fetch(Brew brew)
        {
            if (Purse.Buy(brew)) { Sounds.Play(Noise.Coins, 0.7f); Say(Brews.Of(brew).Name + ": you carry " + Purse.Stock(brew) + " now."); }
            else Missing(Purse.PotionPrice);
        }

        void Missing(int price) => Say(price > Purse.Coins ? "You need " + (price - Purse.Coins) + " more coins. An ad brings " + Purse.PerFilm + "." : "You cannot carry more.");

        // ---- Their pictures: everything that has a shape is drawn once into one small sheet

        static bool Drawn(Goods ware) => ware.Shelf <= Shelf.Guns || ware.Shelf >= Shelf.Wheels && Goods.Shaped(ware) != null;

        static int Cell(Brew brew) => Across * Down - 1 - (int)brew;
        static int Cell(Goods ware)
        {
            int before = 0;
            foreach (var one in Goods.All) { if (one == ware) return before; if (Drawn(one)) before++; }
            return 0;
        }

        void Show(Transform on, int cell)
        {
            var part = new GameObject("Drawn", typeof(RectTransform)).AddComponent<RawImage>();
            part.raycastTarget = false;
            part.rectTransform.SetParent(on, false);
            part.rectTransform.anchorMin = Vector2.zero; part.rectTransform.anchorMax = Vector2.one;
            part.rectTransform.offsetMin = part.rectTransform.offsetMax = Vector2.zero;
            part.texture = pictures;
            part.uvRect = new Rect(cell % Across / (float)Across, cell / Across / (float)Down, 1f / Across, 1f / Down);
        }

        void Paint()
        {
            var models = WareModels.Now;
            if (models == null) return;
            if (pictures == null) pictures = new RenderTexture(CellWide * Across, CellHigh * Down, 16, RenderTextureFormat.ARGB32) { name = "Shop Pictures", antiAliasing = 4 };
            pictures.Create();
            if (paint == null) paint = new Material(models.hand);
            var draw = new CommandBuffer { name = "Shop Pictures" };
            draw.SetRenderTarget(pictures);
            draw.ClearRenderTarget(true, true, Color.clear);
            foreach (var ware in Goods.All) if (Drawn(ware)) Draw(Cell(ware), Goods.Shaped(ware), ware.Shelf >= Shelf.Wheels ? Turned(ware) : ware.Shelf == Shelf.Blades ? Quaternion.LookRotation(new Vector3(0.97f, 0.22f, 0), new Vector3(-0.22f, 0.97f, 0)) : ware.Shelf == Shelf.Bows ? Quaternion.LookRotation(Vector3.up, Vector3.right) : Quaternion.LookRotation(new Vector3(0.98f, 0.17f, 0), Vector3.up), ware.Shelf >= Shelf.Wheels ? CartShape.Look(ware.Shelf, Goods.Shaped(ware)) : (Bounds?)null);
            for (int i = 0; i < Brews.Kinds; i++) Draw(Cell((Brew)i), WareShape.Flask((Brew)i), Quaternion.Euler(-9, 25, 0));
            Graphics.ExecuteCommandBuffer(draw);
            draw.Release();

            void Draw(int cell, Mesh mesh, Quaternion turn, Bounds? part = null)
            {
                if (mesh == null) return;
                var look = part ?? mesh.bounds;
                Vector3 size = look.extents, x = turn * new Vector3(size.x, 0, 0), y = turn * new Vector3(0, size.y, 0), z = turn * new Vector3(0, 0, size.z);
                float deep = Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z) + 0.05f, wide = Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), high = Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), half = Mathf.Max(high, wide * CellHigh / CellWide) * 1.08f;
                draw.SetViewport(new Rect(cell % Across * CellWide, cell / Across * CellHigh, CellWide, CellHigh));
                draw.SetViewProjectionMatrices(Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.Translate(new Vector3(0, 0, 5)), Matrix4x4.Ortho(-half * 2, half * 2, -half, half, Mathf.Max(0.1f, 5 - deep), 5 + deep));
                draw.DrawMesh(mesh, Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-look.center), paint, 0, 1);
            }
        }

        /// From where one sees best what it is.
        static Quaternion Turned(Goods ware)
        {
            switch (ware.Shelf)
            {
                case Shelf.Wheels: case Shelf.Hubs: return Quaternion.Euler(-14, 0, 0) * Quaternion.Euler(0, ware.Shelf == Shelf.Hubs ? 48 : 62, 0);
                case Shelf.Pull: return ware.Number == 0 ? Quaternion.Euler(0, 0, 0) : Quaternion.Euler(-10, 0, 0) * Quaternion.Euler(0, 62, 0);
                case Shelf.Roof: return ware.Bolt > 0 ? Quaternion.Euler(-42, 0, 0) * Quaternion.Euler(0, 68, 0) : Quaternion.Euler(0, 165, 0);
                case Shelf.Aboard: return ware.Rings ? Quaternion.Euler(-8, 160, 0) : Quaternion.Euler(-14, 0, 0) * Quaternion.Euler(0, 68, 0);
                default: return Quaternion.Euler(-10, 0, 0) * Quaternion.Euler(0, 120, 0);
            }
        }
    }
}
