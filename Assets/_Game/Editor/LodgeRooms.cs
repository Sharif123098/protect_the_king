using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    using Deed = ProtectTheKing.HouseDeed;
    using Haunt = ProtectTheKing.HouseHaunt;

    /// What stands in each kind of room, and who lives there. A room is furnished from X0 to X1 and from its back B to Room.Walk; the strip before the windows stays free.
    static class LodgeRooms
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        const Role Man = Role.Villager, Woman = Role.Peasant, Smith = Role.Worker, Kid = Role.Child, Old = Role.Elder;

        public static void Furnish(Room r)
        {
            float m = r.Mid, z = r.Zc, w = r.X1 - r.X0, b = r.B;
            bool wide = r.B < 0.5f; // no stairs behind it
            switch (r.haunt)
            {
                case Haunt.Mess:
                {
                    r.ambient = new Color(0.25f, 0.18f, 0.12f);
                    r.Hearth(r.X0 + 1.3f, 2, true);
                    if (w > 9)
                    {
                        r.Meal(r.X0 + 4.6f, 1.75f, 2.9f, 0, 0.85f, null, true, (Deed.Eat, Man), (Deed.Feast, Smith), (Deed.Eat, Woman), (Deed.Bread, Man), (Deed.Merry, Woman), (Deed.Eat, Smith));
                        r.Meal(r.X1 - 1.9f, 1.8f, 2.2f, 0, 0.85f, Ink.DeepRed, true, (Deed.Merry, Man), (Deed.Eat, Smith), (Deed.Feast, Man), (Deed.Eat, Kid));
                        r.Chandelier(r.X0 + 4.6f, 1.9f, 2.7f); r.Chandelier(r.X1 - 1.9f, 1.9f, 2.6f, 1);
                    }
                    else { r.Meal(m + 0.9f, 2.4f, 2.9f, 0, 0.9f, Ink.Moss, true, (Deed.Eat, Man), (Deed.Merry, Woman), (Deed.Eat, Kid), (Deed.Feast, Smith), (Deed.Eat, Woman), (Deed.Bread, Man)); r.Chandelier(m + 0.9f, 2.4f, 2.6f); }
                    r.Who(Deed.Stroll, Woman, r.X0 + 0.5f, 5.2f, 90, 0, Held.Basket, V(r.X1 - 0.5f, 0, 5.1f));
                    r.Cloth(r.X0 + 3.4f, 3.7f, 1.1f, 1.6f, Ink.Crimson, Ink.Gold); r.Cloth(r.X1 - 1.1f, 3.6f, 1, 1.5f, Ink.DeepBlue, Ink.White); r.ShieldOn(m + 1.1f, 2.9f, Ink.Blue, Ink.White);
                    r.Barrel(r.X1 - 0.5f, 3.9f, 0.85f);
                    break;
                }
                case Haunt.Kitchen:
                {
                    r.ambient = new Color(0.27f, 0.18f, 0.11f);
                    r.Hearth(r.X0 + 1.5f, 2.3f, true, 1.9f); r.Who(Deed.Stir, Woman, r.X0 + 1.5f, b + 1.75f, 180, 0, Held.Ladle);
                    r.Shelf(m + 1.6f, b, 2, 2.3f, 0, "pots"); r.Herbs(m, r.X1 - 0.2f, z + 0.1f);
                    r.Table(m + 1.5f, z + 0.35f, 2.4f, 0.85f, 0, 0.84f); r.Loaf(m + 0.7f, 0.85f, z + 0.5f, 20); r.Fruit(m + 2.3f, 0.85f, z + 0.3f); r.Roast(m + 1.5f, 0.85f, z + 0.2f); r.Bowl(m + 1.05f, 0.85f, z + 0.2f, Ink.Moss); r.Jug(m + 1.95f, 0.85f, z + 0.1f);
                    r.food = V(m + 1.5f, 0.8f, z + 0.35f);
                    r.Who(Deed.Knead, Woman, m + 1.0f, z + 1.1f, 180); r.Who(Deed.Chop, Man, m + 2.1f, z + 1.12f, 180); r.Who(Deed.Bread, Kid, m - 0.05f, z + 0.35f, 90, 0, Held.Bread);
                    r.Sack(r.X1 - 0.4f, b + 0.5f); r.Sack(r.X1 - 0.45f, b + 1.1f, 0.85f, Ink.Leather); r.Barrel(r.X0 + 0.45f, 3.6f, 0.8f); r.Basket(r.X0 + 0.4f, 4.25f, Ink.Rust);
                    r.Lantern(m + 1.5f, 2.35f, z + 0.3f, Ink.Gold, Room.Candle, 0.9f);
                    break;
                }
                case Haunt.Bakery:
                {
                    r.ambient = new Color(0.27f, 0.2f, 0.13f);
                    float ox = r.X0 + 1.4f; // the oven: a dome of clay
                    r.s.Ball(V(ox, 0.7f, b + 0.75f), V(1.15f, 1.15f, 0.85f), Ink.Rust, 0, 14, 7, 0.04f); r.Box(ox, 0.36f, b + 0.75f, 2.2f, 0.72f, 1.5f, Ink.Cloth); r.Box(ox, 1.0f, b + 1.52f, 0.75f, 0.55f, 0.12f, Ink.Black);
                    foreach (int a in new[] { -1, 1 }) r.Box(ox + a * 0.45f, 1.02f, b + 1.55f, 0.16f, 0.66f, 0.16f, Ink.Grey);
                    r.Box(ox, 1.4f, b + 1.55f, 1.06f, 0.16f, 0.18f, Ink.Grey);
                    for (int i = 0; i < 4; i++) r.Flame(V(ox - 0.22f + i * 0.15f, 0.86f, b + 1.58f), 0.06f);
                    r.Lamp(V(ox, 1.1f, b + 2.1f), Room.Fire, 1.5f, 6.5f, 1); r.Hard(V(ox, 0.9f, b + 0.8f), V(2.2f, 1.8f, 1.6f));
                    r.Who(Deed.Fork, Man, ox + 0.1f, b + 2.75f, 180, 0, Held.Spade);
                    r.Table(m + 1.5f, z + 0.3f, 2.3f, 0.9f, 0, 0.84f); for (int i = 0; i < 9; i++) r.Loaf(m + 0.6f + i % 5 * 0.4f, 0.85f, z + 0.12f + i / 5 * 0.32f, i * 40);
                    r.food = V(m + 1.5f, 0.8f, z + 0.3f);
                    r.Who(Deed.Knead, Woman, m + 0.9f, z + 1.1f, 180); r.Who(Deed.Knead, Woman, m + 2, z + 1.1f, 180);
                    r.Shelf(r.X1 - 0.9f, b, 1.7f, 2.1f, 0, "bread"); for (int i = 0; i < 3; i++) r.Sack(m - 0.1f + i * 0.5f, b + 0.35f, 0.85f, Ink.Bone);
                    r.Lantern(m + 1.5f, 2.4f, z + 0.1f, Ink.Gold, Room.Candle, 1); r.Who(Deed.Bread, Kid, r.X1 - 0.35f, 4.05f, 215, 0, Held.Bread);
                    break;
                }
                case Haunt.Barracks:
                {
                    r.ambient = new Color(0.17f, 0.165f, 0.18f);
                    int bunks = Mathf.Min(4, Mathf.FloorToInt((w - 3) / 1.5f));
                    for (int i = 0; i < bunks; i++) { float x = r.X0 + 0.6f + i * 1.5f; r.Bunk(x, b + 1.1f, 180, i % 3 != 1, i % 2 == 0); r.Chest(x, b + 2.45f, 0, false); }
                    float tx = r.X1 - 1.3f; r.Table(tx, z + 0.2f, 1, 1); r.Candles(tx, 0.74f, z + 0.2f, 1);
                    r.Stool(tx - 0.85f, z + 0.2f); r.Stool(tx + 0.85f, z + 0.2f); r.Stool(tx, z - 0.65f);
                    r.Who(Deed.Cards, Role.Guard, tx - 0.85f, z + 0.2f, 90, 0.46f); r.Who(Deed.Cards, Man, tx + 0.85f, z + 0.2f, 270, 0.46f); r.Who(Deed.Cards, Smith, tx, z - 0.65f, 0, 0.46f);
                    for (int i = 0; i < 7; i++) if (i != 4) r.Box(tx - 0.22f + i % 3 * 0.2f, 0.747f, z + 0.02f + i / 3 * 0.2f, 0.07f, 0.008f, 0.11f, i % 2 == 0 ? Ink.White : Ink.Crimson, i * 33);
                    r.ShieldOn(tx, 2.7f, Ink.DeepRed, Ink.Gold, b + 0.05f); r.Lantern(r.X0 + 1.4f, 2.7f, 3.6f, Ink.Blue, Room.Cold, 0.75f);
                    break;
                }
                case Haunt.Armoury:
                {
                    r.ambient = new Color(0.17f, 0.17f, 0.19f);
                    r.Rack(r.X0 + 1.2f, b + 0.02f, 2.1f, 0); r.Rack(r.X1 - 1.2f, b + 0.02f, 2.1f, 0);
                    for (int i = 0; i < 3; i++) if (r.X0 + 0.5f + i * 0.95f < m - 0.4f) r.Armour(r.X0 + 0.5f + i * 0.95f, z + 0.9f, i * 9 - 5);
                    r.Anvil(m + 0.5f, z + 0.35f, 90); r.Who(Deed.Hammer, Smith, m + 1.15f, z + 0.35f, 270, 0, Held.Hammer);
                    r.Bench(r.X1 - 0.5f, z + 0.5f, 1.5f, 90); r.Who(Deed.Shine, Man, r.X1 - 0.5f, z + 0.15f, 270, 0.46f); r.Who(Deed.Shine, Role.Guard, r.X1 - 0.5f, z + 0.95f, 270, 0.46f);
                    for (int i = 0; i < 3; i++) r.ShieldOn(m - 0.9f + i * 0.9f, 2.6f - i % 2 * 0.3f, r.Pick(Ink.Crimson, Ink.DeepBlue, Ink.Moss), Ink.Gold, b + 0.06f);
                    r.Torch(m + 0.45f, b, 0, 1.1f); r.Lantern(r.X1 - 1.5f, 2.4f, z + 0.4f, Ink.Gold, Room.Warm, 0.8f);
                    r.Barrel(m - 0.5f, b + 0.5f, 0.8f); for (int i = 0; i < 5; i++) { var at = V(m - 0.5f, 0.6f, b + 0.5f); r.s.Rod(at, at + V(0.06f * (i - 2), 0.75f, 0.05f * (i % 3 - 1)), 0.012f, 0.012f, Ink.Wood, 4); }
                    break;
                }
                case Haunt.Chapel:
                {
                    r.ambient = new Color(0.19f, 0.16f, 0.2f);
                    r.Altar(m, b + 0.75f); r.Glass(m, 2.7f, 1.2f, 1.9f, b + 0.05f); r.Glass(r.X0 + 1, 2.4f, 0.8f, 1.5f, b + 0.05f); r.Glass(r.X1 - 1, 2.4f, 0.8f, 1.5f, b + 0.05f);
                    r.Rug(m, z + 0.7f, 1.2f, 2.6f, Ink.Crimson, Ink.Gold);
                    foreach (int a in new[] { -1, 1 })
                        for (int i = 0; i < 2; i++)
                        {
                            float x = m + a * Mathf.Min(2.3f, w / 2 - 1.05f), zz = z + 0.35f + i * 1.15f; r.Bench(x, zz, 2);
                            if (i == 0 || a < 0) r.Who(Deed.Listen, i == 0 ? Woman : Old, x - 0.45f, zz, 180, 0.46f);
                            if (i == 1) r.Who(Deed.Listen, Man, x + 0.5f, zz, 180, 0.46f);
                        }
                    r.Who(Deed.Tell, Old, m, b + 1.55f, 0); r.Who(Deed.Pray, Woman, m - 0.2f, z + 1.3f, 180);
                    foreach (int a in new[] { -1, 1 }) for (int i = 0; i < 3; i++) r.Candles(m + a * (1.6f + i * 0.35f), 0.02f, b + 0.35f + i * 0.12f, 0.35f, i == 1);
                    r.Plant(r.X0 + 0.4f, b + 0.5f); r.Plant(r.X1 - 0.4f, b + 0.5f);
                    break;
                }
                case Haunt.Dance:
                {
                    r.ambient = new Color(0.26f, 0.18f, 0.18f);
                    r.Rug(m, z + 0.4f, Mathf.Min(5, w - 1.5f), 2.5f, Ink.DeepRed, Ink.Gold);
                    r.Box(r.X1 - 1.05f, 0.13f, b + 0.75f, 2.1f, 0.26f, 1.4f, Ink.Wood); r.Hard(V(r.X1 - 1.05f, 0.13f, b + 0.75f), V(2.1f, 0.26f, 1.4f));
                    r.Who(Deed.Fiddle, Man, r.X1 - 1.75f, b + 0.75f, 330, 0, Held.None, null, 0.26f); r.Who(Deed.Drum, Smith, r.X1 - 1.0f, b + 0.6f, 330, 0, Held.None, null, 0.26f); r.Who(Deed.Flute, Woman, r.X1 - 0.35f, b + 1.0f, 320, 0, Held.None, null, 0.26f);
                    r.Who(Deed.Jig, Man, m - 1.1f, z + 0.2f, 60); r.Who(Deed.Jig, Woman, m - 0.1f, z + 0.9f, 235); r.Who(Deed.Jig, Kid, m + 1, z + 0.3f, 200); r.Who(Deed.Jig, Woman, m + 1.4f, z + 1.3f, 250);
                    r.Bench(r.X0 + 0.45f, z + 0.2f, 1.9f, 90); r.Who(Deed.Clap, Old, r.X0 + 0.45f, z - 0.3f, 90, 0.46f); r.Who(Deed.Merry, Woman, r.X0 + 0.45f, z + 0.6f, 90, 0.46f); r.Who(Deed.Clap, Man, r.X0 + 0.5f, 4.35f, 110);
                    r.Lantern(m - 1.6f, 2.6f, z, Ink.Crimson, Room.Rose, 0.95f); r.Lantern(m, 2.8f, z + 0.6f, Ink.Gold, Room.Candle, 1.1f); r.Lantern(m + 1.6f, 2.6f, z, Ink.Violet, Room.Violet, 0.95f); r.Lantern(r.X0 + 0.7f, 2.5f, z, Ink.Blue, Room.Cold, 0.7f);
                    for (int i = 0; i < 14; i++) { float x = r.X0 + (i + 0.5f) / 14 * w; r.s.Box(V(x, 3.2f - 0.25f * Mathf.Sin((i + 0.5f) / 14 * Mathf.PI), z + 0.9f), V(0.22f, 0.24f, 0.015f), r.Pick(Ink.Crimson, Ink.Gold, Ink.Blue, Ink.Moss), Quaternion.Euler(0, 0, 45)); }
                    break;
                }
                case Haunt.Alchemist:
                {
                    r.ambient = new Color(0.13f, 0.17f, 0.17f);
                    r.Shelf(r.X0 + 1.1f, b, 2, 2.4f, 0, "flasks"); r.Shelf(r.X1 - 1, b, 1.8f, 2.4f, 0, "books");
                    r.Table(m, z + 0.2f, 2.2f, 0.9f);
                    for (int i = 0; i < 6; i++) { float x = m - 0.9f + i * 0.26f, zz = z + 0.05f + i % 2 * 0.2f; var ink = i % 3 == 0 ? Ink.SapGlow : i % 3 == 1 ? Ink.GhostGlow : Ink.Violet; r.s.Ball(V(x, 0.82f, zz), Vector3.one * 0.08f, ink, -90, 8, 5, -0.2f); r.s.Rod(V(x, 0.89f, zz), V(x, 1.02f, zz), 0.025f, 0.03f, Ink.Pale, 6); }
                    r.Lamp(V(m - 0.5f, 1.2f, z + 0.3f), Room.Green, 1, 5, 0.6f); r.Lamp(V(r.X0 + 1.1f, 1.6f, b + 0.9f), Room.Cold, 0.8f, 4.5f, 0.1f);
                    r.Kettle(V(r.X0 + 0.65f, 0.28f, z + 1.1f), 0.38f, Ink.SapGlow); for (int i = 0; i < 4; i++) r.Flame(V(r.X0 + 0.5f + i * 0.1f, 0.13f, z + 1.1f), 0.08f);
                    r.Lamp(V(r.X0 + 0.7f, 0.95f, z + 1.3f), Room.Green, 0.9f, 4, 1); r.Hard(V(r.X0 + 0.65f, 0.4f, z + 1.1f), V(0.85f, 0.8f, 0.85f));
                    r.Who(Deed.Stir, Old, r.X0 + 1.4f, z + 1.25f, 270, 0, Held.Staff); r.Stool(m + 0.6f, z + 1.0f); r.Who(Deed.Write, Man, m + 0.6f, z + 1.0f, 180, 0.46f); r.Scroll(m + 0.6f, 0.745f, z + 0.45f, 0.4f, 0.26f, 4);
                    r.Globe(r.X1 - 0.5f, z + 0.9f); r.Candles(m + 0.95f, 0.74f, z + 0.0f, 0.7f); r.Who(Deed.Watch, Kid, m - 0.45f, z + 1.05f, 185);
                    r.Lantern(m + 1.4f, 2.6f, z, Ink.Violet, Room.Violet, 0.8f);
                    break;
                }
                case Haunt.Nursery:
                {
                    r.ambient = new Color(0.24f, 0.19f, 0.16f);
                    r.Bed(r.X0 + 0.55f, b + 1.0f, 180, Ink.Blue, true, 0, Ink.Blond, 0.75f); r.Bed(r.X0 + 1.65f, b + 1.0f, 180, Ink.Crimson, true, 0, Ink.Red, 0.75f);
                    r.Rug(m + 0.6f, z + 0.6f, 2.6f, 2, Ink.Moss, Ink.Gold); r.Blocks(m + 0.75f, z + 0.35f); r.ToyHorse(r.X1 - 0.6f, z + 1.3f, 215, Ink.White);
                    foreach (int i in new[] { 0, 1 }) { float x = m + 0.1f + i * 0.9f, zz = z + 1.1f + i * 0.15f; r.Box(x, 0.06f, zz, 0.44f, 0.12f, 0.44f, i == 0 ? Ink.Crimson : Ink.Blue, 20); r.Who(Deed.Listen, Kid, x, zz, i == 0 ? 110 : 40, 0.2f); }
                    r.Cradle(r.X1 - 0.5f, z - 0.2f, 0); r.Chair(r.X1 - 1.35f, z - 0.2f, 90, Ink.Crimson, true); r.Who(Deed.Rock, Woman, r.X1 - 1.35f, z - 0.2f, 90, 0.46f);
                    r.Shelf(m + 0.6f, b, 1.6f, 1.3f, 0, "toys"); r.Painting(m + 0.6f, 2.2f, 0.9f, 0.6f, b + 0.05f);
                    r.Who(Deed.Chase, Kid, r.X0 + 1.2f, z + 1.1f, 0, 0, Held.None, V(r.X0 + 1.2f, 0, z + 1.75f)); r.Who(Deed.Chase, Kid, r.X0 + 1.2f, z + 2.4f, 0, 0, Held.None, V(r.X0 + 1.2f, 0, z + 1.75f));
                    r.Lantern(m + 0.7f, 2.4f, z + 0.3f, Ink.Gold, Room.Candle, 1); r.Lantern(r.X0 + 1.2f, 2.5f, z + 0.6f, Ink.Crimson, Room.Rose, 0.55f);
                    break;
                }
                case Haunt.Maps:
                {
                    r.ambient = new Color(0.19f, 0.17f, 0.15f);
                    r.Table(m, z + 0.1f, 2.7f, 1.2f); r.Scroll(m, 0.745f, z + 0.1f, 2, 0.95f, 2); r.Candles(m - 1.2f, 0.74f, z + 0.4f, 0.9f); r.Candles(m + 1.2f, 0.74f, z - 0.3f, 0.9f);
                    for (int i = 0; i < 7; i++) { float x = m - 0.7f + i * 0.23f, zz = z + 0.1f + (i * 5 % 7 - 3) * 0.09f; r.s.Rod(V(x, 0.76f, zz), V(x, 0.84f, zz), 0.022f, 0.008f, i % 2 == 0 ? Ink.Crimson : Ink.DeepBlue, 6); }
                    r.Shelf(r.X0 + 1, b, 1.8f, 2.4f, 0, "books"); r.Globe(r.X1 - 0.5f, b + 0.6f);
                    r.s.Box(V(m + 0.7f, 2.4f, b + 0.05f), V(2, 1.4f, 0.03f), Ink.Bone); for (int i = 0; i < 22; i++) r.s.Box(V(m + 0.7f + r.R(-0.75f, 0.75f), 2.4f + r.R(-0.45f, 0.45f), b + 0.07f), V(r.R(0.05f, 0.4f), 0.03f, 0.01f), r.Pick(Ink.Moss, Ink.DeepBlue, Ink.Rust), Quaternion.Euler(0, 0, r.R(0, 180)));
                    r.Who(Deed.Chat, Role.Guard, m - 0.9f, z + 1.1f, 180); r.Who(Deed.Chat, Old, m + 0.1f, z + 1.15f, 180); r.Who(Deed.Chat, Man, m + 1.0f, z + 1.1f, 200); r.Chair(m, z - 0.95f, 0, Ink.Crimson, true); r.Who(Deed.Read, Man, m, z - 0.95f, 0, 0.46f);
                    r.Chandelier(m, z + 0.3f, 2.8f, 0.9f);
                    break;
                }
                case Haunt.Treasury:
                {
                    r.ambient = new Color(0.22f, 0.18f, 0.1f);
                    for (int i = 0; i < 4; i++) { float x = r.X0 + 0.7f + i * 1.25f; if (x > r.X1 - 1.4f) break; r.Chest(x, b + 0.55f, 0, i % 3 != 2); }
                    r.Table(m + 0.2f, z + 0.5f, 1.7f, 0.8f); for (int i = 0; i < 12; i++) { float x = m - 0.5f + i % 6 * 0.11f, zz = z + 0.6f + i / 6 * 0.14f; r.s.Rod(V(x, 0.74f, zz), V(x, 0.77f + i * 5 % 7 * 0.016f, zz), 0.045f, 0.045f, Ink.Gold, 8, 0.1f); }
                    r.Candles(m + 0.85f, 0.74f, z + 0.5f, 0.9f); r.Stool(m + 0.2f, z - 0.25f); r.Who(Deed.Write, Old, m + 0.2f, z - 0.25f, 0, 0.46f); r.Scroll(m + 0.25f, 0.745f, z + 0.3f, 0.4f, 0.26f, 8);
                    r.Who(Deed.Watch, Role.Guard, r.X0 + 0.5f, 4.1f, 60); r.Who(Deed.Watch, Role.Guard, r.X1 - 0.5f, 4.1f, 300);
                    r.Lamp(V(r.X0 + 1.3f, 1.2f, b + 1.2f), new Color(1, 0.8f, 0.3f), 0.9f, 4.5f, 0.1f); r.Cloth(r.X1 - 1.4f, 3.3f, 1, 1.8f, Ink.Crimson, Ink.Gold, b + 0.05f); r.Painting(m - 0.4f, 2.4f, 1.1f, 0.8f, b + 0.05f); r.Armour(r.X1 - 0.5f, b + 0.6f, 330);
                    break;
                }
                case Haunt.Workshop:
                {
                    r.ambient = new Color(0.21f, 0.18f, 0.14f);
                    r.Table(m, z + 0.2f, 2.5f, 0.85f, 0, 0.84f); for (int i = 0; i < 4; i++) r.Box(m - 0.8f + i * 0.5f, 0.88f, z + 0.15f, 0.42f, 0.05f, 0.09f, Ink.Straw, i * 31);
                    r.Who(Deed.Hammer, Smith, m - 0.55f, z + 1.0f, 180, 0, Held.Hammer); r.Who(Deed.Hammer, Smith, m + 0.7f, z + 1.0f, 180, 0, Held.Hammer);
                    r.Wheel(V(r.X0 + 0.75f, 0.68f, b + 0.25f), Quaternion.Euler(-12, 0, 0), 0.62f); r.Wheel(V(r.X0 + 2.0f, 0.55f, b + 0.22f), Quaternion.Euler(-12, 0, 0), 0.5f);
                    for (int i = 0; i < 6; i++) r.s.Box(V(r.X1 - 0.3f - i * 0.13f, 1.15f, b + 0.25f + i % 2 * 0.05f), V(0.1f, 2.3f, 0.05f), r.Plank(), Quaternion.Euler(-6, 0, r.Odd() * 30));
                    r.s.Box(V(m + 0.4f, 1.95f, b + 0.04f), V(2, 0.75f, 0.04f), Ink.Umber); for (int i = 0; i < 8; i++) { float x = m - 0.45f + i * 0.24f; r.s.Rod(V(x, 1.72f, b + 0.09f), V(x, 2.05f, b + 0.09f), 0.014f, 0.014f, Ink.Wood, 4); r.s.Box(V(x, 2.08f, b + 0.09f), V(i % 3 == 0 ? 0.16f : 0.06f, i % 3 == 1 ? 0.22f : 0.07f, 0.03f), Ink.Steel); }
                    for (int i = 0; i < 14; i++) r.s.Ball(V(m + r.R(-1.4f, 1.4f), 0.02f, z + r.R(0.7f, 1.4f)), V(0.05f, 0.025f, 0.05f), Ink.Straw, 0, 5, 3, 0.1f);
                    r.Crate(r.X1 - 0.5f, z + 0.9f, 0.6f, 12); r.Lantern(m, 2.4f, z + 0.3f, Ink.Gold, Room.Warm, 1.2f); r.Lantern(r.X0 + 1, 2.4f, z + 0.6f, Ink.Gold, Room.Candle, 0.7f); r.Who(Deed.Sweep, Kid, r.X0 + 0.7f, z + 1.3f, 20, 0, Held.Broom);
                    break;
                }
                case Haunt.Cellar:
                {
                    r.ambient = new Color(0.15f, 0.13f, 0.14f);
                    for (int i = 0; r.X0 + 0.55f + i * 0.95f < r.X1 - 0.45f; i++) { float x = r.X0 + 0.55f + i * 0.95f; r.Barrel(x, b + 0.55f, 1.05f, true, 0); if (i % 3 != 2 && x + 0.9f < r.X1) r.Barrel(x + 0.47f, b + 0.55f, 0.95f, true, 0, 0.7f); }
                    r.Barrel(m - 0.5f, z + 0.6f, 0.86f); r.Mug(m - 0.62f, 0.78f, z + 0.55f); r.Mug(m - 0.38f, 0.78f, z + 0.68f); r.food = V(m - 0.5f, 0.8f, z + 0.6f); r.Stool(m - 1.25f, z + 0.6f); r.Stool(m + 0.25f, z + 0.65f);
                    r.Who(Deed.Feast, Man, m - 1.25f, z + 0.6f, 90, 0.46f); r.Who(Deed.Feast, Smith, m + 0.25f, z + 0.65f, 270, 0.46f); r.Shelf(r.X1 - 0.02f, z + 0.7f, 1.6f, 1.8f, 270, "cheese"); r.Who(Deed.Watch, Woman, r.X1 - 1.0f, z + 0.7f, 90);
                    r.Lantern(m - 0.5f, 2.1f, z + 0.3f, Ink.Gold, Room.Candle, 1); r.Torch(r.X0 + 0.05f, z + 0.9f, 90, 0.8f);
                    break;
                }
                case Haunt.Laundry:
                {
                    r.ambient = new Color(0.2f, 0.2f, 0.21f);
                    r.Hearth(r.X0 + 1.2f, 1.7f, true, 1.3f); r.Tub(m + 0.4f, z + 0.1f, 0.72f, Ink.Pale, true); r.Tub(r.X1 - 0.8f, b + 1.0f, 0.6f, Ink.Blue, false);
                    r.Line(m - 0.4f, r.X1 - 0.1f, b + 0.25f, 2.7f); r.Line(m - 0.6f, r.X1 - 0.1f, z + 1.55f, 3.2f);
                    r.Who(Deed.Knead, Woman, m + 0.4f, z + 1.15f, 180); r.Who(Deed.Stir, Woman, r.X1 - 1.75f, b + 1.0f, 90, 0, Held.Staff); r.Who(Deed.Chat, Woman, r.X0 + 0.6f, z + 1.5f, 80); r.Who(Deed.Chat, Man, r.X0 + 1.6f, z + 1.6f, 265);
                    r.Basket(m + 1.5f, z + 0.9f, Ink.White, 0, 1.2f); r.Lantern(m + 0.9f, 2.5f, z + 0.5f, Ink.Blue, new Color(0.75f, 0.85f, 1), 0.9f);
                    break;
                }
                case Haunt.Library:
                {
                    r.ambient = new Color(0.2f, 0.16f, 0.13f);
                    for (float x = r.X0 + 0.95f; x < r.X1 - 0.8f; x += 1.95f) r.Shelf(x, b, 1.85f, 2.9f, 0, "books");
                    r.Table(m - 0.7f, z + 0.5f, 1.7f, 0.9f); r.Candles(m - 0.65f, 0.74f, z + 0.5f, 1.1f); r.Stool(m - 1.1f, z + 1.3f); r.Who(Deed.Write, Man, m - 1.1f, z + 1.3f, 180, 0.46f); r.Scroll(m - 1.1f, 0.745f, z + 0.76f, 0.4f, 0.26f, 0); r.Stool(m - 0.25f, z - 0.3f); r.Who(Deed.Read, Woman, m - 0.25f, z - 0.3f, 0, 0.46f);
                    r.Rug(r.X1 - 1.3f, z + 0.8f, 1.8f, 1.6f, Ink.DeepBlue, Ink.Gold); r.Chair(r.X1 - 0.8f, z + 0.5f, 300, Ink.DeepRed, true); r.Who(Deed.Read, Old, r.X1 - 0.8f, z + 0.5f, 300, 0.46f); r.Lantern(r.X1 - 1.2f, 2.1f, z + 0.5f, Ink.Gold, Room.Candle, 0.9f);
                    r.Globe(r.X0 + 0.5f, z + 0.9f); for (int i = 0; i < 5; i++) r.Box(m + 0.55f, 0.03f + i * 0.06f, z + 1.2f, 0.24f, 0.055f, 0.32f, r.Pick(Ink.Crimson, Ink.Leather, Ink.Moss), i * 17);
                    break;
                }
                case Haunt.Tavern:
                {
                    r.ambient = new Color(0.26f, 0.17f, 0.11f);
                    float bx = r.X1 - 1.75f; r.Table(bx, z + 0.1f, 1.9f, 0.6f, 90, 1.02f); foreach (int i in new[] { 0, 1 }) r.Barrel(r.X1 - 0.42f, b + 0.6f + i, 0.95f, true, 90, 0.05f);
                    for (int i = 0; i < 4; i++) r.Mug(bx + 0.05f, 1.02f, z - 0.55f + i * 0.4f);
                    r.food = V(bx, 1, z + 0.1f); r.Who(Deed.Shine, Woman, bx + 0.6f, z + 0.65f, 270);
                    bool hearth = wide && w > 9; if (hearth) r.Hearth(r.X0 + 1.2f, 1.8f);
                    float tx = hearth ? r.X0 + 3.5f : r.X0 + 1.1f; r.Meal(tx, z, 1.6f, 0, 0.8f, null, false, (Deed.Feast, Man), (Deed.Merry, Smith), (Deed.Feast, Role.Guard), (Deed.Bread, Woman));
                    // Two who measure their arms, and those who bet on it.
                    float ax = (tx + 0.8f + bx - 0.3f) / 2;
                    if (bx - tx > 3.6f)
                    {
                        r.Table(ax, z + 0.1f, 0.8f, 0.8f); r.Stool(ax - 0.68f, z + 0.1f); r.Stool(ax + 0.68f, z + 0.1f); var grip = V(ax, 0.98f, z + 0.1f); r.Who(Deed.Wrestle, Smith, ax - 0.68f, z + 0.1f, 90, 0.46f, Held.None, grip); r.Who(Deed.Wrestle, Man, ax + 0.68f, z + 0.1f, 270, 0.46f, Held.None, grip);
                        r.Who(Deed.Cheer, Man, ax - 0.35f, z + 1.2f, 180); r.Who(Deed.Cheer, Woman, ax + 0.45f, z + 1.25f, 195); r.Lantern(ax, 2.25f, z + 0.1f, Ink.Crimson, Room.Fire, 0.9f);
                    }
                    r.Lantern(tx, 2.2f, z, Ink.Gold, Room.Warm, 1.1f); r.Lantern(bx, 2.3f, z + 0.3f, Ink.Gold, Room.Candle, 0.8f);
                    if (hearth) r.Who(Deed.Lute, Man, r.X0 + 1.6f, z + 1.5f, 60);
                    r.ShieldOn(m, 2.7f, Ink.Moss, Ink.Gold, b + 0.06f); r.Painting(m + 1.5f, 2.5f, 0.9f, 0.7f, b + 0.05f);
                    break;
                }
                case Haunt.Weavers:
                {
                    r.ambient = new Color(0.22f, 0.19f, 0.17f);
                    r.Loom(r.X0 + 1.1f, b + 0.25f, 0); r.Bench(r.X0 + 1.1f, b + 1.4f, 1); r.Who(Deed.Knit, Woman, r.X0 + 1.1f, b + 1.4f, 180, 0.46f);
                    r.Rug(m + 0.9f, z + 0.6f, 2.4f, 1.7f, Ink.Crimson, Ink.White);
                    r.Shelf(r.X1 - 1, b, 1.8f, 2.2f, 0, "cloth"); r.Chair(m + 0.2f, z + 0.4f, 60, Ink.Moss, true); r.Who(Deed.Knit, Old, m + 0.2f, z + 0.4f, 60, 0.46f); r.Chair(m + 1.7f, z + 0.7f, 280, Ink.Blue); r.Who(Deed.Knit, Woman, m + 1.7f, z + 0.7f, 280, 0.46f);
                    r.Basket(m + 0.95f, z + 0.0f, Ink.Crimson); r.Basket(m + 0.95f, z + 1.25f, Ink.Blue, 0, 0.8f); r.Who(Deed.Watch, Kid, r.X0 + 1.9f, b + 2.0f, 225);
                    r.Lantern(m + 0.9f, 2.3f, z + 0.4f, Ink.Gold, Room.Candle, 1.1f); r.Lantern(r.X0 + 1.1f, 2.5f, z + 0.3f, Ink.Moss, Room.Green, 0.45f); r.Cloth(m + 0.1f, 3.4f, 1, 1.5f, Ink.Moss, Ink.Gold, b + 0.05f);
                    break;
                }
                case Haunt.Infirmary:
                {
                    r.ambient = new Color(0.21f, 0.21f, 0.2f);
                    int beds = Mathf.Min(4, Mathf.FloorToInt((w - 1.5f) / 1.5f));
                    for (int i = 0; i < beds; i++) { r.Bed(r.X0 + 0.65f + i * 1.5f, b + 1.05f, 180, i % 2 == 0 ? Ink.White : Ink.Pale, i % 3 != 1, 0, r.Pick(Ink.Hair, Ink.Grey, Ink.Blond)); if (i % 2 == 1 && i < beds - 1) { r.Stool(r.X0 + 1.4f + i * 1.5f, b + 0.6f, 0.5f); r.Jug(r.X0 + 1.4f + i * 1.5f, 0.5f, b + 0.6f, Ink.White); } }
                    r.Who(Deed.Tend, Role.Healer, r.X0 + 0.65f, b + 2.5f, 180); r.Stool(r.X0 + 1.4f, b + 2.6f); r.Who(Deed.Knit, Woman, r.X0 + 1.4f, b + 2.6f, 200, 0.46f);
                    r.Shelf(r.X1 - 0.6f, b, 1.1f, 2, 0, "flasks"); r.Table(r.X1 - 0.9f, z + 0.7f, 1.3f, 0.7f); r.Kettle(V(r.X1 - 1.2f, 0.76f, z + 0.7f), 0.15f, Ink.Moss); r.Candles(r.X1 - 0.6f, 0.74f, z + 0.7f, 0.9f); r.Who(Deed.Stir, Woman, r.X1 - 1.15f, z + 1.4f, 180, 0, Held.Ladle);
                    r.Lantern(m, 2.5f, z, Ink.White, new Color(0.9f, 0.9f, 1), 0.95f); r.Herbs(r.X1 - 1.7f, r.X1 - 0.1f, z + 0.2f);
                    break;
                }
                case Haunt.Guards:
                {
                    r.ambient = new Color(0.2f, 0.16f, 0.14f);
                    r.Table(m - 0.6f, z + 0.2f, 1.2f, 1); r.Candles(m - 0.6f, 0.74f, z + 0.05f, 1.1f); r.Mug(m - 0.95f, 0.74f, z - 0.1f); r.Mug(m - 0.2f, 0.74f, z + 0.5f); r.food = V(m - 0.6f, 0.8f, z + 0.2f);
                    r.Stool(m - 1.5f, z + 0.2f); r.Stool(m + 0.3f, z + 0.2f); r.Stool(m - 0.6f, z + 1.05f); r.Who(Deed.Cards, Role.Guard, m - 1.5f, z + 0.2f, 90, 0.46f); r.Who(Deed.Cards, Role.Guard, m + 0.3f, z + 0.2f, 270, 0.46f); r.Who(Deed.Grumble, Man, m - 0.6f, z + 1.05f, 180, 0.46f);
                    r.Rack(r.X1 - 1, b + 0.03f, 1.7f, 0); r.s.Rod(V(r.X1 - 0.8f, 0, z + 0.7f), V(r.X1 - 0.8f, 0.5f, z + 0.7f), 0.2f, 0.32f, Ink.Iron, 9); for (int i = 0; i < 5; i++) r.Flame(V(r.X1 - 0.8f, 0.6f, z + 0.7f) + Room.Yaw(i * 72) * V(0, 0, 0.12f), 0.11f);
                    r.Lamp(V(r.X1 - 0.8f, 1, z + 0.9f), Room.Fire, 1.3f, 6, 1); r.Hard(V(r.X1 - 0.8f, 0.4f, z + 0.7f), V(0.6f, 0.8f, 0.6f));
                    r.Who(Deed.Warm, Role.Guard, r.X1 - 0.8f, z + 1.5f, 180); r.ShieldOn(r.X0 + 0.7f, 2.4f, Ink.DeepBlue, Ink.White, b + 0.06f); r.ShieldOn(r.X0 + 1.7f, 2.4f, Ink.Crimson, Ink.Gold, b + 0.06f); r.Bench(r.X0 + 0.9f, b + 0.3f, 1.6f);
                    break;
                }
                case Haunt.Bedroom:
                {
                    r.ambient = new Color(0.21f, 0.17f, 0.18f);
                    r.Bed(r.X0 + 0.7f, b + 1.15f, 180, Ink.Violet, r.dice.Next(2) == 0, 0, Ink.Grey, 1.08f); r.Rug(r.X0 + 2.3f, z + 0.5f, 1.8f, 2.1f, Ink.Violet, Ink.Gold); r.Chest(r.X0 + 0.7f, b + 2.7f, 0, false);
                    r.Table(r.X1 - 1.0f, b + 0.5f, 1.3f, 0.65f); r.Candles(r.X1 - 1.5f, 0.74f, b + 0.4f, 0.9f); r.Stool(r.X1 - 1.0f, b + 1.25f); r.Who(Deed.Write, Role.Lady, r.X1 - 1.0f, b + 1.25f, 180, 0.46f); r.Scroll(r.X1 - 1.0f, 0.745f, b + 0.68f, 0.35f, 0.26f, 0);
                    r.Shelf(m, b, 1.1f, 2.3f, 0, "cloth"); r.Painting(r.X0 + 0.8f, 2.4f, 0.9f, 0.7f, b + 0.05f); r.Painting(r.X1 - 1.0f, 2.1f, 0.6f, 0.8f, b + 0.05f); r.Plant(r.X1 - 0.4f, z + 1.1f); r.Lantern(m + 0.3f, 2.4f, z + 0.4f, Ink.Crimson, Room.Rose, 0.7f); r.Lamp(V(r.X0 + 1, 1.8f, z), Room.Candle, 0.5f, 4.5f, 0.2f);
                    r.Who(Deed.Sweep, Woman, m + 0.4f, z + 1.2f, 100, 0, Held.Broom);
                    break;
                }
                case Haunt.Council:
                {
                    r.ambient = new Color(0.22f, 0.17f, 0.14f);
                    float tw = Mathf.Min(3.2f, w - 2.4f); r.Table(m, z + 0.25f, tw, 1.15f, 0, 0.74f, Ink.Moss); r.Candles(m, 0.74f, z + 0.25f, 1.1f); r.Scroll(m - 0.7f, 0.745f, z + 0.5f, 0.6f, 0.4f, 12); r.Fruit(m + 0.7f, 0.74f, z + 0.25f);
                    r.Chair(m - tw / 2 - 0.45f, z + 0.25f, 90, Ink.Crimson, true, 1.05f); r.Who(Deed.Argue, Man, m - tw / 2 - 0.45f, z + 0.25f, 90, 0.46f); r.Chair(m + tw / 2 + 0.45f, z + 0.25f, 270, Ink.Crimson, true, 1.05f); r.Who(Deed.Argue, Old, m + tw / 2 + 0.45f, z + 0.25f, 270, 0.46f);
                    foreach (int a in new[] { -1, 1 }) { r.Chair(m + a * tw * 0.24f, z - 0.65f, 0, Ink.DeepBlue, true); r.Who(a < 0 ? Deed.Grumble : Deed.Write, a < 0 ? Man : Role.Lady, m + a * tw * 0.24f, z - 0.65f, 0, 0.46f); r.Chair(m + a * tw * 0.24f, z + 1.15f, 180, Ink.DeepBlue, true); }
                    r.Who(Deed.Chat, Woman, m + tw * 0.24f, z + 1.15f, 180, 0.46f); r.Who(Deed.Chat, Man, m - tw * 0.24f, z + 1.15f, 180, 0.46f);
                    r.Cloth(m - 1.5f, 3.5f, 1.1f, 1.7f, Ink.Crimson, Ink.Gold, b + 0.05f); r.Cloth(m + 1.5f, 3.5f, 1.1f, 1.7f, Ink.DeepBlue, Ink.White, b + 0.05f); r.Painting(m, 2.7f, 1.1f, 1.2f, b + 0.05f); r.Chandelier(m, z + 0.25f, 2.7f, 1.2f);
                    break;
                }
                case Haunt.Painter:
                {
                    r.ambient = new Color(0.22f, 0.2f, 0.19f);
                    r.Easel(m, z + 0.1f, 20); { var at = V(m, 0, z + 0.1f) + Room.Yaw(20) * V(0.05f, 0, 0.75f); r.Who(Deed.Paint, Man, at.x, at.z, 200); }
                    r.Chair(r.X1 - 0.8f, z + 0.2f, 290, Ink.Crimson, true); r.Who(Deed.Stand, Role.Lady, r.X1 - 0.8f, z + 0.2f, 290, 0.46f); r.Cloth(r.X1 - 0.95f, 3.2f, 1.5f, 2, Ink.DeepRed, Ink.Gold, b + 0.05f);
                    r.Easel(r.X0 + 0.8f, z + 0.5f, 60); for (int i = 0; i < 4 && r.X0 + 0.7f + i < r.X1 - 2; i++) r.Painting(r.X0 + 0.7f + i * 1.0f, 2.2f + i % 2 * 0.5f, 0.6f, 0.5f + i % 2 * 0.2f, b + 0.05f);
                    r.Table(m + 0.1f, b + 0.35f, 1.4f, 0.5f); for (int i = 0; i < 7; i++) r.s.Rod(V(m - 0.45f + i * 0.17f, 0.74f, b + 0.35f), V(m - 0.45f + i * 0.17f, 0.85f, b + 0.35f), 0.05f, 0.05f, r.Pick(Ink.Crimson, Ink.Blue, Ink.Gold, Ink.Moss, Ink.Violet), 7, 0.1f);
                    r.Lantern(m + 0.6f, 2.5f, z + 0.6f, Ink.White, new Color(1, 0.9f, 0.75f), 1.3f); r.Lantern(r.X0 + 0.9f, 2.4f, z + 0.2f, Ink.Blue, Room.Cold, 0.6f); r.Who(Deed.Watch, Kid, m + 1.1f, z + 1.4f, 235);
                    break;
                }
                case Haunt.Barn:
                {
                    r.ambient = new Color(0.2f, 0.17f, 0.12f);
                    r.Hay(r.X0 + 1.4f, b + 1, 2.6f, 1.3f, 1.8f); r.Hay(r.X1 - 1.1f, b + 0.9f, 2, 0.9f, 1.6f); for (int i = 0; i < 3; i++) r.Box(m + 0.2f + i * 0.02f, 0.24f + i * 0.46f, b + 0.6f, 1.0f - i * 0.1f, 0.44f, 0.6f, Ink.Straw, i * 6); r.Hard(V(m + 0.2f, 0.7f, b + 0.6f), V(1, 1.4f, 0.6f));
                    r.Who(Deed.Fork, Smith, r.X0 + 2.3f, z + 0.5f, 230, 0, Held.Pitchfork); r.Wheel(V(r.X1 - 0.3f, 0.6f, z + 0.9f), Quaternion.Euler(0, 78, 0), 0.55f); r.Basket(m + 0.9f, z + 0.5f, Ink.Gold); r.Basket(m + 1.45f, z + 0.75f, Ink.Moss);
                    r.Box(m + 0.1f, 0.22f, z + 0.9f, 0.5f, 0.44f, 0.5f, Ink.Straw, 10); r.Who(Deed.Bread, Kid, m + 0.1f, z + 0.9f, 20, 0.44f, Held.Bread); r.Box(m - 0.75f, 0.22f, z + 1.0f, 0.5f, 0.44f, 0.5f, Ink.Straw, -14); r.Who(Deed.Merry, Kid, m - 0.75f, z + 1.0f, 40, 0.44f);
                    r.Lantern(m, 2.3f, z + 0.4f, Ink.Gold, Room.Warm, 1.1f); r.Lantern(r.X1 - 0.9f, 2.2f, z + 0.5f, Ink.Gold, Room.Candle, 0.6f);
                    break;
                }
                default: // the lobby of a stair
                {
                    r.ambient = new Color(0.19f, 0.17f, 0.15f);
                    r.Bench(m - 0.8f, b + 0.35f, 1.7f); r.Who(Deed.Chat, Man, m - 1.2f, b + 0.35f, 0, 0.46f); r.Who(Deed.Chat, Woman, m - 0.4f, b + 0.35f, 0, 0.46f); r.Who(Deed.Chat, Smith, m - 0.7f, b + 1.7f, 180);
                    r.Barrel(m + 1.1f, b + 0.45f, 0.85f); r.Fruit(m + 1.1f, 0.76f, b + 0.45f); r.food = V(m + 1.1f, 0.8f, b + 0.45f);
                    r.Torch(m, b, 0, 1.1f); r.Lantern(m + 0.6f, 2.7f, z + 0.6f, r.Upper ? Ink.Violet : Ink.Gold, r.Upper ? Room.Violet : Room.Warm, 0.9f); r.Painting(m + 1.0f, 2.3f, 0.8f, 0.6f, b + 0.05f);
                    break;
                }
            }
        }

        // ---------------------------------------------------------------- On the roof

        public static void Chimney(Room r, float x, float z)
        {
            for (int j = 0; j < 8; j++) r.Box(x, 0.13f + j * 0.26f, z, 0.92f + (j == 7 ? 0.16f : 0), 0.255f, 0.72f + (j == 7 ? 0.16f : 0), j % 3 == 1 ? Ink.Grey : j % 3 == 0 ? Ink.Rust : Ink.Cloth);
            foreach (int a in new[] { -1, 1 }) r.s.Rod(V(x + a * 0.2f, 2.05f, z), V(x + a * 0.2f, 2.4f, z), 0.12f, 0.1f, Ink.Rust, 8);
            r.Lamp(V(x, 2.7f, z), Room.Fire, 0.35f, 3, 1); r.Hard(V(x, 1, z), V(0.95f, 2, 0.75f));
        }

        static void Brazier(Room r, float x, float z)
        {
            for (int i = 0; i < 3; i++) { var way = Room.Yaw(i * 120) * Vector3.forward; r.s.Rod(V(x, 0, z) + way * 0.3f, V(x, 0.55f, z) + way * 0.17f, 0.022f, 0.022f, Ink.Iron, 5); }
            r.s.Rod(V(x, 0.5f, z), V(x, 0.74f, z), 0.17f, 0.31f, Ink.Iron, 10); for (int i = 0; i < 6; i++) r.Flame(V(x, 0.82f + i % 2 * 0.08f, z) + Room.Yaw(i * 60) * V(0, 0, 0.13f), 0.13f);
            r.Lamp(V(x, 1.3f, z), Room.Fire, 1.8f, 8, 1); r.Hard(V(x, 0.4f, z), V(0.6f, 0.8f, 0.6f));
        }

        static void Spyglass(Room r, float x, float z)
        {
            for (int i = 0; i < 3; i++) r.s.Rod(V(x, 1.3f, z), V(x, 0, z) + Room.Yaw(i * 120 + 20) * V(0, 0, 0.42f), 0.022f, 0.026f, Ink.Wood, 5);
            r.s.Rod(V(x, 1.4f, z + 0.4f), V(x, 1.32f, z), 0.032f, 0.045f, Ink.Gold, 8); r.s.Rod(V(x, 1.32f, z), V(x, 1.24f, z - 0.55f), 0.05f, 0.06f, Ink.Leather, 8); r.s.Rod(V(x, 1.24f, z - 0.55f), V(x, 1.235f, z - 0.6f), 0.07f, 0.07f, Ink.Gold, 8); r.Hard(V(x, 0.6f, z), V(0.5f, 1.2f, 0.5f));
        }

        /// A piece of the roof. The battlements are at z about -3, the yard at front. shut: where the way of a stair is.
        public static void Aloft(Room r, int which, float front, System.Func<float, bool> shut)
        {
            float w = r.W, y = front - 0.75f;
            float Free(float x) { for (int i = 0; i < 20; i++) { float at = Mathf.Clamp(x + (i % 2 == 0 ? 1 : -1) * i * 0.25f, 0.7f, w - 0.7f); if (!shut(at)) return at; } return -1; }
            // At the battlements always somebody who looks out, and one who walks along.
            r.Who(Deed.Stroll, Role.Guard, 0.8f, -1.95f, 90, 0, Held.None, V(w - 0.8f, 0, -1.95f));
            switch (which % 6)
            {
                case 0: // the watch at the fire
                    Brazier(r, w * 0.35f, 3.4f); r.Bench(w * 0.35f, 4.7f, 1.8f); r.Who(Deed.Feast, Role.Guard, w * 0.35f - 0.45f, 4.7f, 180, 0.46f); r.Who(Deed.Merry, Man, w * 0.35f + 0.45f, 4.7f, 180, 0.46f); r.Who(Deed.Warm, Role.Guard, w * 0.35f - 0.95f, 3.4f, 90);
                    r.Crate(w * 0.78f, y, 0.7f, 12); r.Crate(w * 0.78f + 0.8f, y + 0.1f, 0.5f, 40); r.Barrel(w * 0.78f - 0.8f, y, 0.9f); { float x = Free(w * 0.7f); if (x > 0) Spyglass(r, x, -1.1f); }
                    break;
                case 1: // a garden over the yard, with somebody who reads
                    for (int i = 0; i < 3; i++) { float x = w * 0.2f + i * 1.7f; r.Box(x, 0.2f, y, 1.5f, 0.4f, 0.6f, Ink.Wood); r.Hard(V(x, 0.2f, y), V(1.5f, 0.4f, 0.6f)); for (int k = 0; k < 14; k++) r.s.Ball(V(x - 0.65f + k * 0.1f, 0.46f + k % 3 * 0.07f, y + (k % 4 - 1.5f) * 0.12f), V(0.1f, 0.09f, 0.1f), k % 3 == 0 ? i == 0 ? Ink.Crimson : i == 1 ? Ink.Gold : Ink.Violet : Ink.Moss, -90, 5, 3, r.Odd()); }
                    r.Bench(w * 0.75f, y - 0.1f, 1.7f, 200); r.Who(Deed.Read, Old, w * 0.75f - 0.4f, y - 0.1f, 200, 0.46f); r.Who(Deed.Knit, Woman, w * 0.75f + 0.4f, y - 0.25f, 200, 0.46f); r.Lantern(w * 0.75f, 2.2f, y, Ink.Gold, Room.Candle, 1.3f); r.s.Box(V(w * 0.75f, 1.4f, y + 0.35f), V(0.09f, 2.8f, 0.09f), Ink.Bark); r.s.Box(V(w * 0.75f, 2.8f, y + 0.15f), V(0.07f, 0.07f, 0.5f), Ink.Bark);
                    r.Who(Deed.Tend, Woman, w * 0.2f + 1.7f, y - 0.75f, 0);
                    break;
                case 2: // washing in the wind, children between it
                    foreach (float x in new[] { w * 0.25f, w * 0.8f }) r.s.Box(V(x, 1.15f, 3.6f), V(0.1f, 2.3f, 0.1f), Ink.Bark); r.Line(w * 0.25f, w * 0.8f, 3.6f, 2.2f); r.Basket(w * 0.5f, 4.3f, Ink.White, 0, 1.1f);
                    { var c = V(w * 0.45f, 0, 5f); r.Who(Deed.Chase, Kid, c.x, c.z - 0.75f, 0, 0, Held.None, c); r.Who(Deed.Chase, Kid, c.x, c.z + 0.75f, 0, 0, Held.None, c); }
                    r.Lantern(w * 0.8f, 2.05f, 3.85f, Ink.Crimson, Room.Rose, 1.1f); r.Who(Deed.Chat, Woman, w * 0.85f, 4.6f, 300); r.Who(Deed.Chat, Woman, w * 0.85f - 1.1f, 5.2f, 110); Brazier(r, w * 0.12f, 3.2f);
                    break;
                case 3: // supper with a view
                    r.Meal(w * 0.4f, 3.7f, 2.3f, 0, 0.85f, Ink.DeepRed, false, (Deed.Feast, Man), (Deed.Eat, Woman), (Deed.Merry, Smith), (Deed.Eat, Man)); r.Lantern(w * 0.4f, 2.4f, 3.7f, Ink.Gold, Room.Candle, 1.5f); foreach (int a in new[] { -1, 1 }) r.s.Box(V(w * 0.4f + a * 1.5f, 1.5f, 3.7f), V(0.09f, 3, 0.09f), Ink.Bark); r.s.Box(V(w * 0.4f, 3, 3.7f), V(3.1f, 0.07f, 0.07f), Ink.Bark);
                    r.Who(Deed.Lute, Man, w * 0.4f + 2.4f, 4.4f, 250); r.Barrel(w * 0.85f, y, 0.9f); r.Barrel(w * 0.85f + 0.8f, y, 0.75f);
                    break;
                case 4: // arrows, stones, and a man who counts them
                    r.Rack(w * 0.3f, y + 0.4f, 1.8f, 180); r.Crate(w * 0.6f, y, 0.6f, 5); r.Crate(w * 0.6f + 0.75f, y, 0.6f, -9); r.Crate(w * 0.6f + 0.35f, y, 0.5f, 22, 0.6f); for (int i = 0; i < 12; i++) r.s.Ball(V(w * 0.82f + i % 4 * 0.26f, 0.12f + i / 8 * 0.2f, y + i / 4 % 2 * 0.26f), Vector3.one * 0.13f, i % 2 == 0 ? Ink.Grey : Ink.Cloth, -90, 7, 5, r.Odd());
                    r.Who(Deed.Write, Old, w * 0.6f + 0.3f, y - 0.95f, 0); r.Who(Deed.Shine, Role.Guard, w * 0.3f, y - 0.6f, 180); Brazier(r, w * 0.45f, 3); { float x = Free(w * 0.8f); if (x > 0) Spyglass(r, x, -1.1f); }
                    break;
                default: // two in love, and a sleeper
                    r.Bench(w * 0.3f, y, 1.6f, 0); r.Who(Deed.Cuddle, Man, w * 0.3f - 0.22f, y, 0, 0.46f); r.Who(Deed.Cuddle, Woman, w * 0.3f + 0.22f, y, 0, 0.46f); r.Lantern(w * 0.3f + 1.2f, 1.9f, y, Ink.Violet, Room.Violet, 1); r.s.Box(V(w * 0.3f + 1.2f, 1.25f, y + 0.2f), V(0.09f, 2.5f, 0.09f), Ink.Bark); r.s.Box(V(w * 0.3f + 1.2f, 2.5f, y + 0.05f), V(0.07f, 0.07f, 0.4f), Ink.Bark);
                    r.Hay(w * 0.75f, 4.3f, 2, 0.5f, 1.4f); Brazier(r, w * 0.55f, 2.9f); r.Who(Deed.Warm, Man, w * 0.55f, 3.65f, 180); r.Plant(w * 0.3f - 1.2f, y, 1.1f);
                    break;
            }
        }
    }
}
