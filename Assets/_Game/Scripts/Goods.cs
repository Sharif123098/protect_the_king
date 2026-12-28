using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    enum Shelf { Blades, Bows, Guns, Paint, Walls, Lamps, Torches, Coats }

    /// One thing that the shop sells. What it can do or how it looks are only numbers here; Sword, Arsenal, Cart, CarriedLight and Paints use them.
    sealed class Goods
    {
        public Shelf Shelf;
        public string Id, Name, Words;
        public int Price;
        /// Its place on the shelf, which is also the number of its mesh in WareModels.
        public int Number;

        // Weapons. Might: how hard it strikes. Haste: how quickly it strikes, is drawn or loaded. Reach: metres more.
        public float Might = 1, Haste = 1, Reach;
        /// How often an enemy reels under it, 0 to 1. Balls: how many leave the barrel at once. Shots: how often it fires before it has to be loaded. Spread: how far the balls scatter.
        public float Reels, Spread;
        public int Balls = 1, Shots = 1;
        public Color? Streak;

        /// Colours. Main and Second: cloth or lacquer and what trims it. Glow: of a light.
        public Color Main, Second, Glow;
        /// Every light another colour.
        public bool Mixed;

        static Color C(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        internal static readonly string[] ShelfNames = { "Blades", "Bows", "Guns", "Carriage", "Armour", "Lamps", "Torches", "Uniforms" };

        internal static readonly Goods[] All =
        {
            new Goods { Shelf = Shelf.Blades, Id = "sword", Name = "Captain's sword", Words = "It has never let you down." },
            new Goods { Shelf = Shelf.Blades, Id = "sabre", Name = "Moor sabre", Words = "Light and curved: strikes much faster, each blow a little weaker.", Price = 90, Might = 0.86f, Haste = 1.38f },
            new Goods { Shelf = Shelf.Blades, Id = "axe", Name = "Headsman's axe", Words = "Slow, but few get up after it.", Price = 160, Might = 1.65f, Haste = 0.8f, Streak = new Color(1, 0.5f, 0.35f) },
            new Goods { Shelf = Shelf.Blades, Id = "hammer", Name = "Thunder hammer", Words = "Whoever it hits reels and loses his own blow.", Price = 230, Might = 1.35f, Haste = 0.84f, Reels = 0.8f, Streak = new Color(1, 0.85f, 0.45f) },
            new Goods { Shelf = Shelf.Blades, Id = "moon", Name = "Moonblade", Words = "Forged from a fallen star. Long, quick and hard.", Price = 420, Might = 1.45f, Haste = 1.15f, Reach = 0.3f, Streak = new Color(0.45f, 0.8f, 1) },

            new Goods { Shelf = Shelf.Bows, Id = "yew", Name = "Yew bow", Words = "Plain wood that shoots straight." },
            new Goods { Shelf = Shelf.Bows, Id = "hunter", Name = "Hunter's bow", Words = "Short: it is drawn in half the time.", Price = 80, Might = 0.9f, Haste = 1.9f },
            new Goods { Shelf = Shelf.Bows, Id = "twin", Name = "Twin bow", Words = "Sends off two arrows at once.", Price = 210, Might = 0.8f, Haste = 1.05f, Balls = 2, Spread = 0.03f },
            new Goods { Shelf = Shelf.Bows, Id = "dragon", Name = "Dragon horn bow", Words = "Hard to draw. Its arrows strike like bolts.", Price = 340, Might = 1.9f, Haste = 0.85f, Reels = 0.5f },

            new Goods { Shelf = Shelf.Guns, Id = "musket", Name = "Long gun", Words = "One heavy ball, then load again." },
            new Goods { Shelf = Shelf.Guns, Id = "blunder", Name = "Blunderbuss", Words = "Seven balls at once. Terrible from near, useless from far.", Price = 140, Might = 0.27f, Haste = 1.15f, Balls = 7, Spread = 0.075f },
            new Goods { Shelf = Shelf.Guns, Id = "double", Name = "Double gun", Words = "Two barrels: two shots before you load.", Price = 260, Might = 0.9f, Haste = 0.85f, Shots = 2 },
            new Goods { Shelf = Shelf.Guns, Id = "storm", Name = "Storm rifle", Words = "The strongest gun of the kingdom, and it throws its victim back.", Price = 440, Might = 1.75f, Haste = 1.1f, Reels = 1 },

            new Goods { Shelf = Shelf.Paint, Id = "red", Name = "Royal red", Words = "Red lacquer and gold, as always.", Main = C(0x6E1420), Second = C(0xC9973A) },
            new Goods { Shelf = Shelf.Paint, Id = "blue", Name = "Midnight blue", Words = "Blue as the hour before dawn, trimmed with silver.", Price = 60, Main = C(0x1B3A74), Second = C(0xB9C3CF) },
            new Goods { Shelf = Shelf.Paint, Id = "green", Name = "Forest green", Words = "The colour of the king's hunters.", Price = 60, Main = C(0x1E5230), Second = C(0xC9973A) },
            new Goods { Shelf = Shelf.Paint, Id = "black", Name = "Raven black", Words = "Black lacquer, silver edges.", Price = 110, Main = C(0x1D1E24), Second = C(0xC4CAD2) },
            new Goods { Shelf = Shelf.Paint, Id = "violet", Name = "Emperor's violet", Words = "A dye that only emperors could pay for.", Price = 150, Main = C(0x552A7E), Second = C(0xE0B04A) },
            new Goods { Shelf = Shelf.Paint, Id = "ivory", Name = "Ivory and gold", Words = "For weddings and for victories.", Price = 240, Main = C(0xD8CDB4), Second = C(0xE3AE3C) },

            new Goods { Shelf = Shelf.Walls, Id = "oak", Name = "Oak walls", Words = "Good wood. It holds for a while." },
            new Goods { Shelf = Shelf.Walls, Id = "bands", Name = "Iron bands", Words = "The cabin holds half as much again.", Price = 130, Might = 1.5f },
            new Goods { Shelf = Shelf.Walls, Id = "plates", Name = "Steel plates", Words = "The cabin holds more than twice as much.", Price = 300, Might = 2.2f },

            new Goods { Shelf = Shelf.Lamps, Id = "oil", Name = "Oil lamps", Words = "Warm yellow light.", Glow = new Color(1, 0.7f, 0.4f) },
            new Goods { Shelf = Shelf.Lamps, Id = "lampmoon", Name = "Moon lamps", Words = "Clear white light that shows more.", Price = 50, Glow = new Color(0.8f, 0.9f, 1) },
            new Goods { Shelf = Shelf.Lamps, Id = "lampgreen", Name = "Marsh lamps", Words = "Green as the light over the moor.", Price = 50, Glow = new Color(0.42f, 1, 0.45f) },
            new Goods { Shelf = Shelf.Lamps, Id = "lampblue", Name = "Sapphire lamps", Words = "Deep blue glass from the south.", Price = 70, Glow = new Color(0.35f, 0.6f, 1) },
            new Goods { Shelf = Shelf.Lamps, Id = "lamprose", Name = "Rose lamps", Words = "The queen chose them.", Price = 70, Glow = new Color(1, 0.42f, 0.62f) },

            new Goods { Shelf = Shelf.Torches, Id = "pitch", Name = "Pitch torches", Words = "Honest fire.", Glow = new Color(1, 0.53f, 0.2f) },
            new Goods { Shelf = Shelf.Torches, Id = "star", Name = "Star fire", Words = "White sparks from the alchemist.", Price = 60, Glow = new Color(0.86f, 0.92f, 1) },
            new Goods { Shelf = Shelf.Torches, Id = "witch", Name = "Witch fire", Words = "Burns blue and cold.", Price = 60, Glow = new Color(0.25f, 0.62f, 1) },
            new Goods { Shelf = Shelf.Torches, Id = "copper", Name = "Copper fire", Words = "Green flames.", Price = 60, Glow = new Color(0.3f, 1, 0.42f) },
            new Goods { Shelf = Shelf.Torches, Id = "dragon2", Name = "Dragon fire", Words = "Red as embers.", Price = 80, Glow = new Color(1, 0.2f, 0.12f) },
            new Goods { Shelf = Shelf.Torches, Id = "amethyst", Name = "Violet fire", Words = "Nobody knows what is in it.", Price = 80, Glow = new Color(0.72f, 0.35f, 1) },
            new Goods { Shelf = Shelf.Torches, Id = "feast", Name = "Festival fire", Words = "Every torchbearer carries another colour.", Price = 180, Glow = new Color(1, 0.53f, 0.2f), Mixed = true },

            new Goods { Shelf = Shelf.Coats, Id = "coatblue", Name = "The king's blue", Words = "As they have always worn it.", Main = C(0x2B4C8C) },
            new Goods { Shelf = Shelf.Coats, Id = "coatgreen", Name = "Hunters' green", Words = "Cloth of the royal foresters.", Price = 70, Main = C(0x2F6B3A) },
            new Goods { Shelf = Shelf.Coats, Id = "coatred", Name = "Guards' scarlet", Words = "One sees them coming.", Price = 70, Main = C(0xA3222B) },
            new Goods { Shelf = Shelf.Coats, Id = "coatblack", Name = "Night watch", Words = "Black, for those who are not afraid of the dark.", Price = 120, Main = C(0x25272F) },
            new Goods { Shelf = Shelf.Coats, Id = "coatwhite", Name = "White order", Words = "They wash them every single morning.", Price = 160, Main = C(0xC9C5BA) },
            new Goods { Shelf = Shelf.Coats, Id = "coatviolet", Name = "Emperor's guard", Words = "Violet cloth, worth a small village.", Price = 200, Main = C(0x5D3390) },
        };

        static readonly Dictionary<string, Goods> byId = new Dictionary<string, Goods>();
        static readonly Goods[] firsts = new Goods[ShelfNames.Length];

        static Goods()
        {
            var many = new int[ShelfNames.Length];
            foreach (var ware in All)
            {
                byId[ware.Id] = ware;
                if (many[(int)ware.Shelf] == 0) firsts[(int)ware.Shelf] = ware;
                ware.Number = many[(int)ware.Shelf]++;
            }
        }

        internal static Goods First(Shelf shelf) => firsts[(int)shelf];
        internal static UnityEngine.Mesh Shaped(Goods ware) => WareModels.MeshOf(ware);
        internal static Goods Find(string id) => id != null && byId.TryGetValue(id, out var ware) ? ware : null;
    }
}
