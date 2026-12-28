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

        const int Supplies = 0, CellWide = 192, CellHigh = 96, Across = 4, Down = 4;
        const float Wide = 812, High = 690, TabWide = 158, RowHigh = 70, RowGap = 6;
        static readonly Crest[] signs = { Crest.Flask, Crest.Crown, Crest.Aim, Crest.Horn, Crest.Wheel, Crest.Shield, Crest.Moon, Crest.Picture, Crest.Banner };

        static int shelf = 1; // the one that was open last
        Action closed;
        RectTransform goods;
        readonly MenuButton[] tabs = new MenuButton[Goods.ShelfNames.Length + 1];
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
                tabs[i] = MenuKit.Button(i == Supplies ? "Supplies" : Goods.ShelfNames[i - 1], board, topLeft, new Vector2(14, -70 - i * 60), new Vector2(TabWide, 54), 19, () => Turn(which)).Dress(Worth.Small, signs[i]);
            }
            goods = new GameObject("Goods", typeof(RectTransform)).GetComponent<RectTransform>();
            goods.SetParent(board, false);
            goods.anchorMin = goods.anchorMax = goods.pivot = topLeft;
            goods.anchoredPosition = new Vector2(14 + TabWide + 12, -70);
            goods.sizeDelta = new Vector2(Wide - TabWide - 40, 540);
            Vector2 low = Vector2.zero, lowRight = new Vector2(1, 0);
            FilmButton.Make(board, low, new Vector2(14, 12), new Vector2(330, 60), 21, "WATCH AD: +" + Purse.PerFilm + " COINS", "", "+" + Purse.PerFilm + " coins", Earned);
            note = MenuKit.Label("Note", board, low, new Vector2(358, 12), new Vector2(270, 60), 16, TextAnchor.MiddleLeft, MenuKit.Dim, "", false, true);
            MenuKit.Button("Back", board, lowRight, new Vector2(-14, 12), new Vector2(150, 60), 22, Close, TextAnchor.MiddleCenter).Dress(Worth.Usual, Crest.Door);
            Say("");
            Paint();
            Purse.Changed += Fill;
            Turn(shelf);
        }

        void OnDestroy()
        {
            Purse.Changed -= Fill;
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

        void Say(string words) => note.text = words.Length > 0 ? words : "Every mission pays " + Purse.LeastPay + " to " + Purse.MostPay + " coins: the more men come home, the more.";

        void Earned(bool earned)
        {
            if (!earned) return;
            Sounds.Play(Noise.Coins, 0.7f);
            Purse.Earn(Purse.PerFilm);
            Say("+" + Purse.PerFilm + " coins. Thank you!");
        }

        internal void Turn(int to)
        {
            shelf = Mathf.Clamp(to, 0, tabs.Length - 1);
            Say("");
            Fill();
            if (!Controls.Touch) tabs[shelf].Select();
        }

        // ---- The goods

        void Fill()
        {
            coins.text = Purse.Coins.ToString();
            for (int i = 0; i < tabs.Length; i++) { tabs[i].Usual = i == shelf ? MenuKit.Gold : MenuKit.Bone; tabs[i].Small = i != shelf; tabs[i].Paint(); }
            for (int i = goods.childCount - 1; i >= 0; i--) { var old = goods.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
            if (shelf == Supplies)
            {
                Row(0, "Healing potion", "Hold it to the lips of a fallen man, and he stands up as good as new. You carry " + Purse.Potions + ".", out var picture, Purse.PotionPrice, false, false, BuyPotion);
                Show(picture, Cell(null));
                return;
            }
            int row = 0;
            foreach (var ware in Goods.All)
            {
                if ((int)ware.Shelf != shelf - 1) continue;
                var mine = ware;
                bool owned = Purse.Owns(ware), worn = Purse.Worn(ware.Shelf) == ware;
                Row(row++, ware.Name, ware.Words, out var picture, ware.Price, owned, worn, () => Press(mine));
                if (ware.Shelf <= Shelf.Guns) Show(picture, Cell(ware));
                else if (ware.Shelf == Shelf.Paint || ware.Shelf == Shelf.Coats)
                {
                    var middle = Vector2.one * 0.5f;
                    bool lacquer = ware.Shelf == Shelf.Paint;
                    MenuKit.Box("Main", picture, middle, new Vector2(0, lacquer ? 3 : 0), new Vector2(78, lacquer ? 40 : 46), ware.Main * 1.25f + new Color(0, 0, 0, 1));
                    if (lacquer) MenuKit.Box("Second", picture, middle, new Vector2(0, -20), new Vector2(78, 7), ware.Second);
                }
                else if (ware.Shelf == Shelf.Walls) MenuKit.Box("Sign", picture, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 46, ware.Number == 0 ? new Color(0.62f, 0.42f, 0.25f) : ware.Number == 1 ? new Color(0.55f, 0.58f, 0.62f) : new Color(0.85f, 0.9f, 0.97f), MenuArt.Of(Crest.Shield));
                else if (ware.Mixed) for (int i = 0; i < 4; i++) Glow(picture, new Vector2(-33 + i * 22, 0), 34, Paints.Feast(i));
                else Glow(picture, Vector2.zero, 58, ware.Glow);
            }
        }

        static void Glow(Transform on, Vector2 at, float size, Color colour)
        {
            MenuKit.Box("Glow", on, Vector2.one * 0.5f, at, Vector2.one * size, new Color(colour.r, colour.g, colour.b, 0.35f), Light);
            MenuKit.Box("Flame", on, Vector2.one * 0.5f, at, Vector2.one * (size * 0.55f), Color.Lerp(colour, Color.white, 0.25f), Light);
        }

        static Sprite light_;
        static Sprite Light { get { if (light_ == null) light_ = MenuKit.Paint(48, 48, (x, y) => { float k = Mathf.Clamp01(1.15f - Mathf.Sqrt(x * x + y * y) * 1.15f); return k * k * (3 - 2 * k); }); return light_; } }

        void Row(int place, string name, string words, out Transform picture, int price, bool owned, bool worn, Action press)
        {
            Vector2 topLeft = new Vector2(0, 1), left = new Vector2(0, 0.5f), right = new Vector2(1, 0.5f);
            float wide = goods.sizeDelta.x;
            var row = MenuKit.Box("Row", goods, topLeft, new Vector2(0, -place * (RowHigh + RowGap)), new Vector2(wide, RowHigh), worn ? new Color(0.3f, 0.23f, 0.11f, 0.75f) : new Color(1, 1, 1, 0.045f)).transform;
            picture = MenuKit.Box("Picture", row, left, new Vector2(6, 0), new Vector2(120, 60), new Color(0.03f, 0.04f, 0.06f, 0.9f)).transform;
            float room = wide - 136 - 134;
            MenuKit.Label("Name", row, topLeft, new Vector2(136, -5), new Vector2(room, 24), 19, TextAnchor.MiddleLeft, worn ? MenuKit.Gold : MenuKit.Bone, name, true);
            MenuKit.Label("Words", row, topLeft, new Vector2(136, -30), new Vector2(room, 38), 15, TextAnchor.UpperLeft, new Color(0.74f, 0.75f, 0.77f), words, false, true);
            var button = MenuKit.Button(worn ? "In use" : owned ? "Use" : price.ToString(), row, right, new Vector2(-6, 0), new Vector2(122, 54), 21, press, TextAnchor.MiddleCenter);
            button.Dress(Worth.Usual, worn ? Crest.Tick : owned ? Crest.None : Crest.Coin);
            if (!owned && Purse.Coins >= price) { button.Golden = true; button.Paint(); }
            if (worn) button.Allow(false);
        }

        void Press(Goods ware)
        {
            if (Purse.Owns(ware)) { Purse.Wear(ware); Say(ware.Name + ": in use now."); }
            else if (Purse.Buy(ware)) { Sounds.Play(Noise.Coins, 0.7f); Say(ware.Name + " is yours."); }
            else Missing(ware.Price);
        }

        void BuyPotion()
        {
            if (Purse.BuyPotion()) { Sounds.Play(Noise.Coins, 0.7f); Say("You carry " + Purse.Potions + " healing potions now."); }
            else Missing(Purse.PotionPrice);
        }

        void Missing(int price) => Say(price > Purse.Coins ? "You need " + (price - Purse.Coins) + " more coins. An ad brings " + Purse.PerFilm + "." : "You cannot carry more.");

        // ---- Their pictures: every weapon is drawn once into one small sheet

        static int Cell(Goods ware)
        {
            if (ware == null) return Across * Down - 1;
            int before = 0;
            foreach (var one in Goods.All) { if (one == ware) return before; if (one.Shelf <= Shelf.Guns) before++; }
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
            if (paint == null) { paint = new Material(models.hand); paint.SetFloat("_Trace", 0.95f); }
            var draw = new CommandBuffer { name = "Shop Pictures" };
            draw.SetRenderTarget(pictures);
            draw.ClearRenderTarget(true, true, Color.clear);
            foreach (var ware in Goods.All) if (ware.Shelf <= Shelf.Guns) Draw(Cell(ware), Goods.Shaped(ware), ware.Shelf == Shelf.Blades ? Quaternion.LookRotation(new Vector3(0.97f, 0.22f, 0), new Vector3(-0.22f, 0.97f, 0)) : ware.Shelf == Shelf.Bows ? Quaternion.LookRotation(Vector3.up, Vector3.right) : Quaternion.LookRotation(new Vector3(0.98f, 0.17f, 0), Vector3.up));
            Draw(Cell(null), models.potion, Quaternion.identity);
            Graphics.ExecuteCommandBuffer(draw);
            draw.Release();

            void Draw(int cell, Mesh mesh, Quaternion turn)
            {
                if (mesh == null) return;
                Vector3 size = mesh.bounds.extents, x = turn * new Vector3(size.x, 0, 0), y = turn * new Vector3(0, size.y, 0), z = turn * new Vector3(0, 0, size.z);
                float wide = Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), high = Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), half = Mathf.Max(high, wide * CellHigh / CellWide) * 1.08f;
                draw.SetViewport(new Rect(cell % Across * CellWide, cell / Across * CellHigh, CellWide, CellHigh));
                draw.SetViewProjectionMatrices(Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.Translate(new Vector3(0, 0, 5)), Matrix4x4.Ortho(-half * 2, half * 2, -half, half, 0.1f, 10));
                draw.DrawMesh(mesh, Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-mesh.bounds.center), paint, 0, 0);
            }
        }
    }
}
