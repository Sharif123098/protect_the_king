using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// What stands and lies about in the adventures.
    public enum Prop
    {
        Chest, Lid, Jaw, Lantern, Skeleton, Shrine, Mound, Stone, OldSword, BellPost, Tent, Embers, Letter, Beacon, Totem, Trunk,
        Child, ChildHead, Pilgrim, PilgrimHead, Crone, CroneHead, Trader, TraderHead, Knight, KnightHead, Ghost, Shade, Bolt, Seal,
        Herb, Track, WayLamp, Crate, Cage, Arch, Barrier, Bier // of the errands, drawn by MissionShape
    }

    /// Draws the things of the adventures, each once, out of the simple forms and colours that everybody is made of.
    static class AdventureProps
    {
        public const int Count = 38;

        public static Mesh Make(Prop what)
        {
            if (what == Prop.Bolt) return Bolt();
            var dice = new System.Random((int)what * 37 + 11);
            float R(float from, float to) => from + (to - from) * (float)dice.NextDouble();
            var s = new Shape(true) { Group = 1 };
            switch (what)
            {
                case Prop.Chest:
                    s.Box(new Vector3(0, 0.23f, 0), new Vector3(0.86f, 0.42f, 0.52f), Ink.Wood, null, -0.05f);
                    s.Box(new Vector3(0, 0.44f, 0), new Vector3(0.76f, 0.02f, 0.42f), Ink.Gold, null, -0.05f); // what gleams in it
                    for (int i = 0; i < 9; i++) s.Ball(new Vector3(R(-0.32f, 0.32f), 0.45f, R(-0.16f, 0.16f)), Vector3.one * R(0.025f, 0.05f), i % 4 == 0 ? Ink.Ruby : Ink.Gold, -10, 6, 3);
                    foreach (float x in new[] { -0.4f, 0, 0.4f }) { s.Box(new Vector3(x, 0.23f, 0), new Vector3(0.05f, 0.44f, 0.55f), Ink.Iron); }
                    s.Box(new Vector3(0, 0.36f, 0.275f), new Vector3(0.12f, 0.13f, 0.03f), Ink.Gold);
                    break;
                case Prop.Lid: // turns round its rear edge, which is its middle
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (i * 36 + 18) * Mathf.Deg2Rad;
                        s.Box(new Vector3(0, Mathf.Sin(a) * 0.17f, 0.26f - Mathf.Cos(a) * 0.23f), new Vector3(0.88f, 0.035f, 0.165f), Ink.Wood, Quaternion.Euler(i * 36 - 72, 0, 0), i % 2 * 0.06f);
                    }
                    foreach (float x in new[] { -0.4f, 0, 0.4f }) for (int i = 0; i < 5; i++) { float a = (i * 36 + 18) * Mathf.Deg2Rad; s.Box(new Vector3(x, Mathf.Sin(a) * 0.185f, 0.26f - Mathf.Cos(a) * 0.245f), new Vector3(0.05f, 0.03f, 0.175f), Ink.Iron, Quaternion.Euler(i * 36 - 72, 0, 0)); }
                    s.Box(new Vector3(0, 0.03f, 0.52f), new Vector3(0.1f, 0.12f, 0.03f), Ink.Gold);
                    break;
                case Prop.Jaw: // the teeth of a chest that is none
                    for (int i = 0; i < 9; i++) { float x = -0.38f + i * 0.095f; s.Rod(new Vector3(x, 0.4f, 0.24f), new Vector3(x, 0.53f + (i % 2) * 0.04f, 0.27f), 0.032f, 0.004f, Ink.OldBone, 5); }
                    for (int side = -1; side < 2; side += 2) for (int i = 0; i < 4; i++) s.Rod(new Vector3(side * 0.4f, 0.4f, -0.12f + i * 0.1f), new Vector3(side * 0.42f, 0.5f, -0.12f + i * 0.1f), 0.028f, 0.004f, Ink.OldBone, 5);
                    s.Box(new Vector3(0, 0.45f, 0), new Vector3(0.8f, 0.03f, 0.46f), Ink.Maw);
                    s.Ball(new Vector3(0, 0.46f, 0.14f), new Vector3(0.13f, 0.05f, 0.3f), Ink.Gore);
                    s.Ball(new Vector3(0.06f, 0.44f, 0.42f), new Vector3(0.1f, 0.03f, 0.18f), Ink.Gore, -90, 8, 5, 0, Quaternion.Euler(24, 14, 0));
                    for (int side = -1; side < 2; side += 2) s.Ball(new Vector3(side * 0.2f, 0.5f, -0.1f), new Vector3(0.05f, 0.05f, 0.05f), Ink.SapGlow);
                    break;
                case Prop.Lantern: LanternAt(s, Vector3.zero, Ink.EmberGlow); break;
                case Prop.Skeleton: // leans against nothing any more
                    s.Ball(new Vector3(0, 0.1f, -0.1f), new Vector3(0.16f, 0.09f, 0.12f), Ink.OldBone);
                    s.Rod(new Vector3(0, 0.1f, 0), new Vector3(0.03f, 0.13f, 0.5f), 0.025f, 0.02f, Ink.OldBone, 5);
                    for (int i = 0; i < 5; i++) for (int side = -1; side < 2; side += 2) { float z = 0.16f + i * 0.07f; s.Rod(new Vector3(0.02f, 0.14f, z), new Vector3(side * (0.15f - i * 0.008f), 0.12f, z + 0.03f), 0.012f, 0.01f, Ink.OldBone, 4); s.Rod(new Vector3(side * (0.15f - i * 0.008f), 0.12f, z + 0.03f), new Vector3(side * 0.08f, 0.2f, z + 0.05f), 0.01f, 0.007f, Ink.OldBone, 4); }
                    SkullAt(s, new Vector3(0.05f, 0.1f, 0.68f));
                    for (int side = -1; side < 2; side += 2) { s.Rod(new Vector3(side * 0.1f, 0.08f, -0.16f), new Vector3(side * 0.24f, 0.05f, -0.55f), 0.025f, 0.02f, Ink.OldBone, 5); s.Rod(new Vector3(side * 0.24f, 0.05f, -0.55f), new Vector3(side * 0.16f, 0.03f, -0.95f), 0.02f, 0.015f, Ink.OldBone, 5); }
                    s.Rod(new Vector3(0.16f, 0.13f, 0.44f), new Vector3(0.5f, 0.04f, 0.6f), 0.016f, 0.013f, Ink.OldBone, 5); s.Rod(new Vector3(0.5f, 0.04f, 0.6f), new Vector3(0.66f, 0.03f, 0.88f), 0.013f, 0.01f, Ink.OldBone, 5);
                    s.Rod(new Vector3(-0.05f, 0.13f, 0.3f), new Vector3(-0.16f, 0.66f, 0.2f), 0.008f, 0.008f, Ink.Wood, 4); s.Box(new Vector3(-0.155f, 0.62f, 0.205f), new Vector3(0.05f, 0.12f, 0.004f), Ink.Crimson, Quaternion.Euler(0, 20, 12)); // an arrow
                    s.Box(new Vector3(-0.05f, 0.05f, 0.12f), new Vector3(0.42f, 0.05f, 0.5f), Ink.DarkRag, Quaternion.Euler(0, 14, 0));
                    break;
                case Prop.Shrine:
                    s.Box(new Vector3(0, 0.12f, 0), new Vector3(1.2f, 0.26f, 0.9f), Ink.Grey, null, -0.14f, 0.94f);
                    s.Box(new Vector3(0, 0.36f, -0.08f), new Vector3(0.92f, 0.24f, 0.62f), Ink.Grey, null, -0.08f, 0.96f);
                    for (int side = -1; side < 2; side += 2) s.Box(new Vector3(side * 0.38f, 0.98f, -0.14f), new Vector3(0.14f, 1.02f, 0.42f), Ink.Grey, Quaternion.Euler(0, 0, side * 2), -0.05f);
                    s.Box(new Vector3(0, 1f, -0.33f), new Vector3(0.7f, 1.02f, 0.08f), Ink.Grey, null, -0.24f);
                    s.Box(new Vector3(-0.27f, 1.6f, -0.12f), new Vector3(0.72f, 0.09f, 0.6f), Ink.Grey, Quaternion.Euler(0, 0, 30), 0);
                    s.Box(new Vector3(0.27f, 1.6f, -0.12f), new Vector3(0.72f, 0.09f, 0.6f), Ink.Grey, Quaternion.Euler(0, 0, -30), 0.03f);
                    s.Loft(8, Ink.White, new[] { new Ring(0.49f, 0.15f, 0.12f, 0.1f, -0.12f), new Ring(0.8f, 0.11f, 0.09f, 0.08f, -0.12f), new Ring(1.04f, 0.13f, 0.08f, 0.07f, -0.12f), new Ring(1.13f, 0.05f, 0.05f, 0.05f, -0.12f) }); // somebody holy
                    s.Ball(new Vector3(0, 1.21f, -0.1f), new Vector3(0.075f, 0.09f, 0.08f), Ink.White);
                    for (int side = -1; side < 2; side += 2) s.Rod(new Vector3(side * 0.12f, 0.98f, -0.08f), new Vector3(side * 0.02f, 0.88f, 0.04f), 0.035f, 0.025f, Ink.White, 6);
                    s.Loft(10, Ink.Gold, new[] { new Ring(1.3f, 0.12f, 0.02f, 0.02f, -0.15f), new Ring(1.33f, 0.13f, 0.02f, 0.02f, -0.15f) }, true);
                    for (int i = 0; i < 6; i++) { float x = -0.44f + i * 0.17f + R(-0.03f, 0.03f), h = R(0.07f, 0.2f), z = R(0.24f, 0.36f); s.Rod(new Vector3(x, 0.24f, z), new Vector3(x, 0.24f + h, z), 0.03f, 0.027f, Ink.Fur, 6); s.Ball(new Vector3(x, 0.275f + h, z), new Vector3(0.013f, 0.035f, 0.013f), Ink.EmberGlow, -90, 5, 3); }
                    for (int i = 0; i < 9; i++) s.Ball(new Vector3(R(-0.6f, 0.6f), R(0.02f, 0.3f), 0.46f), new Vector3(0.09f, 0.03f, 0.05f), Ink.Moss, -90, 6, 3);
                    break;
                case Prop.Mound:
                    s.Ball(Vector3.zero, new Vector3(0.5f, 0.2f, 1), Ink.Umber, 0, 12, 4);
                    for (int i = 0; i < 16; i++) { float a = R(0, 6.28f); s.Ball(new Vector3(Mathf.Sin(a) * R(0.4f, 0.62f), 0.03f, Mathf.Cos(a) * R(0.8f, 1.1f)), new Vector3(R(0.05f, 0.12f), R(0.04f, 0.09f), R(0.05f, 0.12f)), i % 3 == 0 ? Ink.Grey : Ink.Umber, -20, 6, 3); }
                    break;
                case Prop.Stone:
                    s.Box(new Vector3(0, 0.08f, 0), new Vector3(0.82f, 0.18f, 0.4f), Ink.Grey, null, -0.16f, 0.93f);
                    s.Plate(new[] { new Vector2(-0.32f, 0), new Vector2(-0.33f, 0.72f), new Vector2(-0.24f, 0.98f), new Vector2(0, 1.1f), new Vector2(0.24f, 0.98f), new Vector2(0.33f, 0.72f), new Vector2(0.32f, 0) }, new Vector3(0, 0.14f, 0), Quaternion.Euler(-4, 0, 1.5f), 0.16f, Ink.Grey, -0.04f);
                    s.Box(new Vector3(0, 0.92f, 0.1f), new Vector3(0.05f, 0.3f, 0.02f), Ink.Grey, Quaternion.Euler(-4, 0, 1), -0.35f); s.Box(new Vector3(0, 0.98f, 0.1f), new Vector3(0.2f, 0.05f, 0.02f), Ink.Grey, Quaternion.Euler(-4, 0, 1), -0.35f);
                    for (int i = 0; i < 4; i++) s.Box(new Vector3(R(-0.03f, 0.03f), 0.68f - i * 0.1f, 0.1f - i * 0.006f), new Vector3(R(0.3f, 0.44f), 0.028f, 0.012f), Ink.Grey, Quaternion.Euler(-4, 0, 1), -0.35f); // words
                    for (int i = 0; i < 6; i++) s.Ball(new Vector3(R(-0.35f, 0.35f), R(0.1f, 0.3f), 0.12f), new Vector3(0.08f, 0.05f, 0.03f), Ink.Moss, -90, 6, 3);
                    break;
                case Prop.OldSword: // upright, its point in the ground
                    s.Box(new Vector3(0, 0.4f, 0), new Vector3(0.06f, 0.9f, 0.014f), Ink.Pale, null, 0.1f);
                    s.Box(new Vector3(0, 0.4f, 0), new Vector3(0.012f, 0.86f, 0.018f), Ink.GhostGlow);
                    s.Box(new Vector3(0, 0.87f, 0), new Vector3(0.3f, 0.045f, 0.05f), Ink.Gold);
                    s.Rod(new Vector3(0, 0.88f, 0), new Vector3(0, 1.08f, 0), 0.018f, 0.018f, Ink.Leather, 6);
                    s.Ball(new Vector3(0, 1.11f, 0), Vector3.one * 0.036f, Ink.Sapphire);
                    break;
                case Prop.BellPost: // a cord leads down to him who lies there
                    s.Rod(new Vector3(0, -0.1f, 0), new Vector3(0, 1.25f, 0), 0.035f, 0.028f, Ink.Wood, 6);
                    s.Rod(new Vector3(-0.02f, 1.2f, 0), new Vector3(0.34f, 1.26f, 0), 0.024f, 0.018f, Ink.Wood, 5);
                    s.Loft(8, Ink.Gold, new[] { new Ring(0.96f, 0.1f), new Ring(1.02f, 0.075f), new Ring(1.12f, 0.055f), new Ring(1.17f, 0.02f) }.Select(0.3f), true);
                    s.Ball(new Vector3(0.3f, 0.95f, 0), Vector3.one * 0.025f, Ink.Iron);
                    s.Rod(new Vector3(0.3f, 0.95f, 0), new Vector3(0.42f, 0, 0.18f), 0.006f, 0.006f, Ink.Rope, 4);
                    break;
                case Prop.Tent:
                    for (int side = -1; side < 2; side += 2)
                    {
                        s.Facet(new Vector3(side, 1, 0), Ink.Sack, -0.05f, new Vector3(0, 1.42f, -1.1f), new Vector3(0, 1.36f, 1.05f), new Vector3(side * 1.02f, 0.02f, 1), new Vector3(side * 0.98f, 0.02f, -1.1f));
                        s.Facet(new Vector3(-side, -1, 0), Ink.Sack, -0.4f, new Vector3(0, 1.4f, -1.1f), new Vector3(0, 1.34f, 1.05f), new Vector3(side, 0.02f, 1), new Vector3(side * 0.96f, 0.02f, -1.1f));
                        s.Rod(new Vector3(side * 0.12f, 1.55f, 1.07f), new Vector3(-side * 0.62f, 0, 1.12f), 0.026f, 0.03f, Ink.Wood, 5);
                    }
                    s.Facet(new Vector3(0, 0, -1), Ink.Sack, -0.12f, new Vector3(0, 1.42f, -1.1f), new Vector3(-0.98f, 0.02f, -1.1f), new Vector3(0.98f, 0.02f, -1.1f));
                    s.Facet(new Vector3(0, 0, 1), Ink.Sack, -0.5f, new Vector3(0, 1.4f, -1.08f), new Vector3(-0.96f, 0.02f, -1.08f), new Vector3(0.96f, 0.02f, -1.08f));
                    s.Facet(new Vector3(0.4f, 0, 1), Ink.Sack, 0, new Vector3(0, 1.36f, 1.06f), new Vector3(0.98f, 0.02f, 1.02f), new Vector3(0.6f, 0.02f, 1.24f));
                    s.Box(new Vector3(-0.2f, 0.05f, 0), new Vector3(0.6f, 0.1f, 1.5f), Ink.Rag, Quaternion.Euler(0, 6, 0), -0.1f);
                    s.Ball(new Vector3(0.75f, 0.14f, 1.42f), new Vector3(0.2f, 0.16f, 0.15f), Ink.Leather);
                    break;
                case Prop.Embers:
                    for (int i = 0; i < 9; i++) s.Ball(Round(i * 0.7f, 0.42f, 0.05f), new Vector3(R(0.07f, 0.12f), R(0.06f, 0.1f), R(0.07f, 0.12f)), Ink.Grey, -90, 6, 4);
                    for (int i = 0; i < 5; i++) { float a = i * 1.26f + R(-0.2f, 0.2f); s.Rod(Round(a, 0.34f, 0.05f), Round(a + 0.3f, 0.05f, 0.17f), 0.045f, 0.03f, Ink.Night, 6); s.Rod(Round(a, 0.16f, 0.08f), Round(a, 0.05f, 0.15f), 0.032f, 0.025f, Ink.EmberGlow, 5); }
                    for (int i = 0; i < 8; i++) s.Ball(Round(R(0, 6.28f), R(0, 0.2f), 0.04f), Vector3.one * R(0.02f, 0.04f), Ink.EmberGlow, -90, 5, 3);
                    s.Rod(new Vector3(-0.7f, 0.13f, -0.5f), new Vector3(0.5f, 0.13f, -0.75f), 0.14f, 0.12f, Ink.Bark, 7); // to sit on
                    break;
                case Prop.Letter: // on a stump, a knife through it
                    s.Rod(new Vector3(0, -0.05f, 0), new Vector3(0, 0.42f, 0), 0.24f, 0.2f, Ink.Bark, 9); s.Rod(new Vector3(0, 0.42f, 0), new Vector3(0, 0.425f, 0), 0.19f, 0.19f, Ink.Heartwood, 9);
                    s.Box(new Vector3(0, 0.435f, 0), new Vector3(0.2f, 0.008f, 0.27f), Ink.White, Quaternion.Euler(0, 24, 0), 0.25f);
                    s.Box(new Vector3(0.02f, 0.5f, -0.03f), new Vector3(0.022f, 0.14f, 0.006f), Ink.Steel, Quaternion.Euler(0, 20, 8)); s.Rod(new Vector3(0.012f, 0.56f, -0.03f), new Vector3(-0.002f, 0.67f, -0.03f), 0.014f, 0.016f, Ink.Leather, 6);
                    break;
                case Prop.Beacon:
                    for (int i = 0; i < 3; i++) { float a = i * 2.094f; s.Rod(Round(a, 0.62f, -0.05f), Round(a + 0.5f, 0.2f, 1.95f), 0.06f, 0.045f, Ink.Wood, 6); s.Rod(Round(a, 0.47f, 0.7f), Round(a + 2.094f, 0.47f, 0.8f), 0.028f, 0.028f, Ink.Wood, 5); }
                    s.Loft(10, Ink.Iron, new[] { new Ring(1.8f, 0.16f), new Ring(1.92f, 0.34f), new Ring(2.05f, 0.42f) }, true);
                    for (int i = 0; i < 7; i++) { float a = i * 0.9f; s.Rod(Round(a, 0.3f, 1.98f), Round(a + 2.6f, 0.2f, 2.2f), 0.04f, 0.03f, Ink.DeadBark, 5); }
                    break;
                case Prop.Totem:
                    s.Rod(new Vector3(0, -0.2f, 0), new Vector3(0.05f, 1.9f, 0.03f), 0.12f, 0.07f, Ink.DeadBark, 8);
                    for (int i = 0; i < 3; i++) SkullAt(s, Round(i * 2.1f, 0.12f, 0.95f + i * 0.24f));
                    s.Ball(new Vector3(0.05f, 2, 0.06f), new Vector3(0.14f, 0.13f, 0.2f), Ink.OldBone); s.Rod(new Vector3(0.05f, 1.96f, 0.18f), new Vector3(0.05f, 1.86f, 0.42f), 0.08f, 0.045f, Ink.OldBone, 6);
                    for (int side = -1; side < 2; side += 2)
                    {
                        s.Ball(new Vector3(0.05f + side * 0.09f, 2.01f, 0.2f), new Vector3(0.03f, 0.035f, 0.03f), Ink.BloodGlow);
                        Vector3 a = new Vector3(0.05f + side * 0.1f, 2.1f, 0), b = new Vector3(0.05f + side * 0.36f, 2.34f, -0.06f), c = new Vector3(0.05f + side * 0.42f, 2.68f, 0.08f);
                        s.Rod(a, b, 0.032f, 0.025f, Ink.Antler, 6); s.Rod(b, c, 0.025f, 0.008f, Ink.Antler, 5); s.Rod(b, b + new Vector3(side * 0.22f, 0.14f, 0.1f), 0.018f, 0.005f, Ink.Antler, 5); s.Rod(a * 0.4f + b * 0.6f, a * 0.4f + b * 0.6f + new Vector3(side * 0.02f, 0.24f, 0.1f), 0.018f, 0.005f, Ink.Antler, 5);
                        s.Rod(new Vector3(0, 1.45f, 0), new Vector3(side * 0.55f, 1.6f, 0.05f), 0.03f, 0.018f, Ink.DeadBark, 5);
                        for (int i = 0; i < 3; i++) s.Box(new Vector3(side * (0.22f + i * 0.13f), 1.34f - i % 2 * 0.06f, 0.03f), new Vector3(0.07f, 0.36f, 0.01f), i == 1 ? Ink.DeepRed : Ink.DarkRag, Quaternion.Euler(0, i * 20, side * 4));
                    }
                    for (int i = 0; i < 5; i++) s.Box(Round(i * 1.26f, 0.115f - i * 0.006f, 0.35f + i * 0.14f), new Vector3(0.03f, 0.13f, 0.02f), Ink.BloodGlow, Quaternion.Euler(0, i * 72, 30)); // cut into the wood
                    for (int i = 0; i < 8; i++) s.Ball(Round(R(0, 6.28f), R(0.25f, 0.55f), 0.03f), new Vector3(R(0.05f, 0.1f), 0.04f, R(0.05f, 0.1f)), i % 2 == 0 ? Ink.OldBone : Ink.Grey, -90, 6, 3);
                    break;
                case Prop.Trunk: // stands on its foot: 8 m high
                {
                    Vector3 before = new Vector3(0, -0.3f, 0);
                    for (int i = 1; i <= 7; i++) { var next = new Vector3(R(-0.09f, 0.09f), -0.3f + i * 1.2f, R(-0.09f, 0.09f)); s.Rod(before, next, 0.33f - (i - 1) * 0.036f, 0.33f - i * 0.036f, i % 3 == 0 ? Ink.DeadBark : Ink.Bark, 9, -0.05f); before = next; }
                    for (int i = 0; i < 11; i++) { float a = R(0, 6.28f), y = R(3.6f, 7.9f), l = R(0.6f, 1.5f); Vector3 from = Round(a, 0.1f, y), to = Round(a, l, y + l * 0.6f); s.Rod(from, to, 0.06f, 0.025f, Ink.Bark, 5); s.Rod(to, to + Round(a + R(-1f, 1f), 0.5f, 0.3f), 0.025f, 0.006f, Ink.Bark, 4); }
                    for (int i = 0; i < 6; i++) { float a = i * 1.05f; s.Rod(Round(a, 0.2f, 0.25f), Round(a, R(0.5f, 0.8f), -0.12f), 0.1f, 0.03f, Ink.DeadBark, 5); }
                    break;
                }
                case Prop.Child: Cloak(s, 0.86f, 0.24f, Ink.DeepRed, 0); Arm(s, new Vector3(0.12f, 0.68f, 0.04f), new Vector3(0.25f, 0.52f, 0.24f), Ink.DeepRed, Ink.Skin); break;
                case Prop.ChildHead: Head(s, 0.9f, Ink.Skin, Ink.DeepRed, Ink.Blond, false); break;
                case Prop.Pilgrim:
                    Cloak(s, 1.42f, 0.34f, Ink.Umber, 0.02f); Arm(s, new Vector3(0.2f, 1.2f, 0.04f), new Vector3(0.36f, 1.02f, 0.3f), Ink.Umber, Ink.Tan);
                    s.Rod(new Vector3(0.36f, 0, 0.32f), new Vector3(0.37f, 1.75f, 0.28f), 0.02f, 0.018f, Ink.Wood, 5); s.Box(new Vector3(-0.17f, 0.82f, 0.18f), new Vector3(0.22f, 0.24f, 0.1f), Ink.Leather, Quaternion.Euler(-8, -20, 0));
                    break;
                case Prop.PilgrimHead: Head(s, 1, Ink.Tan, Ink.Umber, Ink.Grey, true); break;
                case Prop.Crone:
                    Cloak(s, 1.12f, 0.36f, Ink.DarkRag, 0.22f); Arm(s, new Vector3(0.2f, 0.95f, 0.2f), new Vector3(0.32f, 0.8f, 0.46f), Ink.DarkRag, Ink.Skin);
                    s.Rod(new Vector3(0.34f, 0, 0.52f), new Vector3(0.32f, 1.06f, 0.46f), 0.02f, 0.024f, Ink.DeadBark, 5); s.Ball(new Vector3(0.32f, 1.1f, 0.46f), new Vector3(0.045f, 0.05f, 0.045f), Ink.GhostGlow);
                    s.Loft(12, Ink.Violet, new[] { new Ring(0.72f, 0.3f, 0.3f, 0.3f, 0.12f, -0.05f, 0.08f), new Ring(0.98f, 0.24f, 0.17f, 0.24f, 0.17f), new Ring(1.13f, 0.09f, 0.08f, 0.1f, 0.22f) }, true, 5);
                    break;
                case Prop.CroneHead: Head(s, 0.96f, Ink.PaleFlesh, Ink.Violet, Ink.White, false, 0.04f); break;
                case Prop.Trader:
                    Cloak(s, 1.44f, 0.36f, Ink.DeepMoss, 0.05f);
                    s.Box(new Vector3(0, 1.12f, -0.36f), new Vector3(0.58f, 0.8f, 0.34f), Ink.Leather, null, -0.05f, 0.92f); s.Rod(new Vector3(-0.38f, 1.58f, -0.34f), new Vector3(0.38f, 1.58f, -0.34f), 0.1f, 0.1f, Ink.Crimson, 8);
                    for (int i = 0; i < 5; i++) s.Rod(new Vector3(-0.24f + i * 0.11f, 1.5f, -0.38f), new Vector3(-0.34f + i * 0.16f, 1.95f + i % 2 * 0.16f, -0.42f), 0.016f, 0.012f, i % 2 == 0 ? Ink.Steel : Ink.Wood, 4);
                    s.Rod(new Vector3(0.3f, 0.95f, -0.4f), new Vector3(0.33f, 0.8f, -0.4f), 0.07f, 0.09f, Ink.Gold, 8); s.Ball(new Vector3(-0.33f, 0.95f, -0.38f), new Vector3(0.07f, 0.1f, 0.07f), Ink.Sapphire);
                    Arm(s, new Vector3(0.22f, 1.22f, 0.04f), new Vector3(0.36f, 1.12f, 0.34f), Ink.DeepMoss, Ink.Brown); Arm(s, new Vector3(-0.22f, 1.22f, 0.04f), new Vector3(-0.18f, 0.94f, 0.3f), Ink.DeepMoss, Ink.Brown);
                    LanternAt(s, new Vector3(0.36f, 0.74f, 0.36f), Ink.EmberGlow);
                    break;
                case Prop.TraderHead: Head(s, 1.02f, Ink.Night, Ink.DeepMoss, Ink.Night, false); break; // nobody sees his face
                case Prop.Knight: // sits against a stone, one hand on his wound
                    s.Ball(new Vector3(0, 0.3f, -0.42f), new Vector3(0.55f, 0.6f, 0.34f), Ink.Grey, -60, 9, 5, -0.3f);
                    s.Loft(10, Ink.DeepBlue, new[] { new Ring(0.05f, 0.2f, 0.16f, 0.16f, -0.02f), new Ring(0.3f, 0.17f, 0.13f, 0.13f, -0.06f), new Ring(0.55f, 0.24f, 0.16f, 0.14f, -0.12f), new Ring(0.72f, 0.12f, 0.09f, 0.09f, -0.14f) });
                    s.Box(new Vector3(0.01f, 0.36f, 0.09f), new Vector3(0.05f, 0.26f, 0.02f), Ink.Gold, Quaternion.Euler(-14, 0, 0));
                    for (int side = -1; side < 2; side += 2)
                    {
                        s.Ball(new Vector3(side * 0.25f, 0.62f, -0.12f), new Vector3(0.1f, 0.09f, 0.1f), Ink.Iron);
                        Vector3 knee = side < 0 ? new Vector3(-0.2f, 0.4f, 0.42f) : new Vector3(0.24f, 0.09f, 0.48f), foot = side < 0 ? new Vector3(-0.22f, 0.05f, 0.7f) : new Vector3(0.34f, 0.07f, 0.92f);
                        s.Rod(new Vector3(side * 0.12f, 0.12f, 0.06f), knee, 0.095f, 0.075f, Ink.Mail, 7); s.Rod(knee, foot, 0.075f, 0.055f, Ink.Iron, 7); s.Ball(knee, Vector3.one * 0.082f, Ink.Iron); s.Ball(foot + new Vector3(0, 0, 0.06f), new Vector3(0.055f, 0.055f, 0.13f), Ink.Boot);
                    }
                    s.Rod(new Vector3(0.26f, 0.6f, -0.1f), new Vector3(0.34f, 0.36f, 0.1f), 0.06f, 0.05f, Ink.Mail, 6); s.Rod(new Vector3(0.34f, 0.36f, 0.1f), new Vector3(0.08f, 0.32f, 0.17f), 0.05f, 0.04f, Ink.Iron, 6);
                    s.Rod(new Vector3(-0.26f, 0.6f, -0.1f), new Vector3(-0.44f, 0.3f, 0.02f), 0.06f, 0.05f, Ink.Mail, 6); s.Rod(new Vector3(-0.44f, 0.3f, 0.02f), new Vector3(-0.56f, 0.06f, 0.2f), 0.05f, 0.04f, Ink.Iron, 6);
                    s.Ball(new Vector3(0.06f, 0.3f, 0.15f), new Vector3(0.07f, 0.09f, 0.03f), Ink.Gore); s.Ball(new Vector3(0.3f, 0.01f, 0.2f), new Vector3(0.24f, 0.012f, 0.3f), Ink.Gore);
                    s.Box(new Vector3(-0.72f, 0.03f, 0.35f), new Vector3(0.05f, 0.012f, 0.9f), Ink.Steel, Quaternion.Euler(0, 24, 0)); s.Box(new Vector3(-0.9f, 0.04f, -0.06f), new Vector3(0.24f, 0.03f, 0.04f), Ink.Iron, Quaternion.Euler(0, 24, 0));
                    break;
                case Prop.KnightHead:
                    s.At(new Vector3(0, 0.3f, 0)); s.Ball(new Vector3(0, 0.02f, 0.02f), new Vector3(0.085f, 0.11f, 0.095f), Ink.Skin); s.Ball(new Vector3(0, 0.05f, -0.015f), new Vector3(0.105f, 0.12f, 0.11f), Ink.Iron, -5, 9, 4); s.Ball(new Vector3(0, -0.04f, 0.035f), new Vector3(0.075f, 0.06f, 0.08f), Ink.Hair);
                    s.Box(new Vector3(0, 0.02f, 0.113f), new Vector3(0.02f, 0.09f, 0.03f), Ink.Iron); for (int side = -1; side < 2; side += 2) s.Ball(new Vector3(side * 0.034f, 0.025f, 0.098f), Vector3.one * 0.012f, Ink.Night, -90, 5, 3);
                    return Lowered(s.Finish(what.ToString(), null), 0.3f);
                case Prop.Ghost:
                    s.Loft(15, Ink.Shroud, new[] { new Ring(0.12f, 0.3f, 0.26f, 0.5f, -0.12f, -0.3f, 0.2f), new Ring(0.5f, 0.24f, 0.2f, 0.32f, -0.05f, -0.1f, 0.14f), new Ring(1.05f, 0.21f, 0.16f, 0.18f, 0, 0, 0.07f), new Ring(1.4f, 0.22f, 0.14f, 0.15f, 0, 0.1f, 0.03f), new Ring(1.52f, 0.09f, 0.08f, 0.09f) }, true, 6);
                    s.Ball(new Vector3(0, 1.64f, 0), new Vector3(0.13f, 0.17f, 0.15f), Ink.Shroud, -90, 9, 6, 0.1f); s.Ball(new Vector3(0, 1.61f, 0.075f), new Vector3(0.085f, 0.12f, 0.085f), Ink.Night);
                    for (int side = -1; side < 2; side += 2) { s.Ball(new Vector3(side * 0.035f, 1.635f, 0.15f), new Vector3(0.014f, 0.01f, 0.01f), Ink.GhostGlow, -90, 5, 3); s.Rod(new Vector3(side * 0.2f, 1.36f, 0.02f), new Vector3(side * 0.16f, 1.02f, 0.24f), 0.06f, 0.075f, Ink.Shroud, 7); }
                    s.Ball(new Vector3(0, 1, 0.3f), new Vector3(0.035f, 0.06f, 0.035f), Ink.GhostGlow, -90, 6, 4); // the light it carries
                    break;
                case Prop.Shade: // only ever seen against lightning
                    Cloak(s, 1.62f, 0.3f, Ink.Night, 0.05f); s.Ball(new Vector3(0, 1.72f, 0.08f), new Vector3(0.12f, 0.15f, 0.13f), Ink.Night);
                    for (int side = -1; side < 2; side += 2) { s.Rod(new Vector3(side * 0.2f, 1.45f, 0), new Vector3(side * 0.42f, 1.02f, 0.2f), 0.05f, 0.035f, Ink.Night, 5); s.Rod(new Vector3(side * 0.42f, 1.02f, 0.2f), new Vector3(side * 0.36f, 0.55f, 0.4f), 0.035f, 0.02f, Ink.Night, 5); s.Rod(new Vector3(side * 0.07f, 1.84f, 0.05f), new Vector3(side * 0.24f, 2.12f, 0), 0.025f, 0.005f, Ink.Night, 4); }
                    break;
                case Prop.Seal:
                    s.At(new Vector3(0, 0.5f, 0));
                    s.Plate(new[] { new Vector2(0, 0), new Vector2(0.02f, 0.16f), new Vector2(0.09f, 0.14f), new Vector2(0.15f, 0.07f), new Vector2(0.16f, -0.03f), new Vector2(0.07f, -0.06f) }, Vector3.zero, Quaternion.identity, 0.03f, Ink.Gold, 0.1f);
                    s.Ball(new Vector3(0.08f, 0.05f, 0.015f), new Vector3(0.035f, 0.035f, 0.015f), Ink.Ruby);
                    return Lowered(s.Finish(what.ToString(), null), 0.5f);
                default: MissionShape.Draw(s, what, dice); break;
            }
            return s.Finish(what.ToString(), null);
        }

        static Vector3 Round(float angle, float far, float up) => new Vector3(Mathf.Sin(angle) * far, up, Mathf.Cos(angle) * far);

        /// The bell hangs beside its post.
        static Ring[] Select(this Ring[] rings, float side) { for (int i = 0; i < rings.Length; i++) rings[i].side = side; return rings; }

        static void SkullAt(Shape s, Vector3 at)
        {
            s.Ball(at, new Vector3(0.075f, 0.085f, 0.095f), Ink.OldBone);
            s.Box(at + new Vector3(0, -0.075f, 0.05f), new Vector3(0.07f, 0.05f, 0.06f), Ink.OldBone);
            for (int i = -1; i < 2; i += 2) s.Ball(at + new Vector3(i * 0.032f, -0.005f, 0.08f), new Vector3(0.02f, 0.022f, 0.02f), Ink.Maw, -90, 6, 4);
        }

        static void LanternAt(Shape s, Vector3 at, Ink flame)
        {
            s.Box(at + new Vector3(0, 0.03f, 0), new Vector3(0.15f, 0.04f, 0.15f), Ink.Iron);
            for (int i = 0; i < 4; i++) s.Rod(at + Round(0.785f + i * 1.571f, 0.085f, 0.04f), at + Round(0.785f + i * 1.571f, 0.075f, 0.25f), 0.009f, 0.009f, Ink.Iron, 4);
            s.Box(at + new Vector3(0, 0.27f, 0), new Vector3(0.15f, 0.05f, 0.15f), Ink.Iron, null, 0, 0.45f);
            s.Rod(at + new Vector3(0, 0.05f, 0), at + new Vector3(0, 0.11f, 0), 0.026f, 0.024f, Ink.Fur, 6);
            s.Ball(at + new Vector3(0, 0.155f, 0), new Vector3(0.028f, 0.055f, 0.028f), flame, -90, 6, 4);
        }

        /// A cloak down to the ground, bent forward by so much at the shoulders.
        static void Cloak(Shape s, float high, float wide, Ink ink, float bent)
        {
            s.Loft(15, ink, new[]
            {
                new Ring(0.01f, wide, wide, wide * 1.12f, 0, -0.18f, 0.1f), new Ring(high * 0.32f, wide * 0.8f, wide * 0.75f, wide * 0.9f, bent * 0.2f, -0.06f, 0.09f), new Ring(high * 0.66f, wide * 0.7f, wide * 0.55f, wide * 0.65f, bent * 0.6f, 0, 0.05f),
                new Ring(high * 0.88f, wide * 0.72f, wide * 0.46f, wide * 0.55f, bent * 0.95f, 0.06f, 0.02f), new Ring(high * 0.97f, wide * 0.42f, wide * 0.32f, wide * 0.4f, bent, 0.04f), new Ring(high, 0.05f, 0.05f, 0.05f, bent)
            }, false, 5);
            for (int side = -1; side < 2; side += 2) s.Ball(new Vector3(side * wide * 0.3f, 0.035f, wide * 0.92f), new Vector3(0.05f, 0.045f, 0.1f), Ink.Boot, -90, 6, 4);
        }

        static void Arm(Shape s, Vector3 shoulder, Vector3 hand, Ink sleeve, Ink skin)
        {
            Vector3 elbow = (shoulder + hand) * 0.5f + new Vector3(0, -0.07f, -0.03f);
            s.Rod(shoulder, elbow, 0.06f, 0.055f, sleeve, 7);
            s.Rod(elbow, hand, 0.052f, 0.07f, sleeve, 7);
            s.Ball(hand + (hand - elbow).normalized * 0.035f, Vector3.one * 0.038f, skin, -90, 6, 4);
        }

        /// A head in a hood, its neck at the middle.
        static void Head(Shape s, float size, Ink skin, Ink hood, Ink hair, bool beard, float nose = 0.02f)
        {
            s.Ball(new Vector3(0, 0.12f, -0.02f) * size, new Vector3(0.135f, 0.165f, 0.15f) * size, hood, -90, 11, 7);
            s.Rod(new Vector3(0, 0.22f, -0.07f) * size, new Vector3(0, 0.27f, -0.2f) * size, 0.08f * size, 0.02f * size, hood, 7);
            s.Ball(new Vector3(0, 0.115f, 0.035f) * size, new Vector3(0.105f, 0.13f, 0.105f) * size, Ink.Night, -90, 9, 6);
            s.Ball(new Vector3(0, 0.105f, 0.065f) * size, new Vector3(0.078f, 0.1f, 0.085f) * size, skin, -90, 9, 6);
            if (skin == Ink.Night) { for (int side = -1; side < 2; side += 2) s.Ball(new Vector3(side * 0.032f, 0.125f, 0.148f) * size, new Vector3(0.012f, 0.008f, 0.008f), Ink.EmberGlow, -90, 5, 3); return; }
            s.Ball(new Vector3(0, 0.095f, 0.145f) * size, new Vector3(0.016f, 0.022f, nose) * size, skin, -90, 5, 3, -0.05f);
            for (int side = -1; side < 2; side += 2) { s.Ball(new Vector3(side * 0.031f, 0.125f, 0.138f) * size, new Vector3(0.012f, 0.011f, 0.01f) * size, Ink.Night, -90, 5, 3); s.Ball(new Vector3(side * 0.06f, 0.155f, 0.09f) * size, new Vector3(0.03f, 0.045f, 0.045f) * size, hair, -90, 6, 4); }
            if (beard) s.Ball(new Vector3(0, 0.03f, 0.1f) * size, new Vector3(0.06f, 0.09f, 0.055f) * size, hair, -90, 7, 5);
        }

        static Mesh Lowered(Mesh mesh, float by)
        {
            var spots = mesh.vertices;
            for (int i = 0; i < spots.Length; i++) spots[i].y -= by;
            mesh.vertices = spots;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// A crooked line of light, 1 high, for the glowing material: seen from both sides.
        static Mesh Bolt()
        {
            var dice = new System.Random(5);
            var spots = new List<Vector3>();
            var tints = new List<Color32>();
            var tris = new List<int>();
            void Line(Vector3 from, Vector3 to, int parts, float wide)
            {
                Vector3 last = from;
                for (int i = 1; i <= parts; i++)
                {
                    float left = 1 - i / (float)parts;
                    var next = Vector3.Lerp(from, to, i / (float)parts) + new Vector3((float)dice.NextDouble() - 0.5f, 0, 0) * (0.09f * Mathf.Min(1, left * 3));
                    foreach (var (w, a) in new[] { (wide * 5, (byte)60), (wide, (byte)255) })
                    {
                        int v = spots.Count;
                        var side = new Vector3(w, 0, 0);
                        spots.Add(last - side); spots.Add(last); spots.Add(last + side); spots.Add(next - side); spots.Add(next); spots.Add(next + side);
                        for (int k = 0; k < 6; k++) tints.Add(new Color32(255, 255, 255, k % 3 == 1 ? a : (byte)0));
                        for (int k = 0; k < 2; k++) { tris.Add(v + k); tris.Add(v + k + 3); tris.Add(v + k + 1); tris.Add(v + k + 1); tris.Add(v + k + 3); tris.Add(v + k + 4); }
                    }
                    last = next;
                    if (parts > 8 && i % 4 == 2) Line(last, last + new Vector3(((float)dice.NextDouble() - 0.5f) * 0.4f, -0.16f, 0), 4, wide * 0.4f);
                }
            }
            Line(new Vector3(0.05f, 1, 0), Vector3.zero, 15, 0.0045f);
            var mesh = new Mesh { name = "Bolt" };
            mesh.SetVertices(spots);
            mesh.SetColors(tints);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
